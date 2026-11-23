using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>
/// HÀNH VI Thêm / Sửa ca (F-10-09; R-10-09-4…10, 17…19): Tên cắt khoảng trắng + duy nhất không phân biệt hoa thường kể cả ca Ngừng dùng (theo KHÁCH SẠN); giờ HH:mm + khác nhau + qua nửa đêm; Thứ tự 0..9999 mặc định lớn nhất + 1;
/// ghi đúng cột (HotelId từ vai trò, <c>UpdatedDate</c> = <c>CreatedDate</c> khi tạo, đổi ở mỗi lần sửa), nhật ký MỘT dòng mỗi trường đổi, từ chối đầu vào KHÔNG ghi và KHÔNG lưu <c>RequestId</c>; không có thao tác xoá (R-10-09-3).
/// </summary>
public sealed class ShiftDefinitionWriteTests : IDisposable
{
    private static readonly DateTime Seeded = new(2026, 1, 1);

    private readonly ShiftDefinitionRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static CreateShiftDefinitionCommand Create(string requestId, string name = "Ca sang", string start = "06:00", string end = "14:00", int? order = null)
        => new() { Name = name, StartTime = start, EndTime = end, Order = order, RequestId = requestId };

    private static EditShiftDefinitionCommand Edit(int id, string requestId, string name = "Ca sang", string start = "06:00", string end = "14:00", int order = 1, bool confirm = false, DateTime? expected = null)
        => new() { Id = id, Name = name, StartTime = start, EndTime = end, Order = order, ExpectedUpdatedDate = expected ?? Seeded, ConfirmUsed = confirm, RequestId = requestId };

    [Fact]
    public async Task Them_GhiDungCa_CatTen_DangDung_UpdatedBangCreated_HotelIdTuVaiTro_NhatKyMotDong_CommandRequestOk()
    {
        var request = _rig.Request(ShiftDefinitionRig.Dept1);

        var response = await request.Service.CreateShiftDefinition(Create("REQ-1", "  Ca sang  ", "6:00", "14:00", 3));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var item = response.Data!.Item!;
        (response.Data.ResultCode, response.Data.IsDuplicate).Should().Be(("OK", false));
        (item.Name, item.StartTime, item.EndTime, item.IsActive, item.Order, item.IsOvernight, item.UsedCount).Should().Be(("Ca sang", "06:00", "14:00", true, 3, false, 0));
        _rig.Row(item.Id).Should().Be("Ca sang|06:00:00|14:00:00|1|3|1", "tên cắt khoảng trắng; giờ chuẩn HH:mm:00; HotelId = khách sạn của vai trò (R-10-09-2 / 4 / 6)");
        _rig.Base.Rows($"SELECT CreatedDate = UpdatedDate, CreatedUser, IFNULL(UpdatedUser, '') FROM \"ShiftDefinition\" WHERE Id = {item.Id}")
            .Should().Equal([$"1|{ShiftDefinitionRig.ActorId}|"], "UpdatedDate = CreatedDate khi tạo, UpdatedUser trống (R-10-09-18)");
        item.UpdatedDate.Should().Be(item.CreatedDate);
        _rig.LogLines(item.Id).Should().Equal(["Thêm ca 'Ca sang': 06:00 → 14:00, thứ tự 3, Đang dùng"], "Thêm ghi MỘT dòng thao tác (R-10-09-19)");
        _rig.Base.Rows("SELECT HotelId, RequestId, ResultCode, IFNULL(ReasonCode, '') FROM \"CommandRequest\"").Should().Equal(["1|REQ-1|OK|"], "chỉ lưu kết quả Thành công (R-10-09-15)");
    }

    [Fact]
    public async Task Them_GioQuaNuaDem_IsOvernightTinhRa_KhongLuuCot()
    {
        var response = await _rig.Request(ShiftDefinitionRig.Dept1).Service.CreateShiftDefinition(Create("REQ-N", "Ca dem", "22:00", "06:00"));

        response.Status.Should().BeTrue(response.Message);
        response.Data!.Item!.IsOvernight.Should().BeTrue("EndTime < StartTime (R-10-09-7)");
        _rig.Base.Rows("PRAGMA table_info(\"ShiftDefinition\")").Should().NotContain(r => r.Contains("IsOvernight") || r.Contains("UsedCount"), "IsOvernight / UsedCount TÍNH RA, không lưu");
    }

    [Fact]
    public async Task Them_TenTrung_KhongPhanBietHoaThuong_KeCaNgungDung_KhongLuuRequestId_CungTenKhachSanKhacDuoc()
    {
        _rig.SeedDefinition(1, "Ca Sang", active: false);
        _rig.SeedDefinition(2, "Ca Chieu");

        var request = _rig.Request(ShiftDefinitionRig.Dept1);
        var duplicate = await request.Service.CreateShiftDefinition(Create("REQ-D", "  ca SANG "));

        (duplicate.Status, duplicate.Message, duplicate.Field).Should().Be((false, "Đã có ca tên ca SANG ở khách sạn này.", "Name"), "tên so không phân biệt hoa thường, kể cả ca Ngừng dùng (R-10-09-5)");
        _rig.DefinitionCount().Should().Be(2, "không ghi ca mới");
        _rig.RequestCount().Should().Be(0, "từ chối khác ERR-STATE KHÔNG lưu theo RequestId (R-10-09-15)");

        var otherHotel = await _rig.Request(ShiftDefinitionRig.Dept1).Service.CreateShiftDefinition(Create("REQ-O", "Ca Chieu"));
        otherHotel.Status.Should().BeTrue(otherHotel.Message + " — tên duy nhất THEO KHÁCH SẠN, ca cùng tên ở khách sạn 2 không cản");
    }

    [Theory]
    [InlineData("   ", "06:00", "14:00", 1, "Name", "Tên ca từ 1 đến 100 ký tự.")]
    [InlineData("A", "25:00", "14:00", 1, "StartTime", "Giờ phải từ 00:00 đến 23:59.")]
    [InlineData("A", "06:00", "14:60", 1, "EndTime", "Giờ phải từ 00:00 đến 23:59.")]
    [InlineData("A", "06:00", "abc", 1, "EndTime", "Giờ phải từ 00:00 đến 23:59.")]
    [InlineData("A", "06:00", "06:00", 1, "EndTime", "Giờ kết thúc phải khác giờ bắt đầu.")]
    [InlineData("A", "06:00", "14:00", -1, "Order", "Thứ tự phải là số nguyên từ 0 đến 9999.")]
    [InlineData("A", "06:00", "14:00", 10000, "Order", "Thứ tự phải là số nguyên từ 0 đến 9999.")]
    public async Task Them_DauVaoSai_TuChoiDungO_KhongGhi_KhongLuuRequestId(string name, string start, string end, int order, string field, string message)
    {
        var request = _rig.Request(ShiftDefinitionRig.Dept1);

        var response = await request.Service.CreateShiftDefinition(Create("REQ-X", name, start, end, order));

        (response.Status, response.Message, response.Field).Should().Be((false, message, field), request.Errors);
        _rig.DefinitionCount().Should().Be(0);
        _rig.RequestCount().Should().Be(0, "đầu vào sai KHÔNG lưu — gửi lại sau khi sửa vẫn chạy (R-10-09-15 / 17)");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0, "lệnh sai không sinh nhật ký (R-10-09-17)");
    }

    [Fact]
    public async Task Them_TenDaiDung100KyTu_HopLe_Dai101Bi_TuChoi()
    {
        var ok = await _rig.Request(ShiftDefinitionRig.Dept1).Service.CreateShiftDefinition(Create("REQ-100", new string('a', 100)));
        ok.Status.Should().BeTrue(ok.Message);
        var tooLong = await _rig.Request(ShiftDefinitionRig.Dept1).Service.CreateShiftDefinition(Create("REQ-101", new string('b', 101)));
        (tooLong.Status, tooLong.Field).Should().Be((false, "Name"));
    }

    [Fact]
    public async Task Them_ThuTuBoTrong_LonNhatCongMot_KeCaNgungDung_KhongTinhKhachSanKhac_Tran9999()
    {
        _rig.SeedDefinition(1, "A", order: 3);
        _rig.SeedDefinition(1, "B", order: 7, active: false);
        _rig.SeedDefinition(2, "C", order: 50);

        var next = await _rig.Request(ShiftDefinitionRig.Dept1).Service.GetNextOrder();
        next.Data!.Order.Should().Be(8, "lớn nhất của khách sạn (kể cả Ngừng dùng) + 1; bỏ qua khách sạn khác (R-10-09-9)");
        var created = await _rig.Request(ShiftDefinitionRig.Dept1).Service.CreateShiftDefinition(Create("REQ-O"));
        created.Data!.Item!.Order.Should().Be(8, "bỏ trống Thứ tự ⇒ máy chủ đặt lớn nhất + 1");

        _rig.SeedDefinition(1, "Z", order: 9999);
        (await _rig.Request(ShiftDefinitionRig.Dept1).Service.GetNextOrder()).Data!.Order.Should().Be(9999, "trần 9999");
        (await _rig.Request(ShiftDefinitionRig.Dept2).Service.GetNextOrder()).Data!.Order.Should().Be(51);
    }

    [Fact]
    public async Task ThuTuMacDinh_KhachSanChuaCoCa_LaMot_VaChoPhepTrungThuTu()
    {
        (await _rig.Request(ShiftDefinitionRig.Dept1).Service.GetNextOrder()).Data!.Order.Should().Be(1);
        var first = await _rig.Request(ShiftDefinitionRig.Dept1).Service.CreateShiftDefinition(Create("REQ-1", "A", order: 1));
        var second = await _rig.Request(ShiftDefinitionRig.Dept1).Service.CreateShiftDefinition(Create("REQ-2", "B", order: 1));
        (first.Status, second.Status).Should().Be((true, true), "Thứ tự được phép trùng giữa các ca (R-10-09-9)");
    }

    [Fact]
    public async Task Sua_DoiTenGioThuTu_NhatKyMotDongMoiTruongDoi_UpdatedDateDoi_UpdatedUser()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang", "06:00", "14:00", order: 1);
        var request = _rig.Request(ShiftDefinitionRig.Dept1);

        var response = await request.Service.Edit(Edit(id, "REQ-E", " Ca Sang 2 ", "07:00", "15:00", 2));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Row(id).Should().Be("Ca Sang 2|07:00:00|15:00:00|1|2|1", "không đổi IsActive / HotelId");
        _rig.LogLines(id).Should().Equal(["Tên: 'Ca Sang' → 'Ca Sang 2'", "Giờ bắt đầu: 06:00 → 07:00", "Giờ kết thúc: 14:00 → 15:00", "Thứ tự: 1 → 2"], "MỘT dòng mỗi trường đổi (R-10-09-19, A-67)");
        _rig.Base.Rows($"SELECT UpdatedUser FROM \"ShiftDefinition\" WHERE Id = {id}").Should().Equal([$"{ShiftDefinitionRig.ActorId}"]);
        response.Data!.Item!.UpdatedDate.Should().BeAfter(Seeded, "UpdatedDate đổi ở mỗi lần sửa (R-10-09-16)");
        _rig.Base.Rows("SELECT RequestId, ResultCode FROM \"CommandRequest\"").Should().Equal(["REQ-E|OK"]);
    }

    [Fact]
    public async Task Sua_ChiDoiMotTruong_ChiMotDongNhatKy()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang", order: 1);

        var response = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-1", "Ca Sang", "06:00", "14:00", 5));

        response.Status.Should().BeTrue(response.Message);
        _rig.LogLines(id).Should().Equal(["Thứ tự: 1 → 5"]);
    }

    [Fact]
    public async Task Sua_KhongDoiGi_KhongGhi_KhongNhatKy_KhongLuuRequestId_KhongDoiUpdatedDate()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang", order: 1);

        var response = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-NOOP", " Ca Sang "));

        response.Status.Should().BeTrue(response.Message);
        response.Data!.Item!.Name.Should().Be("Ca Sang");
        _rig.LogLines(id).Should().BeEmpty("không trường nào đổi ⇒ không nhật ký (A-67)");
        _rig.RequestCount().Should().Be(0);
        _rig.UpdatedText(id).Should().Be("2026-01-01 00:00:00", "UpdatedDate không đổi");
    }

    [Fact]
    public async Task Sua_TrungTenCaKhac_TuChoi_ChinhNoDoiHoaThuongThiDuoc_NhatKyKhongDoi()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang");
        _rig.SeedDefinition(1, "Ca Chieu", active: false);

        var duplicate = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-1", "ca CHIEU"));
        (duplicate.Status, duplicate.Message, duplicate.Field).Should().Be((false, "Đã có ca tên ca CHIEU ở khách sạn này.", "Name"));
        _rig.Row(id).Should().StartWith("Ca Sang|");
        _rig.RequestCount().Should().Be(0, "NAME_DUPLICATE KHÔNG lưu theo RequestId");

        var self = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(id, "REQ-2", "CA SANG"));
        self.Status.Should().BeTrue(self.Message + " — kiểm trùng loại trừ chính ca đang sửa (R-10-09-5)");
        _rig.Row(id).Should().StartWith("CA SANG|");
    }

    [Fact]
    public async Task Sua_ThuTuNull_BiTuChoi_KhongLangLeVeKhong()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang", order: 4);
        var command = Edit(id, "REQ-1");
        command.Order = null;

        var response = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(command);

        (response.Status, response.Field).Should().Be((false, "Order"));
        _rig.Row(id).Should().EndWith("|4|1", "Thứ tự không bị đổi về 0 (lessons #13)");
    }

    [Fact]
    public async Task Sua_ThieuId_ThieuMocUpdatedDate_BiTuChoi_KhongLuu()
    {
        var id = _rig.SeedDefinition(1, "Ca Sang");
        var noId = Edit(id, "REQ-1");
        noId.Id = null;
        var noExpected = Edit(id, "REQ-2");
        noExpected.ExpectedUpdatedDate = null;

        var a = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(noId);
        var b = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(noExpected);

        (a.Status, a.Field, b.Status, b.Field).Should().Be((false, "Id", false, "ExpectedUpdatedDate"));
        _rig.RequestCount().Should().Be(0);
    }

    [Fact]
    public async Task KhachSanKhac_403_KhongDocSuaDuocCaCuaKhachSanB_HangCuaBNguyenVen()
    {
        var other = _rig.SeedDefinition(2, "Ca B");

        var read = _rig.Request(ShiftDefinitionRig.Dept1);
        var got = await read.Service.GetById(other);
        got.Status.Should().BeFalse();
        got.Data.Should().BeNull("không trả dữ liệu của khách sạn khác");
        read.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("đọc theo Id ca khách sạn khác ⇒ 403 (R-10-09-2)");

        var edit = _rig.Request(ShiftDefinitionRig.Dept1);
        (await edit.Service.Edit(Edit(other, "REQ-E", "Bi doi"))).Status.Should().BeFalse();
        edit.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("sửa ca khách sạn khác ⇒ 403");

        var off = _rig.Request(ShiftDefinitionRig.Dept1);
        (await off.Service.DeactivateShiftDefinition(new() { Id = other, ExpectedUpdatedDate = Seeded, RequestId = "REQ-D" })).Status.Should().BeFalse();
        off.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("ngừng dùng ca khách sạn khác ⇒ 403");

        _rig.Row(other).Should().Be("Ca B|06:00:00|14:00:00|1|1|2", "hàng của khách sạn B nguyên vẹn");
        _rig.RequestCount().Should().Be(0, "403 KHÔNG lưu");
        var list = await _rig.Request(ShiftDefinitionRig.Dept1).Service.SearchPagedAsync(new());
        list.Data.Should().BeEmpty("danh sách chỉ LỌC theo khách sạn");
    }

    [Fact]
    public async Task SuaCaKhongTonTai_DuLieuKhongTonTai_KhongLuu()
    {
        var response = await _rig.Request(ShiftDefinitionRig.Dept1).Service.Edit(Edit(999, "REQ-1"));

        (response.Status, response.Message).Should().Be((false, "Dữ liệu không tồn tại"));
        _rig.RequestCount().Should().Be(0);
    }

    [Fact]
    public void KhongCoThaoTacXoa_HoacHangLoat_ODichVuVaController()
    {
        var names = typeof(App.Modules.PMS.Application.IShiftDefinitionService).GetMethods().Select(m => m.Name)
            .Concat(typeof(App.Modules.PMS.Controllers.ShiftDefinitionController).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly).Select(m => m.Name))
            .ToList();

        names.Should().NotContain(n => n.Contains("Delete", StringComparison.OrdinalIgnoreCase) || n.Contains("Remove", StringComparison.OrdinalIgnoreCase) || n.StartsWith("Batch", StringComparison.Ordinal),
            "danh mục KHÔNG xoá, KHÔNG hàng loạt (R-10-09-3; prep-prompt mục 4–5)");
        typeof(App.Modules.PMS.Controllers.ShiftDefinitionController).GetMethods()
            .SelectMany(m => m.GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.HttpDeleteAttribute), inherit: false))
            .Should().BeEmpty("không có endpoint DELETE");
    }
}
