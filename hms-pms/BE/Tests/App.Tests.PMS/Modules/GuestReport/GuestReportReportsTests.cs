using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.GuestReport;

/// <summary>
/// Test SỐ LIỆU của sáu báo cáo khách trên bộ dữ liệu gieo của <see cref="GuestReportRig"/> (DEV CHỐT 9): mỗi định nghĩa chỉ số (PRD §3) một ca có số tính tay + ca biên (trả phòng đúng Từ, phòng-đơn 0 đêm, khách đã gỡ,
/// đơn tạm giữ, trang 100, Hoàn tiền âm), trần quét cứng (RANGE_TOO_HEAVY) và IDOR khách sạn 2 (A-10).
/// </summary>
public sealed class GuestReportReportsTests : IDisposable
{
    private readonly GuestReportRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private GuestReportRangeQuery Range(int viewMode = 0) => new() { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, ViewMode = viewMode };

    // ───────────── F-15-14 ─────────────

    [Fact]
    public async Task F14_TheoQuocTich_KhachKhacNhau_TraDungTu_BoKhachDaGo_AnDanhDongRieng()
    {
        var r = await _rig.Request().Service.GetGuestsByNationality(Range());
        r.Status.Should().BeTrue(r.Message);
        var s = r.Data!.Summary;
        (s.Domestic, s.Foreign, s.Anonymized, s.TotalGuests, s.StaysWithoutGuest).Should().Be((1, 2, 1, 4, 1));   // C2 đã gỡ 17/11 không tính; C1 hai phòng-đơn đếm 1; S9 chưa gán khách
        r.Data.Rows.Select(x => (x.Label, x.Guests, x.SharePercent, x.IsDomestic)).Should().Equal(
            ("Mỹ", 1, 25.0m, false), ("Pháp", 1, 25.0m, false), ("Việt Nam", 1, 25.0m, true), ("Đã ẩn danh hoá", 1, 25.0m, null));
        (r.Data.Total!.Guests, r.Data.Total.SharePercent).Should().Be((4, (decimal?)100.0m));
        r.Data.HasSystemDay.Should().BeTrue();
        r.Data.Header.Notes.Should().Contain(x => x.Contains("21/11/2026", StringComparison.Ordinal) && x.Contains("Tạm tính", StringComparison.Ordinal));
    }

    [Fact]
    public async Task F14_TheoHang_ChuaPhanHang_AnDanhCuoi_HangNgungVanHienTen()
    {
        var r = await _rig.Request().Service.GetGuestsByNationality(Range(1));
        r.Status.Should().BeTrue(r.Message);
        r.Data!.Rows.Select(x => (x.Label, x.Guests, x.IsHighlighted)).Should().Equal(
            ("Hạng Bạc", 1, true), ("Hạng Vàng", 1, false), ("Chưa phân hạng", 1, null), ("Đã ẩn danh hoá", 1, null));
    }

    [Fact]
    public async Task F14_Vw09_ChiXinBaCot_KhongFullName_LuonKemHotelId()
    {
        await _rig.Request().Service.GetGuestsByNationality(Range());
        _rig.DirectoryQueries.Should().NotBeEmpty().And.OnlyContain(q => q.HotelId == 1 && q.Columns.SequenceEqual(new[] { "NationalityId", "GuestClassId", "IsAnonymized" }));
    }

    [Fact]
    public async Task F14_KhongPhongDonNao_BangRong_TyTrongGachNgang()
    {
        var r = await _rig.Request().Service.GetGuestsByNationality(new GuestReportRangeQuery { FromDate = new DateTime(2026, 11, 1), ToDate = new DateTime(2026, 11, 5) });
        r.Data!.Rows.Should().BeEmpty();
        (r.Data.Total!.Guests, r.Data.Total.SharePercent).Should().Be((0, (decimal?)null));
    }

    // ───────────── F-15-15 ─────────────

    [Fact]
    public async Task F15_NgayNhan_TheoLoaiPhong_TamGiuDemNhuBooked_TyLeTongTrenTong_PhiHuyTheoNgayGhiSo()
    {
        var r = await _rig.Request().Service.GetCancelNoShow(new GuestReportCancelQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today });
        r.Status.Should().BeTrue(r.Message);
        r.Data!.Rows.Select(x => (x.Label, x.Booked, x.Cancelled, x.NoShow, x.CancelPercent, x.NoShowPercent, x.CancelNoShowPercent, x.CancelFee)).Should().Equal(
            ("Loai B", 4, 1, 0, 25.0m, 0.0m, 25.0m, 200_000m),
            ("Loai 1", 3, 0, 1, 0.0m, 33.3m, 33.3m, 100_000m));                 // S4 của đơn TẠM GIỮ trong mẫu số (OQ-M15-059); phí S6 ghi ngày D (đọc lặp)
        var t = r.Data.Total!;
        (t.Booked, t.Cancelled, t.NoShow, t.CancelPercent, t.NoShowPercent, t.CancelNoShowPercent, t.CancelFee).Should().Be((7, 1, 1, (decimal?)14.3m, (decimal?)14.3m, (decimal?)28.6m, (decimal?)300_000m));
        r.Data.Header.Notes.Should().Contain("Tính theo: Ngày nhận");
    }

    [Fact]
    public async Task F15_TheoNhomNguonKhach_PhiHuyTheoNhomCuaDon()
    {
        var r = await _rig.Request().Service.GetCancelNoShow(new GuestReportCancelQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, ViewMode = 1 });
        r.Data!.Rows.Select(x => (x.Label, x.Booked, x.Cancelled, x.NoShow, x.CancelNoShowPercent, x.CancelFee)).Should().Equal(
            ("Khách lẻ", 5, 1, 1, 40.0m, 300_000m), ("Công ty", 2, 0, 0, 0.0m, 0m));
    }

    [Fact]
    public async Task F15_NgayDat_TheoNgayTaoDon_PhiKhongDoiTheoCachTinh()
    {
        var r = await _rig.Request().Service.GetCancelNoShow(new GuestReportCancelQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, BasisMode = 1 });
        r.Data!.Rows.Select(x => (x.Label, x.Booked, x.CancelFee)).Should().Equal(("Loai 1", 2, 100_000m), ("Loai B", 1, 200_000m));   // đơn R2 (18 23:30), R4 (21 00:20)
        r.Data.Total!.CancelFee.Should().Be(300_000m);
        r.Data.Header.Notes.Should().Contain("Tính theo: Ngày đặt");
    }

    [Fact]
    public async Task F15_LocLoaiPhong_PhiChiCuaLoaiDaChon_MaKhachSanKhac_NotFound()
    {
        var req = _rig.Request();
        var r = await req.Service.GetCancelNoShow(new GuestReportCancelQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, RoomTypeIds = [_rig.TypeB] });
        r.Data!.Rows.Select(x => (x.Label, x.Booked, x.CancelFee)).Should().Equal(("Loai B", 4, 200_000m));
        var other = await req.Service.GetCancelNoShow(new GuestReportCancelQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, RoomTypeIds = [_rig.TypeB, _rig.TypeOther] });
        (other.Status, other.Message).Should().Be((false, GuestReportRules.MsgNotFound));
    }

    [Fact]
    public async Task F15_ChuaGanCancelFee_KyKhongCoPhi_CotPhiGachNgang_KemCanhBao()
    {
        var r = await _rig.Request().Service.GetCancelNoShow(new GuestReportCancelQuery { FromDate = new DateTime(2026, 11, 20), ToDate = new DateTime(2026, 11, 20) });
        r.Data!.CancelFeeNotConfigured.Should().BeTrue();
        r.Data.Rows.Should().OnlyContain(x => x.CancelFee == null);
        r.Data.Total!.CancelFee.Should().BeNull();
        r.Data.Header.Notes.Should().Contain(GuestReportRules.MsgCancelFeeNotConfigured);
    }

    // ───────────── F-15-16 ─────────────

    [Fact]
    public async Task F16_SoDem_PhongDon0Dem_VanTrongMau_KhachDaGoKhongTinh_ThueGioDemRieng()
    {
        var r = await _rig.Request().Service.GetStayLength(new GuestReportStayQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today });
        r.Status.Should().BeTrue(r.Message);
        r.Data!.Rows.Select(x => (x.Label, x.Stays, x.Nights, x.AverageNights, x.Guests, x.AverageGuests)).Should().Equal(
            ("Loai B", 2, 1, 0.50m, 1, 0.50m),                  // S3 0 đêm + S9 1 đêm (S9 chưa gán khách, vẫn trong mẫu)
            ("Loai 1", 1, 2, 2.00m, 1, 1.00m));                 // S1 trả ĐÚNG Từ; C2 đã gỡ không vào GuestCount
        var t = r.Data.Total!;
        (t.Stays, t.Nights, t.AverageNights, t.Guests, t.AverageGuests).Should().Be((3, 3, (decimal?)1.00m, 2, (decimal?)0.67m));   // tổng ÷ tổng
        r.Data.HourlyExcluded.Should().Be(1);
        r.Data.Header.Notes.Should().Contain("Phòng-đơn thuê giờ không tính: 1");
    }

    // ───────────── F-15-17 ─────────────

    [Fact]
    public async Task F17_HopHuyTat_BoTrang100_TongGomCsdl_LechKhongChan_DongConVaGhiChuTrenMan()
    {
        var r = await _rig.Request().Service.GetServiceUsage(new GuestReportServiceUsageQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today });
        r.Status.Should().BeTrue(r.Message);
        r.Data!.TotalRows.Should().Be(6);
        (r.Data.Total!.Count, r.Data.Total.Total, r.Data.Total.NetAmount, r.Data.Total.Tax).Should().Be((6, 1_380_000m, 1_377_000m, 2_999m));
        (r.Data.MismatchCount, r.Data.MismatchAmount).Should().Be((1, 1m));
        r.Data.Mismatches.Should().ContainSingle(x => x.TransactionId == _rig.T2 && x.Amount == 1m);
        r.Data.Rows.Select(x => x.Total).Should().Equal(500_000m, 600_000m, 200_000m, 30_000m, -50_000m, 100_000m);   // DateSystem rồi Id
        var minibar = r.Data.Rows.Single(x => x.Id == _rig.T2);
        (minibar.Items.Count, minibar.Mismatch, minibar.Note, minibar.RoomCode).Should().Be((2, (decimal?)1m, (string?)"khách gọi thêm", (string?)"103"));
        r.Data.Rows[0].Should().Match<App.Modules.PMS.Application.DTO.GuestReportServiceUsageRowDTO>(x => x.GuestName == "Nguyễn Văn A" && x.BookingReference == "BK-1" && x.RoomCode == "101");
        r.Data.Rows.Single(x => x.Total == -50_000m).GuestName.Should().Be("Người đặt BK-2");
        r.Data.Rows.Single(x => x.Total == 600_000m).TransactionKind.Should().Be("Phần chia");
    }

    [Fact]
    public async Task F17_HopHuyBat_CapHuyTuTrietTieu_NhanDaHuyVaDaoDau()
    {
        var r = await _rig.Request().Service.GetServiceUsage(new GuestReportServiceUsageQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, IncludeCancelled = true });
        (r.Data!.TotalRows, r.Data.Total!.Total).Should().Be((8, 1_380_000m));
        r.Data.Rows.Select(x => x.TransactionKind).Should().Contain("Đã huỷ").And.Contain("Giao dịch đảo dấu");
    }

    [Theory]
    [InlineData("BK-2", 2, 550_000)]
    [InlineData("103", 1, 30_000)]
    [InlineData("không-có", 0, 0)]
    public async Task F17_OTimMaDonHoacSoPhong(string keyword, int rows, decimal total)
    {
        var r = await _rig.Request().Service.GetServiceUsage(new GuestReportServiceUsageQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, Keyword = keyword });
        r.Status.Should().BeTrue(r.Message);
        (r.Data!.TotalRows, r.Data.Total!.Total).Should().Be((rows, total));
    }

    [Fact]
    public async Task F17_LocDichVu_LoaiDichVu_NguoiGhi_MaThanhToan_NotFound()
    {
        var req = _rig.Request();
        var fee = await req.Service.GetServiceUsage(new GuestReportServiceUsageQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, ServiceIds = [_rig.SvcFee] });
        fee.Data!.Total!.Total.Should().Be(300_000m);
        var type = await req.Service.GetServiceUsage(new GuestReportServiceUsageQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, ServiceTypeIds = [_rig.TypeRevenueOther] });
        type.Data!.Total!.Total.Should().Be(280_000m);
        var user = await req.Service.GetServiceUsage(new GuestReportServiceUsageQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, CreatedUserIds = [7] });
        user.Data!.TotalRows.Should().Be(0);
        var pay = await req.Service.GetServiceUsage(new GuestReportServiceUsageQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, ServiceIds = [_rig.SvcCash] });
        (pay.Status, pay.Message).Should().Be((false, GuestReportRules.MsgNotFound));
    }

    [Fact]
    public async Task F17_LatTrang_GuiMoc_KhongTinhLaiTong_MocLa_ThamSoKhongHopLe()
    {
        var req = _rig.Request();
        var first = await req.Service.GetServiceUsage(new GuestReportServiceUsageQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, PageSize = 20 });
        var mark = first.Data!.Header.ReadMark!.Value;
        var next = await req.Service.GetServiceUsage(new GuestReportServiceUsageQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, PageSize = 20, ReadMark = mark });
        next.Data!.Total.Should().BeNull();
        next.Data.TotalRows.Should().Be(6);
        var bad = await req.Service.GetServiceUsage(new GuestReportServiceUsageQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, ReadMark = mark + 1_000 });
        (bad.Status, bad.Message).Should().Be((false, GuestReportRules.MsgParamInvalid));
    }

    // ───────────── F-15-18 ─────────────

    [Fact]
    public async Task F18_SoTienSoDoi_HoanTienAm_SoQuyChung_BaBangKhopNhau()
    {
        var r = await _rig.Request().Service.GetGuestPayments(new GuestReportPaymentQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today });
        r.Status.Should().BeTrue(r.Message);
        r.Data!.Rows.Select(x => (x.Amount, x.PaymentKindLabel, x.RoomLabel, x.ShiftLabel)).Should().Equal(
            (1_000_000m, "Thanh toán", "101", "5"), (300_000m, "Thanh toán", GuestReportRules.LabelGeneralLedger, GuestReportRules.LabelNoShift),
            (400_000m, "Ghi công nợ", "101", GuestReportRules.LabelNoShift), (-100_000m, "Hoàn tiền", "102", "7"));
        r.Data.Rows[0].GuestName.Should().Be("Nguyễn Văn A");
        r.Data.Rows[1].Should().Match<App.Modules.PMS.Application.DTO.GuestReportPaymentRowDTO>(x => x.PaymentRef == "FT123" && x.GuestName == "Người đặt BK-2");
        r.Data.Methods.Select(x => (x.ServiceName, x.IsCash, x.Payment, x.Refund, x.Receivable, x.NetReceived)).Should().BeEquivalentTo(new[]
        {
            ("Chuyển khoản", (bool?)false, 300_000m, 0m, 0m, 300_000m), ("Ghi công nợ", false, 0m, 0m, 400_000m, 0m), ("Tiền mặt", true, 1_000_000m, -100_000m, 0m, 900_000m),
        });
        (r.Data.MethodTotal!.NetReceived, r.Data.MethodTotal.Receivable).Should().Be((1_200_000m, 400_000m));
        r.Data.Shifts.Select(x => (x.ShiftId ?? 0, x.NoRealCash, x.CashIn, x.CashOut, x.NetCash)).Should().Equal(
            (5, false, 1_200_000m, 0m, 1_200_000m), (6, false, 500_000m, 0m, 500_000m), (7, false, 0m, 600_000m, -600_000m), (8, true, 0m, 200_000m, -200_000m));
        r.Data.ShiftTotal!.NetCash.Should().Be(900_000m);   // = Thực thu dòng Tiền mặt «Có» (R-15-18-29)
    }

    [Fact]
    public async Task F18_OCa_HopHuyTat_KhongKiemCheo_KemChuThich_HopHuyBat_Khop()
    {
        var req = _rig.Request();
        var off = await req.Service.GetGuestPayments(new GuestReportPaymentQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, ShiftId = 7 });
        off.Status.Should().BeTrue(off.Message);
        (off.Data!.TotalRows, off.Data.CrossCheckSkipped, off.Data.ShiftTotal!.NetCash).Should().Be((1, true, -600_000m));
        off.Data.Header.Notes.Should().Contain(GuestReportRules.MsgCrossCheckSkipped);
        var on = await req.Service.GetGuestPayments(new GuestReportPaymentQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, ShiftId = 7, IncludeCancelled = true });
        (on.Data!.TotalRows, on.Data.CrossCheckSkipped, on.Data.MethodTotal!.NetReceived).Should().Be((2, false, -600_000m));
    }

    [Fact]
    public async Task F18_ChiKhongGanCa_Loai_ThamSoSai()
    {
        var req = _rig.Request();
        (await req.Service.GetGuestPayments(new GuestReportPaymentQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, UnassignedShiftOnly = true })).Data!.TotalRows.Should().Be(2);
        (await req.Service.GetGuestPayments(new GuestReportPaymentQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, PaymentKinds = [2] })).Data!.Rows.Select(x => x.Amount).Should().Equal(-100_000m);
        (await req.Service.GetGuestPayments(new GuestReportPaymentQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, PaymentKinds = [] })).Message.Should().Be(GuestReportRules.MsgKindRequired);
        (await req.Service.GetGuestPayments(new GuestReportPaymentQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, PaymentKinds = [5] })).Message.Should().Be(GuestReportRules.MsgParamInvalid);
        (await req.Service.GetGuestPayments(new GuestReportPaymentQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, ShiftId = 0 })).Message.Should().Be(GuestReportRules.MsgShiftInvalid);
        (await req.Service.GetGuestPayments(new GuestReportPaymentQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, ServiceIds = [_rig.SvcRoom] })).Message.Should().Be(GuestReportRules.MsgNotFound);
    }

    // ───────────── F-15-19 ─────────────

    [Fact]
    public async Task F19_NgayTra_TienCaDoiDon_ConLaiKhopBalance_CongNoDoiTac_TrangThaiDon()
    {
        var r = await _rig.Request().Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today });
        r.Status.Should().BeTrue(r.Message);
        r.Data!.OrderIds.Should().Equal(_rig.R1, _rig.R2);
        var r1 = r.Data.Rows[0];
        (r1.RoomCharge, r1.OtherServices, r1.Discount, r1.Total, r1.Paid, r1.Receivable, r1.Remaining, r1.PartnerDebtRemaining).Should().Be((500_000m, 30_000m, 0m, 530_000m, 1_000_000m, 400_000m, -470_000m, 400_000m));
        (r1.RoomCodes, r1.Nights, r1.OrderStatus, r1.PartnerName).Should().Be(("101, 103", (int?)2, (int?)4, (string?)"Khách lẻ"));
        r1.OrderStatusLabel.Should().NotBeNullOrEmpty();
        var r2 = r.Data.Rows[1];
        (r2.RoomCharge, r2.Discount, r2.Total, r2.Paid, r2.Remaining, r2.RoomCodes, r2.Nights).Should().Be((650_000m, -50_000m, 600_000m, 200_000m, 400_000m, "102, Chưa xếp 1", (int?)4));   // EAL_OUT ngày 17 vẫn tính (cả đời đơn)
        var t = r.Data.Total!;
        (t.Count, t.Nights, t.RoomCharge, t.Total, t.Paid, t.Receivable, t.Remaining, t.PartnerDebtRemaining).Should().Be((2, (int?)6, 1_150_000m, 1_130_000m, 1_200_000m, 400_000m, -70_000m, 400_000m));
        (r1.ServiceAmount, r2.ServiceAmount, t.ServiceAmount).Should().Be((530_000m, 650_000m, 1_180_000m), "D12: Tiền DV = Tiền phòng + Dịch vụ khác, hàng Tổng cộng dồn");
        r.Data.Header.Notes.Should().Contain(x => x.Contains("luỹ kế", StringComparison.Ordinal));
        _rig.BillCalls.Should().OnlyContain(x => x >= 1 && x <= 100);
    }

    [Fact]
    public async Task F19_NgayNhan_SapMocGiam_NgayGhiGiaoDich_SapMaDon_DonChiHuy()
    {
        var req = _rig.Request();
        var byIn = await req.Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, BasisMode = 1 });
        byIn.Data!.OrderIds.Should().Equal(_rig.R4, _rig.R1, _rig.R2);
        byIn.Data.Rows[0].Should().Match<App.Modules.PMS.Application.DTO.GuestReportOrderRowDTO>(x => !x.HasTransactions && x.RoomCodes == "Chưa xếp 1" && x.Nights == 2);
        var byTx = await req.Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, BasisMode = 2 });
        byTx.Data!.OrderIds.Should().Equal(_rig.R1, _rig.R2, _rig.R3);
        byTx.Data.Rows[2].Should().Match<App.Modules.PMS.Application.DTO.GuestReportOrderRowDTO>(x => x.RoomCodes == "-" && x.Nights == null && x.OtherServices == 300_000m);
    }

    [Fact]
    public async Task F19_LocTrangThai_DoiTac_SoPhong()
    {
        var req = _rig.Request();
        (await req.Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, OrderStatus = 2 })).Data!.OrderIds.Should().Equal(_rig.R1);
        (await req.Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, PartnerIds = [_rig.PartnerAbc] })).Data!.OrderIds.Should().Equal(_rig.R2);
        (await req.Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, RoomCode = " 103 " })).Data!.OrderIds.Should().Equal(_rig.R1);
        (await req.Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, RoomCode = "999" })).Message.Should().Be(GuestReportRules.MsgRoomNotFound);
        (await req.Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, PartnerIds = [_rig.PartnerOther] })).Message.Should().Be(GuestReportRules.MsgNotFound);
    }

    [Fact]
    public async Task F19_LechBalance_ChayLaiMotLan_HetLech_KhongBaoLoi()
    {
        _rig.SkewBalances = 1;
        var r = await _rig.Request().Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today });
        r.Status.Should().BeTrue(r.Message);
        _rig.BillCalls.Should().HaveCount(2);   // lần đầu lệch ⇒ chạy lại CẢ lần Xem một lần
    }

    [Fact]
    public async Task F19_VanLechSauLanChayLai_LoiTinhBaoCao_GhiLogMayChu()
    {
        _rig.SkewBalances = 99;
        var req = _rig.Request();
        var r = await req.Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today });
        (r.Status, r.Message).Should().Be((false, GuestReportRules.MsgReportFailed));
        r.Data.Should().BeNull();
        req.ServerLog.Entries.Should().Contain(x => x.Message.Contains("lệch Balance", StringComparison.Ordinal));
        _rig.BillCalls.Should().HaveCount(2);
    }

    [Fact]
    public async Task F19_LatTrang_ChiDonGuiLen_MaKhachSanKhac_NotFound_ThieuMoc()
    {
        var req = _rig.Request();
        var first = await req.Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today });
        var mark = first.Data!.Header.ReadMark;
        var rows = await req.Service.GetOrderRows(new GuestReportOrderRowsQuery { ReservationIds = [_rig.R2], ReadMark = mark });
        rows.Data!.Select(x => (x.ReservationId, x.Remaining)).Should().Equal((_rig.R2, 400_000m));
        (await req.Service.GetOrderRows(new GuestReportOrderRowsQuery { ReservationIds = [_rig.R2, _rig.ROther], ReadMark = mark })).Message.Should().Be(GuestReportRules.MsgNotFound);
        (await req.Service.GetOrderRows(new GuestReportOrderRowsQuery { ReservationIds = [_rig.R2] })).Message.Should().Be(GuestReportRules.MsgParamInvalid);
        (await req.Service.GetOrderRows(new GuestReportOrderRowsQuery { ReservationIds = Enumerable.Range(1, 101).ToList(), ReadMark = mark })).Message.Should().Be(GuestReportRules.MsgParamInvalid);
    }

    [Fact]
    public async Task F19_HopChiTiet_MoiGiaoDich_KhongLocTrang_TongNhomKhopDong_KhachSanKhac_NotFound()
    {
        var req = _rig.Request();
        var r = await req.Service.GetOrderDetail(new GuestReportOrderDetailQuery { ReservationId = _rig.R2, PageSize = 20 });
        r.Status.Should().BeTrue(r.Message);
        r.Data!.TotalRows.Should().Be(9);
        r.Data.Groups.ToDictionary(x => x.Group, x => x.Total).Should().BeEquivalentTo(new Dictionary<string, decimal>
        {
            ["Tiền phòng"] = 650_000m, ["Giảm giá toàn đơn"] = -50_000m, ["Thanh toán"] = -300_000m, ["Đặt cọc"] = 0m, ["Hoàn tiền"] = 100_000m,
        });
        r.Data.Rows.Should().Contain(x => x.TransactionKind == "Giao dịch đảo dấu");
        (await req.Service.GetOrderDetail(new GuestReportOrderDetailQuery { ReservationId = _rig.ROther })).Message.Should().Be(GuestReportRules.MsgNotFound);
    }

    // ───────────── Sửa sau review #48 ─────────────

    [Fact]
    public async Task F14_PhongDonNhanTruocTu_TraDungTu_KhachVanDuocDem()
    {
        // Kỳ 18…18: chỉ S1 (nhận 16, trả ĐÚNG 18) — phần (b) của R-15-14-24.
        var r = await _rig.Request().Service.GetGuestsByNationality(new GuestReportRangeQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.From });
        r.Status.Should().BeTrue(r.Message);
        (r.Data!.Summary.TotalGuests, r.Data.Summary.Domestic, r.Data.Summary.StaysWithoutGuest).Should().Be((1, 1, 0));
    }

    [Fact]
    public async Task F19_KhachSanChuaCoGiaoDich_MocBang0_LatTrangVanChay()
    {
        _rig.Base.Execute("DELETE FROM \"Transaction\" WHERE HotelId = 1");
        var req = _rig.Request();
        var first = await req.Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today });
        first.Status.Should().BeTrue(first.Message);
        first.Data!.Header.ReadMark.Should().Be(0);
        var page = await req.Service.GetOrderRows(new GuestReportOrderRowsQuery { ReservationIds = [_rig.R2], ReadMark = 0 });
        page.Status.Should().BeTrue(page.Message);
        page.Data!.Single().Total.Should().Be(0m);
        (await req.Service.GetOrderRows(new GuestReportOrderRowsQuery { ReservationIds = [_rig.R2], ReadMark = -1 })).Message.Should().Be(GuestReportRules.MsgParamInvalid);
    }

    [Fact]
    public async Task F19_TenKhachDaiDien_ChiTraChoDongCuaTrang_XuatVanTraDu()
    {
        _rig.Base.Execute($"UPDATE \"Reservation\" SET OrdererFullName = '' WHERE Id IN ({_rig.R1}, {_rig.R2})");
        var req = _rig.Request();
        var empty = await req.Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, PageIndex = 2, PageSize = 20 });
        empty.Status.Should().BeTrue(empty.Message);
        (empty.Data!.Rows.Count, empty.Data.Total!.Count).Should().Be((0, 2));
        _rig.DirectoryQueries.Should().NotContain(q => q.Columns.Contains("FullName"), "hàng Tổng không cần tên ⇒ không đọc VW-09 FullName cho đơn ngoài trang");

        var page = await req.Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, PageSize = 20 });
        page.Data!.Rows[0].GuestName.Should().Be("Nguyễn Văn A");   // khách đại diện của phòng-đơn đầu tiên (S1)
        _rig.DirectoryQueries.Should().Contain(q => q.Columns.Contains("FullName"));

        _rig.DirectoryQueries.Clear();
        (await req.Service.Export(new GuestReportOutputCommand { Report = App.Modules.PMS.Domain.EGuestReportKind.Orders, FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today })).Status.Should().BeTrue();
        req.Exported.OfType<App.Modules.PMS.Application.DTO.GuestReportOrderRowDTO>().First().GuestName.Should().Be("Nguyễn Văn A");
    }

    [Fact]
    public async Task F19_LatTrangLechBalance_BaoLoi_KhongDoiMocNgam()
    {
        var req = _rig.Request();
        var first = await req.Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today });
        _rig.BillCalls.Clear();
        _rig.SkewBalances = 1;
        var page = await req.Service.GetOrderRows(new GuestReportOrderRowsQuery { ReservationIds = [_rig.R1], ReadMark = first.Data!.Header.ReadMark });
        (page.Status, page.Message).Should().Be((false, GuestReportRules.MsgReportFailed));
        _rig.BillCalls.Should().HaveCount(1, "lật trang KHÔNG chạy lại với mốc mới");
    }

    [Fact]
    public async Task TranQuet_KyKhongChuaD_VuotTran_DemTruocKhiDoc()
    {
        var req = _rig.Request();
        req.Service.ScanLimitTransactions = 3;
        var r = await req.Service.GetGuestPayments(new GuestReportPaymentQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today.AddDays(-1) });
        (r.Status, r.Message).Should().Be((false, GuestReportRules.MsgRangeTooHeavy));
    }

    // ───────────── Trần quét cứng + kiểm tham số + IDOR ─────────────

    [Fact]
    public async Task TranQuet_VuotTran_RangeTooHeavy_DungTranVanChay()
    {
        var req = _rig.Request();
        req.Service.ScanLimitStays = 6;
        var heavy = await req.Service.GetCancelNoShow(new GuestReportCancelQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today });
        (heavy.Status, heavy.Message).Should().Be((false, GuestReportRules.MsgRangeTooHeavy));
        heavy.Data.Should().BeNull();
        req.Service.ScanLimitStays = 7;
        (await req.Service.GetCancelNoShow(new GuestReportCancelQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today })).Status.Should().BeTrue();

        req.Service.ScanLimitGuests = 2;
        (await req.Service.GetGuestsByNationality(Range())).Message.Should().Be(GuestReportRules.MsgRangeTooHeavy);
        req.Service.ScanLimitTransactions = 3;
        (await req.Service.GetGuestPayments(new GuestReportPaymentQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today })).Message.Should().Be(GuestReportRules.MsgRangeTooHeavy);
    }

    [Fact]
    public async Task KiemThamSo_ThuTuLoi_ViewModeCoTrang()
    {
        var s = _rig.Request().Service;
        (await s.GetGuestsByNationality(new GuestReportRangeQuery { ToDate = GuestReportRig.Today })).Message.Should().Be(GuestReportRules.MsgDateRequired);
        (await s.GetGuestsByNationality(new GuestReportRangeQuery { FromDate = GuestReportRig.Today, ToDate = GuestReportRig.From })).Message.Should().Be(GuestReportRules.MsgDateOrder);
        (await s.GetGuestsByNationality(new GuestReportRangeQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today.AddDays(1) })).Message.Should().Be("Đến ngày không được lớn hơn ngày hệ thống 21/11/2026");
        (await s.GetGuestsByNationality(new GuestReportRangeQuery { FromDate = GuestReportRig.Today.AddDays(-366), ToDate = GuestReportRig.Today })).Message.Should().Be(GuestReportRules.MsgRangeTooLong);
        (await s.GetGuestsByNationality(Range(2))).Message.Should().Be(GuestReportRules.MsgParamInvalid);
        (await s.GetStayLength(new GuestReportStayQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, PageSize = 30 })).Message.Should().Be(GuestReportRules.MsgParamInvalid);
        (await s.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today, BasisMode = 3 })).Message.Should().Be(GuestReportRules.MsgParamInvalid);
    }

    [Fact]
    public async Task Idor_KhachSan2_ChiThayDuLieuCuaMinh_KhachSan1_KhongThayKhachSan2()
    {
        var other = _rig.Request(GuestReportRig.Dept2);
        var usage = await other.Service.GetServiceUsage(new GuestReportServiceUsageQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today });
        (usage.Data!.TotalRows, usage.Data.Total!.Total).Should().Be((1, 999_999m));
        var orders = await other.Service.GetOrders(new GuestReportOrderQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today });
        orders.Data!.OrderIds.Should().Equal(_rig.ROther);
        var guests = await other.Service.GetGuestsByNationality(Range());
        _rig.DirectoryQueries.Should().OnlyContain(q => q.HotelId == 2);   // VW-09 luôn mang HotelId của ngữ cảnh
        guests.Data!.Summary.TotalGuests.Should().Be(0);

        var mine = await _rig.Request().Service.GetServiceUsage(new GuestReportServiceUsageQuery { FromDate = GuestReportRig.From, ToDate = GuestReportRig.Today });
        mine.Data!.Rows.Should().NotContain(x => x.Total == 999_999m);
    }
}
