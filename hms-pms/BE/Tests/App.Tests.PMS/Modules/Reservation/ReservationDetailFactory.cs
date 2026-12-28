using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using Microsoft.Extensions.Caching.Memory;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Dựng <see cref="ReservationDetailService"/> (B3 · B4 · B5 của hộp chi tiết đơn 2026-12-03) trên CÙNG CSDL SQLite / ngữ cảnh khách sạn của một <see cref="ReservationRequest"/>: VW-06 / VW-05 của Folio THẬT
/// (test hành vi tiền — lessons #3), nhật ký <c>adm.Log</c> thật của rig.
/// </summary>
public static class ReservationDetailFactory
{
    /// <summary>Hàm làm gì: dựng dịch vụ đọc hộp chi tiết cho request. Tham số: request của <see cref="ReservationRig"/>. Trả về: dịch vụ. Tác dụng phụ: không.</summary>
    /// <param name="r">Request đã dựng.</param>
    /// <returns>Dịch vụ đọc.</returns>
    public static ReservationDetailService Detail(ReservationRequest r)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var db = r.Db;
        var hotel = r.Hotel;
        var reservations = new ReservationRepository(db, cache, hotel);
        return new ReservationDetailService(
            new ListLogger<ReservationDetailService>(), reservations, new ReservationRoomRepository(db, cache, hotel), new ReservationRoomPriceRepository(db, cache, hotel),
            new RoomRepository(db, cache, hotel), new RoomMoveHistoryRepository(db, cache, hotel), new BatchOperationRepository(db, cache, hotel), new BatchOperationItemRepository(db, cache),
            reservations, new ReservationLogRepository(db, cache), r.BalanceView, new FolioTransactionView(new TransactionRepository(db, cache, hotel)),
            new TimeSystemView(new TimeSystemRepository(db, cache, hotel), hotel), new NoOpUserMappingService(), new RoomTypeRepository(db, cache, hotel));
    }
}
