using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.OperationsReport;

/// <summary>
/// Test HÀNH VI của sáu báo cáo trên bộ dữ liệu gieo (A-128 mục 5; số kỳ vọng tính tay từ <see cref="OperationsReportRig"/>): Guest Ledger / Tiền cọc / City Ledger (VW-22, VW-20 thật), khách đến và đi,
/// báo cáo nhanh cuối ngày, tồn kho, Dashboard, kiểm soát nội bộ; IDOR khách sạn khác (A-10); bộ lọc sai.
/// </summary>
public sealed class OperationsReportReportsTests : IDisposable
{
    private readonly OperationsReportRig _rig = new();
    private static readonly DateTime Today = OperationsReportRig.Today;
    private static readonly DateTime Yesterday = OperationsReportRig.Yesterday;

    public void Dispose() => _rig.Dispose();

    // ── F-15-05 Guest Ledger ──

    [Fact]
    public async Task GuestLedger_MoiBillConDu_DonCheckin_KhongBuTru_SapTriTuyetDoi()
    {
        var result = await _rig.Request().Service.GetGuestLedger(new OperationsReportGuestLedgerQuery { PageSize = 50 });

        result.Status.Should().BeTrue(result.Message);
        var rows = result.Data.Rows;
        rows.Select(x => (x.FolioName, x.Page, x.Debit, x.Credit)).Should().Equal(("101", 1, 700_000m, 0m), ("101", 2, 0m, 200_000m), ("Sổ quỹ chung", 1, 50_000m, 0m));
        rows.Should().OnlyContain(x => x.BookingReference == "BK-1", "R2 bill bằng 0 không có dòng; trang 100 không có ở VW-22; đơn Booked / Checkout không vào Guest Ledger");
        rows[0].Guests.Should().Be("Nguyễn Văn An, Trần Thị Bình");
        rows[0].PartnerName.Should().Be("Công ty ABC");
        rows[0].CheckInTime.Should().Be(new DateTime(2026, 11, 19, 14, 0, 0));
        result.Data.Total!.BillCount.Should().Be(3);
        result.Data.Total.Debit.Should().Be(750_000m);
        result.Data.Total.Credit.Should().Be(200_000m, "hàng Tổng KHÔNG bù trừ Dư nợ và Dư có (R-15-05-18)");
        _rig.BillCalls.Should().Equal([3], "VW-22 MỘT lần cho lô 3 đơn Checkin (R-15-05-14)");
        _rig.DirectoryQueries.Should().OnlyContain(q => q.Reader == ECustomerReader.Mod15 && q.Columns.SequenceEqual(new[] { "FullName" }), "VW-09 chỉ xin họ tên (R-15-05-20)");
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    public async Task GuestLedger_LoaiSoDu_LocDau(int kind, int expected)
    {
        var result = await _rig.Request().Service.GetGuestLedger(new OperationsReportGuestLedgerQuery { BalanceKind = kind, PageSize = 20 });
        result.Data.Rows.Should().HaveCount(expected);
        (kind == 1 ? result.Data.Rows.All(x => x.Debit > 0) : result.Data.Rows.All(x => x.Credit > 0)).Should().BeTrue();
    }

    [Fact]
    public async Task GuestLedger_TimKiem_KhongPhanBietDau_VaTuKhoaNgan()
    {
        var byGuest = await _rig.Request().Service.GetGuestLedger(new OperationsReportGuestLedgerQuery { Keyword = "BINH", PageSize = 20 });
        byGuest.Data.Rows.Should().HaveCount(3, "«BINH» khớp «Trần Thị Bình» không phân biệt hoa thường và dấu");
        var byRoom = await _rig.Request().Service.GetGuestLedger(new OperationsReportGuestLedgerQuery { Keyword = "101", PageSize = 20 });
        byRoom.Data.Rows.Should().HaveCount(2);
        var shortKey = await _rig.Request().Service.GetGuestLedger(new OperationsReportGuestLedgerQuery { Keyword = " a ", PageSize = 20 });
        shortKey.Status.Should().BeFalse();
        shortKey.Message.Should().Be("Từ khoá tối thiểu 2 ký tự");
    }

    [Fact]
    public async Task GuestLedger_ThamSoNgoaiMien_BiTuChoi()
    {
        (await _rig.Request().Service.GetGuestLedger(new OperationsReportGuestLedgerQuery { BalanceKind = 3, PageSize = 20 })).Message.Should().Be("Tham số không hợp lệ");
        (await _rig.Request().Service.GetGuestLedger(new OperationsReportGuestLedgerQuery { PageSize = 30 })).Message.Should().Be("Tham số không hợp lệ");
    }

    // ── F-15-05 Tiền cọc nhận trước ──

    [Fact]
    public async Task TienCoc_DonBooked_CoBillAm_CocVaDuNoTachRieng()
    {
        var result = await _rig.Request().Service.GetDeposits(new OperationsReportDepositQuery { PageSize = 20 });

        result.Status.Should().BeTrue(result.Message);
        var row = result.Data.Rows.Should().ContainSingle("R7 chỉ có bill dương ⇒ không dòng (R-15-05-24)").Subject;
        row.BookingReference.Should().Be("BK-3");
        row.Deposit.Should().Be(1_000_000m);
        row.UnpaidDebit.Should().Be(100_000m, "bill dương của phòng-đơn chưa đến KHÔNG bù trừ cọc (R-15-05-23)");
        row.DepositBillCount.Should().Be(1);
        row.RoomCount.Should().Be(3);
        row.EarliestCheckIn.Should().Be(Today);
        result.Data.Total!.ReservationCount.Should().Be(1);
        result.Data.Notes.Should().ContainSingle(x => x.StartsWith("Thẻ chỉ liệt kê đơn chưa Check-in có tiền cọc", StringComparison.Ordinal));

        var detail = await _rig.Request().Service.GetDepositDetail(new OperationsReportReservationQuery { ReservationId = _rig.R3 });
        detail.Data.Should().ContainSingle(x => x.FolioName == "101" && x.Page == 1 && x.Deposit == 1_000_000m);
        (await _rig.Request().Service.GetDepositDetail(new OperationsReportReservationQuery { ReservationId = _rig.R1 })).Message.Should().Be("Không tìm thấy dữ liệu.", "đơn Checkin không phải đơn của thẻ cọc");
    }

    // ── F-15-05 City Ledger ──

    [Fact]
    public async Task CityLedger_SoVw20_BonTheTuoiNo_DuChuaPhanBo_PhepKiem()
    {
        var result = await _rig.Request().Service.GetCityLedger(new OperationsReportCityLedgerQuery { PageSize = 20 });

        result.Status.Should().BeTrue(result.Message);
        var row = result.Data.Rows.Should().ContainSingle().Subject;
        row.PartnerName.Should().Be("Công ty ABC");
        row.PartnerGroupName.Should().Be("Công ty");
        row.Debt.Should().Be(700_000m, "1.000.000 Receivable − 300.000 phiếu thu");
        row.Age0To30.Should().Be(400_000m);
        row.Age61To90.Should().Be(350_000m, "600.000 − 250.000 đã phân bổ, tuổi 81 ngày");
        row.Unallocated.Should().Be(50_000m);
        (row.Age0To30 + row.Age31To60 + row.Age61To90 + row.AgeOver90 - row.Unallocated).Should().Be(row.Debt, "R-15-05-33");
        row.ReservationCount.Should().Be(1);
        row.TransactionCount.Should().Be(2);
        row.OldestDate.Should().Be(new DateTime(2026, 9, 1));
        row.LatestDate.Should().Be(new DateTime(2026, 11, 11));

        var detail = await _rig.Request().Service.GetCityLedgerDetail(new OperationsReportCityLedgerDetailQuery { PartnerId = _rig.PartnerCty, PageSize = 20 });
        detail.Data.Should().ContainSingle(x => x.BookingReference == "BK-4" && x.TransactionCount == 2 && x.Outstanding == 750_000m && x.OldestDate == new DateTime(2026, 9, 1));
    }

    [Fact]
    public async Task CityLedger_DenNgayQuaKhu_VaSauD_TinhNhuD()
    {
        var past = await _rig.Request().Service.GetCityLedger(new OperationsReportCityLedgerQuery { AsOfDate = new DateTime(2026, 11, 10), PageSize = 20 });
        var row = past.Data.Rows.Should().ContainSingle().Subject;
        row.Debt.Should().Be(600_000m, "giao dịch 11/11 và phiếu 15/11 sau Đến ngày không tính");
        row.Age61To90.Should().Be(600_000m);
        row.Unallocated.Should().Be(0m);

        var future = await _rig.Request().Service.GetCityLedger(new OperationsReportCityLedgerQuery { AsOfDate = new DateTime(2026, 12, 31), PageSize = 20 });
        future.Data.Rows.Single().Debt.Should().Be(700_000m);
        future.Data.Notes.Should().ContainSingle(x => x.Contains("được tính là ngày hệ thống 21/11/2026", StringComparison.Ordinal));
    }

    // ── F-15-06 Khách đến và đi ──

    [Fact]
    public async Task KhachDen_TongHopKhongTheoTrangThai_MacDinhAnHuy_BuongPhong()
    {
        var result = await _rig.Request().Service.GetArrivalDeparture(new OperationsReportArrivalQuery { PageSize = 20 });

        result.Status.Should().BeTrue(result.Message);
        var data = result.Data;
        (data.Summary.Expected, data.Summary.Done, data.Summary.Pending, data.Summary.NoShow).Should().Be((4, 1, 2, 1));
        data.Rows.Select(x => x.ReservationRoomId).Should().Equal(_rig.S8, _rig.S3, data.Rows[2].ReservationRoomId, _rig.S9);
        data.Rows.Should().NotContain(x => x.StatusLabel == "Đã huỷ", "Cancel mặc định ẩn (R-15-06-10)");
        var s3 = data.Rows.Single(x => x.ReservationRoomId == _rig.S3);
        s3.Housekeeping.Should().Be("Chờ khách cũ trả", "phòng 101 còn phòng-đơn Checkin S1 (R-15-06-19)");
        s3.ExpectedGuests.Should().Be(2);
        s3.Guests.Should().Be("-");
        s3.Highlight.Should().BeTrue();
        data.Rows.Single(x => x.ReservationRoomId == _rig.S9).Housekeeping.Should().Be("Bẩn");
        var s8 = data.Rows.Single(x => x.ReservationRoomId == _rig.S8);
        (s8.RoomCode, s8.Guests, s8.GuestCount, s8.StatusLabel, s8.Housekeeping).Should().Be(("Chưa xếp", "Đỗ Em", 1, "Đã nhận phòng", (string?)null));
        data.ShowHousekeeping.Should().BeTrue();

        var withCancel = await _rig.Request().Service.GetArrivalDeparture(new OperationsReportArrivalQuery { Statuses = [0, 1, 2, 3, 4], PageSize = 20 });
        withCancel.Data.Rows.Should().HaveCount(5);
        withCancel.Data.Summary.Expected.Should().Be(4, "Cancel không vào Dự kiến");
    }

    [Fact]
    public async Task KhachDi_HaiNhanh_SoDuFolio_BillKhac0()
    {
        var result = await _rig.Request().Service.GetArrivalDeparture(new OperationsReportArrivalQuery { Tab = 1, PageSize = 20 });

        result.Status.Should().BeTrue(result.Message);
        (result.Data.Summary.Expected, result.Data.Summary.Done, result.Data.Summary.Pending).Should().Be((2, 1, 1));
        result.Data.Rows.Select(x => (x.ReservationRoomId, x.StatusLabel)).Should().Equal((_rig.S5, "Đã trả phòng"), (_rig.S2, "Chờ trả phòng"));
        var s2 = result.Data.Rows[1];
        (s2.FolioBalance, s2.NonZeroBills, s2.Highlight).Should().Be(((decimal?)150_000m, (int?)0, true));
        result.Data.Rows[0].NonZeroBills.Should().Be(1, "bill S5 còn 420.000");
        result.Data.Rows.Should().OnlyContain(x => x.Housekeeping == null);
        (await _rig.Request().Service.GetArrivalDeparture(new OperationsReportArrivalQuery { Tab = 1, Statuses = [1], PageSize = 20 })).Message.Should().Be("Tham số không hợp lệ", "Booked ngoài miền thẻ Khách đi");
    }

    [Fact]
    public async Task KhachDen_GomTheoDon_VaHopPhongDon_VaTuKhoa()
    {
        var grouped = await _rig.Request().Service.GetArrivalDeparture(new OperationsReportArrivalQuery { GroupByReservation = true, PageSize = 20 });
        grouped.Data.Groups.Select(x => (x.BookingReference, x.RoomCount)).Should().Equal(("BK-6", 1), ("BK-3", 2), ("BK-5", 1));
        grouped.Data.Groups[1].StatusSummary.Should().Be("Chưa đến 2");
        grouped.Data.TotalRows.Should().Be(3);

        var rooms = await _rig.Request().Service.GetArrivalDepartureRooms(new OperationsReportArrivalRoomsQuery { ReservationId = _rig.R3, GroupByReservation = true, PageSize = 20 });
        rooms.Data.Select(x => x.ReservationRoomId).Should().Equal(_rig.S3, _rig.S9);

        var byGuest = await _rig.Request().Service.GetArrivalDeparture(new OperationsReportArrivalQuery { Keyword = "do em", PageSize = 20 });
        byGuest.Data.Rows.Should().ContainSingle(x => x.ReservationRoomId == _rig.S8);
        byGuest.Data.Summary.Expected.Should().Be(1, "khối tổng hợp theo Tìm kiếm (R-15-06-22)");
    }

    [Fact]
    public async Task KhachDen_TuKhoaQuaRong_TuChoi()
    {
        var id = (int)_rig.Base.Count("SELECT Id FROM \"Reservation\" WHERE BookingReference = 'BK-7'");
        _rig.Clone("Reservation", id, 101, ("BookingReference", "'ZZ-' || i"));
        var result = await _rig.Request().Service.GetArrivalDeparture(new OperationsReportArrivalQuery { Keyword = "zz", PageSize = 20 });
        result.Status.Should().BeFalse();
        result.Message.Should().Be("Từ khoá quá rộng, hãy gõ thêm");
    }

    // ── F-15-07 Báo cáo nhanh cuối ngày ──

    [Fact]
    public async Task BaoCaoNhanh_NgayDaChot_MacDinhNgayTruocD()
    {
        var result = await _rig.Request().Service.GetDailyFlash(new OperationsReportDayQuery());

        result.Status.Should().BeTrue(result.Message);
        var d = result.Data;
        d.Date.Should().Be(Yesterday, "D − 1 có dòng Close (R-15-07-6)");
        d.DataState.Should().Be(EOperationsDataState.Closed);
        (d.Available, d.Sold, d.OccupancyPercent).Should().Be((4, 3, (decimal?)75.0m));
        (d.RoomRevenue, d.Adr, d.Revpar).Should().Be(((decimal?)1_000_000m, (decimal?)333_333m, (decimal?)250_000m));
        (d.TotalRevenue, d.RoomPart, d.HourPart, d.OtherPart).Should().Be((1_440_000m, 1_000_000m, 200_000m, 240_000m));
        (d.NetAmount, d.Tax, d.Mismatch).Should().Be((1_435_000m, 4_999m, 1m));
        d.Warnings.Should().ContainSingle(x => x.Contains("lệch Tổng doanh thu 1 đồng", StringComparison.Ordinal));
        (d.Arrivals, d.Departures, d.ArrivalGuests, d.DepartureGuests).Should().Be((1, 0, 1, 0));
        d.TopServices.Select(x => (x.Code, x.Total)).Should().Equal(("GIATLA", 120_000m), ("NUOC", 50_000m));
    }

    [Fact]
    public async Task BaoCaoNhanh_TrangThaiSoLieu_VaNgaySauD()
    {
        var noSnapshot = await _rig.Request().Service.GetDailyFlash(new OperationsReportDayQuery { Date = Yesterday.AddDays(-1) });
        (noSnapshot.Data.DataState, noSnapshot.Data.StateNote).Should().Be((EOperationsDataState.NoSnapshot, "Ngày này đã đóng trước khi có số chốt, số liệu tính theo cấu hình hiện có."));
        var noClose = await _rig.Request().Service.GetDailyFlash(new OperationsReportDayQuery { Date = new DateTime(2026, 11, 18) });
        noClose.Data.StateNote.Should().Be("Ngày này không có dòng đóng ngày, số liệu tính theo cấu hình hiện có.");
        var today = await _rig.Request().Service.GetDailyFlash(new OperationsReportDayQuery { Date = Today });
        (today.Data.DataState, today.Data.Available, today.Data.Sold, today.Data.Arrivals, today.Data.Departures, today.Data.DepartureGuests).Should().Be((EOperationsDataState.Provisional, 3, 2, 1, 1, 1));
        var after = await _rig.Request().Service.GetDailyFlash(new OperationsReportDayQuery { Date = Today.AddDays(1) });
        after.Message.Should().Be("Ngày không được lớn hơn ngày hệ thống 21/11/2026");
    }

    // ── F-15-09 Tồn kho ──

    [Fact]
    public async Task TonKho_MoiKho_CongThucTon_TapSanPham_CanhBao()
    {
        var result = await _rig.Request().Service.GetStock(new OperationsReportStockQuery { FromDate = new DateTime(2026, 11, 1), ToDate = Today, PageSize = 20 });

        result.Status.Should().BeTrue(result.Message);
        var rows = result.Data.Rows;
        rows.Select(x => x.ProductCode).Should().Equal("BIA", "NUOC", "OLD");
        rows.Select(x => (x.Opening, x.Import, x.Export, x.Adjustment, x.Closing)).Should().Equal((100m, 20m, 30m, -5m, 85m), (0m, 60m, 2m, 3m, 61m), (5m, 0m, 0m, 0m, 5m));
        rows.Select(x => x.LevelLabel).Should().Equal(null, "Vượt tối đa", "Đã tắt theo dõi");
        rows[0].UnitName.Should().Be("Chai");
        result.Data.Total.Should().BeNull("không hàng Tổng (R-15-09-19)");

        var warning = await _rig.Request().Service.GetStock(new OperationsReportStockQuery { FromDate = new DateTime(2026, 11, 1), ToDate = Today, OnlyWarning = true, PageSize = 20 });
        warning.Data.Rows.Select(x => x.ProductCode).Should().Equal("NUOC", "OLD");
        var keyword = await _rig.Request().Service.GetStock(new OperationsReportStockQuery { FromDate = new DateTime(2026, 11, 1), ToDate = Today, Keyword = "bia", PageSize = 20 });
        keyword.Data.Rows.Should().ContainSingle(x => x.ProductCode == "BIA");
    }

    [Fact]
    public async Task TonKho_TheoKho_ChiCapCoDong_VaHopBienDong()
    {
        var result = await _rig.Request().Service.GetStock(new OperationsReportStockQuery { FromDate = new DateTime(2026, 11, 1), ToDate = Today, WarehouseIds = [_rig.Warehouse1, _rig.Warehouse2], PageSize = 20 });
        result.Data.Rows.Select(x => (x.ProductCode, x.WarehouseName, x.Closing)).Should().Equal(
            ("BIA", "Kho chính", 65m), ("BIA", "Kho quầy", 20m), ("NUOC", "Kho chính", 58m), ("NUOC", "Kho quầy", 3m), ("OLD", "Kho chính", 5m));
        result.Data.Notes.Should().ContainSingle("Ngưỡng tồn tối thiểu và tối đa là của sản phẩm, không theo kho.");

        var detail = await _rig.Request().Service.GetStockMovements(new OperationsReportStockMovementQuery { ProductId = _rig.ProductNuoc, FromDate = new DateTime(2026, 11, 1), ToDate = Today, PageSize = 20 });
        detail.Data.Select(x => (x.TypeLabel, x.Quantity)).Should().Equal(("Nhập", 60m), ("Điều chỉnh", 3m), ("Xuất", 2m));
        detail.Data[2].TransactionId.Should().Be(_rig.SaleTransaction, "Giao dịch liên kết qua dòng chi tiết bán hàng (R-15-09-22)");
        detail.Data[0].TransactionId.Should().BeNull();
    }

    [Fact]
    public async Task TonKho_KiemKhoangNgay()
    {
        (await _rig.Request().Service.GetStock(new OperationsReportStockQuery { ToDate = Today, PageSize = 20 })).Message.Should().Be("Hãy chọn Từ ngày và Đến ngày");
        (await _rig.Request().Service.GetStock(new OperationsReportStockQuery { FromDate = Today, ToDate = Today.AddDays(-1), PageSize = 20 })).Message.Should().Be("Từ ngày phải nhỏ hơn hoặc bằng Đến ngày");
        (await _rig.Request().Service.GetStock(new OperationsReportStockQuery { FromDate = Today, ToDate = Today.AddDays(1), PageSize = 20 })).Message.Should().Be("Tồn kho chỉ tính tới ngày hệ thống.");
        (await _rig.Request().Service.GetStock(new OperationsReportStockQuery { FromDate = Today.AddDays(-366), ToDate = Today, PageSize = 20 })).Message.Should().Be("Khoảng ngày tối đa là 366 ngày");
    }

    // ── F-15-10 Dashboard ──

    [Fact]
    public async Task Dashboard_NgayDaChot_LuyKeThang_TongChiaTong()
    {
        var result = await _rig.Request().Service.GetDashboard(new OperationsReportDayQuery { Date = Yesterday }, revenueAllowed: true);

        result.Status.Should().BeTrue(result.Message);
        var d = result.Data;
        (d.DataState, d.OccupancyPercent, d.Adr, d.Revpar).Should().Be((EOperationsDataState.Closed, (decimal?)75.0m, (decimal?)333_333m, (decimal?)250_000m));
        d.MonthOccupancyPercent.Should().Be(9.8m, "6 phòng-đêm bán ÷ 61 phòng-đêm khả dụng (19 đêm × 3 + số chốt 4)");
        d.MonthAdr.Should().Be(250_000m, "1.500.000 ÷ 6");
        d.MonthRevpar.Should().Be(24_590m, "1.500.000 ÷ 61");
        (d.RoomRevenueMissing, d.MonthUntilPrevious).Should().Be((false, false));
        (d.OverdueTotal, d.OverdueVietnam, d.OverdueForeign, d.OverdueNoGuest).Should().Be((4, 2, 1, 1));
        d.TomorrowRows.Should().HaveCount(2);
        d.TomorrowRows.Should().OnlyContain(x => x.FreeRooms == Math.Max(0, x.TotalRooms - x.HeldRooms) && x.Overbooked == Math.Max(0, x.HeldRooms - x.TotalRooms));
        d.TomorrowFree.Should().Be(d.TomorrowRows.Sum(x => x.FreeRooms));
        d.TomorrowRows.Single(x => x.RoomTypeId == _rig.TypeA).TotalRooms.Should().Be(2);
    }

    [Fact]
    public async Task Dashboard_NgayD_ChuaGhiTienPhong_LuyKeToiNgayTruoc()
    {
        var result = await _rig.Request().Service.GetDashboard(new OperationsReportDayQuery(), revenueAllowed: true);

        var d = result.Data;
        d.Date.Should().Be(Today);
        (d.DataState, d.Sold, d.RoomRevenueMissing, d.MonthUntilPrevious).Should().Be((EOperationsDataState.Provisional, 2, true, true));
        d.Adr.Should().BeNull();
        d.Revpar.Should().BeNull();
        d.MonthAdr.Should().Be(250_000m, "lũy kế loại đêm D khỏi mẫu số (R-15-10-11)");
        d.MonthOccupancyPercent.Should().Be(12.5m, "công suất không đổi: 8 ÷ 64");
    }

    // ── F-15-12 Kiểm soát nội bộ ──

    [Fact]
    public async Task KiemSoatNoiBo_TheoNguoi_DenBu_DieuChinh_TyLe()
    {
        var result = await _rig.Request().Service.GetInternalControl(new OperationsReportInternalControlQuery { FromDate = new DateTime(2026, 10, 1), ToDate = new DateTime(2026, 10, 31), PageSize = 20 });

        result.Status.Should().BeTrue(result.Message);
        var rows = result.Data.Rows;
        rows.Select(x => (x.UserId, x.CompensationCount, x.CompensationTotal, x.AdjustmentCount, x.AdjustmentTotal, x.Deduction, x.Percent)).Should().Equal(
            (7, 1, 150_000m, 1, 50_000m, 200_000m, 19.4m),
            (8, 0, 0m, 2, -60_000m, -60_000m, -5.8m));
        rows[0].CompensationNet.Should().Be(136_364m);
        rows.Should().OnlyContain(x => x.RoomRevenue == 1_030_000m, "Doanh thu phòng tháng 10 = 1.000.000 + 80.000 − 50.000 (cặp huỷ, thuê giờ không vào)");
        var total = result.Data.Total;
        (total.CompensationCount, total.AdjustmentCount, total.Deduction, total.Percent).Should().Be((1, 3, 140_000m, (decimal?)13.6m));
        result.Data.Notes.Should().ContainSingle();
    }

    [Fact]
    public async Task KiemSoatNoiBo_TheoThang_VaDieuChinhKiemKe_TheoTuan()
    {
        var byMonth = await _rig.Request().Service.GetInternalControl(new OperationsReportInternalControlQuery { FromDate = new DateTime(2026, 10, 1), ToDate = new DateTime(2026, 10, 31), ViewMode = 1, PageSize = 20 });
        byMonth.Data.Rows.Should().ContainSingle(x => x.Label == "10/2026" && x.Deduction == 140_000m && x.Percent == 13.6m);

        var nov = await _rig.Request().Service.GetInternalControl(new OperationsReportInternalControlQuery { FromDate = new DateTime(2026, 11, 1), ToDate = Today, PageSize = 20 });
        nov.Data.StockRows.Select(x => (x.WeekStart, x.Label, x.ResolvedUserName, x.DecreaseCount, x.DecreaseValue, x.IncreaseCount, x.IncreaseValue)).Should().Equal(
            (new DateTime(2026, 11, 16), "-", "-", 0, 0m, 1, 0m),
            (new DateTime(2026, 11, 9), "7", "8", 1, 100_000m, 0, 0m));
        (nov.Data.StockTotal.DecreaseValue, nov.Data.StockTotal.IncreaseCount).Should().Be((100_000m, 1));
        (await _rig.Request().Service.GetInternalControl(new OperationsReportInternalControlQuery { FromDate = Today, ToDate = Today, ViewMode = 3, PageSize = 20 })).Message.Should().Be("Tham số không hợp lệ");
    }

    // ── IDOR khách sạn khác (A-10) ──

    [Fact]
    public async Task KhachSanKhac_KhongThayVaNotFound()
    {
        var other = _rig.Request(OperationsReportRig.Dept2).Service;
        var ledger = await other.GetGuestLedger(new OperationsReportGuestLedgerQuery { PageSize = 20 });
        ledger.Data.Rows.Should().ContainSingle(x => x.BookingReference == "BK-9" && x.Debit == 999_999m);
        (await other.GetDepositDetail(new OperationsReportReservationQuery { ReservationId = _rig.R3 })).Message.Should().Be("Không tìm thấy dữ liệu.");
        (await other.GetCityLedgerDetail(new OperationsReportCityLedgerDetailQuery { PartnerId = _rig.PartnerCty, PageSize = 20 })).Message.Should().Be("Không tìm thấy dữ liệu.");
        (await other.GetStock(new OperationsReportStockQuery { FromDate = Today, ToDate = Today, WarehouseIds = [_rig.Warehouse1], PageSize = 20 })).Message.Should().Be("Không tìm thấy dữ liệu.");
        (await other.GetStockMovements(new OperationsReportStockMovementQuery { ProductId = _rig.ProductBia, FromDate = Today, ToDate = Today, PageSize = 20 })).Message.Should().Be("Không tìm thấy dữ liệu.");
        var stock = await other.GetStock(new OperationsReportStockQuery { FromDate = new DateTime(2026, 11, 1), ToDate = Today, PageSize = 20 });
        stock.Data.Rows.Should().ContainSingle(x => x.Closing == 777m);
        var flash = await other.GetDailyFlash(new OperationsReportDayQuery { Date = Yesterday });
        flash.Data.TotalRevenue.Should().Be(999_999m);
    }

    // ── Review #47 (fix): trần đọc (A-131 mục 2), Nature ở CSDL, trả sớm, Từ ngày, ô Đối tác, log máy chủ ──

    [Fact]
    public async Task TranGiaoDich_DemTruoc_VuotTran_KyQuaDai()
    {
        foreach (var call in new Func<OperationsReportService, Task<string?>>[]
        {
            async s => (await s.GetDailyFlash(new OperationsReportDayQuery { Date = Yesterday })).Message,
            async s => (await s.GetDashboard(new OperationsReportDayQuery { Date = Yesterday }, true)).Message,
            async s => (await s.GetInternalControl(new OperationsReportInternalControlQuery { FromDate = new DateTime(2026, 10, 1), ToDate = Today, PageSize = 20 })).Message,
        })
        {
            var request = _rig.Request();
            request.Service.ScanLimitTransactions = 1;
            (await call(request.Service)).Should().Be(OperationsReportRules.MsgRangeTooHeavy, "đếm ở CSDL TRƯỚC khi đọc, vượt ⇒ RANGE_TOO_HEAVY (A-131 mục 2)");
        }

        _rig.SeedTx(1, _rig.R1, _rig.SvcMinibar, 10_000m, Today, null);
        _rig.SeedTx(1, _rig.R1, _rig.SvcMinibar, 20_000m, Today, null);
        var onlyD = _rig.Request();
        onlyD.Service.ScanLimitTransactions = 1;
        (await onlyD.Service.GetDailyFlash(new OperationsReportDayQuery { Date = Today })).Message.Should().Be(OperationsReportRules.MsgRangeTooHeavy, "phần ngày D (đọc lặp) cũng đếm trước");

        var ok = _rig.Request();
        ok.Service.ScanLimitTransactions = 1_000;
        (await ok.Service.GetDailyFlash(new OperationsReportDayQuery { Date = Yesterday })).Status.Should().BeTrue();
    }

    [Fact]
    public async Task TranBienDongKho_DemTruoc_VuotTran_KyQuaDai()
    {
        var request = _rig.Request();
        request.Service.ScanLimitMovements = 1;
        (await request.Service.GetStock(new OperationsReportStockQuery { FromDate = new DateTime(2026, 11, 1), ToDate = Today, PageSize = 20 })).Message.Should().Be(OperationsReportRules.MsgRangeTooHeavy);
        request.Service.ScanLimitMovements = 1_000;
        (await request.Service.GetStock(new OperationsReportStockQuery { FromDate = new DateTime(2026, 11, 1), ToDate = Today, PageSize = 20 })).Status.Should().BeTrue();
    }

    [Fact]
    public async Task TuKhoaKhachDen_QuetDonVuotTran_TuKhoaQuaRong()
    {
        var request = _rig.Request();
        request.Service.ScanLimitKeywordReservations = 1;
        (await request.Service.GetArrivalDeparture(new OperationsReportArrivalQuery { Keyword = "do em", PageSize = 20 })).Message.Should().Be("Từ khoá quá rộng, hãy gõ thêm", "đếm đơn trước khi quét (trần 100.000)");
        request.Service.ScanLimitKeywordReservations = 1_000;
        (await request.Service.GetArrivalDeparture(new OperationsReportArrivalQuery { Keyword = "do em", PageSize = 20 })).Data.Rows.Should().ContainSingle(x => x.ReservationRoomId == _rig.S8);
    }

    [Fact]
    public async Task KhachDi_TraSom_TheoStatusDateSystem_KhongTheoNgayTraDuKien()
    {
        var early = _rig.SeedStay(1, _rig.R4, _rig.TypeA, 4, Yesterday.AddHours(14), Today.AddDays(2).AddHours(12), statusDate: Today, actualOut: Today.AddHours(9));
        var leftYesterday = _rig.SeedStay(1, _rig.R4, _rig.TypeA, 4, Yesterday.AddDays(-2).AddHours(14), Today.AddHours(12), statusDate: Yesterday, actualOut: Yesterday.AddHours(9));

        var result = await _rig.Request().Service.GetArrivalDeparture(new OperationsReportArrivalQuery { Tab = 1, PageSize = 20 });

        result.Status.Should().BeTrue(result.Message);
        var ids = result.Data.Rows.Select(x => x.ReservationRoomId).ToList();
        ids.Should().Contain(early, "trả phòng SỚM hôm nay (StatusDateSystem = D, ngày trả dự kiến D+2) là Khách đi của D (R-15-06-11)");
        ids.Should().NotContain(leftYesterday, "đã trả hôm qua dù ngày trả dự kiến = D");
    }

    [Fact]
    public async Task TonKho_BienDongDungNgayTu_KhongVaoTonDauKy()
    {
        var result = await _rig.Request().Service.GetStock(new OperationsReportStockQuery { FromDate = new DateTime(2026, 11, 5), ToDate = Today, PageSize = 20 });

        result.Status.Should().BeTrue(result.Message);
        var bia = result.Data.Rows.Single(x => x.ProductCode == "BIA");
        (bia.Opening, bia.Import, bia.Export, bia.Adjustment, bia.Closing).Should().Be((100m, 20m, 30m, -5m, 85m), "Xuất 30 ngày 05/11 = ngày Từ ⇒ thuộc kỳ; Tồn đầu kỳ = tồn cuối ngày 04/11");
    }

    [Fact]
    public async Task HopBienDongKho_PhanTrangMayChu()
    {
        var page = await _rig.Request().Service.GetStockMovements(new OperationsReportStockMovementQuery { ProductId = _rig.ProductBia, FromDate = new DateTime(2026, 10, 1), ToDate = Today, PageIndex = 2, PageSize = 20 });
        page.Status.Should().BeTrue(page.Message);
        page.Data.Should().BeEmpty();
        page.Total.Should().Be(4, "tổng đếm ở CSDL cho cả kỳ");
        var first = await _rig.Request().Service.GetStockMovements(new OperationsReportStockMovementQuery { ProductId = _rig.ProductBia, FromDate = new DateTime(2026, 10, 1), ToDate = Today, PageSize = 20 });
        first.Data.Should().HaveCount(4);
        first.Data.Select(x => x.Date).Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task ODoiTac_TimVaPhanTrangOMayChu_ChiBonCot()
    {
        var all = await _rig.Request().Service.GetPartners(new OperationsReportPartnerQuery { PageSize = 20 });
        all.Status.Should().BeTrue(all.Message);
        all.Data.Select(x => x.Name).Should().Equal("Công ty ABC", "Khách lẻ");
        all.Total.Should().Be(2, "chỉ đối tác của khách sạn đang chọn");
        var found = await _rig.Request().Service.GetPartners(new OperationsReportPartnerQuery { Keyword = "ABC", PageSize = 20 });
        found.Data.Should().ContainSingle("từ khoá lọc ở máy chủ").Which.Should().Match<App.Modules.PMS.Application.DTO.OperationsReportOptionDTO>(x => x.Id == _rig.PartnerCty && x.Code == "ABC" && x.Status);
        found.Total.Should().Be(1);
        (await _rig.Request().Service.GetPartners(new OperationsReportPartnerQuery { PageIndex = 2, PageSize = 20 })).Data.Should().BeEmpty();
        (await _rig.Request().Service.GetPartners(new OperationsReportPartnerQuery { Keyword = new string('x', 101), PageSize = 20 })).Message.Should().Be("Tham số không hợp lệ");
    }

    [Fact]
    public async Task CityLedger_CoDoiTac_DocMotSo_KhopSoToanKhachSan()
    {
        var all = await _rig.Request().Service.GetCityLedger(new OperationsReportCityLedgerQuery { PageSize = 20 });
        var one = await _rig.Request().Service.GetCityLedger(new OperationsReportCityLedgerQuery { PartnerId = _rig.PartnerCty, PageSize = 20 });
        one.Data.Rows.Should().ContainSingle().Which.Should().BeEquivalentTo(all.Data.Rows.Single(x => x.PartnerId == _rig.PartnerCty));
    }

    [Fact]
    public void LogMayChu_BoLocChiMa_KhongTuKhoa()
    {
        var text = OperationsReportRules.LogFilter(new OperationsReportArrivalQuery { Keyword = "Nguyễn Văn An", Date = Today, Tab = 1, Statuses = [3, 4], PageIndex = 2, PageSize = 20 });
        text.Should().Contain("Keyword=có nhập").And.Contain("Statuses=3,4").And.Contain("Date=2026-11-21").And.Contain("Tab=1").And.NotContain("Nguyễn");
        OperationsReportRules.LogFilter(null).Should().BeEmpty();
        OperationsReportRules.MsgLimit(50_000).Should().Be("Kết quả vượt 50.000 dòng, hãy thu hẹp bộ lọc");
    }

    [Fact]
    public async Task LenhXuat_ThieuBaoCao_TuChoi_VaBatBuoc()
    {
        var property = typeof(OperationsReportOutputCommand).GetProperty(nameof(OperationsReportOutputCommand.Report))!;
        property.PropertyType.Should().Be(typeof(EOperationsReportKind?));
        property.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.RequiredAttribute), false).Should().ContainSingle("client bỏ trường ⇒ 400, không lặng lẽ thành Guest Ledger");
        var request = _rig.Request();
        (await request.Service.Export(new OperationsReportOutputCommand())).Message.Should().Be("Tham số không hợp lệ");
        request.Journal.Should().BeEmpty();
    }
}
