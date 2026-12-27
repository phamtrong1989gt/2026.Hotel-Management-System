using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using FluentAssertions;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// XEM TRƯỚC lô Check-out phải nêu ngay vướng Folio (GATE-03) thay vì để lỗi lúc chạy: bill của phòng còn số dư, tiền phòng chưa ghi, và Folio chung (MAIN) còn số dư khi trả phòng cuối (R-08-09-35).
/// </summary>
public sealed class ReservationBatchCheckOutPreviewTests : IDisposable
{
    private static readonly DateTime T = ReservationRig.Today;
    private readonly ReservationBatchRig _rig = new();

    private ReservationRig Rig => _rig.Rig;

    public void Dispose() => _rig.Dispose();

    /// <summary>Đơn hai phòng đang ở 101 · 102 từ hôm qua 14:00 (trả ngày mai); đêm hôm qua giá <paramref name="price101"/> / 0, chưa ghi tiền phòng khi giá &gt; 0.</summary>
    private (int Reservation, int R101, int R102) Staying(decimal price101 = 0)
    {
        var start = T.AddDays(-1).AddHours(14);
        var (reservation, r101) = Rig.SeedBooking("BK-2026-00001", roomId: Rig.Room101, checkIn: start, days: 2);
        var r102 = Rig.SeedRoom(reservation, roomId: Rig.Room102, checkIn: start, days: 2);
        Rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3, ActualCheckInTime = '{ReservationRig.Text(start)}', StatusDateSystem = '{start:yyyy-MM-dd}' WHERE ReservationId = {reservation}");
        Rig.Base.Execute($"UPDATE \"Reservation\" SET Status = 3 WHERE Id = {reservation}");
        for (var night = T.AddDays(-1); night < T.AddDays(1); night = night.AddDays(1))
        {
            Rig.SeedPrice(r101, night, night < T ? price101 : 0, physicalRoom: Rig.Room101, status: 3);
            Rig.SeedPrice(r102, night, 0, physicalRoom: Rig.Room102, status: 3);
        }
        return (reservation, r101, r102);
    }

    private static ReservationBatchRunCommand CheckOut(int reservation, string requestId, params int[] rooms) => new()
    {
        ReservationId = reservation, OperationType = EReservationBatchOperation.CheckOut, ReservationRoomIds = [.. rooms], AcknowledgedWarnings = true, RequestId = requestId,
        ActualCheckOutTime = T.AddHours(11), Reason = "Khách trả sớm",
    };

    private async Task<List<ReservationBatchPreviewRowDTO>> Rows(int reservation, params int[] rooms)
    {
        var (_, batch, _, _) = _rig.Request();
        var preview = await batch.Preview(CheckOut(reservation, "xem-" + string.Join("-", rooms), rooms), ReservationBatchPermissions.All);
        preview.Status.Should().BeTrue(preview.Message);
        return preview.Data!.Rows;
    }

    private bool Runnable(ReservationBatchPreviewRowDTO row) => row.Level is EReservationBatchRowLevel.Valid or EReservationBatchRowLevel.Warning;

    [Fact]
    public async Task Preview_blocks_a_room_whose_folio_still_has_a_balance()
    {
        var (reservation, r101, r102) = Staying();
        Rig.SeedTransaction(reservation, r101, r101, 500_000);

        var rows = await Rows(reservation, r101, r102);

        var blocked = rows.Single(x => x.ReservationRoomId == r101);
        blocked.Level.Should().Be(EReservationBatchRowLevel.Block);
        blocked.Code.Should().Be(ReservationBatchRules.CodeFolioBlocked);
        blocked.Message.Should().Contain("còn");
        Runnable(rows.Single(x => x.ReservationRoomId == r102)).Should().BeTrue("Folio của phòng còn lại bằng 0 và đơn còn phòng mở");
    }

    [Fact]
    public async Task Preview_blocks_a_room_with_unposted_room_charge()
    {
        var (reservation, r101, r102) = Staying(price101: 100_000);

        var rows = await Rows(reservation, r101, r102);

        rows.Single(x => x.ReservationRoomId == r101).Code.Should().Be(ReservationBatchRules.CodeFolioBlocked);
        Runnable(rows.Single(x => x.ReservationRoomId == r102)).Should().BeTrue();
    }

    [Fact]
    public async Task Preview_blocks_only_the_last_room_when_the_main_folio_has_a_balance()
    {
        var (reservation, r101, r102) = Staying();
        Rig.SeedTransaction(reservation, null, null, 300_000);

        var all = await Rows(reservation, r101, r102);
        Runnable(all[0]).Should().BeTrue();
        all[^1].Level.Should().Be(EReservationBatchRowLevel.Block);
        all[^1].Code.Should().Be(ReservationBatchRules.CodeFolioLastRoom, "giao diện phân biệt với vướng Folio của riêng phòng");
        all[^1].Message.Should().Contain("sổ quỹ chung");

        var one = await Rows(reservation, r101);
        Runnable(one.Single()).Should().BeTrue("còn phòng khác đang ở nên Folio chung chưa phải về 0");
        Runnable((await Rows(reservation, r102)).Single()).Should().BeTrue("phòng bị khoá khi chọn hết vẫn trả được khi phòng kia ở lại");
    }

    [Fact]
    public async Task Run_checks_out_the_first_room_and_leaves_the_blocked_last_room_in_house()
    {
        var (reservation, r101, r102) = Staying();
        Rig.SeedTransaction(reservation, null, null, 300_000);
        var (_, batch, _, _) = _rig.Request();

        var result = await batch.Run(CheckOut(reservation, "chay-main", r101, r102), ReservationBatchPermissions.All);

        result.Status.Should().BeTrue(result.Message);
        _rig.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {r101} AND Status = 4").Should().Be(1);
        _rig.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {r102} AND Status = 3").Should().Be(1);
    }
}
