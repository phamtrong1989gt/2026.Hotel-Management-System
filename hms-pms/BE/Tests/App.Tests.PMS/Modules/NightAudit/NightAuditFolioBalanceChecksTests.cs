using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using FluentAssertions;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>Kiểm số dư, ngày ghi, công nợ và cấu hình của MOD-08 (R-08-09-56..59, 61, 62): NA-19 phòng đã rời · NA-20 đơn đã đóng · NA-21 ghi sai ngày · NA-23 công nợ đối tác · NA-24 thiếu gán ROOM_DAY; và NA-07 nhiều đơn.</summary>
public sealed class NightAuditFolioBalanceChecksTests : NightAuditCheckTestBase
{
    private string FolioLink => $"/main/folio?reservationId={Id(Order)}";

    /// <summary>Phòng-đơn chính trả phòng ngày D sau hai đêm D-2, D-1.</summary>
    private void DepartedToday(int status = 4)
        => SetStay(Stay, $"Status = {status}, StatusDateSystem = '{Today:yyyy-MM-dd}', CheckInTime = '{Day(-2, 14)}', CheckOutTime = '{Day(0, 12)}'");

    [Fact]
    public async Task NA06_RaSoatNgayDaDong_KhongCoMoChoSua()   // tiền phòng chỉ ghi theo ngày hệ thống hiện tại ⇒ mở Folio không xoá được vướng của ngày đã đóng
    {
        var open = await RunAsync("NA-06", context: Context(NightAuditCheckMode.Scan));
        var closed = await RunAsync("NA-06", context: Context(NightAuditCheckMode.Scan, openClose: new NightAuditLog { Id = 1, Action = ENightAuditAction.Close, Date = Today }));

        open.Issues.Should().NotBeEmpty().And.OnlyContain(x => x.FixLink != null);
        closed.Issues.Should().NotBeEmpty().And.OnlyContain(x => x.FixLink == null);
    }

    // ---------- NA-19 ----------

    [Fact]
    public async Task NA19_DuTienPhongVaSoDu0_Dat_PhongHuyKhongDoiTienPhong()
    {
        DepartedToday();
        Charge(500_000m, day: -2, binding: "ROOM_DAY", useStay: Stay);
        Charge(500_000m, day: -1, binding: "ROOM_DAY", useStay: Stay);
        Payment(-1_000_000m);

        (await RunAsync("NA-19")).Total.Should().Be(0);

        var cancelled = Rig.Folio.SeedRoom(Order, status: 2);
        SetStay(cancelled, $"StatusDateSystem = '{Today:yyyy-MM-dd}', CheckInTime = '{Day(-2, 14)}'");
        (await RunAsync("NA-19")).Total.Should().Be(0);
    }

    [Fact]
    public async Task NA19_ThieuDemVaConSoDu_Chan_NgayDaDongThiThieuTienKhongCoDuongDan()
    {
        DepartedToday();
        Charge(500_000m, day: -2, binding: "ROOM_DAY", useStay: Stay);

        var result = await RunAsync("NA-19");

        result.Issues.Should().HaveCount(2).And.OnlyContain(x => x.Level == NightAuditIssueLevel.Block && x.FixLink == FolioLink);
        result.Issues.Single(x => x.IssueCode == "SO_DU_FOLIO_PHONG_CUOI").Message.Should().Contain("của Folio còn nợ 500.000").And.Contain("Checked out");
        result.Issues.Single(x => x.IssueCode == "THIEU_TIEN_PHONG_PHONG_CUOI").Message.Should().Contain("20/11/2026").And.NotContain("19/11/2026");

        var scanned = await RunAsync("NA-19", context: Context(NightAuditCheckMode.Scan, openClose: new NightAuditLog { Date = Today, CreatedDate = Today.AddDays(1) }));
        scanned.Issues.Single(x => x.IssueCode == "THIEU_TIEN_PHONG_PHONG_CUOI").FixLink.Should().BeNull();
        scanned.Issues.Single(x => x.IssueCode == "SO_DU_FOLIO_PHONG_CUOI").FixLink.Should().Be(FolioLink);
    }

    // ---------- NA-20 ----------

    [Fact]
    public async Task NA20_DonDaDongCoGiaoDichHomNayCanBang_Dat_DonDoiTrangThaiHomNayThuocNA07()
    {
        Charge(50_000m);
        Payment(-50_000m);
        (await RunAsync("NA-20")).Total.Should().Be(0);

        Charge(10_000m);
        SetStay(Stay, $"StatusDateSystem = '{Today:yyyy-MM-dd}'");
        (await RunAsync("NA-20")).Total.Should().Be(0, "đơn đổi trạng thái trong ngày D do NA-07 xét");
    }

    [Fact]
    public async Task NA20_DonDongTuTruocConSoDu_CanhBaoCanLyDo_KeCaKhiHaiBillBuNhau()
    {
        Charge(50_000m);

        var issue = (await RunAsync("NA-20")).Issues.Should().ContainSingle().Subject;
        issue.IssueCode.Should().Be("SO_DU_DON_KHAC_0");
        issue.Level.Should().Be(NightAuditIssueLevel.ReasonWarning);
        issue.FixLink.Should().Be(FolioLink);
        issue.Message.Should().Contain("BK-1").And.Contain("và còn nợ 50.000");

        Rig.Folio.SeedTransaction(Order, null, Rig.Folio.WaterService, -50_000m);   // bill MAIN âm: tổng đơn 0 nhưng hai bill khác 0
        (await RunAsync("NA-20")).Issues.Should().ContainSingle().Which.Message.Should().Contain("50.000");
    }

    // ---------- NA-21 (sổ cái + phiếu thu) ----------

    private int Receipt(decimal amount, int day = 0, byte kind = 0, int? reverses = null, string created = Stamp)
        => Rig.Base.SeedRaw("PartnerReceipt", ("HotelId", 1), ("PartnerId", Rig.Folio.Partner), ("ServiceId", Rig.Folio.CashService), ("Kind", kind), ("Amount", $"{amount:0}.0"),
            ("ReversesReceiptId", reverses), ("DateSystem", Day(day)), ("CreatedDate", created), ("CreatedUser", 0));

    [Fact]
    public async Task NA21_GhiDungNgay_DongDaoDauVaPhieuDaoKhongTinh_Dat()
    {
        Charge(1_000m, created: Day(0, 9));
        Charge(2_000m, day: -1);                                              // ghi TRƯỚC lần đóng gần nhất
        Charge(3_000m, day: 1, page: 100, referentType: 0);
        Charge(-3_000m, day: 1, page: 100, referentType: 1);
        Charge(4_000m, day: 1, postMode: 2, referentType: 3);
        Charge(5_000m, day: -1, postMode: 2, referentType: 3, created: Day(0, 9));   // phần chia mang ngày của phiếu gốc
        var reversed = Receipt(10_000m, day: 1);
        Receipt(10_000m, day: 1, kind: 1, reverses: reversed);

        (await RunAsync("NA-21", context: Context(lastCloseAt: Today.AddDays(-1).AddHours(23)))).Total.Should().Be(0);
    }

    [Fact]
    public async Task NA21_NgayTuongLai_VaGhiLuiSauKhiDong_CanhBaoCanLyDo()
    {
        var future = Charge(1_000m, day: 1);
        var backdated = Charge(2_000m, day: -1, created: Day(0, 9));
        var receipt = Receipt(5_000m, day: 1);

        var result = await RunAsync("NA-21", context: Context(lastCloseAt: Today.AddDays(-1).AddHours(23)));

        result.Total.Should().Be(3);
        result.Issues.Should().OnlyContain(x => x.IssueCode == "GHI_SAI_NGAY" && x.Level == NightAuditIssueLevel.ReasonWarning);
        result.Issues.Single(x => x.Message.StartsWith($"Giao dịch {Id(future)} ", StringComparison.Ordinal)).FixLink.Should().Be(FolioLink);
        result.Issues.Single(x => x.Message.StartsWith($"Giao dịch {Id(backdated)} ", StringComparison.Ordinal)).Message.Should().Contain("sau khi đã đóng ngày");
        var paper = result.Issues.Single(x => x.Message.StartsWith($"Phiếu thu công nợ {Id(receipt)} ", StringComparison.Ordinal));
        paper.FixLink.Should().Be("/main/partner-receipt");
        paper.GroupKey.Should().BeNull();

        (await RunAsync("NA-21")).Total.Should().Be(2, "chưa đóng ngày lần nào thì không xét ghi lùi");
    }

    [Fact]
    public async Task NA21_RaSoat_ChiXetDongNgayDGhiSauKhiDongNgayD()
    {
        Charge(1_000m, created: Day(0, 9));
        Charge(2_000m, day: 1, created: Day(1, 9));
        var late = Charge(3_000m, created: Day(1, 9));
        var closed = new NightAuditLog { Date = Today, CreatedDate = Today.AddDays(1).AddHours(1) };

        var result = await RunAsync("NA-21", context: Context(NightAuditCheckMode.Scan, openClose: closed));

        result.Issues.Should().ContainSingle().Which.Message.Should().StartWith($"Giao dịch {Id(late)} ");
        (await RunAsync("NA-21", context: Context(NightAuditCheckMode.Scan))).Total.Should().Be(0, "ngày chưa đóng");
    }

    // ---------- NA-23 ----------

    private void CompanyPartner()
    {
        var partner = Rig.Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", 1), ("Code", "CT"), ("Name", "Công ty"), ("IsDefault", 0), ("Status", 1), ("CreatedDate", Stamp), ("CreatedUser", 0));
        SetOrder(Order, $"PartnerId = {Id(partner)}");
    }

    private int Debt(decimal amount) => Payment(-amount, paymentKind: 3);

    private void Allocate(int receipt, int debt, decimal amount)
        => Rig.Base.SeedRaw("PartnerReceiptAllocation", ("HotelId", 1), ("PartnerReceiptId", receipt), ("TransactionId", debt), ("Amount", $"{amount:0}.0"), ("CreatedDate", Stamp), ("CreatedUser", 0));

    [Fact]
    public async Task NA23_PhanBoVuaDu_PhieuDaDaoKhongTinh_Dat()
    {
        CompanyPartner();
        var debt = Debt(100_000m);
        Allocate(Receipt(100_000m), debt, 100_000m);
        var reversed = Receipt(100_000m);
        Allocate(reversed, debt, 100_000m);
        Receipt(100_000m, kind: 1, reverses: reversed);

        (await RunAsync("NA-23")).Total.Should().Be(0);
    }

    [Fact]
    public async Task NA23_PhanBoVuotPhieu_VaVuotKhoanCongNo_CanhBao()
    {
        CompanyPartner();
        var first = Debt(100_000m);
        var second = Debt(100_000m);
        var over = Receipt(100_000m);
        Allocate(over, first, 60_000m);
        Allocate(over, second, 60_000m);                    // phiếu phân bổ 120.000 > 100.000
        Allocate(Receipt(60_000m, day: -3), first, 60_000m);   // khoản thứ nhất nhận 120.000 > 100.000 (cộng cả phiếu ngày khác)

        var result = await RunAsync("NA-23");

        result.Total.Should().Be(2);
        result.Issues.Should().OnlyContain(x => x.IssueCode == "CONG_NO_DOI_TAC_LECH" && x.Level == NightAuditIssueLevel.Warning && x.Message.Contains("2 điểm lệch"));
        var paper = result.Issues.Single(x => x.Message.StartsWith("Phiếu thu công nợ", StringComparison.Ordinal));
        paper.FixLink.Should().Be("/main/partner-receipt");
        paper.GroupKey.Should().BeNull();
        result.Issues.Single(x => x.Message.StartsWith($"Khoản công nợ giao dịch {Id(first)} ", StringComparison.Ordinal)).FixLink.Should().Be(FolioLink);
    }

    [Fact]
    public async Task NA23_GhiCongNoChoDoiTacMacDinh_CanhBao()
    {
        var debt = Debt(100_000m);   // đơn của rig dùng đối tác mặc định «Khách lẻ»

        var issue = (await RunAsync("NA-23")).Issues.Should().ContainSingle().Subject;

        issue.Message.Should().StartWith($"Giao dịch {Id(debt)} ").And.Contain("đối tác mặc định");
        issue.FixLink.Should().Be(FolioLink);
    }

    // ---------- NA-24 ----------

    private void InHouseTonight()
    {
        SetOrder(Order, "Status = 3");
        SetStay(Stay, "Status = 3, StatusDateSystem = NULL");
    }

    [Fact]
    public async Task NA24_DaGanDichVu_HoacKhongConDemThieu_Dat()
    {
        InHouseTonight();
        Charge(500_000m, binding: "ROOM_DAY", useStay: Stay);
        (await RunAsync("NA-24")).Total.Should().Be(0, "chưa gán dịch vụ nhưng không đêm nào thiếu tiền");

        Sql("DELETE FROM \"Transaction\"");
        Rig.Folio.SeedService(Rig.Folio.RevenueType, "TP", "Tiền phòng", binding: "ROOM_DAY");
        (await RunAsync("NA-24")).Total.Should().Be(0, "đã gán dịch vụ đang dùng — việc thiếu tiền là của NA-06");
    }

    [Fact]
    public async Task NA24_ChuaGanHoacDichVuNgung_MaConDemThieu_CanhBaoCanLyDo()
    {
        InHouseTonight();

        var issue = (await RunAsync("NA-24")).Issues.Should().ContainSingle().Subject;

        issue.IssueCode.Should().Be("THIEU_GAN_ROOM_DAY");
        issue.Level.Should().Be(NightAuditIssueLevel.ReasonWarning);
        issue.FixLink.Should().Be("/main/hotel-service-binding");
        issue.GroupKey.Should().BeNull();
        issue.Message.Should().StartWith("Khách sạn chưa gán dịch vụ");

        var service = Rig.Folio.SeedService(Rig.Folio.RevenueType, "TP", "Tiền phòng", binding: "ROOM_DAY");
        Sql($"UPDATE \"Service\" SET Status = 0 WHERE Id = {Id(service)}");
        (await RunAsync("NA-24")).Issues.Should().ContainSingle().Which.Message.Should().Contain("đã ngừng sử dụng");
    }

    // ---------- NA-07 (sửa kèm: quá 100 đơn) ----------

    [Fact]
    public async Task NA07_HonMotTramDonDongTrongNgay_KhongLoi()
    {
        for (var i = 2; i <= 102; i++)
        {
            var (order, stay) = Rig.Folio.SeedOtherBooking(1, $"BK-{Id(i)}");
            SetOrder(order, "Status = 4");
            SetStay(stay, $"Status = 4, StatusDateSystem = '{Today:yyyy-MM-dd}'");
            Rig.Folio.SeedTransaction(order, stay, Rig.Folio.WaterService, 1_000m);
        }

        (await RunAsync("NA-07")).Total.Should().Be(101);
    }
}
