using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Lịch sử đổi phòng của phòng-đơn đang ở (MOD-06 · M06-F06) — mỗi lần Đổi phòng một dòng, CHỈ GHI THÊM (BR-M06-005, BR-M06-074); bảng DO MODULE KHÁC SỞ HỮU (MOD-06); ở module Loại phòng (#10) chỉ là mô hình CHỈ ĐỌC để đếm tham chiếu
/// <c>FromRoomTypeId</c> + <c>ToRoomTypeId</c> (R-02-04-13, R-02-04-20, DC-12, luật B1–B2). KHÔNG có controller, dịch vụ, DTO ở đây. Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, BR-M06-002): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>.
/// <para>Cột theo <c>_architecture/sql-table/RoomMoveHistory.sql</c> (bảng nhật ký AUD2: chỉ <c>CreatedDate</c> / <c>CreatedUser</c>, không có <c>UpdatedDate</c> / <c>UpdatedUser</c> / <c>Status</c>). Bảng KHÔNG có khoá ngoại vật lý (A-60).</para>
/// </summary>
public class RoomMoveHistory : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Phòng-đơn được đổi (<see cref="ReservationRoom.Id"/>).</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Khách sạn (A-10) — bằng khách sạn của đơn, bất biến (BR-M06-002).</summary>
    public int HotelId { get; set; }

    /// <summary>Phòng cũ (<see cref="Room.Id"/>).</summary>
    public int FromRoomId { get; set; }

    /// <summary>Phòng mới (<see cref="Room.Id"/>), khác phòng cũ (BR-M06-069).</summary>
    public int ToRoomId { get; set; }

    /// <summary>Loại phòng của phòng cũ lúc đổi (<see cref="RoomType.Id"/>); NULL ở dòng cũ. Cột được đếm bởi hàm tham chiếu DC-12 của Loại phòng (chỉ mục <c>IX_RoomMoveHistory_FromRoomTypeId</c>); hàng NULL không tính.</summary>
    public int? FromRoomTypeId { get; set; }

    /// <summary>Loại phòng của phòng mới lúc đổi (<see cref="RoomType.Id"/>); NULL ở dòng cũ. Cột được đếm bởi hàm tham chiếu DC-12 của Loại phòng (chỉ mục <c>IX_RoomMoveHistory_ToRoomTypeId</c>); hàng NULL không tính.</summary>
    public int? ToRoomTypeId { get; set; }

    /// <summary>Thời điểm đổi theo giờ Việt Nam (UTC+7) lúc ghi.</summary>
    public DateTime MovedDate { get; set; }

    /// <summary>Ngày hệ thống lúc đổi, chỉ để tra cứu; NULL ở dòng cũ.</summary>
    public DateOnly? MovedDateSystem { get; set; }

    /// <summary>Lý do đổi phòng — bắt buộc, ≤ 500, đã bỏ khoảng trắng đầu / cuối (BR-M06-069).</summary>
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    /// <summary>Thời điểm ghi (AUD2).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người đổi phòng (AUD2) — 0 = Hệ thống (A-59).</summary>
    public int CreatedUser { get; set; }
}
