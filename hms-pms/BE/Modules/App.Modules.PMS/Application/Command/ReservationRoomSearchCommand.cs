using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đọc bảng Danh sách phòng của một đơn (VW-03 trong tiến trình; R-06-01-13/14/22): lọc, sắp, phân trang ở máy chủ (20 / 50 / 100, mặc định 50).</summary>
public class ReservationRoomSearchCommand : BaseSearchPagedCommand
{
    /// <summary>Đơn cần xem (bắt buộc).</summary>
    public int ReservationId { get; set; }

    /// <summary>Trạng thái phòng-đơn.</summary>
    public EReservationRoomStatus? Status { get; set; }

    /// <summary>Loại phòng (một giá trị mỗi lần).</summary>
    public int? RoomTypeId { get; set; }

    /// <summary>Tầng.</summary>
    public int? FloorId { get; set; }

    /// <summary>Số phòng hoặc họ tên khách đang ở (tối đa 100 ký tự).</summary>
    public string? Keyword { get; set; }

    /// <summary>#114 — ô lọc cột «Phòng»: số phòng chứa chuỗi này (không phân biệt hoa thường / dấu; cắt khoảng trắng; dưới 2 ký tự = không lọc; tối đa 100 ký tự — R-06-01-5).</summary>
    public string? RoomCode { get; set; }

    /// <summary>#114 — ô lọc cột «Khách»: họ tên một khách ĐANG Ở của phòng-đơn chứa chuỗi này (không dấu, như <see cref="Keyword"/>; dưới 2 ký tự = không lọc; tối đa 100 ký tự).</summary>
    public string? GuestName { get; set; }

    /// <summary>Chỉ phòng-đơn chưa gán phòng.</summary>
    public bool? Unassigned { get; set; }

    /// <summary>Chỉ phòng-đơn chưa có khách.</summary>
    public bool? NoGuest { get; set; }

    /// <summary>Chỉ phòng-đơn Booked được gán phòng đang bị khoá hoặc ngừng sử dụng («cần xếp lại»).</summary>
    public bool? BlockedRoom { get; set; }
}
