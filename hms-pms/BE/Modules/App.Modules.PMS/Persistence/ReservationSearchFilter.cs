using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Bộ lọc danh sách đơn (F-06-01 R-06-01-3…8, -10) do dịch vụ dựng sau khi đã kiểm đầu vào; repository chỉ áp. Tất cả điều kiện thoả ĐỒNG THỜI; khoảng ngày theo PHẦN NGÀY, hai đầu tính cả.
/// </summary>
public sealed class ReservationSearchFilter
{
    /// <summary>Trạng thái đơn (0…4); null = Tất cả.</summary>
    public EReservationRoomStatus? Status { get; set; }

    /// <summary>Từ khoá đã cắt (≥ 2 ký tự) — khớp chứa, không phân biệt hoa thường và dấu; null = không tìm.</summary>
    public string? Keyword { get; set; }

    /// <summary>Dãy chữ số của từ khoá (≥ 2 chữ số) để so với <c>OrdererPhone</c> đã bỏ ký tự không phải chữ số (R-06-01-6); null = không so.</summary>
    public string? PhoneDigits { get; set; }

    /// <summary>Ngày nhận từ (phần ngày của <c>CheckInTime</c>).</summary>
    public DateTime? ArrivalFrom { get; set; }

    /// <summary>Ngày nhận đến (gồm).</summary>
    public DateTime? ArrivalTo { get; set; }

    /// <summary>Ngày trả từ (phần ngày của <c>CheckOutTime</c>).</summary>
    public DateTime? DepartureFrom { get; set; }

    /// <summary>Ngày trả đến (gồm).</summary>
    public DateTime? DepartureTo { get; set; }

    /// <summary>Đối tác của đơn; null = không lọc.</summary>
    public int? PartnerId { get; set; }

    /// <summary>Chỉ đơn tạm giữ QUÁ HẠN tính tới thời điểm này (UTC+7): <c>IsHold</c>, còn phòng-đơn Booked, <c>HoldUntil</c> không sau thời điểm (R-06-01-10); null = không lọc.</summary>
    public DateTime? OverdueHoldAt { get; set; }

    /// <summary>Cột sắp (đã qua danh sách cho phép).</summary>
    public string SortBy { get; set; } = "Id";

    /// <summary>Chiều sắp tăng.</summary>
    public bool Ascending { get; set; }

    /// <summary>Trang (từ 1).</summary>
    public int Page { get; set; } = 1;

    /// <summary>Số dòng mỗi trang (20 / 50 / 100).</summary>
    public int PageSize { get; set; } = 50;
}
