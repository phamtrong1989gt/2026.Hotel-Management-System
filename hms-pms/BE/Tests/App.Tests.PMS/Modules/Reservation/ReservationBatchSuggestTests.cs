using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// F-06-12 xếp phòng tự động: VW-19 thuần XÁC ĐỊNH (cặp thông nhau R-06-12-6, tham lam R-06-12-7, một phòng một lần R-06-12-8, giới hạn đã biết D91), gợi ý CHỈ ĐỌC + không giữ chỗ,
/// áp dụng qua khung lô (mỗi dòng gọi AssignRoom đơn lẻ), phòng vừa bị giữ ⇒ ERR-ROOM rồi Thử lại cùng phòng.
/// </summary>
public sealed class ReservationBatchSuggestTests : IDisposable
{
    private readonly ReservationBatchRig _rig = new();

    private ReservationRig Rig => _rig.Rig;

    [Fact]
    public void ThuatToan_GhepCapThongNhau_RoiThamLam_MotPhongMotLan_XacDinh()
    {
        var free = new Dictionary<int, List<int>> { [1] = [501, 502, 503], [2] = [501, 502, 503], [3] = [501, 502, 503] };
        var connected = new HashSet<(int, int)> { (502, 503), (503, 502) };

        var picks = ReservationBatchService.Suggest([1, 2, 3], free, connected);

        picks[1].Should().Be((502, true), "cặp (1,2): a đầu tiên của C(1) có phòng thông nhau thuộc C(2)");
        picks[2].Should().Be((503, true));
        picks[3].Should().Be((501, false), "phòng-đơn lẻ cuối nhận phòng đầu tiên chưa dùng");
        ReservationBatchService.Suggest([1, 2, 3], free, connected).Should().BeEquivalentTo(picks, "cùng đầu vào cho cùng kết quả");
    }

    [Fact]
    public void ThuatToan_GioiHanDaBiet_D91_KhongXepLai()
    {
        var free = new Dictionary<int, List<int>> { [1] = [501, 502], [2] = [501] };
        var picks = ReservationBatchService.Suggest([1], free, new HashSet<(int, int)>());
        var both = ReservationBatchService.Suggest([1, 2], new Dictionary<int, List<int>> { [1] = [501, 502], [2] = [501] }, new HashSet<(int, int)>());

        picks[1].RoomId.Should().Be(501);
        both.Should().NotContainKey(2, "P1 nhận 501 làm P2 hết phòng — thuật toán KHÔNG xếp lại (OQ-M06-058)");
    }

    [Fact]
    public async Task GoiY_ChiDoc_ThongNhau_ApDungQuaLo_PhongVuaBiGiu_ErrRoom_ThuLai()
    {
        var (reservation, r1) = Rig.SeedBooking("BK-2026-00001");
        var r2 = Rig.SeedRoom(reservation);
        Rig.Base.SeedRaw("RoomConnection", ("RoomId", Rig.Room101), ("ConnectedRoomId", Rig.Room102));
        var (r, batch, _, _) = _rig.Request();

        var suggestion = await batch.SuggestRooms(reservation);

        suggestion.Status.Should().BeTrue(suggestion.Message);
        suggestion.Data!.Rows.Select(x => (x.ReservationRoomId, x.RoomId, x.IsConnected)).Should().Equal((r1, Rig.Room101, true), (r2, Rig.Room102, true));
        (await batch.SuggestRooms(reservation)).Data!.Rows.Select(x => x.RoomId).Should().Equal(suggestion.Data.Rows.Select(x => x.RoomId));
        _rig.Count("SELECT COUNT(*) FROM \"ReservationRoom\" WHERE RoomId IS NOT NULL").Should().Be(0, "gợi ý KHÔNG ghi, KHÔNG giữ chỗ");

        var (holder, _) = Rig.SeedBooking("BK-2026-00002", roomId: Rig.Room102);   // đơn khác giữ 102 sau khi gợi ý
        var command = new ReservationBatchRunCommand
        {
            ReservationId = reservation, OperationType = EReservationBatchOperation.AutoAssign, RequestId = "lo-goi-y",
            Assignments = suggestion.Data.Rows.Select(x => new ReservationBatchAssignLine { ReservationRoomId = x.ReservationRoomId, RoomId = x.RoomId }).ToList(),
        };
        var applied = await batch.Run(command, ReservationBatchPermissions.All);

        applied.Status.Should().BeTrue(applied.Message + r.Errors);
        applied.Data!.Items.Select(x => x.ResultCode).Should().Equal(null, "ERR-ROOM");
        _rig.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {r1} AND RoomId = {Rig.Room101}").Should().Be(1);
        r.Events.Published.Count(x => x.Event is ReservationRoomAssignedEvent).Should().Be(1, "mỗi dòng Đã xử lý phát EV-02 của lệnh gán phòng đơn lẻ");

        Rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 2 WHERE ReservationId = {holder}");   // đơn giữ phòng huỷ
        var retry = await batch.Retry(new ReservationBatchRetryCommand { BatchId = applied.Data.BatchIds.Single(), RequestId = "rt-goi-y" }, ReservationBatchPermissions.All);
        retry.Data!.Status.Should().Be(EBatchStatus.Completed, "Thử lại cùng phòng cho dòng ERR-ROOM (A-137 mục 4)");
        _rig.Count($"SELECT COUNT(*) FROM \"ReservationRoom\" WHERE Id = {r2} AND RoomId = {Rig.Room102}").Should().Be(1);
    }

    [Fact]
    public async Task ApDung_ChonTrungPhong_TuChoi_KhongTaoLo()
    {
        var (reservation, r1) = Rig.SeedBooking("BK-2026-00001");
        var r2 = Rig.SeedRoom(reservation);
        var (_, batch, _, _) = _rig.Request();
        var duplicate = await batch.Run(new ReservationBatchRunCommand
        {
            ReservationId = reservation, OperationType = EReservationBatchOperation.AutoAssign, RequestId = "lo-trung",
            Assignments = [new() { ReservationRoomId = r1, RoomId = Rig.Room101 }, new() { ReservationRoomId = r2, RoomId = Rig.Room101 }],
        }, ReservationBatchPermissions.All);

        duplicate.Status.Should().BeFalse();
        duplicate.Message.Should().Contain("đã chọn cho phòng-đơn khác");
        _rig.Count("SELECT COUNT(*) FROM \"BatchOperation\"").Should().Be(0);
    }

    public void Dispose() => _rig.Dispose();
}
