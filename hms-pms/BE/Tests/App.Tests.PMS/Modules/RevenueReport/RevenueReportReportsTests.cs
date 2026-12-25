using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.RevenueReport;

/// <summary>
/// Test HÀNH VI của sáu báo cáo trên bộ dữ liệu gieo (A-124 mục 6; số kỳ vọng tính tay từ <see cref="RevenueReportRig"/>): công suất (nhóm a số chốt / nhóm b VW-02, Tạm tính), ADR, RevPAR, doanh thu theo nhóm
/// (khớp sổ giao dịch, cặp huỷ trang 100 tự triệt tiêu, Lệch 1 đồng), Night Audit (tám khối), nguồn khách (tổng = F-15-04 và = phòng-đêm bán F-15-02 — R-15-13-11), IDOR khách sạn khác (A-10), biên tham số.
/// </summary>
public sealed class RevenueReportReportsTests : IDisposable
{
    private readonly RevenueReportRig _rig = new();
    private static readonly DateTime From = RevenueReportRig.From;
    private static readonly DateTime Today = RevenueReportRig.Today;

    public void Dispose() => _rig.Dispose();

    // ── F-15-01 Công suất ──

    [Fact]
    public async Task CongSuat_TheoNgay_NhomA_SoChot_NhomB_Vw02_TamTinh()
    {
        var result = await _rig.Request().Service.GetOccupancy(new RevenueReportOccupancyQuery { FromDate = From, ToDate = Today, PageSize = 50 });

        result.Status.Should().BeTrue(result.Message);
        var rows = result.Data.Rows;
        rows.Select(x => x.Available).Should().Equal(4, 3, 3, 3);          // 18: số chốt A = 4, B thiếu dòng ⇒ 0 · 19 mở lại / 20 không số chốt / 21 = D ⇒ VW-02 (2 + 1)
        rows.Select(x => x.Sold).Should().Equal(1, 1, 1, 1);               // S1 (18) · S2 (19, 20, 21); nhận = trả, Cancel, thuê giờ, Booked KHÔNG tính
        rows.Select(x => x.Booked).Should().Equal(0, 0, 0, 1);             // S4 Booked đêm 21
        rows.Select(x => x.OccupancyPercent).Should().Equal(25.0m, 33.3m, 33.3m, 33.3m);
        rows.Select(x => x.Provisional).Should().Equal(false, true, false, true);   // 19 đã mở lại chưa đóng lại · 21 = D
        rows[1].Reopened.Should().BeTrue();
        result.Data.Total!.Available.Should().Be(13);
        result.Data.Total.Sold.Should().Be(4);
        result.Data.Total.Unsold.Should().Be(9);
        result.Data.Total.OccupancyPercent.Should().Be(30.8m, "tổng ÷ tổng (4 / 13), KHÔNG trung bình các phần trăm");
        result.Data.HasSystemDay.Should().BeTrue();
        result.Data.HasReopenedDay.Should().BeTrue();
    }

    [Fact]
    public async Task CongSuat_TheoLoaiPhong_VaPhanTrang_HangTongTrenToanKetQua()
    {
        var byType = await _rig.Request().Service.GetOccupancy(new RevenueReportOccupancyQuery { FromDate = From, ToDate = Today, ViewMode = 1, PageSize = 50 });
        byType.Data.Rows.Select(x => (x.RoomTypeId, x.Available, x.Sold)).Should().Equal((_rig.TypeA, 10, 4), (_rig.TypeB, 3, 0));
        byType.Data.Rows[1].OccupancyPercent.Should().Be(0.0m);

        var page2 = await _rig.Request().Service.GetOccupancy(new RevenueReportOccupancyQuery { FromDate = From, ToDate = Today, PageIndex = 1, PageSize = 20, RoomTypeIds = [_rig.TypeB] });
        page2.Data.Total!.Available.Should().Be(3, "loại B: 0 (số chốt thiếu dòng) + 1 + 1 + 1");
        page2.Data.Total.Sold.Should().Be(0);
        page2.Data.Total.OccupancyPercent.Should().Be(0.0m);
    }

    [Fact]
    public async Task CongSuat_ChiTietPhongBan_DungPhongDonCuaNgay()
    {
        var detail = await _rig.Request().Service.GetOccupancyDetail(new RevenueReportOccupancyDetailQuery { Date = From.AddDays(2), PageSize = 20 });

        detail.Status.Should().BeTrue(detail.Message);
        detail.Data.Should().ContainSingle();
        detail.Data[0].BookingReference.Should().Be("BK-2");
        detail.Data[0].RoomCode.Should().Be("101");
        detail.Data[0].OrdererFullName.Should().Be("Người đặt BK-2");
        detail.Total.Should().Be(1, "số dòng = Phòng bán của dòng đã bấm (R-15-01-28)");
    }

    // ── F-15-02 ADR / F-15-03 RevPAR ──

    [Fact]
    public async Task Adr_TheoNgay_DoanhThuPhong_ChiaPhongDemBan_CapHuyTrietTieu()
    {
        var result = await _rig.Request().Service.GetAdr(new RevenueReportRangeQuery { FromDate = From, ToDate = Today, PageSize = 50 });

        result.Status.Should().BeTrue(result.Message);
        var rows = result.Data.Rows;
        rows.Select(x => x.Label).Should().Equal("18/11/2026", "19/11/2026", "20/11/2026", "21/11/2026");
        rows.Select(x => x.RoomRevenue).Should().Equal(627_500m, 577_500m, 677_500m, 577_500m);   // 19: gốc + đảo dấu trang 100 ⇒ 0
        rows.Select(x => x.Adr).Should().Equal(627_500m, 577_500m, 677_500m, 577_500m);
        rows[2].HourRevenue.Should().Be(200_000m, "thuê giờ cột riêng, KHÔNG vào Doanh thu phòng");
        rows[2].Discount.Should().Be(-50_000m, "giảm giá toàn đơn KHÔNG vào Doanh thu phòng");
        var total = result.Data.Total!;
        total.RoomRevenue.Should().Be(2_460_000m);
        total.SoldNights.Should().Be(4);
        total.Adr.Should().Be(615_000m, "tổng ÷ tổng");
        total.RoomDay.Should().Be(2_310_000m);
        total.EarlyIn.Should().Be(100_000m);
        total.LateOut.Should().Be(50_000m);
        result.Data.RoomDayNotConfigured.Should().BeFalse();
        result.Data.Header.ReadMark.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Adr_TheoThang_MotDong_BangHangTong()
    {
        var result = await _rig.Request().Service.GetAdr(new RevenueReportRangeQuery { FromDate = From, ToDate = Today, ViewMode = 1, PageSize = 20 });
        result.Data.Rows.Should().ContainSingle().Which.Label.Should().Be("11/2026");
        result.Data.Rows[0].Adr.Should().Be(615_000m);
    }

    [Fact]
    public async Task Adr_ChuaGanRoomDay_VaKhongCoGiaoDichRoomDay_HienGachVaCanhBao()
    {
        _rig.Base.Execute("DELETE FROM \"HotelServiceBinding\" WHERE HotelId = 1");
        _rig.Base.Execute("UPDATE \"Transaction\" SET BindingCode = NULL WHERE HotelId = 1 AND BindingCode = 'ROOM_DAY'");

        var result = await _rig.Request().Service.GetAdr(new RevenueReportRangeQuery { FromDate = From, ToDate = Today, PageSize = 50 });

        result.Data.RoomDayNotConfigured.Should().BeTrue();
        result.Data.Total!.RoomRevenue.Should().BeNull();
        result.Data.Total.Adr.Should().BeNull();
        result.Data.Total.SoldNights.Should().Be(4, "Phòng-đêm bán vẫn hiện (R-15-02-28)");
    }

    [Fact]
    public async Task Adr_DaGanRoomDay_KhongCanhBao_DuKyKhongCoGiaoDichRoomDay()
    {
        var result = await _rig.Request().Service.GetAdr(new RevenueReportRangeQuery { FromDate = Today, ToDate = Today, PageSize = 20 });
        result.Data.RoomDayNotConfigured.Should().BeFalse();
        _rig.Base.Execute("DELETE FROM \"HotelServiceBinding\" WHERE HotelId = 1");
        var stillHasTx = await _rig.Request().Service.GetAdr(new RevenueReportRangeQuery { FromDate = Today, ToDate = Today, PageSize = 20 });
        stillHasTx.Data.RoomDayNotConfigured.Should().BeFalse("kỳ CÓ giao dịch ROOM_DAY ⇒ tính bình thường dù đã bỏ gán (đủ HAI vế)");
    }

    [Fact]
    public async Task Revpar_DoanhThuPhong_ChiaPhongDemKhaDung_TrucTiep()
    {
        var result = await _rig.Request().Service.GetRevpar(new RevenueReportRangeQuery { FromDate = From, ToDate = Today, PageSize = 50 });

        result.Status.Should().BeTrue(result.Message);
        result.Data.Rows.Select(x => x.AvailableNights).Should().Equal(4, 3, 3, 3);
        result.Data.Rows.Select(x => x.Revpar).Should().Equal(156_875m, 192_500m, 225_833m, 192_500m);
        var total = result.Data.Total!;
        total.AvailableNights.Should().Be(13);
        total.Revpar.Should().Be(189_231m, "2.460.000 ÷ 13 = 189.230,77 làm tròn nửa lên");
        total.OccupancyPercent.Should().Be(30.8m);
        total.Adr.Should().Be(615_000m);
        total.Discount.Should().Be(-50_000m);
    }

    // ── F-15-04 Doanh thu theo nhóm dịch vụ ──

    [Fact]
    public async Task NhomDichVu_TongKhopSoGiaoDich_TyTrong_Lech()
    {
        var result = await _rig.Request().Service.GetServiceRevenue(new RevenueReportServiceQuery { FromDate = From, ToDate = Today, PageSize = 50 });

        result.Status.Should().BeTrue(result.Message);
        result.Data.Rows.Select(x => (x.ServiceTypeId, x.Total)).Should().Equal((_rig.TypeRoom, 2_660_000m), (_rig.TypeMinibar, 30_000m), (_rig.TypeDiscount, -50_000m));
        result.Data.Rows.Select(x => x.SharePercent).Should().Equal(100.8m, 1.1m, -1.9m);
        var total = result.Data.Total!;
        total.Total.Should().Be(2_640_000m, "= Σ Total Revenue của sổ giao dịch khách sạn 1 trong kỳ (cặp huỷ triệt tiêu, khách sạn 2 không lọt)");
        total.SharePercent.Should().Be(100.0m);
        result.Data.Rows[1].Mismatch.Should().Be(1m);
        total.Mismatch.Should().Be(1m);
        result.Data.MismatchCount.Should().Be(1);
        result.Data.Mismatches.Should().ContainSingle().Which.Amount.Should().Be(1m);
        result.Data.Rows[0].TransactionCount.Should().Be(9, "trang 100 KHÔNG lọc — cả hai dòng của cặp huỷ");
    }

    [Fact]
    public async Task NhomDichVu_LocGiamGia_VaTheoDichVu()
    {
        var only = await _rig.Request().Service.GetServiceRevenue(new RevenueReportServiceQuery { FromDate = From, ToDate = Today, DiscountFilter = 1, PageSize = 20 });
        only.Data.Total!.Total.Should().Be(-50_000m);
        var except = await _rig.Request().Service.GetServiceRevenue(new RevenueReportServiceQuery { FromDate = From, ToDate = Today, DiscountFilter = 2, PageSize = 20 });
        except.Data.Total!.Total.Should().Be(2_690_000m);

        var byService = await _rig.Request().Service.GetServiceRevenue(new RevenueReportServiceQuery { FromDate = From, ToDate = Today, ViewMode = 1, PageSize = 50 });
        byService.Data.Rows.Where(x => x.Level == 1 && x.ServiceTypeId == _rig.TypeRoom).Select(x => (x.ServiceId, x.Total))
            .Should().Equal((_rig.SvcRoom, 2_310_000m), (_rig.SvcHour, 200_000m), (_rig.SvcEal, 150_000m));
        byService.Data.Rows.Where(x => x.Level == 1).Sum(x => x.Total).Should().Be(byService.Data.Total!.Total);
    }

    [Fact]
    public async Task NhomDichVu_ChiTiet_HienCaHaiDongCapHuy_NhanLoaiGiaoDich()
    {
        var detail = await _rig.Request().Service.GetServiceRevenueDetail(new RevenueReportServiceDetailQuery
        {
            FromDate = From, ToDate = Today, ServiceTypeId = _rig.TypeRoom, Date = From.AddDays(1), PageSize = 20,
        });

        detail.Status.Should().BeTrue(detail.Message);
        detail.Data.Select(x => x.TransactionKind).Should().Equal("Giao dịch thường", "Đã huỷ", "Giao dịch đảo dấu");
        detail.Data.Sum(x => x.Total).Should().Be(577_500m, "tổng của chi tiết = số của dòng đã bấm");
    }

    // ── F-15-08 Night Audit ──

    [Fact]
    public async Task NightAudit_NgayDaDong_TamKhoi()
    {
        var result = await _rig.Request().Service.GetNightAudit(new RevenueReportNightAuditQuery { Date = From.AddDays(2) });

        result.Status.Should().BeTrue(result.Message);
        var r = result.Data;
        r.Reopened.Should().BeFalse();
        (r.Available, r.Sold, r.Arrivals, r.Departures).Should().Be((3, 1, 1, 0));
        r.OccupancyPercent.Should().Be(33.3m);
        r.RoomRevenue.Should().Be(677_500m);
        r.Adr.Should().Be(677_500m);
        r.Revpar.Should().Be(225_833m);
        r.ServiceTotal.Total.Should().Be(857_500m);
        r.MismatchCount.Should().Be(1);
        r.Payments.Should().ContainSingle().Which.NetAmount.Should().Be(1_000_000m, "số đối của Total (khách trả là dương)");
        r.Shifts.Should().ContainSingle().Which.CashIn.Should().Be(1_000_000m);
        r.DebtChange.Should().Be(-142_500m);
        r.Deposit.Should().Be(300_000m, "ngày Close mới nhất ⇒ Σ |bill âm| của đơn Booked qua VW-22");
        r.CheckCount.Should().Be(12);
        r.HighWarningCount.Should().Be(1);
        r.CheckSeconds.Should().Be(1.3m);
        r.Checks.Select(x => x.CheckCode).Should().Equal("NA-05", "NA-01");
        r.Seal.Select(x => x.Matched).Should().Equal(true, true, true, true);
        r.TransactionCount.Should().Be(6);
    }

    [Fact]
    public async Task NightAudit_KhoiKiem_HienTenKiemChuCuaMucVaTenNguoi_KhongHienMa()
    {
        var named = await _rig.Request(userMapping: new NamedCheckUserMappingService(new Dictionary<int, string> { [3] = "Lê Thu Ngân" }))
            .Service.GetNightAudit(new RevenueReportNightAuditQuery { Date = From.AddDays(2) });

        named.Status.Should().BeTrue(named.Message);
        named.Data.Checks.Select(x => (x.CheckName, x.LevelLabel, x.ByUser)).Should().Equal(
            ("Hồ sơ khai báo lưu trú quá hạn", "Cảnh báo cao", "Lê Thu Ngân: 1"),
            ("Ngày hệ thống so với ngày đồng hồ", "Cảnh báo", "Người khác: 1"));

        var unknown = await _rig.Request().Service.GetNightAudit(new RevenueReportNightAuditQuery { Date = From.AddDays(2) });
        unknown.Data.Checks[0].ByUser.Should().Be("Không xác định: 1", "lõi không tra ra người thì không để lộ mã u3");
    }

    [Fact]
    public void NightAudit_TenKiem_MaChuaCoTenHienChinMa_MucLaHienChuKhac()
    {
        NightAuditCheckNames.Name("NA-99").Should().Be("NA-99");
        NightAuditCheckNames.LevelLabel("?").Should().Be("Khác");
        NightAuditCheckNames.All.Values.Should().OnlyContain(x => x.Length > 0 && !x.StartsWith("NA-"));
    }

    [Fact]
    public async Task NightAudit_NgayDaMoLai_DoiChieuGach_VaNgayKhongDong_ThamSoKhongHopLe()
    {
        var reopened = await _rig.Request().Service.GetNightAudit(new RevenueReportNightAuditQuery { Date = From.AddDays(1) });
        reopened.Data.Reopened.Should().BeTrue();
        reopened.Data.Deposit.Should().BeNull("không phải ngày Close mới nhất");
        reopened.Data.Seal.Should().OnlyContain(x => x.Matched == null);
        reopened.Data.CheckCount.Should().BeNull("dòng Close cũ chưa có bộ kiểm");

        var notClosed = await _rig.Request().Service.GetNightAudit(new RevenueReportNightAuditQuery { Date = Today });
        notClosed.Status.Should().BeFalse();
        notClosed.Message.Should().Be(RevenueReportRules.MsgParamInvalid);

        var days = await _rig.Request().Service.GetClosedDays(new RevenueReportPagedQuery { PageSize = 20 });
        days.Data.Select(x => (x.Date, x.Reopened)).Should().Equal((From.AddDays(2), false), (From.AddDays(1), true), (From, false));
    }

    [Fact]
    public async Task NightAudit_BangGiaoDich_CungMocDoc()
    {
        var report = await _rig.Request().Service.GetNightAudit(new RevenueReportNightAuditQuery { Date = From.AddDays(2) });
        // Giao dịch ghi SAU lần Xem (ngày đã mở lại …) không được lọt vào lật trang của CÙNG lần Xem (R-15-08-25, 26).
        _rig.Clone("Transaction", (int)_rig.Base.Count("SELECT MIN(Id) FROM \"Transaction\" WHERE HotelId = 1 AND DateSystem LIKE '2026-11-20%'"), 1);
        var page = await _rig.Request().Service.GetNightAuditTransactions(new RevenueReportNightAuditTransactionQuery { Date = From.AddDays(2), ReadMark = report.Data.Header.ReadMark, PageSize = 20 });
        page.Data.Should().HaveCount(6);
        page.Data.Should().BeInAscendingOrder(x => x.Id);
        var fresh = await _rig.Request().Service.GetNightAuditTransactions(new RevenueReportNightAuditTransactionQuery { Date = From.AddDays(2), PageSize = 20 });
        fresh.Data.Should().HaveCount(7);
    }

    // ── F-15-13 Nguồn khách ──

    [Fact]
    public async Task NguonKhach_TheoNhom_TongBangDoanhThuVaPhongDemBan()
    {
        var result = await _rig.Request().Service.GetRevenueBySource(new RevenueReportSourceQuery { FromDate = From, ToDate = Today, PageSize = 20 });

        result.Status.Should().BeTrue(result.Message);
        result.Data.Rows.Select(x => (x.Label, x.Revenue, x.Nights)).Should().Equal(("Công ty", 1_982_500m, 3), ("Khách lẻ", 627_500m, 1), ("Chưa xếp nhóm", 30_000m, 0));
        result.Data.Rows[0].RevenuePercent.Should().Be(75.1m);
        result.Data.Rows[0].NightsPercent.Should().Be(75.0m);
        result.Data.Total!.Revenue.Should().Be(2_640_000m, "= Tổng cộng F-15-04 cùng kỳ (R-15-13-11)");
        result.Data.Total.Nights.Should().Be(4, "= Phòng-đêm bán F-15-02 cùng kỳ (R-15-13-11)");
    }

    [Fact]
    public async Task NguonKhach_TheoDoiTac_PhanTrangTheoDongDoiTac_VaLocChuaXepNhom()
    {
        var result = await _rig.Request().Service.GetRevenueBySource(new RevenueReportSourceQuery { FromDate = From, ToDate = Today, ViewMode = 1, PageSize = 20 });
        result.Data.TotalRows.Should().Be(3, "đếm dòng ĐỐI TÁC, dòng nhóm không tính");
        result.Data.Rows.Select(x => x.Level).Should().Equal(0, 1, 0, 1, 0, 1);

        var ungrouped = await _rig.Request().Service.GetRevenueBySource(new RevenueReportSourceQuery { FromDate = From, ToDate = Today, IncludeUngrouped = true, PageSize = 20 });
        ungrouped.Data.Rows.Should().ContainSingle().Which.Ungrouped.Should().BeTrue();
        ungrouped.Data.Total!.Revenue.Should().Be(30_000m);
    }

    // ── IDOR khách sạn khác (A-10; test M15 số 4) ──

    [Fact]
    public async Task KhachSanKhac_KhongLotSoLieu_MaKhachSanKhac_KhongTimThay()
    {
        var other = await _rig.Request(RevenueReportRig.Dept2).Service.GetAdr(new RevenueReportRangeQuery { FromDate = From, ToDate = Today, PageSize = 20 });
        other.Data.Total!.RoomRevenue.Should().Be(999_999m);
        other.Data.Total.SoldNights.Should().Be(4);

        var foreignType = await _rig.Request().Service.GetOccupancy(new RevenueReportOccupancyQuery { FromDate = From, ToDate = Today, RoomTypeIds = [_rig.TypeA, _rig.TypeOther], PageSize = 20 });
        foreignType.Status.Should().BeFalse();
        foreignType.Message.Should().Be(RevenueReportRules.MsgNotFound, "mã của khách sạn khác ⇒ cả yêu cầu bị từ chối, không bỏ riêng mã sai");

        var foreignGroup = await _rig.Request().Service.GetRevenueBySource(new RevenueReportSourceQuery { FromDate = From, ToDate = Today, PartnerGroupIds = [_rig.GroupOther], PageSize = 20 });
        foreignGroup.Message.Should().Be(RevenueReportRules.MsgNotFound);

        var foreignService = await _rig.Request().Service.GetServiceRevenueDetail(new RevenueReportServiceDetailQuery { FromDate = From, ToDate = Today, ServiceId = 999_999, PageSize = 20 });
        foreignService.Message.Should().Be(RevenueReportRules.MsgNotFound);
    }

    // ── Vòng sửa review #46 (A-131) ──

    [Fact]
    public async Task TranCung_SoDongDocVe_VuotThi_KyQuaDai_KhongTraNuaVoi()
    {
        var request = _rig.Request();
        request.Service.ScanLimitTransactions = 3;
        var adr = await request.Service.GetAdr(new RevenueReportRangeQuery { FromDate = From, ToDate = Today, PageSize = 20 });
        adr.Status.Should().BeFalse();
        adr.Message.Should().Be(RevenueReportRules.MsgRangeTooHeavy);
        adr.Data.Should().BeNull();

        var stays = _rig.Request();
        stays.Service.ScanLimitStays = 1;
        var occupancy = await stays.Service.GetOccupancy(new RevenueReportOccupancyQuery { FromDate = From, ToDate = Today, PageSize = 50 });
        occupancy.Message.Should().Be(RevenueReportRules.MsgRangeTooHeavy);

        var ok = _rig.Request();
        ok.Service.ScanLimitTransactions = 11;   // ngày đã qua 18…20 có 11 giao dịch (kể cả cặp huỷ, thu tiền): ĐÚNG trần vẫn chạy
        (await ok.Service.GetAdr(new RevenueReportRangeQuery { FromDate = From, ToDate = Today, PageSize = 20 })).Status.Should().BeTrue();
    }

    [Fact]
    public async Task Huy_DungLanChay()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var act = () => _rig.Request().Service.GetServiceRevenue(new RevenueReportServiceQuery { FromDate = From, ToDate = Today, PageSize = 20 }, cts.Token);
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task MocDoc_ChiTietM6_VaBangM7_KiemMocHopLe()
    {
        var view = await _rig.Request().Service.GetServiceRevenue(new RevenueReportServiceQuery { FromDate = From, ToDate = Today, PageSize = 20 });
        var mark = view.Data.Header.ReadMark!.Value;
        _rig.Clone("Transaction", (int)_rig.Base.Count("SELECT MIN(Id) FROM \"Transaction\" WHERE HotelId = 1 AND DateSystem LIKE '2026-11-19%'"), 1);

        RevenueReportServiceDetailQuery Detail(int? readMark) => new() { FromDate = From, ToDate = Today, ServiceTypeId = _rig.TypeRoom, Date = From.AddDays(1), PageSize = 20, ReadMark = readMark };
        (await _rig.Request().Service.GetServiceRevenueDetail(Detail(mark))).Data.Should().HaveCount(3, "cùng mốc lần Xem ⇒ tổng chi tiết = số của dòng");
        (await _rig.Request().Service.GetServiceRevenueDetail(Detail(null))).Data.Should().HaveCount(4);
        (await _rig.Request().Service.GetServiceRevenueDetail(Detail(mark + 1000))).Message.Should().Be(RevenueReportRules.MsgParamInvalid);
        (await _rig.Request().Service.GetNightAuditTransactions(new RevenueReportNightAuditTransactionQuery { Date = From.AddDays(2), ReadMark = 0, PageSize = 20 })).Message
            .Should().Be(RevenueReportRules.MsgParamInvalid);
    }

    [Fact]
    public async Task NguonKhach_DonKhongDocDuoc_VaoChuaXepNhom_TongVanKhopSoGiaoDich()
    {
        _rig.Base.Execute($"DELETE FROM \"Reservation\" WHERE Id = {_rig.R3}");
        var result = await _rig.Request().Service.GetRevenueBySource(new RevenueReportSourceQuery { FromDate = From, ToDate = Today, PageSize = 20 });
        result.Status.Should().BeTrue(result.Message);
        result.Data.Total!.Revenue.Should().Be(2_640_000m, "không bỏ lặng lẽ doanh thu của đơn không đọc được (= F-15-04)");
        result.Data.Rows.Single(x => x.Ungrouped).Revenue.Should().Be(30_000m);
    }

    // ── Biên tham số (R-15-01-10, 11) ──

    [Theory]
    [InlineData(0, 1, RevenueReportRules.MsgOccupancyAfterSystem)]
    [InlineData(2, 0, RevenueReportRules.MsgDateOrder)]
    [InlineData(-366, 0, RevenueReportRules.MsgRangeTooLong)]
    public async Task CongSuat_BienKhoangNgay(int fromOffset, int toOffset, string message)
    {
        var result = await _rig.Request().Service.GetOccupancy(new RevenueReportOccupancyQuery { FromDate = Today.AddDays(fromOffset), ToDate = Today.AddDays(toOffset), PageSize = 50 });
        result.Status.Should().BeFalse();
        result.Message.Should().Be(message);
    }

    [Fact]
    public async Task Bien_366Ngay_DuocPhep_ThamSoNgoaiMien_BiTuChoi()
    {
        (await _rig.Request().Service.GetAdr(new RevenueReportRangeQuery { FromDate = Today.AddDays(-365), ToDate = Today, PageSize = 20 })).Status.Should().BeTrue();
        (await _rig.Request().Service.GetAdr(new RevenueReportRangeQuery { FromDate = From, ToDate = Today.AddDays(1), PageSize = 20 })).Message
            .Should().Be(RevenueReportRules.MsgDateAfterSystem(Today));
        (await _rig.Request().Service.GetAdr(new RevenueReportRangeQuery { FromDate = From, ToDate = Today, PageSize = 30 })).Message.Should().Be(RevenueReportRules.MsgParamInvalid);
        (await _rig.Request().Service.GetAdr(new RevenueReportRangeQuery { FromDate = From, ToDate = Today, ViewMode = 2, PageSize = 20 })).Message.Should().Be(RevenueReportRules.MsgParamInvalid);
        (await _rig.Request().Service.GetAdr(new RevenueReportRangeQuery { FromDate = null, ToDate = Today, PageSize = 20 })).Message.Should().Be(RevenueReportRules.MsgDateRequired);
    }

    [Fact]
    public async Task ChiDoc_XemKhongGhiBangNao()
    {
        var before = (_rig.Base.Count("SELECT COUNT(*) FROM \"Transaction\""), _rig.Base.Count("SELECT COUNT(*) FROM \"ReservationRoom\""), _rig.Logs());
        await _rig.Request().Service.GetOccupancy(new RevenueReportOccupancyQuery { FromDate = From, ToDate = Today, PageSize = 50 });
        await _rig.Request().Service.GetNightAudit(new RevenueReportNightAuditQuery());
        await _rig.Request().Service.GetRevenueBySource(new RevenueReportSourceQuery { FromDate = From, ToDate = Today, PageSize = 20 });
        (_rig.Base.Count("SELECT COUNT(*) FROM \"Transaction\""), _rig.Base.Count("SELECT COUNT(*) FROM \"ReservationRoom\""), _rig.Logs()).Should().Be(before, "Xem KHÔNG ghi gì, kể cả nhật ký (R-15-01-39)");
    }
}
