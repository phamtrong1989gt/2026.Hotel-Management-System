using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Folio;
using FluentAssertions;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>Kiểm sổ cái của MOD-08 (R-08-09-52..55, 60): NA-15 tiền phòng ghi trùng · NA-16 sai số học / sai dấu / số lượng 0 · NA-17 trang 100 không cân · NA-18 trỏ chéo · NA-22 lệch giá chốt.</summary>
public sealed class NightAuditFolioLedgerChecksTests : NightAuditCheckTestBase
{
    private string FolioLink => $"/main/folio?reservationId={Id(Order)}";

    // ---------- NA-15 ----------

    [Fact]
    public async Task NA15_MotTienPhongMoiDem_CapHuyKhongTinh_Dat()
    {
        Charge(500_000m, binding: "ROOM_DAY", useStay: Stay);
        Charge(500_000m, binding: "ROOM_DAY", useStay: Stay, page: 100);
        Charge(-500_000m, binding: "ROOM_DAY", useStay: Stay, page: 100, referentType: 1);

        (await RunAsync("NA-15")).Total.Should().Be(0);
    }

    /// <summary>Bỏ chỉ mục duy nhất chống ghi trùng tiền phòng: NA-15 là lưới PHÁT HIỆN dữ liệu lỗi (nạp tay, chỉ mục bị gỡ), nên test phải gieo được đúng dữ liệu mà chỉ mục cấm.</summary>
    private void AllowDuplicateRoomCharge() => Sql("DROP INDEX \"UX_Transaction_UseReservationRoomId_DateSystem_BindingCode\"");

    [Fact]
    public async Task NA15_HaiTienPhongCungDem_Chan_CoDuongDanFolio_NgayDaDongThiBoDuongDan()
    {
        AllowDuplicateRoomCharge();
        Charge(500_000m, binding: "ROOM_DAY", useStay: Stay);
        Charge(500_000m, binding: "ROOM_DAY", useStay: Stay);

        var issue = (await RunAsync("NA-15")).Issues.Should().ContainSingle().Subject;

        issue.IssueCode.Should().Be("TIEN_PHONG_TRUNG");
        issue.Level.Should().Be(NightAuditIssueLevel.Block);
        issue.FixLink.Should().Be(FolioLink);
        issue.GroupKey.Should().Be("Đơn BK-1");
        issue.Message.Should().Contain("2 giao dịch Tiền phòng theo ngày").And.Contain("21/11/2026");

        var scanned = await RunAsync("NA-15", context: Context(NightAuditCheckMode.Scan, openClose: new NightAuditLog { Date = Today, CreatedDate = Today.AddDays(1) }));
        scanned.Issues.Should().ContainSingle().Which.FixLink.Should().BeNull("ngày đã đóng thì không sửa được trên màn Folio");
    }

    [Fact]
    public async Task NA15_DieuChinhMotPhanKhongTinh_PhuPhiGioChiTinhSauKhiNhanPhong()
    {
        AllowDuplicateRoomCharge();
        Charge(500_000m, binding: "ROOM_DAY", useStay: Stay);
        Charge(50_000m, binding: "ROOM_DAY", useStay: Stay, postMode: 1);
        Charge(-20_000m, binding: "ROOM_DAY", useStay: Stay, referentType: 2);
        SetStay(Stay, $"ActualCheckInTime = '{Day(0, 10)}'");
        Charge(90_000m, binding: "ROOM_HOUR", useStay: Stay, created: Day(0, 8));    // lần ở trước (đã hoàn tác nhận phòng)
        Charge(90_000m, binding: "ROOM_HOUR", useStay: Stay, created: Day(0, 11));

        (await RunAsync("NA-15")).Total.Should().Be(0);

        Charge(90_000m, binding: "ROOM_HOUR", useStay: Stay, created: Day(0, 12));
        (await RunAsync("NA-15")).Issues.Should().ContainSingle().Which.Message.Should().Contain("Tiền phòng theo giờ");
    }

    // ---------- NA-16 ----------

    [Fact]
    public async Task NA16_DauDungVaCacNgoaiLe_Dat()
    {
        Charge(20_000m);
        Charge(-5_000m, binding: "COMPENSATION");
        Charge(-2_000m, isDiscount: true);
        Payment(-20_000m);
        Payment(7_000m, paymentKind: 2);                                           // hoàn tiền: dương
        var root = Charge(30_000m, page: 100, referentType: 0);
        Charge(-30_000m, page: 100, referentType: 1, referentId: root);           // dòng đảo dấu

        (await RunAsync("NA-16")).Total.Should().Be(0);
    }

    [Fact]
    public async Task NA16_SaiDau_Chan_CoDuongDan_SaiSoHocHoacSoLuong0_CanHoTro()
    {
        var negativeRevenue = Charge(-5_000m);
        var positivePayment = Payment(9_000m);
        var noQuantity = Charge(1_000m);
        Sql($"UPDATE \"Transaction\" SET Quantity = '0.0' WHERE Id = {Id(noQuantity)}");
        var broken = Charge(2_000m);
        Sql($"UPDATE \"Transaction\" SET TotalTax = '10.0' WHERE Id = {Id(broken)}");

        var result = await RunAsync("NA-16");

        result.Total.Should().Be(4);
        result.Issues.Should().OnlyContain(x => x.IssueCode == "GIAO_DICH_SAI_SO" && x.Level == NightAuditIssueLevel.Block);
        foreach (var id in new[] { negativeRevenue, positivePayment })
            result.Issues.Single(x => x.Message.StartsWith($"Giao dịch {Id(id)} ", StringComparison.Ordinal)).FixLink.Should().Be(FolioLink);
        foreach (var id in new[] { noQuantity, broken })
        {
            var issue = result.Issues.Single(x => x.Message.StartsWith($"Giao dịch {Id(id)} ", StringComparison.Ordinal));
            issue.FixLink.Should().BeNull();
            issue.GroupKey.Should().Be($"Giao dịch {Id(id)}");
            issue.Message.Should().Contain("Cần hỗ trợ kỹ thuật");
        }
    }

    // ---------- NA-17 ----------

    [Fact]
    public async Task NA17_CapHuyVaCapChiaCanBang_Dat()
    {
        var root = Charge(30_000m, page: 100, referentType: 0);
        var reversal = Charge(-30_000m, page: 100, referentType: 1, referentId: root);
        Sql($"UPDATE \"Transaction\" SET ReferentId = {Id(reversal)} WHERE Id = {Id(root)}");
        var split = Charge(40_000m, page: 100, referentType: 4);
        var splitBack = Charge(-40_000m, page: 100, referentType: 4, postMode: 2, referentId: split);
        Sql($"UPDATE \"Transaction\" SET ReferentId = {Id(splitBack)} WHERE Id = {Id(split)}");

        (await RunAsync("NA-17")).Total.Should().Be(0);
        (await RunAsync("NA-16")).Total.Should().Be(0, "cặp huỷ và cặp chia không phải sai dấu");
    }

    [Fact]
    public async Task NA17_GocKhongCoDaoDau_HoacCapLech_Chan_CanHoTro()
    {
        Charge(30_000m, page: 100, referentType: 0);
        var root = Charge(50_000m, folio: 0, page: 100, referentType: 0);
        Charge(-40_000m, folio: 0, page: 100, referentType: 1, referentId: root);

        var result = await RunAsync("NA-17");

        result.Total.Should().Be(2);
        result.Issues.Should().OnlyContain(x => x.IssueCode == "TRANG_100_KHONG_CAN" && x.Level == NightAuditIssueLevel.Block && x.FixLink == null && x.GroupKey == "Đơn BK-1");
        result.Issues.Should().Contain(x => x.Message.Contains("không có giao dịch đảo dấu")).And.Contain(x => x.Message.Contains("còn chênh 10.000"));
    }

    // ---------- NA-18 ----------

    [Fact]
    public async Task NA18_ThamChieuCungDonCungKhachSan_Dat()
    {
        Charge(20_000m, useStay: Stay);

        (await RunAsync("NA-18")).Total.Should().Be(0);
    }

    [Fact]
    public async Task NA18_TroSangDonKhac_DichVuKhachSanKhac_CaKhongCo_SanPhamLa_Chan()
    {
        var (_, otherStay) = Rig.Folio.SeedOtherBooking(1, "BK-2");
        var foreignType = Rig.Base.SeedRaw("ServiceType", ("HotelId", 2), ("Code", "K2"), ("Name", "KS2"), ("Nature", 0), ("RequireRoom", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        var foreignService = Rig.Folio.SeedService(foreignType, "X2", "Dịch vụ KS2", hotelId: 2);
        var foreignProduct = Rig.Folio.SeedProduct("P2", "Hàng KS2", 1_000m, hotelId: 2);

        var folio = Charge(1_000m, folio: otherStay);
        var service = Charge(2_000m, serviceId: foreignService);
        var shift = Charge(3_000m, shiftId: 9_999);
        var product = Charge(4_000m);
        Rig.Base.SeedRaw("TransactionItem", ("HotelId", 1), ("TransactionId", product), ("ProductId", foreignProduct), ("ProductName", "Hàng KS2"), ("Quantity", "1.0"), ("Price", "4000.0"), ("Total", "4000.0"),
            ("CreatedDate", Stamp), ("CreatedUser", 0));

        var result = await RunAsync("NA-18");

        result.Total.Should().Be(4);
        result.Issues.Should().OnlyContain(x => x.IssueCode == "THAM_CHIEU_CHEO" && x.Level == NightAuditIssueLevel.Block && x.FixLink == null);
        result.Issues.Single(x => x.GroupKey == $"Giao dịch {Id(folio)}").Message.Should().Contain("Folio thuộc đơn khác");
        result.Issues.Single(x => x.GroupKey == $"Giao dịch {Id(service)}").Message.Should().Contain("dịch vụ không thuộc khách sạn");
        result.Issues.Single(x => x.GroupKey == $"Giao dịch {Id(shift)}").Message.Should().Contain("ca không thuộc khách sạn");
        result.Issues.Single(x => x.GroupKey == $"Giao dịch {Id(product)}").Message.Should().Contain("sản phẩm không thuộc khách sạn");
    }

    // ---------- NA-22 ----------

    [Fact]
    public async Task NA22_DungGiaChot_ChiaTheoGiaDaGomThue_ChietKhauBoQua_Dat()
    {
        PriceRow(Stay, 0, "500000.0");
        Charge(500_000m, binding: "ROOM_DAY", useStay: Stay);
        var net = Rig.Folio.SeedRoom(Order);
        PriceRow(net, 0, "550000.0", net: true);
        var gross = Charge(550_000m, folio: net, binding: "ROOM_DAY", useStay: net);
        Sql($"UPDATE \"Transaction\" SET TotalFirstTax = '500000.0', TotalTax = '50000.0' WHERE Id = {Id(gross)}");
        var discounted = Rig.Folio.SeedRoom(Order);
        PriceRow(discounted, 0, "500000.0");
        var row = Charge(450_000m, folio: discounted, binding: "ROOM_DAY", useStay: discounted);
        Sql($"UPDATE \"Transaction\" SET TotalDiscount = '50000.0' WHERE Id = {Id(row)}");

        (await RunAsync("NA-22")).Total.Should().Be(0);
    }

    [Fact]
    public async Task NA22_LechGiaChot_CanhBao_CoDuongDanFolio()
    {
        PriceRow(Stay, 0, "500000.0");
        Charge(400_000m, binding: "ROOM_DAY", useStay: Stay);

        var issue = (await RunAsync("NA-22")).Issues.Should().ContainSingle().Subject;

        issue.IssueCode.Should().Be("TIEN_PHONG_LECH_GIA_CHOT");
        issue.Level.Should().Be(NightAuditIssueLevel.Warning);
        issue.FixLink.Should().Be(FolioLink);
        issue.Message.Should().Contain("400.000").And.Contain("500.000");
    }

    /// <summary>
    /// Ghi tiền phòng THẬT bằng <c>PostRoomCharge</c> (dịch vụ ROOM_DAY thuế 8 % phí 5 %, cờ NET = <paramref name="serviceNet"/>) cho một đêm có dòng giá chốt <c>IsNET</c> TRỐNG, rồi chạy NA-22.
    /// Cờ NET lúc ghi = <c>lineNet ?? service.IsNET</c> (R-08-06-12) — NA-22 phải so theo CÙNG cờ đó (CR-14).
    /// </summary>
    private async Task<NightAuditCheckResult> PostRoomDayWithBlankNetAndRunNa22Async(bool serviceNet, decimal price)
    {
        Rig.Folio.SetHotel();
        Rig.Folio.SeedBound("ROOM_DAY", tax: 8, charge: 5, net: serviceNet);
        var stay = Rig.Folio.SeedStay(Order);
        Rig.Folio.SeedNight(stay, price, net: null);
        Rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {Id(stay)} AND IsNET IS NULL").Should().Be(1, "dòng giá chốt phải để trống cờ NET");
        var total = FolioMath.Compute(price, 1, 0, 0, 8, 5, serviceNet).Total;

        var posted = await Rig.Folio.Request().Service.PostRoomCharge(FolioDot3Kit.RoomCharge("ROOM_DAY", "na22-rc", (stay, total)));

        posted.Status.Should().BeTrue(posted.Message);
        Rig.Base.Count($"SELECT COUNT(*) FROM \"Transaction\" WHERE UseReservationRoomId = {Id(stay)} AND BindingCode = 'ROOM_DAY' AND IsNET = {(serviceNet ? 1 : 0)}").Should().Be(1, "dòng tiền phòng ghi cờ NET của dịch vụ");
        return await RunAsync("NA-22");
    }

    // Đột biến đã chạy (2026-12-23, tạm sửa rồi khôi phục): EffectiveNet trả `priceNet == true` (luật cũ: IsNET trống = «không NET») ⇒ ca «dịch vụ NET» và «lệch thật» đỏ.
    [Fact]
    public async Task NA22_GiaChotIsNetTrong_DichVuRoomDayNet_TienPhongSoTheoTong_KhongBaoLechGia()
    {
        var result = await PostRoomDayWithBlankNetAndRunNa22Async(serviceNet: true, price: 1_000_000m);

        result.Total.Should().Be(0, "IsNET trống ⇒ theo dịch vụ NET ⇒ tiền phòng ghi Total = giá chốt, không lệch");
    }

    [Fact]
    public async Task NA22_GiaChotIsNetTrong_DichVuRoomDayKhongNet_TienPhongSoTheoTruocThue_KhongBaoLechGia()
    {
        var result = await PostRoomDayWithBlankNetAndRunNa22Async(serviceNet: false, price: 1_000_000m);

        result.Total.Should().Be(0, "IsNET trống ⇒ theo dịch vụ không NET ⇒ so TotalFirstTax với giá chốt");
    }

    [Fact]
    public async Task NA22_GiaChotIsNetTrong_LechThat_VanBao_SoTheoCoNetDaGhi()
    {
        // Dịch vụ NET (cờ ghi = 1) nhưng số tiền ghi 450.000 khác giá chốt 550.000 ⇒ vẫn báo, số ghi là TỔNG (không phải tiền trước thuế).
        var net = Rig.Folio.SeedRoom(Order);
        var price = PriceRow(net, 0, "550000.0");
        Sql($"UPDATE \"ReservationRoomPrice\" SET IsNET = NULL WHERE Id = {Id(price)}");
        var row = Charge(450_000m, folio: net, binding: "ROOM_DAY", useStay: net);
        Sql($"UPDATE \"Transaction\" SET TotalFirstTax = '400000.0', TotalTax = '50000.0', IsNET = 1 WHERE Id = {Id(row)}");

        var issue = (await RunAsync("NA-22")).Issues.Should().ContainSingle().Subject;

        issue.IssueCode.Should().Be("TIEN_PHONG_LECH_GIA_CHOT");
        issue.Message.Should().Contain("450.000").And.Contain("550.000").And.NotContain("400.000");
    }

    [Theory]
    [InlineData(null, true, true)]
    [InlineData(null, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, false)]
    public void NA22_EffectiveNet_DongGiaCoCoThiLayCoDo_TrongThiLayCoDaGhi(bool? priceNet, bool recordedNet, bool expected)
        => FolioRoomPriceMismatchNightAuditCheck.EffectiveNet(priceNet, recordedNet).Should().Be(expected);
}
