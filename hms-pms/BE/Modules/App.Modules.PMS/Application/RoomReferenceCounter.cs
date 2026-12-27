using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Cài đặt <see cref="IRoomReferenceCounter"/>: gọi <c>CountByRoomAsync</c> của tám repository (mỗi bảng một câu GROUP BY — R-02-05-14, DC-12). Hai bảng nối RoomConnection / RoomAdvancedNote KHÔNG đếm.</summary>
public sealed class RoomReferenceCounter : IRoomReferenceCounter
{
    /// <summary>Các cột tham chiếu mà Xoá đếm (A-238, K1-9) — thêm câu đếm thì thêm cặp ở đây; test canh đối chiếu với DDL.</summary>
    public static readonly IReadOnlyList<CatalogReferenceColumn> ReferenceColumns =
        [new("ReservationRoom", "RoomId"), new("ReservationRoomPrice", "RoomId"), new("RoomMoveHistory", "FromRoomId"), new("RoomMoveHistory", "ToRoomId"), new("StayDeclaration", "RoomId"), new("RoomBlock", "RoomId"), new("Transaction", "RoomId"), new("Complaint", "RoomId"), new("BatchOperationItem", "TargetId")];

    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IReservationRoomPriceRepository _prices;
    private readonly IRoomMoveHistoryRepository _moves;
    private readonly IStayDeclarationRepository _declarations;
    private readonly IRoomBlockRepository _blocks;
    private readonly ITransactionRepository _transactions;
    private readonly IComplaintRepository _complaints;
    private readonly IBatchOperationItemRepository _batchItems;

    /// <summary>Hàm làm gì: khởi tạo bộ đếm với tám repository tham chiếu phòng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="reservationRooms">Phòng-đơn.</param>
    /// <param name="prices">Dòng giá theo phòng.</param>
    /// <param name="moves">Lịch sử đổi phòng.</param>
    /// <param name="declarations">Khai báo lưu trú.</param>
    /// <param name="blocks">Khoá phòng.</param>
    /// <param name="transactions">Giao dịch.</param>
    /// <param name="complaints">Khiếu nại.</param>
    /// <param name="batchItems">Dòng lô (chỉ lô Buồng phòng được đếm — bộ đếm truyền <see cref="HousekeepingRules.OperationTypePrefix"/> cho repository để lọc loại lô).</param>
    public RoomReferenceCounter(
        IReservationRoomRepository reservationRooms,
        IReservationRoomPriceRepository prices,
        IRoomMoveHistoryRepository moves,
        IStayDeclarationRepository declarations,
        IRoomBlockRepository blocks,
        ITransactionRepository transactions,
        IComplaintRepository complaints,
        IBatchOperationItemRepository batchItems)
    {
        _reservationRooms = reservationRooms;
        _prices = prices;
        _moves = moves;
        _declarations = declarations;
        _blocks = blocks;
        _transactions = transactions;
        _complaints = complaints;
        _batchItems = batchItems;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Tập rỗng ⇒ kết quả rỗng, không đọc CSDL. Thứ tự bảng cố định theo <see cref="RoomReferenceCounts"/> (phòng-đơn trước, dòng lô cập nhật buồng phòng sau cùng — bảng nền tảng, chỉ tính dòng của lô Buồng phòng).</remarks>
    public async Task<RoomReferenceCounts> CountAsync(IReadOnlyCollection<int> roomIds, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roomIds);
        var ids = roomIds.Distinct().ToList();
        if (ids.Count == 0)
            return new RoomReferenceCounts([]);

        return new RoomReferenceCounts(
        [
            (RoomReferenceCounts.TableReservationRoom, await _reservationRooms.CountByRoomAsync(ids, ct)),
            (RoomReferenceCounts.TableReservationRoomPrice, await _prices.CountByRoomAsync(ids, ct)),
            (RoomReferenceCounts.TableRoomMoveHistory, await _moves.CountByRoomAsync(ids, ct)),
            (RoomReferenceCounts.TableStayDeclaration, await _declarations.CountByRoomAsync(ids, ct)),
            (RoomReferenceCounts.TableRoomBlock, await _blocks.CountByRoomAsync(ids, ct)),
            (RoomReferenceCounts.TableTransaction, await _transactions.CountByRoomAsync(ids, ct)),
            (RoomReferenceCounts.TableComplaint, await _complaints.CountByRoomAsync(ids, ct)),
            (RoomReferenceCounts.TableBatchOperationItem, await _batchItems.CountByRoomAsync(ids, HousekeepingRules.OperationTypePrefix, ct)),
        ]);
    }
}
