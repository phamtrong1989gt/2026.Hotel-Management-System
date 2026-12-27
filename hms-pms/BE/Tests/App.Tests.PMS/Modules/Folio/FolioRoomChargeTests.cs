using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Common;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI F-08-06 Tính tiền phòng hàng loạt (ĐỢT 3, A-136 mục 1; bài học #29 — mỗi nhánh tiền một test, đột biến ở báo cáo): bốn biến thể (giá đêm / VW-08 giờ / phụ phí đến sớm / về muộn), partial-commit (dòng lỗi không chặn dòng khác),
/// cần xác nhận lại khi lệch số tiền, trùng (TRUNG) dưới khoá, ERR-DUP khi gửi lại cùng mã, ERR-DAY dừng lô rồi Tiếp tục, trần lô (ERR-LIMIT) và chia lô CF-10, IDOR khách sạn 2, dòng lặp, đối chiếu kiểm NA-06.
/// </summary>
public sealed class FolioRoomChargeTests : IDisposable
{
    private readonly FolioRig _rig = new();
    private readonly int _roomDay;

    public FolioRoomChargeTests()
    {
        _rig.SetHotel();
        _roomDay = _rig.SeedBound(FolioRules.BindingRoomDay, tax: 8, charge: 5);
    }

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private static decimal Expected(decimal price, bool net = false) => FolioMath.Compute(price, 1, 0, 0, 8, 5, net).Total;

    [Fact]
    public async Task TheoNgay_XemTruoc_GiaDem_ThieuGia_Trung_VaKhongLietKeNgayTra()
    {
        var withPrice = _rig.Room;
        _rig.SeedNight(withPrice, 1_000_000m);
        var noPrice = _rig.SeedStay(_rig.Reservation);
        var leavingToday = _rig.SeedStay(_rig.Reservation, checkOut: FolioRig.Today.AddHours(12));
        var charged = _rig.SeedStay(_rig.Reservation);
        _rig.SeedNight(charged, 500_000m);
        _rig.SeedTransaction(_rig.Reservation, charged, _roomDay, 500_000m, useRoom: charged, bindingCode: FolioRules.BindingRoomDay);

        var r = await _rig.Request().Service.RoomChargePreview(new FolioRoomChargePreviewQuery { BindingCode = "room_day" });

        r.Status.Should().BeTrue(r.Message);
        r.Data.Title.Should().Be("THÊM GIAO DỊCH TIỀN PHÒNG THEO NGÀY ĐÊM");
        r.Data.Rows.Select(x => x.ReservationRoomId).Should().Equal([withPrice, noPrice, charged], "xếp mã phòng của đơn tăng dần; ngày trả = hôm nay không còn đêm ⇒ không liệt kê (R-08-06-5)");
        r.Data.Rows.Should().NotContain(x => x.ReservationRoomId == leavingToday);
        var ok = r.Data.Rows[0];
        ok.Selectable.Should().BeTrue();
        ok.Total.Should().Be(Expected(1_000_000m), "MỘT hàm thuế phí (R-08-06-13)");
        r.Data.Rows[1].RowCode.Should().Be(FolioRules.RowMissingPrice);
        r.Data.Rows[1].RowMessage.Should().Contain("21/11/2026");
        r.Data.Rows[2].RowCode.Should().Be(FolioRules.RowDuplicate, "đã có ROOM_DAY gốc cùng ô (R-08-06-14)");
        (r.Data.CountAll, r.Data.CountValid, r.Data.CountError, r.Data.CountDuplicate).Should().Be((3, 1, 1, 1));
        r.Data.CanCommit.Should().BeTrue();
    }

    [Fact]
    public async Task TheoNgay_DongDieuChinhVaDongCuaF0808_KhongChiemO()
    {
        _rig.SeedNight(_rig.Room, 800_000m);
        _rig.SeedTransaction(_rig.Reservation, _rig.Room, _roomDay, -100_000m, useRoom: _rig.Room, bindingCode: FolioRules.BindingRoomDay, referentType: 2, referentId: 1);
        _rig.SeedTransaction(_rig.Reservation, null, _roomDay, 100_000m, useRoom: _rig.Room, bindingCode: FolioRules.BindingRoomDay, postMode: 1);

        var r = await _rig.Request().Service.RoomChargePreview(new FolioRoomChargePreviewQuery { BindingCode = FolioRules.BindingRoomDay });

        r.Data.Rows.Single().Selectable.Should().BeTrue("một cách đếm duy nhất: dòng điều chỉnh (ReferentType 2) và dòng PostMode 1 không chiếm ô (R-08-06-14)");
    }

    [Fact]
    public async Task Commit_PartialCommit_DongLoiKhongChanDongKhac_VaGhiDungCot()
    {
        _rig.SeedNight(_rig.Room, 1_000_000m);
        var noPrice = _rig.SeedStay(_rig.Reservation);
        var before = _rig.Transactions();
        var request = _rig.Request();

        var r = await request.Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rc-1", (_rig.Room, Expected(1_000_000m)), (noPrice, 0m)));

        r.Status.Should().BeTrue(r.Message + request.Errors);
        r.Data.ResultCode.Should().Be("OK");
        r.Data.Rows.Select(x => (x.ReservationRoomId, x.Result, x.ResultCode)).Should().Equal([
            (_rig.Room, (byte)EBatchItemResult.Processed, "OK"), (noPrice, (byte)EBatchItemResult.Error, FolioRules.RowMissingPrice)]);
        r.Data.Status.Should().Be((byte)EBatchStatus.CompletedWithErrors);
        _rig.Transactions().Should().Be(before + 1);
        var row = (await request.RowsAsync()).Last();
        (row.BindingCode, row.ServiceId, row.UseReservationRoomId, row.FolioReservationRoomId, row.Quantity, row.PostMode, row.ShiftId, row.ChargedToTime, row.DateSystem)
            .Should().Be((FolioRules.BindingRoomDay, _roomDay, _rig.Room, _rig.Room, 1m, (byte?)0, (int?)null, (DateTime?)null, FolioRig.Today), "R-08-06-12: Quantity 1, PostMode 0, ShiftId trống, Folio DC-17");
        row.Total.Should().Be(Expected(1_000_000m));
        _rig.Base.Rows("SELECT OperationType FROM \"BatchOperation\"").Should().Equal([FolioRules.OperationRoomCharge]);
        _rig.Base.Rows("SELECT Action FROM \"Log\"").Should().Contain(x => x.StartsWith("PostRoomCharge"));
    }

    [Fact]
    public async Task Commit_LechSoTien_CanXacNhanLai_KhongGhi_TraSoMoi()
    {
        _rig.SeedNight(_rig.Room, 1_000_000m);
        var before = _rig.Transactions();

        var r = await _rig.Request().Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rc-2", (_rig.Room, 999m)));

        r.Data.Rows.Single().Result.Should().Be((byte)EBatchItemResult.Skipped);
        r.Data.Rows.Single().ResultCode.Should().Be(FolioRules.RowReconfirm);
        r.Data.Rows.Single().Total.Should().Be(Expected(1_000_000m), "trả lại số tiền MỚI (R-08-06-17)");
        _rig.Transactions().Should().Be(before);
    }

    [Fact]
    public async Task Commit_GuiLaiCungMa_ErrDup_KhongGhiLanHai_VaLoMoiBiTrung()
    {
        _rig.SeedNight(_rig.Room, 1_000_000m);
        var cmd = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rc-3", (_rig.Room, Expected(1_000_000m)));
        var first = await _rig.Request().Service.PostRoomCharge(cmd);
        first.Data.CountProcessed.Should().Be(1);
        first.Data.Total.Should().Be(Expected(1_000_000m));
        var after = _rig.Transactions();

        var again = await _rig.Request().Service.PostRoomCharge(cmd);
        again.Data.ResultCode.Should().Be("ERR-DUP");
        again.Data.IsDuplicate.Should().BeTrue();
        (again.Data.CountProcessed, again.Data.Total).Should().Be((1, Expected(1_000_000m)), "bản phát lại trả ĐÚNG tổng của bảng cũ, không 0 (chạy thử full luồng 2026-12-24)");
        _rig.Transactions().Should().Be(after);

        var other = await _rig.Request().Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rc-3b", (_rig.Room, Expected(1_000_000m))));
        other.Data.Rows.Single().ResultCode.Should().Be(FolioRules.RowDuplicate, "lô mới cùng ô ⇒ Bỏ qua do trùng, kiểm dưới khoá (R-08-06-18 lớp 1)");
        other.Data.Rows.Single().Result.Should().Be((byte)EBatchItemResult.Skipped);
        _rig.Transactions().Should().Be(after);
        _rig.Batches().Should().Be(2);
    }

    [Fact]
    public async Task Commit_NgayDoi_DungLo_ChuaXuLy_RoiTiepTucVoiNgayMoi()
    {
        _rig.SeedNight(_rig.Room, 1_000_000m);
        _rig.SeedNight(_rig.Room, 1_100_000m, FolioRig.Today.AddDays(1));
        var second = _rig.SeedStay(_rig.Reservation);
        _rig.SeedNight(second, 1_100_000m, FolioRig.Today.AddDays(1));
        var cmd = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rc-day", (_rig.Room, Expected(1_000_000m)), (second, Expected(1_100_000m)));

        var stopped = await _rig.Request(systemDate: FolioRig.Today.AddDays(1)).Service.PostRoomCharge(cmd);

        stopped.Status.Should().BeTrue();
        stopped.Data.ResultCode.Should().Be(FolioRules.CodeErrDay);
        stopped.Data.Status.Should().Be((byte)EBatchStatus.StoppedByDayError);
        stopped.Data.Rows.Should().OnlyContain(x => x.Result == (byte)EBatchItemResult.NotProcessed && x.ResultCode == FolioRules.CodeErrDay, "dòng đầu ERR-DAY ⇒ dừng, dòng sau «Chưa xử lý (ERR-DAY)» (R-08-06-25)");
        _rig.Transactions().Should().Be(0);

        _rig.Base.Execute($"UPDATE \"TimeSystem\" SET Date = '{FolioRig.Text(FolioRig.Today.AddDays(1))}' WHERE HotelId = 1");
        var resume = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rc-day-2", (_rig.Room, Expected(1_100_000m)), (second, Expected(1_100_000m)));
        resume.RetryOfRequestId = "rc-day";
        resume.ExpectedDate = FolioRig.Today.AddDays(1);
        var continued = await _rig.Request(systemDate: FolioRig.Today.AddDays(1)).Service.PostRoomCharge(resume);

        continued.Data.CountProcessed.Should().Be(2, continued.Message);
        continued.Data.Status.Should().Be((byte)EBatchStatus.Completed);
        _rig.Batches().Should().Be(1, "Tiếp tục cập nhật CHÍNH lô (DC-13)");
        _rig.Transactions().Should().Be(2);
    }

    [Fact]
    public async Task ThuLai_DongLoi_GhiTrongChinhLo_DongDaGhiKhongGhiLai_BamLaiCungMa_ErrDup()
    {
        _rig.SeedNight(_rig.Room, 1_000_000m);
        var noPrice = _rig.SeedStay(_rig.Reservation);
        var lines = new[] { (_rig.Room, Expected(1_000_000m)), (noPrice, Expected(800_000m)) };
        var first = await _rig.Request().Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rt-1", lines));
        first.Data.CountError.Should().Be(1);
        first.Data.Total.Should().Be(Expected(1_000_000m), "dòng Lỗi không cộng vào tổng đã ghi");

        _rig.SeedNight(noPrice, 800_000m);
        var retry = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rt-2", lines);
        retry.RetryOfRequestId = "rt-1";
        var rq = _rig.Request();
        var r = await rq.Service.PostRoomCharge(retry);

        r.Data.Should().NotBeNull(r.Message + rq.Errors);
        r.Data.Rows.Should().OnlyContain(x => x.Result == (byte)EBatchItemResult.Processed, r.Message);
        r.Data.Status.Should().Be((byte)EBatchStatus.Completed);
        r.Data.Total.Should().Be(Expected(1_000_000m) + Expected(800_000m), "tổng của CẢ lô, khớp CountProcessed — gồm dòng đã ghi ở lượt đầu");
        _rig.Transactions().Should().Be(2, "dòng đã ghi KHÔNG ghi lại");
        _rig.Batches().Should().Be(1, "Thử lại cập nhật CHÍNH lô");

        var lost = await _rig.Request().Service.PostRoomCharge(retry);   // mất phản hồi ⇒ bấm lại cùng mã
        lost.Status.Should().BeTrue();
        lost.Data.ResultCode.Should().Be("ERR-DUP", "trả bảng kết quả, không BATCH_STATE_INVALID (review minor 5)");
        lost.Data.Total.Should().Be(r.Data.Total, "bản phát lại trả đúng tổng của lượt vừa mất phản hồi");
        _rig.Transactions().Should().Be(2);
    }

    [Fact]
    public async Task HaiPhienThuLai_LoDangDoPhienKhacNhan_BatchRunning_KhongGhi_LoQuaHanThiNhanDuoc()
    {
        _rig.SeedNight(_rig.Room, 1_000_000m);
        var noPrice = _rig.SeedStay(_rig.Reservation);
        var lines = new[] { (_rig.Room, Expected(1_000_000m)), (noPrice, Expected(800_000m)) };
        await _rig.Request().Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "cc-1", lines));
        _rig.SeedNight(noPrice, 800_000m);
        // Phiên A vừa NHẬN lô (Đang chạy, nhịp mới) — phiên B gửi Thử lại cùng lô:
        _rig.Base.Execute($"UPDATE \"BatchOperation\" SET Status = 1, UpdatedDate = '{FolioRig.Text(PTCore.Common.AppClock.Now)}'");
        var retry = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "cc-2", lines);
        retry.RetryOfRequestId = "cc-1";

        var b = await _rig.Request().Service.PostRoomCharge(retry);
        b.Status.Should().BeFalse();
        b.Data.ResultCode.Should().Be(FolioRules.CodeBatchRunning, "nhận lô bằng UPDATE có điều kiện: một phiên thắng (review major 2)");
        _rig.Transactions().Should().Be(1, "phiên thua KHÔNG ghi tiền");

        _rig.Base.Execute($"UPDATE \"BatchOperation\" SET UpdatedDate = '{FolioRig.Text(PTCore.Common.AppClock.Now.AddHours(-2))}'");   // phiên A chết giữa chừng ⇒ lô kẹt quá hạn
        retry.RequestId = "cc-3";
        (await _rig.Request().Service.PostRoomCharge(retry)).Data.CountProcessed.Should().Be(2);
        _rig.Transactions().Should().Be(2);
    }

    [Fact]
    public async Task TranLo_PhamViDon_ErrLimit_KhongTaoLo_PhamViKhachSan_TuChiaLo()
    {
        _rig.SetHotel(batchSize: 1);
        _rig.SeedNight(_rig.Room, 1_000_000m);
        var second = _rig.SeedStay(_rig.Reservation);
        _rig.SeedNight(second, 1_000_000m);
        var cmd = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rc-lim", (_rig.Room, Expected(1_000_000m)), (second, Expected(1_000_000m)));
        cmd.ReservationId = _rig.Reservation;

        var limited = await _rig.Request().Service.PostRoomCharge(cmd);
        limited.Status.Should().BeFalse();
        limited.Data.ResultCode.Should().Be(FolioRules.CodeErrLimit, "phạm vi một đơn vượt CF-10 ⇒ chặn (R-08-06-23)");
        _rig.Batches().Should().Be(0);

        cmd.ReservationId = null;
        cmd.RequestId = "rc-lim-2";
        var split = await _rig.Request().Service.PostRoomCharge(cmd);
        split.Data.BatchCount.Should().Be(2, "phạm vi khách sạn tự chia lô CF-10 dòng (R-08-06-23)");
        _rig.Base.Rows("SELECT RequestId FROM \"BatchOperation\" ORDER BY BatchId").Should().Equal(["rc-lim-2#1", "rc-lim-2#2"]);
        split.Data.CountProcessed.Should().Be(2);
    }

    [Fact]
    public async Task HinhDang_DongLap_ErrInput_IdorKhachSan2_Chan_KhongTaoLo()
    {
        _rig.SeedNight(_rig.Room, 1_000_000m);
        var dup = await _rig.Request().Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rc-d", (_rig.Room, 1m), (_rig.Room, 1m)));
        dup.Data.ResultCode.Should().Be(FolioRules.CodeErrInput, "bài học #29: dòng lặp không được ghi gấp đôi");

        var (_, otherRoom) = _rig.SeedOtherBooking(2, "BK-H2");
        var idor = await _rig.Request().Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "rc-i", (otherRoom, 1m)));
        idor.Status.Should().BeFalse();
        idor.Data.ResultCode.Should().Be(FolioRules.CodeHotelMismatch, "R-08-06-1: phòng của đơn khách sạn khác ⇒ từ chối TRƯỚC khi tạo lô");
        _rig.Batches().Should().Be(0);
        _rig.Transactions().Should().Be(0);
    }

    [Fact]
    public async Task ChuaGanDichVu_BienTheBiChan()
    {
        var r = await _rig.Request().Service.RoomChargePreview(new FolioRoomChargePreviewQuery { BindingCode = FolioRules.BindingRoomHour });
        r.Data.NotConfiguredMessage.Should().Be("Khách sạn chưa cấu hình dịch vụ tiền phòng theo giờ");
        var c = await _rig.Request().Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingRoomHour, "rc-nc", (_rig.Room, 1m)));
        c.Data.ResultCode.Should().Be(FolioRules.CodeNotConfigured);
    }

    [Fact]
    public async Task TheoGio_ChuaCoGioRa_ChiXem_GhiKhiCoGioRaTuHopCheckout_CatGiay()
    {
        _rig.SeedBound(FolioRules.BindingRoomHour, tax: 8, charge: 5);
        var hour = new FakeHourPriceLookup();
        var stay = _rig.SeedStay(_rig.Reservation, rental: 1, checkIn: FolioRig.Today.AddHours(8), checkOut: FolioRig.Today.AddHours(12), actualIn: FolioRig.Today.AddHours(8));

        var preview = await _rig.Request(hourPrices: hour).Service.RoomChargePreview(new FolioRoomChargePreviewQuery { BindingCode = FolioRules.BindingRoomHour });
        preview.Data.Rows.Single().RowCode.Should().Be(FolioRules.RowNoCheckout, "chưa có giờ ra ⇒ chỉ xem (R-08-06-10)");
        preview.Data.CanCommit.Should().BeFalse();

        var notYet = await _rig.Request(hourPrices: hour).Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingRoomHour, "rh-1", (stay, Expected(150_000m))));
        notYet.Data.Rows.Single().ResultCode.Should().Be(FolioRules.RowNoCheckout, "máy chủ kiểm lại lúc Commit");
        _rig.Transactions().Should().Be(0);

        hour.Calls.Clear();
        var outTime = FolioRig.Today.AddHours(9).AddMinutes(10).AddSeconds(59);   // 70 phút 59 giây ⇒ 70 (R-08-06-6)
        var cmd = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomHour, "rh-2", (stay, Expected(150_000m)));
        cmd.CheckoutTime = outTime;
        var ok = await _rig.Request(hourPrices: hour).Service.PostRoomCharge(cmd);

        ok.Data.CountProcessed.Should().Be(1, ok.Message);
        hour.Calls.Single().Minutes.Should().Be(70);
        hour.Calls.Single().Date.Should().Be(FolioRig.Today);
        var row = (await _rig.Request().RowsAsync()).Single();
        row.ChargedToTime.Should().Be(outTime, "ROOM_HOUR ghi giờ ra đã dùng (R-08-06-9)");
        row.BindingCode.Should().Be(FolioRules.BindingRoomHour);
    }

    [Fact]
    public async Task TheoGio_ThieuMocGio_DongLoi_GiaNgayCoNet()
    {
        _rig.SeedBound(FolioRules.BindingRoomHour, tax: 8, charge: 5);
        var hour = new FakeHourPriceLookup { Reply = _ => new HourPriceResult { Reason = HourPriceResult.MissingTier, Message = "Thiếu mốc 5 giờ" } };
        var stay = _rig.SeedStay(_rig.Reservation, rental: 1, checkIn: FolioRig.Today.AddHours(8), actualIn: FolioRig.Today.AddHours(8), actualOut: FolioRig.Today.AddHours(13));

        var missing = await _rig.Request(hourPrices: hour).Service.RoomChargePreview(new FolioRoomChargePreviewQuery { BindingCode = FolioRules.BindingRoomHour });
        missing.Data.Rows.Single().RowCode.Should().Be(FolioRules.RowMissingTier);
        missing.Data.Rows.Single().RowMessage.Should().Be("Thiếu mốc 5 giờ", "nguyên thông điệp VW-08 (R-08-06-15)");

        hour.Reply = _ => new HourPriceResult { Price = 400_000m, IsNET = true, PriceBasis = HourPriceResult.DayPriceBasis };
        var day = await _rig.Request(hourPrices: hour).Service.RoomChargePreview(new FolioRoomChargePreviewQuery { BindingCode = FolioRules.BindingRoomHour });
        var r = day.Data.Rows.Single();
        (r.PriceBasis, r.IsNET, r.Total).Should().Be((HourPriceResult.DayPriceBasis, true, 400_000m), "đã chuyển giá ngày: IsNET của ô giá ngày, Total = giá nhập (R-08-06-11, 12)");
        _ = stay;
    }

    [Fact]
    public async Task PhuPhi_DenSom_KhongVuotMinutesBlock_KhongLietKe_VuotThiTraEal0()
    {
        _rig.SeedBound(FolioRules.BindingEarlyIn);
        var eal = new FakeEarlyLatePriceLookup();
        var onTime = _rig.SeedStay(_rig.Reservation, actualIn: FolioRig.Today.AddHours(13).AddMinutes(55));   // 5 phút sớm ≤ 10
        var early = _rig.SeedStay(_rig.Reservation, actualIn: FolioRig.Today.AddHours(10));                    // 240 phút sớm

        var r = await _rig.Request(earlyLatePrices: eal).Service.RoomChargePreview(new FolioRoomChargePreviewQuery { BindingCode = FolioRules.BindingEarlyIn });

        r.Data.Rows.Select(x => x.ReservationRoomId).Should().Equal([early], "R-08-06-7: Minutes > MinutesBlock mới liệt kê");
        eal.Calls.Single().EalType.Should().Be(0);
        eal.Calls.Single().Minutes.Should().Be(240);
        _ = onTime;
    }

    [Fact]
    public async Task PhuPhi_VeMuon_GioRaThuc_TraEal1_GhiChargedToTime()
    {
        _rig.SeedBound(FolioRules.BindingLateOut);
        var eal = new FakeEarlyLatePriceLookup();
        var outAt = FolioRig.Today.AddHours(15);
        var late = _rig.SeedStay(_rig.Reservation, checkOut: FolioRig.Today.AddHours(12), actualIn: FolioRig.Today.AddDays(-1).AddHours(14), actualOut: outAt);

        var r = await _rig.Request(earlyLatePrices: eal).Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingLateOut, "lo-1", (late, 50_000m)));

        r.Data.CountProcessed.Should().Be(1, r.Message);
        eal.Calls.Should().OnlyContain(x => x.EalType == 1 && x.Minutes == 180);
        (await _rig.Request().RowsAsync()).Single().ChargedToTime.Should().Be(outAt);
    }

    [Fact]
    public async Task DoiChieu_KiemNA06_SauKhiGhiTienPhongNgay_KhongConVuong()
    {
        _rig.SeedNight(_rig.Room, 1_000_000m);
        var request = _rig.Request();
        var check = new FolioRoomChargeNightAuditCheck(new ReservationRoomRepository(request.Db, new MemoryCache(new MemoryCacheOptions()), request.Hotel),
            new TransactionRepository(request.Db, new MemoryCache(new MemoryCacheOptions()), request.Hotel), new ReservationRoomPriceRepository(request.Db, new MemoryCache(new MemoryCacheOptions()), request.Hotel),
            new RoomRepository(request.Db, new MemoryCache(new MemoryCacheOptions()), request.Hotel), new ReservationRepository(request.Db, new MemoryCache(new MemoryCacheOptions()), request.Hotel));
        var context = new NightAuditCheckContext { HotelId = 1, Now = AppClock.Now, BusinessDate = FolioRig.Today };
        (await check.RunAsync(context, default)).Issues.Should().ContainSingle(x => x.GroupKey == "Đơn BK-1", "trước khi ghi: thiếu tiền phòng")
            .Which.Message.Should().StartWith("Phòng chưa xếp chưa ghi tiền phòng ngày ");   // giàn không xếp số phòng: không hiện Id phòng-đơn

        (await request.Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "na-1", (_rig.Room, FolioMath.Compute(1_000_000m, 1, 0, 0, 8, 5, false).Total)))).Data.CountProcessed.Should().Be(1);

        request.Db.ChangeTracker.Clear();
        (await check.RunAsync(context, default)).Issues.Should().NotContain(x => x.GroupKey == "Đơn BK-1", "F-08-06 là đường ghi thoả NA-06 (một định nghĩa «đủ tiền phòng»)");
    }
}
