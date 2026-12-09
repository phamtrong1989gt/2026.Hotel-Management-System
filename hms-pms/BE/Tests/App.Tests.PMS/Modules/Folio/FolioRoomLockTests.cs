using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// ĐỢT 3 (A-136 mục 4 — drift từ review #28 đợt 3 / A-134): MỌI lệnh ghi giao dịch của Folio khoá CHIA SẺ phòng-đơn của đơn NGAY SAU khoá <c>Reservation</c> và TRƯỚC khi đọc trạng thái / INSERT — cùng thứ tự Reservation → ReservationRoom của K07 / K10
/// (không khoá vòng). Ca chen: hoàn tác Check-in (K10) commit đúng lúc Folio xin khoá phòng-đơn ⇒ Folio đọc trạng thái DƯỚI khoá và bị chặn (một trong hai bị chặn).
/// Bản khoá giả ghi riêng lần khoá phòng-đơn kèm VỊ TRÍ trong nhật ký chung («@2» = ngay sau time + reservation).
/// </summary>
public sealed class FolioRoomLockTests : IDisposable
{
    private readonly FolioRig _rig = new();

    public FolioRoomLockTests() => _rig.SetHotel();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Đổi trạng thái phòng-đơn trên CÙNG kết nối / giao dịch SQLite của yêu cầu (giả giao dịch khác đã commit trước khi khoá được cấp).</summary>
    private void SetStatusInTx(FolioRequest request, EReservationRoomStatus status)
        => request.Db.Database.ExecuteSql($"UPDATE \"ReservationRoom\" SET Status = {(int)status} WHERE Id = {_rig.Room}");

    [Fact]
    public async Task GhiDichVu_KhoaPhongDon_SauReservation_TruocMoiKhoaKhac_TrongGiaoDich()
    {
        var request = _rig.Request();

        await _rig.PostAsync(request, _rig.WaterService, 1, "lock-1");

        request.Locks.RoomLocks.Should().Equal([$"rooms:{_rig.Reservation}:S:tx=True@2"], "khoá phòng-đơn ngay sau time + reservation (vị trí 2 của nhật ký chung), trong giao dịch");
        request.Journal[1].Should().Be($"reservation:{_rig.Reservation}:S:tx=True");
    }

    [Fact]
    public async Task HuyGiaoDich_CungKhoaPhongDon_TruocKhoaGiaoDichGoc()
    {
        var request = _rig.Request();
        var id = await _rig.PostAsync(request, _rig.WaterService, 1, "lock-2");
        request.Locks.RoomLocks.Clear();
        request.Journal.Clear();

        (await request.Service.CancelTransaction(_rig.Cancel("lock-3", "Sai", id))).Status.Should().BeTrue();

        var position = int.Parse(request.Locks.RoomLocks.Single().Split('@')[1]);
        request.Journal.FindIndex(x => x.StartsWith("transactions:")).Should().BeGreaterThanOrEqualTo(position, "phòng-đơn khoá TRƯỚC giao dịch gốc (thứ tự chung)");
    }

    [Fact]
    public async Task HoanTacCheckinChen_TruocKhiFolioDuocKhoa_GhiTienPhongBiChan_KhongGhi()
    {
        var roomDay = _rig.SeedBound(FolioRules.BindingRoomDay);
        _rig.SeedNight(_rig.Room, 700_000m);
        var request = _rig.Request();
        request.Locks.OnRoomsLock = _ => SetStatusInTx(request, EReservationRoomStatus.Booked);   // K10 commit ngay trước khi khoá S của Folio được cấp

        var r = await request.Service.PostRoomCharge(FolioDot3Kit.RoomCharge(FolioRules.BindingRoomDay, "race-1", (_rig.Room, 700_000m)));

        r.Data.Rows.Single().ResultCode.Should().Be(FolioRules.RowNotCheckin, "trạng thái đọc DƯỚI khoá phòng-đơn ⇒ thấy Booked");
        _rig.Transactions().Should().Be(0, "một trong hai bị chặn: không lọt giao dịch tiền phòng cho phòng-đơn đã hoàn tác");
        _ = roomDay;
    }

    [Fact]
    public async Task HoanTacCheckinChen_GhiDichVuThuong_FolioPhongKhongConMo_BiChan()
    {
        var request = _rig.Request();
        request.Locks.OnRoomsLock = _ => SetStatusInTx(request, EReservationRoomStatus.Checkout);   // K07 commit chen

        var r = await request.Service.PostService(_rig.Service(_rig.WaterService, 1, "race-2"));

        r.Status.Should().BeFalse();
        r.Data.ResultCode.Should().Be(FolioRules.CodeRoomState);
        _rig.Transactions().Should().Be(0);
    }
}
