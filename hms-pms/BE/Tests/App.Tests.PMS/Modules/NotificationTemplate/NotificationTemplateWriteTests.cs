using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Rig = App.Tests.PMS.Modules.NotificationTemplate.NotificationTemplateServiceRig;

namespace App.Tests.PMS.Modules.NotificationTemplate;

/// <summary>Đường ghi đơn: <c>RowVersion</c> (R-14-01-17), trường bất biến, cờ xác nhận ở máy chủ (R-14-01-12, -13), chặn xoá (R-14-01-14), nhật ký mỗi trường (R-14-01-29, -31) và lọc danh sách trên cột mã chuỗi.</summary>
public sealed class NotificationTemplateWriteTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Người khác đã sửa (RowVersion đổi) ⇒ chặn, không ghi đè; nạp lại thì lưu được, một dòng nhật ký mỗi trường đổi, nội dung chỉ «đã đổi».</summary>
    [Fact]
    public async Task Sua_RowVersionLech_KhongGhiDe_NapLaiThiLuu_NhatKyMoiTruong()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "TPL_A");
        var stale = await _rig.EditOfAsync(Rig.Dept1, id);
        _rig.Execute($"UPDATE \"NotificationTemplate\" SET Name = 'Người khác', RowVersion = randomblob(8) WHERE Id = {id}");
        stale.Name = "Tôi sửa";

        var refused = await _rig.Request(Rig.Dept1).Service.Edit(stale);

        refused.Status.Should().BeFalse();
        refused.Field.Should().Be("RowVersion");
        refused.Message.Should().Be("Mẫu đã bị người khác sửa, hãy nạp lại");
        _rig.Rows($"SELECT Name FROM \"NotificationTemplate\" WHERE Id = {id}").Should().Equal("Người khác");

        var logsBefore = _rig.Count("SELECT COUNT(*) FROM \"Log\"");
        var fresh = await _rig.EditOfAsync(Rig.Dept1, id);
        fresh.Name = "Tôi sửa";
        fresh.BodyTemplate = "Nội dung mới {{GuestName}}";
        var saved = await _rig.Request(Rig.Dept1).Service.Edit(fresh);

        saved.Status.Should().BeTrue(saved.Message);
        _rig.Rows($"SELECT Action FROM \"Log\" WHERE Id > {logsBefore} ORDER BY Id").Should().Equal("Name: 'Người khác' → 'Tôi sửa'", "BodyTemplate: đã đổi");
    }

    /// <summary>Đổi Mã / Loại / Kênh khi sửa ⇒ từ chối đúng ô, không ghi (R-14-01-2, -5, -6).</summary>
    [Fact]
    public async Task Sua_TruongBatBien_TuChoi()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "TPL_A");
        foreach (var (field, change) in new (string, Action<EditNotificationTemplateCommand>)[]
                 {
                     ("Code", c => c.Code = "TPL_B"),
                     ("TriggerCode", c => c.TriggerCode = ENotificationTriggerCode.ReservationCancelled),
                     ("Channel", c => c.Channel = ENotificationChannel.Sms),
                 })
        {
            var command = await _rig.EditOfAsync(Rig.Dept1, id);
            command.Name = "Đổi tên";
            change(command);

            var result = await _rig.Request(Rig.Dept1).Service.Edit(command);

            result.Status.Should().BeFalse(field);
            result.Field.Should().Be(field);
        }

        _rig.Rows($"SELECT Code, Name, TriggerCode, Channel FROM \"NotificationTemplate\" WHERE Id = {id}").Should().Equal("TPL_A|Mẫu TPL_A|EV-01|0");
    }

    /// <summary>Tắt mẫu đang được quy tắc hoạt động dùng và lưu mẫu nhắc thiếu {{OptOutText}}: máy chủ đòi cờ, đúng cờ mới ghi.</summary>
    [Fact]
    public async Task CoXacNhan_MayChuDoi()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "TPL_A");
        _rig.SeedRule(1, id);
        var command = await _rig.EditOfAsync(Rig.Dept1, id);
        command.IsActive = false;

        var refused = await _rig.Request(Rig.Dept1).Service.Edit(command);
        refused.Status.Should().BeFalse();
        refused.Field.Should().Be("ConfirmDeactivate");
        refused.Message.Should().Contain("1 quy tắc");
        _rig.Count($"SELECT IsActive FROM \"NotificationTemplate\" WHERE Id = {id}").Should().Be(1);
        _rig.RuleCounts.Should().Equal([(true, (IsolationLevel?)IsolationLevel.Serializable)], "lượt tắt mẫu đếm quy tắc trong giao dịch SERIALIZABLE");

        command.ConfirmDeactivate = true;
        (await _rig.Request(Rig.Dept1).Service.Edit(command)).Status.Should().BeTrue();
        _rig.Count($"SELECT IsActive FROM \"NotificationTemplate\" WHERE Id = {id}").Should().Be(0);
        _rig.RuleCounts.Should().HaveCount(1, "đã xác nhận thì không đếm lại");

        var reminder = Rig.NewTemplate("TPL_REMIND");
        reminder.TriggerCode = ENotificationTriggerCode.CheckInReminder;
        reminder.Subject = "Nhắc lịch";
        var warned = await _rig.Request(Rig.Dept1).Service.Create(reminder);
        warned.Status.Should().BeFalse();
        warned.Field.Should().Be("ConfirmMissingOptOut");
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\" WHERE Code = 'TPL_REMIND'").Should().Be(0);

        reminder.ConfirmMissingOptOut = true;
        (await _rig.Request(Rig.Dept1).Service.Create(reminder)).Status.Should().BeTrue();
    }

    /// <summary>Thêm nội dung sai (loại / kênh, tiêu đề, độ dài, biến, SMS có tiêu đề) ⇒ từ chối đúng ô, đúng câu, không ghi hàng và không ghi nhật ký (R-14-01-6 … -9).</summary>
    [Fact]
    public async Task Them_NoiDungSai_TuChoiDungO_KhongGhi()
    {
        var cases = new (string Field, string Message, Action<CreateNotificationTemplateCommand> Change)[]
        {
            ("Channel", "Loại thông báo này không dùng kênh đã chọn", c => c.Channel = ENotificationChannel.Internal),
            ("Subject", "Tiêu đề không được trống", c => c.Subject = null),
            ("Subject", "tối đa 200 ký tự", c => c.Subject = new string('a', 201)),
            ("Subject", "không xuống dòng", c => c.Subject = "dòng 1\ndòng 2"),
            ("Subject", "Mẫu có biến không hợp lệ: {{BookingTerms}}", c => c.Subject = "{{BookingTerms}}"),
            ("BodyTemplate", "tối đa 20.000 ký tự", c => c.BodyTemplate = new string('a', 20001)),
            ("BodyTemplate", "Mẫu có biến không hợp lệ: {{IdentificationCard}}", c => c.BodyTemplate = "{{IdentificationCard}}"),
            ("BodyTemplate", "tối đa 500 ký tự", c => { c.Channel = ENotificationChannel.Sms; c.Subject = null; c.BodyTemplate = new string('a', 501); }),
            ("Subject", "SMS không có tiêu đề", c => c.Channel = ENotificationChannel.Sms),
            ("Code", "Mã không được trống, tối đa 50 ký tự", c => c.Code = "TPL SAI"),
        };

        foreach (var (field, message, change) in cases)
        {
            var command = Rig.NewTemplate("TPL_BAD");
            change(command);

            var result = await _rig.Request(Rig.Dept1).Service.Create(command);

            result.Status.Should().BeFalse(message);
            result.Field.Should().Be(field, message);
            result.Message.Should().Contain(message);
        }

        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0);
    }

    /// <summary>Sửa kiểm nội dung theo loại / kênh ĐANG LƯU: từ chối đúng ô, bản ghi và nhật ký giữ nguyên.</summary>
    [Fact]
    public async Task Sua_NoiDungSai_TuChoiDungO_KhongGhi()
    {
        var email = await _rig.CreateAsync(Rig.Dept1, "TPL_MAIL");
        var create = Rig.NewTemplate("TPL_SMS");
        create.Channel = ENotificationChannel.Sms;
        create.Subject = null;
        var sms = (await _rig.Request(Rig.Dept1).Service.Create(create)).Data!.Id;
        const string snapshot = "SELECT Name, IFNULL(Subject, 'NULL'), BodyTemplate, IFNULL(UpdatedUser, '') FROM \"NotificationTemplate\" ORDER BY Id";
        var before = _rig.Rows(snapshot);
        var logs = _rig.Count("SELECT COUNT(*) FROM \"Log\"");

        var cases = new (int Id, string Field, string Message, Action<EditNotificationTemplateCommand> Change)[]
        {
            (email, "Subject", "Tiêu đề không được trống", c => c.Subject = "   "),
            (email, "BodyTemplate", "Mẫu có biến không hợp lệ: {{Sai}}", c => c.BodyTemplate = "{{Sai}}"),
            (email, "BodyTemplate", "Mẫu có biến không hợp lệ: {{GuestName", c => c.BodyTemplate = "{{GuestName"),
            (email, "BodyTemplate", "tối đa 20.000 ký tự", c => c.BodyTemplate = new string('a', 20001)),
            (sms, "Subject", "SMS không có tiêu đề", c => c.Subject = "Có tiêu đề"),
            (sms, "BodyTemplate", "tối đa 500 ký tự", c => c.BodyTemplate = new string('a', 501)),
        };

        foreach (var (id, field, message, change) in cases)
        {
            var command = await _rig.EditOfAsync(Rig.Dept1, id);
            command.Name = "Tên mới";
            change(command);

            var result = await _rig.Request(Rig.Dept1).Service.Edit(command);

            result.Status.Should().BeFalse(message);
            result.Field.Should().Be(field, message);
            result.Message.Should().Contain(message);
        }

        _rig.Rows(snapshot).Should().Equal(before);
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(logs);
    }

    /// <summary>Xem trước từ chối nội dung sai như khi lưu (kênh, biến, độ dài, SMS có tiêu đề), không dựng, không ghi; chưa nhập tiêu đề vẫn xem được (R-14-01-18).</summary>
    [Fact]
    public async Task XemTruoc_NoiDungSai_TuChoiDungO_KhongGhi()
    {
        PreviewNotificationTemplateCommand Valid() => new()
        {
            TriggerCode = ENotificationTriggerCode.BookingConfirmed, Channel = ENotificationChannel.Email, Subject = "Xin chào {{GuestName}}", BodyTemplate = "Mã {{BookingReference}}",
        };
        var cases = new (string Field, string Message, Action<PreviewNotificationTemplateCommand> Change)[]
        {
            ("Channel", "Loại thông báo này không dùng kênh đã chọn", c => c.Channel = ENotificationChannel.Internal),
            ("Subject", "Mẫu có biến không hợp lệ: {{Sai}}", c => c.Subject = "{{Sai}}"),
            ("BodyTemplate", "Mẫu có biến không hợp lệ: }}", c => c.BodyTemplate = "a }}"),
            ("BodyTemplate", "tối đa 20.000 ký tự", c => c.BodyTemplate = new string('a', 20001)),
            ("Subject", "tối đa 200 ký tự", c => c.Subject = new string('a', 201)),
            ("Subject", "SMS không có tiêu đề", c => c.Channel = ENotificationChannel.Sms),
        };

        foreach (var (field, message, change) in cases)
        {
            var command = Valid();
            change(command);

            var result = await _rig.Request(Rig.Dept1).Service.Preview(command);

            result.Status.Should().BeFalse(message);
            result.Data.Should().BeNull(message);
            result.Field.Should().Be(field, message);
            result.Message.Should().Contain(message);
        }

        var ok = await _rig.Request(Rig.Dept1).Service.Preview(Valid());
        (ok.Data!.Subject, ok.Data.Body).Should().Be(("Xin chào Nguyễn Văn A", "Mã BK-2026-00001"));
        var noSubject = Valid();
        noSubject.Subject = null;
        (await _rig.Request(Rig.Dept1).Service.Preview(noSubject)).Data!.Subject.Should().BeNull();
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\"").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0);
    }

    /// <summary>Danh sách KHÔNG trả nội dung; nạp theo Id thì trả đủ (nơi cần nội dung phải gọi GetById).</summary>
    [Fact]
    public async Task DanhSach_KhongTraNoiDung_GetByIdTraDu()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "TPL_A");

        var list = await _rig.Request(Rig.Dept1).Service.SearchPagedAsync(new NotificationTemplateSearchPagedCommand());
        var one = await _rig.Request(Rig.Dept1).Service.GetById(id);

        list.Data!.Single().BodyTemplate.Should().BeNull();
        list.Data!.Single().Subject.Should().Be("Xác nhận {{BookingReference}}");
        one.Data!.BodyTemplate.Should().Be("Kính gửi {{GuestName}}");
    }

    /// <summary>Danh sách CHIẾU CỘT ở SQL: câu đọc trang không chọn cột BodyTemplate (A-140); các cột lưới vẫn đủ (Mã, Tên, Tiêu đề, cờ, mốc).</summary>
    [Fact]
    public async Task DanhSach_SqlKhongDocCotNoiDung()
    {
        await _rig.CreateAsync(Rig.Dept1, "TPL_A");
        _rig.Spy.Commands.Clear();

        var list = await _rig.Request(Rig.Dept1).Service.SearchPagedAsync(new NotificationTemplateSearchPagedCommand());

        list.Status.Should().BeTrue(list.Message);
        var item = list.Data!.Single();
        (item.Code, item.Name, item.IsActive).Should().Be(("TPL_A", "Mẫu TPL_A", true));
        item.CreatedDate.Should().NotBe(default);
        item.RowVersion.Should().NotBeEmpty();
        var pageReads = _rig.Spy.Commands.Select(c => c.Sql).Where(sql => sql.Contains("FROM \"NotificationTemplate\"", StringComparison.Ordinal) && !sql.Contains("COUNT(", StringComparison.OrdinalIgnoreCase)).ToList();
        pageReads.Should().NotBeEmpty("phép kiểm phải thấy câu đọc trang");
        pageReads.Should().OnlyContain(sql => !sql.Contains("BodyTemplate", StringComparison.Ordinal), "lưới không đọc nội dung mẫu");
    }

    /// <summary>Lượt TẮT mẫu (SERIALIZABLE) bị chọn làm nạn nhân deadlock ⇒ câu «tải lại» dưới ô RowVersion (hộp hiện «Nạp lại»), không lỗi hệ thống, không ghi (A-140).</summary>
    [Fact]
    public async Task Sua_TatMau_Deadlock_BaoTaiLai_KhongGhi()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "TPL_A");
        var edit = await _rig.EditOfAsync(Rig.Dept1, id);
        edit.IsActive = false;
        var logsBefore = _rig.Count("SELECT COUNT(*) FROM \"Log\"");

        var refused = await _rig.Request(Rig.Dept1, new App.Tests.PMS.Modules.NotificationRule.NotificationRuleFakeDbException(1205)).Service.Edit(edit);

        refused.Status.Should().BeFalse();
        refused.Message.Should().Be("Dữ liệu vừa thay đổi, vui lòng tải lại rồi thử lại");
        refused.Field.Should().Be("RowVersion");
        _rig.Rows($"SELECT IsActive FROM \"NotificationTemplate\" WHERE Id = {id}").Should().Equal("1");
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(logsBefore);
    }

    /// <summary>Xoá đơn: đang hoạt động ⇒ chặn; còn tham chiếu ⇒ chặn kèm tổng; sạch ⇒ xoá thật.</summary>
    [Fact]
    public async Task Xoa_ChanHoatDongVaThamChieu()
    {
        var id = await _rig.CreateAsync(Rig.Dept1, "TPL_A");
        (await _rig.Request(Rig.Dept1).Service.Delete(id)).Message.Should().Be("Mẫu đang hoạt động. Ngừng hoạt động trước khi xoá.");

        _rig.Execute($"UPDATE \"NotificationTemplate\" SET IsActive = 0 WHERE Id = {id}");
        _rig.SeedLog(1, id);
        var references = await _rig.Request(Rig.Dept1).Service.CountReferences(id);
        references.Data!.Select(x => (x.TableName, x.Count, x.ActiveCount)).Should().Equal(("NotificationLog", 1, 0));
        (await _rig.Request(Rig.Dept1).Service.Delete(id)).Message.Should().Be("Không thể xoá vì đã có 1 bản ghi khác sử dụng");

        _rig.Execute("DELETE FROM \"NotificationLog\"");
        (await _rig.Request(Rig.Dept1).Service.Delete(id)).Status.Should().BeTrue();
        _rig.Count("SELECT COUNT(*) FROM \"NotificationTemplate\"").Should().Be(0);
    }

    /// <summary>Lọc nhiều Loại / Kênh và tìm theo Tiêu đề chạy được trên cột lưu CHUỖI mã; mặc định mới nhất trước.</summary>
    [Fact]
    public async Task DanhSach_LocLoaiKenhTieuDe_TrenCotChuoiMa()
    {
        var booking = await _rig.CreateAsync(Rig.Dept1, "TPL_BOOK");
        var sms = Rig.NewTemplate("TPL_CANCEL");
        sms.TriggerCode = ENotificationTriggerCode.ReservationCancelled;
        sms.Channel = ENotificationChannel.Sms;
        sms.Subject = null;
        var cancel = (await _rig.Request(Rig.Dept1).Service.Create(sms)).Data!.Id;
        _rig.Rows($"SELECT TriggerCode, IFNULL(Subject, 'NULL') FROM \"NotificationTemplate\" WHERE Id = {cancel}").Should().Equal("EV-09|NULL");

        async Task<IEnumerable<int>> Ids(NotificationTemplateSearchPagedCommand command)
        {
            var response = await _rig.Request(Rig.Dept1).Service.SearchPagedAsync(command);
            response.Status.Should().BeTrue(response.Message);
            return response.Data!.Select(x => x.Id);
        }

        (await Ids(new())).Should().Equal(cancel, booking);
        (await Ids(new() { TriggerCode = [ENotificationTriggerCode.ReservationCancelled] })).Should().Equal(cancel);
        (await Ids(new() { TriggerCode = [ENotificationTriggerCode.ReservationCancelled, ENotificationTriggerCode.BookingConfirmed] })).Should().HaveCount(2);
        (await Ids(new() { Channel = [ENotificationChannel.Email] })).Should().Equal(booking);
        (await Ids(new() { Subject = "Xác nhận" })).Should().Equal(booking);
    }
}
