using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Reflection;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Complaint;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// Đợt sửa danh mục 2 (Dev chốt theo đề xuất reviewer 2026-12-03, A-142): mốc khoá lạc quan của Sửa qua <see cref="CatalogEditStamp"/> (bắt buộc, <c>UpdatedDate ?? CreatedDate</c>, mốc mới luôn tăng),
/// Thêm / Sửa / Xoá / CMD-04 trong giao dịch SERIALIZABLE, bế tắc 1205 ⇒ <see cref="ResponseMessages.ConcurrentWrite"/> (CMD-04 tra Replay trước), Sửa CHẶN trùng giấy tờ + quốc tịch như Thêm (bỏ chính hồ sơ),
/// đọc chéo khách sạn có trần <see cref="CustomerService.MaxCrossHotelRows"/>.
/// </summary>
public sealed class CustomerStampAndIsolationTests : IDisposable
{
    private readonly CustomerServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static void Deadlock(App.Tests.PMS.HotelScope.ProbeOperationalContext _) => throw new FakeDeadlockException();

    private static EditCustomerCommand EditOf(int id, string name, string? card, int nationalityId, DateTime stamp, bool? confirm = null) => new()
    {
        Id = id,
        FullName = name,
        Sex = ESex.Male,
        NationalityId = nationalityId,
        IdentificationCard = card,
        IdentificationType = card == null ? null : EIdentificationType.CitizenId,
        ExpectedUpdatedDate = stamp,
        ConfirmWarnings = confirm,
    };

    private List<string> Snapshot() => _rig.Rows("SELECT Id, FullName, IdentificationCard, NationalityId, UpdatedDate, IdDocRevision FROM \"Customer\" ORDER BY Id")
        .Concat(_rig.Rows("SELECT CustomerId, Channel FROM \"CustomerChannelConsent\" ORDER BY CustomerId, Channel")).Concat(_rig.ActivityLog().Where(x => !x.Contains("|ViewCustomer:"))).ToList();   // nhật ký XEM không phải dữ liệu ghi của lệnh

    /// <summary>Mốc bắt buộc ([Required] + chốt thứ hai ở dịch vụ); hồ sơ chưa sửa lần nào nhận mốc CreatedDate; lệch ⇒ ERR-STATE gắn Field để hộp nạp lại.</summary>
    [Fact]
    public async Task Sua_MocBatBuoc_MocTaoMoiKhop_MocLech_ErrStateCoField()
    {
        typeof(EditCustomerCommand).GetProperty(nameof(EditCustomerCommand.ExpectedUpdatedDate))!.GetCustomAttribute<RequiredAttribute>()!.ErrorMessage
            .Should().Be(CatalogEditStamp.ExpectedRequiredMessage);

        var id = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Goc"));
        var before = Snapshot();
        var missing = EditOf(id, "Doi", null, CustomerServiceRig.Vietnam, default);
        missing.ExpectedUpdatedDate = null;
        var refused = await _rig.Request(CustomerServiceRig.Dept1).Service.Edit(missing);
        (refused.Status, refused.Message, refused.Field).Should().Be((false, CatalogEditStamp.ExpectedRequiredMessage, CatalogEditStamp.Field));

        var stale = await _rig.Request(CustomerServiceRig.Dept1).Service.Edit(EditOf(id, "Doi", null, CustomerServiceRig.Vietnam, _rig.Stamp(id).AddSeconds(-1)));
        (stale.Status, stale.Message, stale.Field).Should().Be((false, CustomerRules.StateChangedMessage, CatalogEditStamp.Field));
        Snapshot().Should().Equal(before, "thiếu / lệch mốc ⇒ không ghi gì");

        var created = _rig.Stamp(id);
        _rig.Rows($"SELECT IFNULL(UpdatedDate, 'null') FROM \"Customer\" WHERE Id = {id}").Should().Equal(["null"], "hồ sơ chưa sửa lần nào ⇒ mốc = CreatedDate");
        var saved = await _rig.Request(CustomerServiceRig.Dept1).Service.Edit(EditOf(id, "Doi", null, CustomerServiceRig.Vietnam, created));
        saved.Status.Should().BeTrue(saved.Message);
        saved.Data!.UpdatedDate.Should().BeAfter(created);
    }

    /// <summary>Mốc đang lưu ở TƯƠNG LAI (đồng hồ lùi) ⇒ mốc mới = mốc cũ + 1 tick (CatalogEditStamp.Next), không đứng yên.</summary>
    [Fact]
    public async Task Sua_MocMoiLuonTang_KhiDongHoLui()
    {
        var id = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Goc"));
        var future = new DateTime(2099, 1, 1, 0, 0, 0);
        _rig.Rows($"UPDATE \"Customer\" SET UpdatedDate = '2099-01-01 00:00:00' WHERE Id = {id}");

        var saved = await _rig.Request(CustomerServiceRig.Dept1).Service.Edit(EditOf(id, "Doi", null, CustomerServiceRig.Vietnam, _rig.Stamp(id)));

        saved.Status.Should().BeTrue(saved.Message);
        _rig.Stamp(id).Ticks.Should().Be(future.AddTicks(1).Ticks);
    }

    /// <summary>Thêm / Sửa / Xoá / CMD-04 (Apply) xin giao dịch SERIALIZABLE (kiểm chặn trùng / đếm lại tham chiếu cùng giao dịch ghi — lessons #26).</summary>
    [Fact]
    public async Task ThemSuaXoaCmd04_GiaoDichSerializable()
    {
        var id = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Goc"));
        _rig.Isolations.Last().Should().Be(IsolationLevel.Serializable, "Thêm");

        _rig.Isolations.Clear();
        (await _rig.Request(CustomerServiceRig.Dept1).Service.Edit(EditOf(id, "Doi", null, CustomerServiceRig.Vietnam, _rig.Stamp(id)))).Status.Should().BeTrue();
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable], "Sửa");

        _rig.Isolations.Clear();
        (await _rig.Request(CustomerServiceRig.Dept1).Service.Delete(id)).Status.Should().BeTrue();
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable], "Xoá");

        _rig.Isolations.Clear();
        var cmd = await _rig.Request(CustomerServiceRig.Dept1).Commands.FindOrCreateAsync(Cmd04("iso-1"));
        cmd.Status.Should().BeTrue(cmd.Message);
        _rig.Isolations.Should().Contain(IsolationLevel.Serializable, "CMD-04 Apply");
    }

    /// <summary>Bế tắc 1205 ở Thêm / Sửa / Xoá ⇒ «ghi cùng lúc» (ConcurrentWrite), không phải lỗi hệ thống; không ghi gì.</summary>
    [Fact]
    public async Task BeTac_ThemSuaXoa_ConcurrentWrite_KhongGhi()
    {
        var id = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Goc"));
        var before = Snapshot();

        _rig.InsideNextTransaction = Deadlock;
        var create = await _rig.Request(CustomerServiceRig.Dept1).Service.CreateCustomer(CustomerServiceRig.NewCustomer("Moi"));
        _rig.InsideNextTransaction = Deadlock;
        var edit = await _rig.Request(CustomerServiceRig.Dept1).Service.Edit(EditOf(id, "Doi", null, CustomerServiceRig.Vietnam, _rig.Stamp(id)));
        _rig.InsideNextTransaction = Deadlock;
        var delete = await _rig.Request(CustomerServiceRig.Dept1).Service.Delete(id);

        foreach (var (name, result) in new[] { ("Thêm", (create.Status, create.Message)), ("Sửa", (edit.Status, edit.Message)), ("Xoá", (delete.Status, delete.Message)) })
            result.Should().Be((false, ResponseMessages.ConcurrentWrite), name);
        Snapshot().Should().Equal(before);
    }

    /// <summary>CMD-04 bế tắc: lần gửi song song cùng RequestId đã thắng ⇒ trả kết quả đã lưu (Replay); chưa có ⇒ ConcurrentWrite, không ghi CommandRequest.</summary>
    [Fact]
    public async Task BeTac_Cmd04_XemReplayTruoc_RoiConcurrentWrite()
    {
        _rig.InsideNextTransaction = Deadlock;
        var lost = await _rig.Request(CustomerServiceRig.Dept1).Commands.FindOrCreateAsync(Cmd04("dl-1"));
        (lost.Status, lost.Message).Should().Be((false, ResponseMessages.ConcurrentWrite));
        _rig.Rows("SELECT COUNT(*) FROM \"Customer\"").Should().Equal("0");
        _rig.Rows("SELECT COUNT(*) FROM \"CommandRequest\"").Should().Equal(["0"], "bế tắc không lưu theo RequestId ⇒ gửi lại được");

        // «Lần gửi song song» commit thật NGAY TRƯỚC giao dịch của lần này, rồi lần này bị chọn làm nạn nhân bế tắc.
        int? winnerId = null;
        _rig.BeforeNextTransaction = async () =>
        {
            var first = await _rig.Request(CustomerServiceRig.Dept1).Commands.FindOrCreateAsync(Cmd04("dl-2"));
            first.Status.Should().BeTrue(first.Message);
            winnerId = first.Data!.CustomerId;
            throw new FakeDeadlockException();
        };
        var replayed = await _rig.Request(CustomerServiceRig.Dept1).Commands.FindOrCreateAsync(Cmd04("dl-2"));
        replayed.Status.Should().BeTrue(replayed.Message);
        replayed.Data!.CustomerId.Should().Be(winnerId, "Replay trả kết quả của lần thắng");
        _rig.Rows("SELECT COUNT(*) FROM \"Customer\"").Should().Equal(["1"], "không tạo hồ sơ thứ hai");
    }

    /// <summary>ĐỔI LUẬT (A-142): Sửa sang cặp «giấy tờ + quốc tịch» của hồ sơ KHÁC ⇒ chặn cứng kể cả có cờ xác nhận; khác quốc tịch ⇒ chỉ cảnh báo mềm; giữ nguyên cặp (bản ghi cũ đã trùng sẵn) ⇒ vẫn sửa được ô khác.</summary>
    [Fact]
    public async Task Sua_ChanTrungGiayToVaQuocTich_BoChinhHoSo()
    {
        var a = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach A", "079123456789"));
        var b = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach B", "079000000001"));
        var before = Snapshot();

        _rig.Isolations.Clear();
        var blocked = await _rig.Request(CustomerServiceRig.Dept1).Service.Edit(EditOf(b, "Khach B", "079123456789", CustomerServiceRig.Vietnam, _rig.Stamp(b), confirm: true));
        (blocked.Status, blocked.Message, blocked.Field).Should().Be((false, CustomerRules.DuplicateIdAndNationalityMessage, nameof(EditCustomerCommand.ConfirmWarnings)));
        _rig.Isolations.Should().Equal([IsolationLevel.Serializable], "kiểm chặn trong giao dịch Serializable");
        Snapshot().Should().Equal(before);

        var dup = await _rig.Request(CustomerServiceRig.Dept1).Service.FindDuplicates(new FindCustomerDuplicatesCommand { Id = b, IdentificationCard = "079123456789", NationalityId = CustomerServiceRig.Vietnam });
        dup.Data.Should().ContainSingle().Which.Should().Match<App.Modules.PMS.Application.DTO.CustomerDuplicateDTO>(x => x.Id == a && x.IsBlocking, "hộp M3 ở chế độ Sửa hiện dòng chặn");

        var soft = await _rig.Request(CustomerServiceRig.Dept1).Service.Edit(EditOf(b, "Khach B", "079123456789", CustomerServiceRig.Usa, _rig.Stamp(b)));
        (soft.Status, soft.Field).Should().Be((false, nameof(EditCustomerCommand.ConfirmWarnings)));
        soft.Message.Should().NotBe(CustomerRules.DuplicateIdAndNationalityMessage, "khác quốc tịch chỉ là cảnh báo mềm");
        var confirmed = await _rig.Request(CustomerServiceRig.Dept1).Service.Edit(EditOf(b, "Khach B", "079123456789", CustomerServiceRig.Usa, _rig.Stamp(b), confirm: true));
        confirmed.Status.Should().BeTrue(confirmed.Message);

        // Chính hồ sơ: đổi tên, giữ cặp giấy tờ + quốc tịch ⇒ không tự chặn mình.
        (await _rig.Request(CustomerServiceRig.Dept1).Service.Edit(EditOf(a, "Khach A moi", "079123456789", CustomerServiceRig.Vietnam, _rig.Stamp(a)))).Status.Should().BeTrue();

        // Dữ liệu cũ đã trùng sẵn (trước luật): giữ nguyên cặp ⇒ vẫn sửa được ô khác [AI-PROPOSED].
        _rig.Rows($"UPDATE \"Customer\" SET NationalityId = {CustomerServiceRig.Vietnam} WHERE Id = {b}");
        var legacy = await _rig.Request(CustomerServiceRig.Dept1).Service.Edit(EditOf(b, "Khach B doi ten", "079123456789", CustomerServiceRig.Vietnam, _rig.Stamp(b)));
        legacy.Status.Should().BeTrue(legacy.Message);
    }

    /// <summary>Đọc chéo khách sạn khác có trần cứng: quá trần ⇒ lỗi rõ «lọc hẹp hơn» (Field HotelId); lọc hẹp ⇒ đọc được.</summary>
    [Fact]
    public async Task DocCheo_QuaTran_LoiRo_LocHepThiDocDuoc()
    {
        var seed = await _rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Mau"));
        var columns = _rig.Rows("SELECT name FROM pragma_table_info('Customer') WHERE name <> 'Id'").Select(x => $"\"{x}\"").ToList();
        var list = string.Join(", ", columns);
        _rig.Rows($"WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < {CustomerService.MaxCrossHotelRows}) INSERT INTO \"Customer\" ({list}) SELECT {list} FROM n, \"Customer\" WHERE \"Customer\".Id = {seed}");
        await _rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Rieng Mot"));

        var tooMany = await _rig.Request(CustomerServiceRig.Dept1).Service.SearchPagedAsync(new CustomerSearchPagedCommand { HotelId = 2, PageIndex = 1 });
        (tooMany.Status, tooMany.Message, tooMany.Field).Should().Be((false, CustomerService.CrossHotelTooManyMessage, nameof(CustomerSearchPagedCommand.HotelId)));

        var narrow = await _rig.Request(CustomerServiceRig.Dept1).Service.SearchPagedAsync(new CustomerSearchPagedCommand { HotelId = 2, PageIndex = 1, FullName = "Rieng" });
        narrow.Status.Should().BeTrue(narrow.Message);
        narrow.Data.Should().ContainSingle().Which.IsReadOnly.Should().BeTrue();
    }

    private static FindOrCreateCustomerCommand Cmd04(string requestId) => new()
    {
        HotelId = 1, RequestId = requestId, Mode = ECustomerCommandMode.Apply, FullName = "Khach Lenh", Sex = ESex.Male, NationalityId = CustomerServiceRig.Vietnam,
    };
}
