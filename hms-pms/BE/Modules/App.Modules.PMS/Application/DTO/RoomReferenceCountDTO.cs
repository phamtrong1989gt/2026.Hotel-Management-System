namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng đếm tham chiếu của phòng (GET CountReferences/{id}; R-02-05-14/15, DC-12): bảng nào tham chiếu bao nhiêu dòng. Chỉ trả bảng có <see cref="Count"/> &gt; 0; hai bảng nối RoomConnection / RoomAdvancedNote KHÔNG tính (xoá cùng phòng).</summary>
public class RoomReferenceCountDTO
{
    /// <summary>Tên bảng tham chiếu (ReservationRoom · ReservationRoomPrice · RoomMoveHistory · StayDeclaration · RoomBlock · Transaction · Complaint · BatchOperationItem).</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Số dòng tham chiếu phòng ở bảng đó.</summary>
    public int Count { get; set; }
}
