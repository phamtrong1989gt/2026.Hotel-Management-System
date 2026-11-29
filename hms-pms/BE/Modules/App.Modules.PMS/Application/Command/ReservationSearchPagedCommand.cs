using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tìm kiếm phân trang đơn (GET SearchPaged; F-06-01 R-06-01-3…10). <c>HotelId</c> KHÔNG có (suy từ vai trò, R-06-01-2). <c>PageSize</c> chỉ nhận 20 / 50 / 100 (dịch vụ từ chối giá trị khác, R-06-01-3);
/// hai khoảng ngày phải đủ hai đầu (≤ 366 ngày). Dịch vụ tự dựng điều kiện (không dùng <c>SearchBuilder</c>: từ khoá trải nhiều bảng).
/// </summary>
public class ReservationSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Trạng thái đơn 0…4; trống = Tất cả (R-06-01-4).</summary>
    public EReservationRoomStatus? Status { get; set; }

    /// <summary>Từ khoá (≥ 2 ký tự sau khi cắt, tối đa 100) — R-06-01-5/6.</summary>
    public string? Keyword { get; set; }

    /// <summary>Ngày nhận từ.</summary>
    public DateOnly? ArrivalFrom { get; set; }

    /// <summary>Ngày nhận đến.</summary>
    public DateOnly? ArrivalTo { get; set; }

    /// <summary>Ngày trả từ.</summary>
    public DateOnly? DepartureFrom { get; set; }

    /// <summary>Ngày trả đến.</summary>
    public DateOnly? DepartureTo { get; set; }

    /// <summary>Đối tác của đơn (kể cả đối tác Ngừng sử dụng).</summary>
    public int? PartnerId { get; set; }

    /// <summary>Chỉ đơn tạm giữ quá hạn (bấm dải cảnh báo, R-06-01-10).</summary>
    public bool? OnlyOverdueHold { get; set; }
}
