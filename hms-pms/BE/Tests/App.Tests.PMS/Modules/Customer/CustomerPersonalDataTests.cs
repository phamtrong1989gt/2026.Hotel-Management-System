using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// DỮ LIỆU CÁ NHÂN trong nhật ký (R-03-03-58/61, R-03-04-13): bảy cột cá nhân không bao giờ xuất hiện ở <c>adm.Log</c> của khách, ở log kỹ thuật hay ở <c>CommandRequest</c>; kèm EV-29, <c>IdDocRevision</c> và «tạo đối tác từ khách».
/// </summary>
public sealed class CustomerPersonalDataTests : IDisposable
{
    private static readonly string[] _secrets =
    [
        "Nguyen Van Bimat", "Tran Thi Kinmat", "079123456789", "B7654321", "0901 000 111", "0902000222", "bimat@vidu.vn", "kinmat@vidu.vn",
        "12 Duong Rieng", "99 Pho Kin", "ghi chu kin 1", "ghi chu kin 2", "1990", "1991",
    ];

    private readonly CustomerServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task ThemSuaXoa_NhatKyKhongCoGiaTriCaNhan_IdDocRevisionVaEv29_Dung()
    {
        var create = CustomerServiceRig.NewCustomer("  Nguyen   Van Bimat ", "079 123-456 789", "0901 000 111");
        create.Email = "bimat@vidu.vn";
        create.Address = "12 Duong Rieng";
        create.Note = "ghi chu kin 1";
        create.Birthday = new DateTime(1990, 5, 6);
        create.AllowNotification = true;
        var id = await _rig.CreateAsync(CustomerServiceRig.Dept1, create);

        _rig.Rows($"SELECT FullName, IdentificationCard, Phone FROM \"Customer\" WHERE Id = {id}").Should().Equal("Nguyen Van Bimat|079123456789|0901 000 111");
        _rig.ActivityLog().Should().ContainSingle(x => x.EndsWith("|" + CustomerRegistrar.CreateLogLine));

        var request = _rig.Request(CustomerServiceRig.Dept1);
        var edit = new EditCustomerCommand
        {
            Id = id, FullName = "Tran Thi Kinmat", Sex = ESex.Female, NationalityId = CustomerServiceRig.Usa, IdentificationCard = "B7654321", IdentificationType = EIdentificationType.Passport,
            Phone = "0902000222", Email = "kinmat@vidu.vn", Address = "99 Pho Kin", Note = "ghi chu kin 2", Birthday = new DateTime(1991, 7, 8), GuestClassId = CustomerServiceRig.Vip,
            ExpectedUpdatedDate = _rig.Stamp(id),
        };
        var saved = await request.Service.Edit(edit);
        saved.Status.Should().BeTrue(saved.Message + request.Errors);
        _rig.Rows($"SELECT IdDocRevision FROM \"Customer\" WHERE Id = {id}").Should().Equal(["1"], "năm trường đổi cùng lúc chỉ tăng một lần (R-03-03-33)");
        var changed = request.Events.Published.Should().ContainSingle().Which.Should().BeOfType<CustomerIdentityChangedEvent>().Which;
        changed.ChangedFields.Should().BeEquivalentTo("IdentificationCard", "IdentificationType", "FullName", "NationalityId", "Birthday");
        (changed.CustomerId, changed.HotelId, changed.IdDocRevision).Should().Be((id, 1, 1));

        _rig.ActivityLog().Select(x => x.Split('|')[2]).Should().Contain(
        [
            "Họ tên: đã đổi", "Số giấy tờ: đã đổi", "Ngày sinh: đã đổi", "Điện thoại: đã đổi", "Email: đã đổi", "Địa chỉ: đã đổi", "Ghi chú: đã đổi",
            "Giới tính: Nam → Nữ", "Quốc tịch: 'Việt Nam' → 'Hoa Kỳ'", "Loại giấy tờ: Căn cước công dân → Hộ chiếu", "Đồng ý nhận thông báo (Email): không → có", "Nguồn đồng ý (SMS): (trống) → Form thêm khách",
        ]);

        // Lưu lại đúng giá trị cũ: không ghi, không tăng, không phát sự kiện.
        var again = _rig.Request(CustomerServiceRig.Dept1);
        edit.ExpectedUpdatedDate = saved.Data.UpdatedDate;
        var logCount = _rig.ActivityLog().Count;
        (await again.Service.Edit(edit)).Status.Should().BeTrue(again.Errors);
        again.Events.Published.Should().BeEmpty();
        _rig.ActivityLog().Should().HaveCount(logCount);

        var delete = _rig.Request(CustomerServiceRig.Dept1);
        (await delete.Service.Delete(id)).Status.Should().BeTrue(delete.Errors);
        _rig.ActivityLog().Should().ContainSingle(x => x.EndsWith("|" + CustomerService.DeleteLogLine));
        _rig.Rows("SELECT COUNT(*) FROM \"CustomerChannelConsent\"").Should().Equal("0");

        AssertNoSecret(_rig.ActivityLog());
        AssertNoSecret(_rig.Rows("SELECT COALESCE(ResultJson, '') FROM \"CommandRequest\""));
        AssertNoSecret(new[] { request, again, delete }.SelectMany(r => r.Logs.Entries.Select(e => e.Message)));
    }

    [Fact]
    public async Task TaoDoiTacTuKhach_DungLuatDoiTac_NhatKyDoiTacKhongLanVaoKhach_KhongDungHoSo()
    {
        var source = CustomerServiceRig.NewCustomer("Nguyen Van Bimat", phone: "0902000222");
        source.Email = "bimat@vidu.vn";
        source.Address = "12 Duong Rieng";
        var id = await _rig.CreateAsync(CustomerServiceRig.Dept1, source);
        var before = _rig.Rows($"SELECT FullName, Phone, IdDocRevision, UpdatedDate FROM \"Customer\" WHERE Id = {id}");
        var command = new CreatePartnerFromCustomerCommand
        {
            CustomerId = id, PartnerGroupId = 10, Code = "khach_le", Name = "Nguyen Van Bimat", Phone = "0902000222", TaxCode = "8765432109", Email = "bimat@vidu.vn", Address = "12 Duong Rieng",
        };

        var refused = await _rig.Request(CustomerServiceRig.Dept1).Service.CreatePartner(command);
        refused.Status.Should().BeFalse();
        (refused.Field, refused.Message).Should().Be(("Code", CustomerService.PartnerDefaultCodeMessage));

        command.Code = "KH" + id;
        var request = _rig.Request(CustomerServiceRig.Dept1);
        var created = await request.Service.CreatePartner(command);
        created.Status.Should().BeTrue(created.Message + request.Errors);
        _rig.Rows("SELECT HotelId, Code, IsDefault, Status FROM \"Partner\"").Should().Equal($"1|KH{id}|0|1");

        command.Code = "KH-2";
        var warned = await _rig.Request(CustomerServiceRig.Dept1).Service.CreatePartner(command);
        (warned.Status, warned.Field).Should().Be((false, "ConfirmWarnings"));
        _rig.Rows("SELECT COUNT(*) FROM \"Partner\"").Should().Equal("1");
        command.ConfirmWarnings = true;
        (await _rig.Request(CustomerServiceRig.Dept1).Service.CreatePartner(command)).Status.Should().BeTrue();

        var log = _rig.ActivityLog();
        log.Should().ContainSingle(x => x.EndsWith($"|CreateCustomer: tạo đối tác từ khách (đối tác #{created.Data!.Id})"));
        var partnerLines = log.Where(x => x.StartsWith($"Partner|{created.Data!.Id}|")).Select(x => x.Split('|')[2]).ToList();
        partnerLines.Should().Equal(
            ["Nhóm đối tác: đã đổi", "Mã: đã đổi", "Tên: đã đổi", "Mã số thuế: đã đổi", "Điện thoại: đã đổi", "Email: đã đổi", "Địa chỉ: đã đổi", "Trạng thái: đã đổi"],
            "dòng nhật ký của module Partner mang đối tượng Partner và CHỈ ghi tên trường (R-03-03-58, dev chốt 2026-11-26)");
        // KHÔNG dòng nào của TOÀN BỘ nhật ký (kể cả đối tượng Partner, sau hai lần tạo đối tác) còn dữ liệu cá nhân hay mã số thuế.
        AssertNoSecret(log);
        log.Should().NotContain(x => x.Contains("8765432109") || x.Contains("Bimat") || x.Contains("0902000222"));

        // Đường thêm đối tác THƯỜNG của module Partner giữ nguyên: vẫn ghi giá trị.
        var normal = await _rig.Request(CustomerServiceRig.Dept1).Partners.Create(new CreatePartnerCommand { PartnerGroupId = 10, Code = "DT-THUONG", Name = "Cong ty Thuong", Phone = "0909999999" });
        normal.Status.Should().BeTrue(normal.Message);
        _rig.ActivityLog().Should().Contain(x => x.Contains("'Cong ty Thuong'")).And.Contain(x => x.Contains("'0909999999'"));
        _rig.Rows($"SELECT FullName, Phone, IdDocRevision, UpdatedDate FROM \"Customer\" WHERE Id = {id}").Should().Equal(before);

        _rig.MarkAnonymized(id);
        command.Code = "KH-3";
        (await _rig.Request(CustomerServiceRig.Dept1).Service.CreatePartner(command)).Message.Should().Be(CustomerRules.ReadOnlyMessage);
    }

    [Theory]
    [InlineData("Tên: (trống) → 'Nguyen Van Bimat'", "Tên: đã đổi")]
    [InlineData("Địa chỉ: 'a: b' → 'c'", "Địa chỉ: đã đổi")]
    [InlineData("Thêm đối tác 'Nguyen Van Bimat'", "Thông tin đối tác: đã đổi")]
    [InlineData("Xóa đối tác: 'Nguyen Van Bimat' (mã 'KH1')", "Thông tin đối tác: đã đổi")]
    [InlineData("0902000222: gọi lại", "Thông tin đối tác: đã đổi")]
    [InlineData(": Nguyen Van Bimat", "Thông tin đối tác: đã đổi")]
    public void NhatKyDoiTacTuKhach_DongLaCungKhongGiuGiaTri(string line, string expected)
        => CustomerPartnerLogService.Redact(line).Should().Be(expected);

    private static void AssertNoSecret(IEnumerable<string> lines)
    {
        foreach (var line in lines)
            foreach (var secret in _secrets)
            {
                // «1990» / «1991» chỉ tìm trong phần chữ nhật ký (không tính mốc thời gian).
                var text = line.Contains('|') ? line.Split('|')[^1] : line;
                text.Should().NotContainEquivalentOf(secret);
            }
    }
}
