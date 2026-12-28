using App.Modules.PMS.Application.Command;
using Microsoft.EntityFrameworkCore;
using PTCore.Application;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// Phần ĐỌC + ranh giới của dịch vụ khách sạn (review vòng hai F2, F4, F5, F7): hàng chip <c>Count</c> (đếm theo nhóm, bỏ qua cột chip, theo bộ lọc) · <c>SearchDepartments</c> (chỉ đơn vị mã khác rỗng + Status true + chưa gắn — trừ khách sạn đang sửa; tối đa 20; sắp theo Code) ·
/// ca TOCTOU (kiểm trước qua, chỉ mục duy nhất của CSDL bắt trong giao dịch ⇒ rollback TOÀN BỘ; nhánh <c>MSG_DUPLICATE</c>) · Code lưu đúng chữ của đơn vị (R-02-01-4) · đơn vị Ngừng sử dụng có câu riêng.
/// </summary>
public sealed class HotelReadAndRaceTests : IDisposable
{
    private readonly HotelServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<(int All, int On, int Off)> Chips(HotelCountCommand? command = null)
    {
        var response = await _rig.Service.Count(command ?? new HotelCountCommand());
        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        var chips = response.Data!;
        return (chips.Single(x => x.Status is null).Count, chips.Single(x => x.Status == EFlagStatus.On).Count, chips.Single(x => x.Status == EFlagStatus.Off).Count);
    }

    [Fact]
    public async Task Count_BaNhom_BoQuaCotChip_TheoBoLoc()
    {
        var first = await _rig.CreateAsync("KS01", "Khach san 01", 21);
        await _rig.CreateAsync("KS02", "Khach san 02", 22);
        var third = await _rig.CreateAsync("KS03", "Hotel 03", 23);
        var deactivate = HotelServiceRig.UnchangedEdit(third, "KS03", "Hotel 03");
        deactivate.Status = false;
        (await _rig.EditAsync(deactivate)).Status.Should().BeTrue(_rig.Errors);

        (await Chips()).Should().Be((3, 2, 1));
        (await Chips(new HotelCountCommand { Status = false })).Should().Be((3, 2, 1), "cột chip KHÔNG lọc chính nó — nếu không số đếm co về chip đang chọn");
        (await Chips(new HotelCountCommand { Name = "Khach san" })).Should().Be((2, 2, 0));
        (await Chips(new HotelCountCommand { Code = "S03" })).Should().Be((1, 0, 1), "tìm chứa (hoa thường theo collation CSDL — SQLite phân biệt nên dùng đúng chữ)");
        first.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task SearchDepartments_ChiDonViHopLe_TruDonViCuaChinhKhachSanDangSua_Toi20_SapTheoCode()
    {
        _rig.Departments.Add(1, "A1", "Alpha");
        _rig.Departments.Add(3, "C1", "Ngung", active: false);
        _rig.Departments.Add(4, "", "KhongMa");
        _rig.Departments.Add(5, "  ", "MaToanKhoangTrang");
        _rig.Departments.Add(6, "ho ", "Van phong cong ty");         // cấp công ty: không gắn khách sạn
        for (var i = 0; i < 25; i++) _rig.Departments.Add(100 + i, $"F{i:00}", $"Khach san F{i:00}");
        await _rig.CreateAsync("B1", "Beta", 2);                       // đã gắn khách sạn
        var editing = await _rig.CreateAsync("E1", "Echo", 7);        // khách sạn đang sửa

        var addPhase = (await _rig.Service.SearchDepartments(new HotelDepartmentLookupCommand())).Data!;
        addPhase.Should().HaveCount(20, "tối đa 20 mục");
        addPhase.Select(x => x.Code).Should().Equal(new[] { "A1" }.Concat(Enumerable.Range(0, 19).Select(i => $"F{i:00}")), "sắp theo Code; loại đơn vị tắt, mã rỗng, đã gắn khách sạn");
        addPhase.First().Should().BeEquivalentTo(new { Code = "A1", Name = "Alpha", DepartmentId = 1 });

        var editPhase = (await _rig.Service.SearchDepartments(new HotelDepartmentLookupCommand { HotelId = editing })).Data!;
        editPhase.Select(x => x.Code).Take(3).Should().Equal("A1", "E1", "F00");
        editPhase.Should().NotContain(x => x.Code == "B1", "đơn vị của khách sạn KHÁC vẫn bị loại");

        (await _rig.Service.SearchDepartments(new HotelDepartmentLookupCommand { Key = "ALPHA" })).Data!.Select(x => x.Code).Should().Equal("A1");
        (await _rig.Service.SearchDepartments(new HotelDepartmentLookupCommand { Key = "f1" })).Data!.Select(x => x.Code).Should().Equal(Enumerable.Range(10, 10).Select(i => $"F{i}"));
        (await _rig.Service.SearchDepartments(new HotelDepartmentLookupCommand { Key = "không có gì" })).Data.Should().BeEmpty();
        (await _rig.Service.SearchDepartments(new HotelDepartmentLookupCommand { Key = "ho" })).Data!.Select(x => x.Code).Should().NotContain("ho", "đơn vị cấp công ty không chọn được, gõ tìm cũng không ra");
        (await _rig.Service.SearchDepartments(new HotelDepartmentLookupCommand { Key = "cong ty", HotelId = editing })).Data.Should().BeEmpty("hộp Sửa cũng không đổi sang đơn vị cấp công ty được");
    }

    [Fact]
    public async Task Toctou_KiemTruocQua_ChiMucDuyNhatBatTrongGiaoDich_RollbackToanBo()
    {
        _rig.Departments.Add(21, "KS01", "Khach san 01");
        // Giữa «các bước kiểm trước» và «giao dịch ghi» một request khác chèn khách sạn trùng TÊN (UX_Hotel_Name) — chỉ CSDL bắt được.
        _rig.ServiceUser.OnUserIdRead = () => _rig.Execute(
            "INSERT INTO Hotel (Code, DepartmentMappingId, Name, TaxCode, SettingCheckInTime, SettingCheckOutTime, MinutesBlock, MaxRoomsPerReservation, BatchChunkSize, GateCheckTimeoutSeconds, GuestImportFileRetentionHours, CleaningBufferMinutes, ResetHousekeepingOnDayClose, Status, CreatedDate, CreatedUser) " +
            "VALUES ('RACE', 99, 'Khach san 01', '0312345678', '14:00', '12:00', 10, 100, 50, 15, 24, 0, 1, 1, '2026-11-22 00:00:00', 0)");

        var response = await _rig.Service.CreateHotel(HotelServiceRig.ValidCreate());

        response.Status.Should().BeFalse();
        // pending 2026-11-22: IsUniqueViolation của lõi nay nhận cả vi phạm duy nhất của SQLite ⇒ ca đua đi đúng nhánh MSG_DUPLICATE (bản cũ rơi vào đường lỗi chung — test đọc chữ «UNIQUE» trong nhật ký kỹ thuật). Nguyên nhân rollback vẫn là chỉ mục UX_Hotel_Name của CSDL.
        response.Message.Should().Be("Mã, Tên hoặc đơn vị của khách sạn đã tồn tại");
        _rig.Errors.Should().BeEmpty("vi phạm duy nhất ĐÃ được nhận ra ⇒ trả câu «đã tồn tại», không ghi lỗi kỹ thuật chung");
        _rig.Count("SELECT COUNT(*) FROM Hotel").Should().Be(1, "chỉ còn hàng của request cạnh tranh — hàng của K77 bị rollback");
        _rig.Count("SELECT COUNT(*) FROM TaxAndServiceCharge").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM Warehouse").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"Log\"").Should().Be(0);
        _rig.Events.Published.Should().BeEmpty("lỗi xảy ra ở lần lưu ĐẦU — chưa tới bước phát EV-18");
    }

    [Fact]
    public async Task ViPhamChiMucDuyNhatKieuSqlServer_DoiThanhCauDuyNhat_KhongTaoGi()
    {
        // Ca SQL Server: đưa đúng loại ngoại lệ của SQL Server thật (SqlException 2601) vào GIỮA giao dịch. (Từ 2026-11-22 lõi cũng nhận vi phạm duy nhất của SQLite — ca trên chạy bằng SQLite thật; ca này giữ để khoá hành vi SqlException.)
        _rig.Departments.Add(21, "KS01", "Khach san 01");
        _rig.Events.ThrowOnPublish = new DbUpdateException("trùng khoá", SqlExceptionFactory.Create(2601));

        var response = await _rig.Service.CreateHotel(HotelServiceRig.ValidCreate());

        response.Status.Should().BeFalse();
        response.Message.Should().Be("Mã, Tên hoặc đơn vị của khách sạn đã tồn tại");
        _rig.Count("SELECT COUNT(*) FROM Hotel").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM TaxAndServiceCharge").Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM Warehouse").Should().Be(0);
    }

    [Fact]
    public async Task Them_KhopDonViKhongPhanBietHoaThuong_LuuDungChuCuaDonVi()
    {
        _rig.Departments.Add(21, "KS01", "Khach san 01");

        var response = await _rig.Service.CreateHotel(HotelServiceRig.ValidCreate("ks01", "Khach san 01"));

        response.Status.Should().BeTrue(response.Message + _rig.Errors);
        response.Data!.Code.Should().Be("KS01");
        _rig.Rows("SELECT Code FROM Hotel").Single().Should().Be("KS01", "R-02-01-4: Code = MÃ đơn vị, không phải chữ client gõ");
    }

    [Fact]
    public async Task Sua_GoCodeChiKhacHoaThuong_KhongPhaiDoiCode_KhongCanhBao_KhongGhi()
    {
        var id = await _rig.CreateAsync();
        var logsBefore = _rig.LogActions().Count;

        var response = await _rig.EditAsync(HotelServiceRig.UnchangedEdit(id, code: "ks01"));

        response.Status.Should().BeTrue("cùng đơn vị, chỉ khác hoa thường ⇒ không cần ConfirmWarnings: " + response.Message + _rig.Errors);
        _rig.Rows("SELECT Code FROM Hotel").Single().Should().Be("KS01");
        _rig.LogActions().Count.Should().Be(logsBefore);
    }

    [Fact]
    public async Task Sua_DoiCodeSangDonViKhac_CanXacNhan_NoiLaiDonVi_XoaCacheHaiDonVi_HaiDongNhatKy()
    {
        var id = await _rig.CreateAsync();
        _rig.Departments.Add(22, "KS02", "Khach san 02");
        _rig.ResolverCache.Set(21, id, _rig.ResolverCache.Generation(21));
        _rig.ResolverCache.Set(22, null, _rig.ResolverCache.Generation(22));
        var logsBefore = _rig.LogActions().Count;
        var edit = HotelServiceRig.UnchangedEdit(id, code: "ks02");

        var rejected = await _rig.EditAsync(edit);
        rejected.Status.Should().BeFalse();
        rejected.Field.Should().Be("ConfirmWarnings");
        rejected.Message.Should().Contain("Đổi mã khách sạn");
        _rig.Rows("SELECT Code FROM Hotel").Single().Should().Be("KS01");

        edit.ConfirmWarnings = true;
        var accepted = await _rig.EditAsync(edit);

        accepted.Status.Should().BeTrue(accepted.Message + _rig.Errors);
        _rig.Rows("SELECT Code, DepartmentMappingId FROM Hotel").Single().Should().Be("KS02|22", "lưu đúng chữ của đơn vị mới + nối DepartmentMappingId");
        _rig.LogActions().Skip(logsBefore).Should().Equal("Mã: 'KS01' → 'KS02'", "Id đơn vị (DepartmentMappingId): 21 → 22");
        _rig.ResolverCache.TryGet(21, out _).Should().BeFalse("xoá cache đơn vị CŨ");
        _rig.ResolverCache.TryGet(22, out _).Should().BeFalse("xoá cache đơn vị MỚI");
    }

    [Fact]
    public async Task Sua_GoCodeGiongChuDangLuuNhungKhopDonViKhac_VanLaDoiDonVi_CanhBao_XoaCacheCaHaiDonVi_LogDoiDonVi()
    {
        var id = await _rig.CreateAsync();                       // «KS01» gắn đơn vị 21
        _rig.Departments.Items.Clear();                          // SSO đổi tên đơn vị 21 rồi tạo đơn vị 30 mang mã «KS01»
        _rig.Departments.Add(21, "KS01-CU", "Khach san 01 (cu)");
        _rig.Departments.Add(30, "KS01", "Khach san 01");
        _rig.ResolverCache.Set(21, id, _rig.ResolverCache.Generation(21));
        _rig.ResolverCache.Set(30, null, _rig.ResolverCache.Generation(30));
        var logsBefore = _rig.LogActions().Count;
        var edit = HotelServiceRig.UnchangedEdit(id, code: "ks01");   // chữ gõ khác hoa thường nhưng khớp ĐƠN VỊ KHÁC; chữ đơn vị «KS01» = chữ đang lưu

        var rejected = await _rig.EditAsync(edit);

        rejected.Status.Should().BeFalse();
        rejected.Field.Should().Be("ConfirmWarnings", "DepartmentMappingId đổi 21 → 30 là đổi đơn vị — phải cảnh báo dù chữ Code y nguyên (R-02-01-5)");
        rejected.Message.Should().Contain("Đổi mã khách sạn");
        _rig.Rows("SELECT DepartmentMappingId FROM Hotel").Single().Should().Be("21");

        edit.ConfirmWarnings = true;
        var accepted = await _rig.EditAsync(edit);

        accepted.Status.Should().BeTrue(accepted.Message + _rig.Errors);
        _rig.Rows("SELECT Code, DepartmentMappingId FROM Hotel").Single().Should().Be("KS01|30");
        _rig.LogActions().Skip(logsBefore).Should().Equal("Id đơn vị (DepartmentMappingId): 21 → 30");
        _rig.ResolverCache.TryGet(21, out _).Should().BeFalse("xoá cache đơn vị CŨ — nếu không đơn vị 21 vẫn thấy khách sạn tới 5 phút");
        _rig.ResolverCache.TryGet(30, out _).Should().BeFalse("xoá cache đơn vị MỚI — nếu không đơn vị 30 bị chặn («chưa gán») tới 5 phút");
    }

    [Fact]
    public async Task DonViCoNhungNgungSuDung_CauRieng_KhongBaoChuaCoDonVi()
    {
        _rig.Departments.Add(21, "KS01", "Khach san 01", active: false);

        var response = await _rig.Service.CreateHotel(HotelServiceRig.ValidCreate());

        response.Status.Should().BeFalse();
        response.Field.Should().Be("Code");
        response.Message.Should().Contain("đang Ngừng sử dụng ở SSO").And.NotContain("Chưa có đơn vị");

        _rig.Departments.Items.Clear();
        (await _rig.Service.CreateHotel(HotelServiceRig.ValidCreate())).Message.Should().Contain("Chưa có đơn vị mang mã này ở SSO", "đơn vị không tồn tại vẫn dùng câu cũ");
    }

    [Theory]
    [InlineData("HO")]
    [InlineData("ho")]
    public async Task DonViCapCongTy_ThemHoacDoiMa_TuChoiDuoiOMa_KhongGhi(string code)
    {
        _rig.Departments.Add(9, "HO", "Van phong cong ty");

        var create = await _rig.Service.CreateHotel(HotelServiceRig.ValidCreate(code, "Khach san moi"));

        create.Status.Should().BeFalse("gọi thẳng API cũng không gắn được khách sạn vào đơn vị cấp công ty");
        create.Field.Should().Be("Code");
        create.Message.Should().Contain("cấp công ty");
        _rig.Rows("SELECT Id FROM Hotel").Should().BeEmpty();

        var id = await _rig.CreateAsync("KS01", "Khach san 01", 21);
        var edit = await _rig.EditAsync(HotelServiceRig.UnchangedEdit(id, code, "Khach san 01"));

        edit.Status.Should().BeFalse();
        edit.Field.Should().Be("Code");
        _rig.Rows("SELECT Code, DepartmentMappingId FROM Hotel").Single().Should().Be("KS01|21");
    }
}
