using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Review độc lập 2026-12-04 (Reservation decisions #106) — phần khung lô F-06-11:
/// mục 2 (dev chốt phương án a) Check-out lô: phòng-đơn ĐÃ có tiền giờ / phụ phí (<c>ROOM_HOUR</c> / <c>EAL_IN</c> / <c>EAL_OUT</c> — VW-06 <c>HasHourOrSurcharge</c>) KHÔNG nhận giờ rời
/// chung của lô mà dùng giờ trả đã tính tiền như lệnh đơn (R-06-07-6); xem trước ghi chú dòng «dùng giờ trả đã tính tiền»; Thử lại lô cũ cũng qua;
/// mục 1 (đường lô) «Đổi ngày trả» gia hạn khách Checkin quá hạn không báo <c>HET_PHONG</c> oan (lô gọi EditRoom đơn lẻ).
/// Rig: loại «Loai 1» có HAI phòng (101, 102), ngày hệ thống 21/11/2026 (đồng hồ đã qua ngày ⇒ «bây giờ» nghiệp vụ = 21/11 23:59).
/// Đột biến đã chạy 2026-12-04 trên BẢN SAO ngoài cây git (scratchpad), 5 / 5 ca ĐỎ: (M2) dòng Check-out luôn nhận giờ rời chung ⇒ Theory ×3 (EAL_IN / ROOM_HOUR / EAL_OUT: dòng 101 Lỗi)
/// + <c>ThuLaiLoCu…</c> (lô CompletedWithErrors); (M1a) EditRoom lấy «phần cũ» theo giờ dự kiến ⇒ <c>DoiNgayTraLo…</c> (dòng Lỗi HET_PHONG).
/// </summary>
public sealed class ReservationBatchReviewFixTests : IDisposable
{
    private static readonly DateTime T = ReservationRig.Today;
    private readonly ReservationBatchRig _rig = new();

    private ReservationRig Rig => _rig.Rig;

    /// <summary>Đơn hai phòng Checkin 101 · 102 từ 20/11 14:00 → 22/11 12:00; đêm 20 + 21 giá chốt 0 (đủ tiền phòng), số dư bill 0. <paramref name="missingNight101"/> ⇒ 101 thiếu đêm 21/11.</summary>
    private (int Reservation, int R101, int R102) Staying(bool missingNight101 = false)
    {
        var start = T.AddDays(-1).AddHours(14);
        var (reservation, r101) = Rig.SeedBooking("BK-2026-00001", roomId: Rig.Room101, checkIn: start, days: 2);
        var r102 = Rig.SeedRoom(reservation, roomId: Rig.Room102, checkIn: start, days: 2);
        Rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{ReservationRig.Text(start)}', StatusDateSystem = '{start:yyyy-MM-dd}' WHERE ReservationId = {reservation}");
        Rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");
        for (var night = T.AddDays(-1); night < T.AddDays(1); night = night.AddDays(1))
        {
            if (!(missingNight101 && night == T))
                Rig.SeedPrice(r101, night, 0, physicalRoom: Rig.Room101, status: 3);
            Rig.SeedPrice(r102, night, 0, physicalRoom: Rig.Room102, status: 3);
        }
        return (reservation, r101, r102);
    }

    /// <summary>Gieo một giao dịch tiền giờ / phụ phí (số tiền 0 — không đổi số dư bill) cho phòng-đơn; <paramref name="chargedTo"/> = giờ ra đã tính tiền (chỉ ROOM_HOUR / EAL_OUT có).</summary>
    private void Charged(int reservation, int room, string binding, DateTime? chargedTo)
    {
        var tx = Rig.SeedTransaction(reservation, room, room, 0, binding, T);
        if (chargedTo is { } at)
            Rig.Base.Execute($"UPDATE \"Transaction\" SET ChargedToTime = '{ReservationRig.Text(at)}' WHERE Id = {tx}");
    }

    /// <summary>Lệnh Check-out lô với giờ rời CHUNG 21/11 11:00.</summary>
    private static ReservationBatchRunCommand CheckOut(int reservation, string requestId, params int[] rooms) => new()
    {
        ReservationId = reservation, OperationType = EReservationBatchOperation.CheckOut, ReservationRoomIds = [.. rooms], AcknowledgedWarnings = true, RequestId = requestId,
        ActualCheckOutTime = T.AddHours(11),
    };

    private long Items(int batchId, EBatchItemResult result) => _rig.Count($"SELECT COUNT(*) FROM \"BatchOperationItem\" WHERE BatchId = {batchId} AND Result = {(int)result}");

    private long OutAt(int room, DateTime at) => _rig.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {room} AND Status = 4 AND ActualCheckOutTime = '{ReservationRig.Text(at)}'");

    // ─────────────── Mục 2: Check-out lô với phòng đã có tiền giờ / phụ phí ───────────────

    [Theory]
    [InlineData("EAL_IN", false)]
    [InlineData("ROOM_HOUR", true)]
    [InlineData("EAL_OUT", true)]
    public async Task CheckOutLo_Phong101CoTienGioHoacPhuPhi_DungGioDaTinhTien_CaHaiPhongQua(string binding, bool hasChargedTo)
    {
        var (reservation, r101, r102) = Staying();
        var chargedTo = T.AddHours(13);
        Charged(reservation, r101, binding, hasChargedTo ? chargedTo : null);
        var (r, batch, _, _) = _rig.Request();
        var command = CheckOut(reservation, "lo-co-" + binding, r101, r102);

        var preview = await batch.Preview(command, ReservationBatchPermissions.All);
        preview.Status.Should().BeTrue(preview.Message);
        var row101 = preview.Data!.Rows.Single(x => x.ReservationRoomId == r101);
        row101.Level.Should().Be(EReservationBatchRowLevel.Warning, "dòng có ghi chú «dùng giờ đã tính tiền»");
        row101.Warnings.Should().Contain(x => x.StartsWith("Phòng đã có tiền giờ / phụ phí: dùng giờ trả đã tính tiền", StringComparison.Ordinal));
        if (hasChargedTo)
            row101.Warnings.Should().Contain(ReservationBatchRules.MsgChargedTimeUsed(chargedTo));
        preview.Data.Rows.Single(x => x.ReservationRoomId == r102).Warnings.Should().NotContain(x => x.StartsWith("Phòng đã có tiền giờ", StringComparison.Ordinal));

        var run = await batch.Run(command, ReservationBatchPermissions.All);

        run.Status.Should().BeTrue(run.Message + r.Errors);
        var id = run.Data!.BatchIds.Single();
        Items(id, EBatchItemResult.Processed).Should().Be(2, "cả hai phòng Check-out (trước khi sửa: 101 bị từ chối «giờ đã khoá»)");
        _rig.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE ReservationId = {reservation} AND Status = 4").Should().Be(2);
        OutAt(r102, T.AddHours(11)).Should().Be(1, "phòng không có tiền giờ / phụ phí dùng giờ rời CHUNG");
        if (hasChargedTo)
            OutAt(r101, chargedTo).Should().Be(1, "giờ trả = giờ ra đã tính tiền (R-06-07-6), không phải giờ chung");
        else
            OutAt(r101, T.AddHours(11)).Should().Be(0, "EAL_IN: không nhận giờ chung — máy chủ tự lấy giờ mặc định như hộp Check-out đơn");
    }

    [Fact]
    public async Task ThuLaiLoCu_DongPhuPhiLoi_ChayLaiKhongNhanGioChung_Qua()
    {
        var (reservation, r101, r102) = Staying(missingNight101: true);   // 101 thiếu tiền đêm 21/11 ⇒ dòng 101 Lỗi ở lần chạy đầu
        var chargedTo = T.AddHours(13);
        Charged(reservation, r101, "EAL_OUT", chargedTo);
        var (r, batch, _, _) = _rig.Request();
        var first = await batch.Run(CheckOut(reservation, "lo-co-rt", r101, r102), ReservationBatchPermissions.All);
        first.Status.Should().BeTrue(first.Message + r.Errors);
        var id = first.Data!.BatchIds.Single();
        Items(id, EBatchItemResult.Error).Should().Be(1, "dòng 101 Lỗi (thiếu tiền phòng)");
        OutAt(r102, T.AddHours(11)).Should().Be(1);

        Rig.SeedPrice(r101, T, 0, physicalRoom: Rig.Room101, status: 3);   // sửa nguyên nhân; tham số lô (giờ rời chung 11:00) giữ nguyên trong lô cũ
        var retry = await batch.Retry(new ReservationBatchRetryCommand { BatchId = id, RequestId = "rt-co-1", AcknowledgedWarnings = true }, ReservationBatchPermissions.All);

        retry.Status.Should().BeTrue(retry.Message + r.Errors);
        retry.Data!.Status.Should().Be(EBatchStatus.Completed);
        Items(id, EBatchItemResult.Processed).Should().Be(2);
        OutAt(r101, chargedTo).Should().Be(1, "Thử lại cũng không áp giờ chung cho phòng đã có phụ phí về muộn");
    }

    // ─────────────── Mục 1 (đường lô): Đổi ngày trả khách Checkin quá hạn ───────────────

    [Fact]
    public async Task DoiNgayTraLo_KhachCheckinQuaHanHomNay_KhachKhacNhanHomNay_KhongHetPhongOan()
    {
        var start = T.AddDays(-1).AddHours(14);
        var (reservation, g) = Rig.SeedBooking("BK-2026-00001", roomId: Rig.Room101, checkIn: start, days: 1);   // 20/11 14:00 → 21/11 12:00, quá hạn hôm nay
        Rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{ReservationRig.Text(start)}', StatusDateSystem = '{start:yyyy-MM-dd}' WHERE Id = {g}");
        Rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");
        Rig.SeedBooking("BK-2026-00002", checkIn: T.AddHours(14), days: 1);   // B chưa xếp 21/11 14:00 → 22/11 12:00
        var (r, batch, _, _) = _rig.Request();
        var command = new ReservationBatchRunCommand
        {
            ReservationId = reservation, OperationType = EReservationBatchOperation.ChangeCheckOutDate, ReservationRoomIds = [g], AcknowledgedWarnings = true, RequestId = "lo-ngay-qh",
            NewCheckOutDate = T.AddDays(1),
        };

        var run = await batch.Run(command, ReservationBatchPermissions.All);

        run.Status.Should().BeTrue(run.Message + r.Errors);
        Items(run.Data!.BatchIds.Single(), EBatchItemResult.Processed).Should().Be(1, "trước khi sửa: dòng Lỗi HET_PHONG oan");
        _rig.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {g} AND CheckOutTime = '{ReservationRig.Text(T.AddDays(1).AddHours(12))}'").Should().Be(1);
    }

    public void Dispose() => _rig.Dispose();
}
