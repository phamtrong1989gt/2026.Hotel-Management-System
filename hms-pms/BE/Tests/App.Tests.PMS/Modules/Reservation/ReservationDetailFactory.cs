using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;
using App.Tests.PMS.HotelScope;
using App.Tests.PMS.Modules.Hotel;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using PTCore.Modules.Category.Domain;
using PTCore.Modules.Category.Persistence;
using System.Linq.Expressions;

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
            new ReservationRoomCustomerRepository(db, cache, hotel), new RoomRepository(db, cache, hotel), new RoomMoveHistoryRepository(db, cache, hotel), new BatchOperationRepository(db, cache, hotel), new BatchOperationItemRepository(db, cache),
            reservations, new ReservationLogRepository(db, cache), r.BalanceView, new FolioTransactionView(new TransactionRepository(db, cache, hotel)),
            new TimeSystemView(new TimeSystemRepository(db, cache, hotel), hotel), new NoOpUserMappingService(),
            new StayDeclarationDueView(new StayDeclarationRepository(db, cache, hotel), new StayDeclarationSettingRepository(db, cache, hotel), Nationalities()), new RoomTypeRepository(db, cache, hotel));
    }

    /// <summary>Hàm làm gì: danh mục quốc tịch của lõi (bản giả): Id 1 = Việt Nam, Id 2 = Hoa Kỳ. Tham số: không. Trả về: repository. Tác dụng phụ: không.</summary>
    /// <returns>Repository giả.</returns>
    public static INationalityRepository Nationalities()
    {
        var mock = new Mock<INationalityRepository>();
        mock.Setup(x => x.GetAllAsync(It.IsAny<Expression<Func<Nationality, bool>>>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync([new Nationality { Id = 1, Code = "VN", Name = "Việt Nam", IsMainCurrency = true }, new Nationality { Id = 2, Code = "US", Name = "Hoa Kỳ" }]);
        return mock.Object;
    }
}
