using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.Modules.Reservation;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Persistence.Base;
using Rig = App.Tests.PMS.Modules.Reservation.ReservationRig;

namespace App.Tests.PMS.Modules.RoomChange;

/// <summary>
/// Lớp khoá THẬT <see cref="RoomStockLock"/> (đề bài «tồn phòng» 2026-12-26, vòng sửa mục 1): mọi test khác dùng khoá GIẢ <c>RecordingRoomStockLock</c> nên đảo thứ tự khoá vẫn xanh — ở đây dựng <c>RoomStockLock</c> thật trên
/// <c>IReservationRowLock</c> giả ghi THỨ TỰ + tham số (<see cref="FakeReservationRowLock"/>) và HotelRepository thật của giàn. Đỏ khi: đảo khoá Tồn lên trước ngày hệ thống, bỏ khoá ngày hệ thống, đổi độc quyền thành chia sẻ,
/// gọi khoá phòng với danh sách rỗng, bỏ cộng 5 giây vào CF-31 (trống = 60 ⇒ 65 giây).
/// </summary>
public sealed class RoomStockLockOrderTests : IDisposable
{
    private readonly Rig _rig = new();
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    public void Dispose()
    {
        _cache.Dispose();
        _rig.Dispose();
    }

    private (RoomStockLock Lock, ReservationRequest Request) Build(int department = Rig.Dept1)
    {
        var request = _rig.Request(department);
        return (new RoomStockLock(request.Locks, new HotelRepository(request.Db, _cache), request.Hotel), request);
    }

    [Fact]
    public async Task LockAsync_DungThuTuKhoaCuaDatPhong_NgayHeThongChiaSe_RoiKhoaTon_RoiPhongDocQuyenIdTangDan()
    {
        var (stockLock, request) = Build();

        await stockLock.LockAsync([_rig.Room102, _rig.Room101]);

        request.Journal.Should().Equal(["date:65:tx=False", "availability:65:tx=False", $"rooms:{_rig.Room101},{_rig.Room102}:{RowLockMode.Exclusive}"],
            "TimeSystem (chia sẻ) → khoá Tồn → Room (ĐỘC QUYỀN, Id tăng dần) — đúng thứ tự của Đặt phòng; Đóng ngày giữ X TimeSystem rồi mới khoá Room nên đảo thứ tự là vòng chờ");
    }

    [Fact]
    public async Task LockAsync_DanhSachPhongRong_KhongGoiKhoaPhong_ChiNgayHeThongVaKhoaTon()
    {
        var (stockLock, request) = Build();

        await stockLock.LockAsync([]);

        request.Journal.Should().Equal(["date:65:tx=False", "availability:65:tx=False"], "ngừng sử dụng loại phòng chỉ cần khoá tồn — KHÔNG khoá hàng phòng nào");
    }

    [Fact]
    public async Task LockAsync_ThoiHanChoLaCF31CongNamGiay_TrongLa60_DatGiaTriKhacLaGiaTriDo()
    {
        _rig.Base.Execute("UPDATE \"Hotel\" SET GateRunTimeoutSeconds = 120 WHERE Id = 1");
        var (stockLock, request) = Build();

        await stockLock.LockAsync([_rig.Room101]);

        request.Journal.Should().Equal(["date:125:tx=False", "availability:125:tx=False", $"rooms:{_rig.Room101}:{RowLockMode.Exclusive}"], "(CF-31 = 120) + 5 giây = 125 — cả ba khoá cùng một thời hạn");
    }

    [Fact]
    public async Task LockAsync_TraNgayHeThongDocDuoiKhoa_ChuaCoDongNgayHeThong_TraNullVaVanLayKhoaTiep()
    {
        var (stockLock, request) = Build();
        (await stockLock.LockAsync([_rig.Room101])).Should().Be(Rig.Today, "ngày hệ thống đọc dưới khoá chia sẻ");

        var (otherLock, otherRequest) = Build(Rig.Dept2);   // khách sạn 2 chưa có dòng TimeSystem
        (await otherLock.LockAsync([_rig.OtherRoom])).Should().BeNull();
        otherRequest.Journal.Should().Equal(["date:65:tx=False", "availability:65:tx=False", $"rooms:{_rig.OtherRoom}:{RowLockMode.Exclusive}"], "chưa có ngày hệ thống ⇒ đi tiếp (hàm kiểm tồn sẽ tự chặn fail-closed)");
        request.Journal.Should().HaveCount(3);
    }

    [Fact]
    public async Task LockAsync_ChoNgayHeThongQuaHan_Nem_KhongLayKhoaTonVaPhong()
    {
        var (stockLock, request) = Build();
        request.Locks.TimeoutOnSystemDate = true;

        var act = async () => await stockLock.LockAsync([_rig.Room101]);

        await act.Should().ThrowAsync<ReservationLockTimeoutException>();
        request.Journal.Should().Equal(["date:65:tx=False"], "khoá đầu bận ⇒ dừng, không lấy tiếp khoá nào");
    }
}
