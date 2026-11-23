using System.Globalization;
using App.Modules.PMS.Application.Events;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// K77 NGUYÊN TỬ (PRD Hotel §5.4 bước 6, R-02-01-30; CHECKLIST H1b điều 3, 4, 5, 6) — ngoại lệ ĐƯỢC PHÉP viết test hành vi của dịch vụ (rủi ro cao). Chạy <c>HotelService.CreateHotel</c> THẬT trên <c>OperationalContext</c> THẬT (SQLite in-memory) với
/// ba repository thật, <c>TransactionExecutor</c> + <c>LogService</c> thật và đơn vị CHƯA gán khách sạn nào (khách sạn ĐẦU TIÊN): hợp lệ ⇒ đủ 5 dòng dữ liệu + 1 dòng nhật ký trong MỘT giao dịch; lỗi giữa chừng ⇒ KHÔNG còn gì.
/// </summary>
public sealed class CreateHotelAtomicTests : IDisposable
{
    private const int Department = 21;

    private readonly HotelServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private void GivenDepartment(int id = Department, string code = "KS01", string name = "Khach san 01") => _rig.Departments.Add(id, code, name);

    private long Rows(string table) => _rig.Count($"SELECT COUNT(*) FROM \"{table}\"");

    private void AssertNothingWritten()
    {
        Rows("Hotel").Should().Be(0, "không tạo khách sạn");
        Rows("TaxAndServiceCharge").Should().Be(0, "không sao mức thuế phí");
        Rows("Warehouse").Should().Be(0, "không tạo kho");
        Rows("Log").Should().Be(0, "không còn dòng nhật ký nào (cùng giao dịch)");
    }

    [Fact]
    public async Task HopLe_GhiDuNamDongVaNhatKyTrongMotGiaoDich_XoaCacheResolverCuaDonVi()
    {
        GivenDepartment();
        _rig.ResolverCache.Set(Department, null, _rig.ResolverCache.Generation(Department));   // resolver đang nhớ «đơn vị chưa gán khách sạn»

        var response = await _rig.Service.CreateHotel(HotelServiceRig.ValidCreate());

        response.Status.Should().BeTrue(response.Message);
        var id = response.Data!.Id;
        id.Should().BeGreaterThan(0);
        response.Data.Status.Should().BeTrue();
        response.Data.DefaultServiceCharge.Should().Be(5m);
        response.Data.DefaultTaxRate.Should().Be(10m);

        Rows("Hotel").Should().Be(1);
        var hotel = _rig.Rows("SELECT Code, DepartmentMappingId, Status, DefaultServiceCharge, DefaultTaxRate, CreatedUser FROM Hotel").Single().Split('|');
        hotel[0].Should().Be("KS01");
        hotel[1].Should().Be(Department.ToString(CultureInfo.InvariantCulture), "DepartmentMappingId = Id đơn vị do MÁY CHỦ điền (R-02-01-4)");
        hotel[2].Should().Be("1");
        decimal.Parse(hotel[3], CultureInfo.InvariantCulture).Should().Be(5m);
        decimal.Parse(hotel[4], CultureInfo.InvariantCulture).Should().Be(10m);
        hotel[5].Should().Be("7", "người đang đăng nhập (R-02-01-49)");

        var rates = _rig.Rows("SELECT Type, Percentage, Status, HotelId, CreatedUser FROM TaxAndServiceCharge")
            .Select(r => r.Split('|')).Select(p => (Type: p[0], Percentage: decimal.Parse(p[1], CultureInfo.InvariantCulture), Status: p[2], HotelId: p[3], User: p[4]))
            .OrderBy(x => x.Type).ThenBy(x => x.Percentage).ToList();
        rates.Select(x => (x.Type, x.Percentage)).Should().Equal([("0", 8m), ("0", 10m), ("1", 5m)], "Tax 8 · Tax 10 · ServiceCharge 5 (R-02-01-31)");
        rates.Should().OnlyContain(x => x.Status == "1" && x.HotelId == id.ToString(CultureInfo.InvariantCulture) && x.User == "7", "đang Sử dụng, HotelId = khách sạn MỚI, người đang đăng nhập");

        _rig.Rows("SELECT Code, Name, IsActive, HotelId FROM Warehouse").Should().Equal($"KHO_CHINH|Kho chính|1|{id}");
        Rows("Log").Should().Be(1);
        _rig.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'CreateHotel%'").Should().Be(1, "hành động nhật ký CreateHotel (R-02-01-50)");

        _rig.Events.Published.Should().ContainSingle().Which.Should().Be(new HotelCreatedEvent(id, HotelServiceRig.Today), "EV-18 mang HotelId + ngày hệ thống bắt đầu (R-02-01-33)");
        _rig.ResolverCache.TryGet(Department, out _).Should().BeFalse("K77 xoá cache IHotelResolver của đơn vị mới (PRD 9.14)");
    }

    [Fact]
    public async Task EV18BiTuChoiSauKhiGhiBanGhiCon_RollbackToanBo_KhongConKhachSanLanBanGhiCon()
    {
        GivenDepartment();
        _rig.Events.ThrowOnPublish = new InvalidOperationException("MOD-11 từ chối EV-18");
        _rig.ResolverCache.Set(Department, null, _rig.ResolverCache.Generation(Department));

        var response = await _rig.Service.CreateHotel(HotelServiceRig.ValidCreate());

        response.Status.Should().BeFalse("delegate KHÔNG nuốt lỗi — lỗi nổi ra ngoài giao dịch (CHECKLIST điều 4)");
        AssertNothingWritten();
        _rig.ResolverCache.TryGet(Department, out _).Should().BeTrue("K77 lỗi thì KHÔNG xoá cache (chưa gán gì)");
    }

    [Fact]
    public async Task NhatKyLoiOBuocCuoi_RollbackToanBo_KhongConKhachSanLanBanGhiCon()
    {
        GivenDepartment();
        _rig.Log.Fail = true;

        var response = await _rig.Service.CreateHotel(HotelServiceRig.ValidCreate());

        response.Status.Should().BeFalse();
        AssertNothingWritten();
    }

    [Fact]
    public async Task DonViDaGanKhachSanKhac_TuChoiDuoiOMa_KhongGhiGiThem()
    {
        // Hai khách sạn cùng MỘT đơn vị = MẤT CÔ LẬP (CHECKLIST điều 3): đơn vị 21 đang gắn khách sạn «OLD1»; sau đó SSO đổi mã đơn vị 21 thành «KS01» rồi người dùng thêm khách sạn «KS01».
        GivenDepartment(code: "OLD1", name: "Khach san cu");
        (await _rig.Service.CreateHotel(HotelServiceRig.ValidCreate("OLD1", "Khach san cu"))).Status.Should().BeTrue();
        _rig.Departments.Items.Clear();
        GivenDepartment(code: "KS01", name: "Khach san moi");

        var second = await _rig.Service.CreateHotel(HotelServiceRig.ValidCreate("KS01", "Khach san moi"));

        second.Status.Should().BeFalse();
        second.Field.Should().Be("Code");
        second.Message.Should().Contain("đã gắn khách sạn khác");
        Rows("Hotel").Should().Be(1);
        Rows("TaxAndServiceCharge").Should().Be(3);
        Rows("Warehouse").Should().Be(1);
    }

    [Fact]
    public async Task CanhBaoMemChuaXacNhan_TuChoiKemDanhSach_KhongGhiGi_XacNhanRoiMoiGhi()
    {
        GivenDepartment();
        var command = HotelServiceRig.ValidCreate();
        command.TaxCode = "123";   // không đủ 10 / 13 chữ số ⇒ cảnh báo mềm (R-02-01-7)

        var rejected = await _rig.Service.CreateHotel(command);

        rejected.Status.Should().BeFalse();
        rejected.Field.Should().Be("ConfirmWarnings");
        rejected.Message.Should().Contain("Mã số thuế không đủ 10 hoặc 13 chữ số");
        AssertNothingWritten();

        command.ConfirmWarnings = true;
        (await _rig.Service.CreateHotel(command)).Status.Should().BeTrue("xác nhận cảnh báo mềm ⇒ ghi (R-02-01-53)");
        Rows("Hotel").Should().Be(1);
    }
}
