using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả đếm tham chiếu DC-12 của một tập phòng (R-02-05-14): với mỗi bảng (ReservationRoom · ReservationRoomPrice · RoomMoveHistory · StayDeclaration · RoomBlock · Transaction · Complaint · BatchOperationItem) là từ điển «RoomId → số dòng».
/// Hai bảng nối RoomConnection / RoomAdvancedNote KHÔNG tính (bị xoá cùng phòng — R-02-05-14).
/// </summary>
public sealed class RoomReferenceCounts
{
    /// <summary>Tên bảng — phòng-đơn (<c>ReservationRoom.RoomId</c>).</summary>
    public const string TableReservationRoom = "ReservationRoom";

    /// <summary>Tên bảng — dòng giá theo phòng (<c>ReservationRoomPrice.RoomId</c>).</summary>
    public const string TableReservationRoomPrice = "ReservationRoomPrice";

    /// <summary>Tên bảng — lịch sử đổi phòng (<c>RoomMoveHistory.FromRoomId</c> / <c>ToRoomId</c>).</summary>
    public const string TableRoomMoveHistory = "RoomMoveHistory";

    /// <summary>Tên bảng — khai báo lưu trú (<c>StayDeclaration.RoomId</c>).</summary>
    public const string TableStayDeclaration = "StayDeclaration";

    /// <summary>Tên bảng — khoá phòng (<c>RoomBlock.RoomId</c>).</summary>
    public const string TableRoomBlock = "RoomBlock";

    /// <summary>Tên bảng — giao dịch (<c>Transaction.RoomId</c>).</summary>
    public const string TableTransaction = "Transaction";

    /// <summary>Tên bảng — khiếu nại (<c>Complaint.RoomId</c>).</summary>
    public const string TableComplaint = "Complaint";

    /// <summary>Tên bảng — dòng lô cập nhật buồng phòng (<c>BatchOperationItem.TargetId</c> của lô có <c>OperationType</c> bắt đầu «HousekeepingStatus.» — R-02-05-14).</summary>
    public const string TableBatchOperationItem = "BatchOperationItem";

    private readonly List<(string Table, Dictionary<int, int> Counts)> _tables;

    /// <summary>Hàm làm gì: dựng kết quả từ các bảng đã đếm theo thứ tự hiển thị. Tham số: <paramref name="tables"/> — (tên bảng, đếm theo phòng). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="tables">Các bảng đã đếm.</param>
    public RoomReferenceCounts(IEnumerable<(string Table, Dictionary<int, int> Counts)> tables)
    {
        _tables = [.. tables];
    }

    /// <summary>Hàm làm gì: tổng số dòng tham chiếu một phòng ở mọi bảng. Tham số: <paramref name="roomId"/> — Id phòng. Trả về: tổng (0 khi không có). Tác dụng phụ: không.</summary>
    /// <param name="roomId">Id phòng.</param>
    /// <returns>Tổng số tham chiếu.</returns>
    public int Total(int roomId) => _tables.Sum(t => t.Counts.GetValueOrDefault(roomId));

    /// <summary>Hàm làm gì: các dòng «bảng — số dòng» của một phòng (chỉ bảng có số &gt; 0), theo thứ tự cố định. Tham số: <paramref name="roomId"/> — Id phòng. Trả về: danh sách DTO. Tác dụng phụ: không.</summary>
    /// <param name="roomId">Id phòng.</param>
    /// <returns>Các dòng đếm theo bảng.</returns>
    public List<RoomReferenceCountDTO> ToItems(int roomId)
        => _tables
            .Where(t => t.Counts.GetValueOrDefault(roomId) > 0)
            .Select(t => new RoomReferenceCountDTO { TableName = t.Table, Count = t.Counts[roomId] })
            .ToList();
}
