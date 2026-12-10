using System.Linq.Expressions;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Bộ lọc danh sách đơn (F-06-01 R-06-01-3…8, -10) do dịch vụ dựng sau khi đã kiểm đầu vào; repository chỉ áp. Tất cả điều kiện thoả ĐỒNG THỜI; khoảng ngày theo PHẦN NGÀY, hai đầu tính cả.
/// ĐỔI 2026-12-03 (decisions #94.1): điều kiện trên CỘT của đơn (trạng thái, đối tác, ô lọc cột, tra cứu nâng cao) nằm ở <see cref="Predicate"/> do bộ tìm chuẩn của lõi dựng; phần còn lại là tiêu chí trải bảng khác.
/// </summary>
public sealed class ReservationSearchFilter
{
    /// <summary>Điều kiện trên cột của đơn do <c>SearchBuilder.BuildPredicate</c> của lõi dựng (ô lọc cột + tra cứu nâng cao); null = không lọc.</summary>
    public Expression<Func<Reservation, bool>>? Predicate { get; set; }

    /// <summary>Ô lọc cột Người đặt — chứa, KHÔNG phân biệt hoa thường và dấu (R-06-01-6); null = không lọc.</summary>
    public string? OrdererName { get; set; }

    /// <summary>Ô lọc cột Điện thoại có ≥ 2 chữ số — so dãy chữ số với <c>OrdererPhone</c> đã bỏ ký tự phân cách; null = không lọc.</summary>
    public string? OrdererPhoneDigits { get; set; }

    /// <summary>Số phòng của một phòng-đơn (chứa, không phân biệt dấu); null = không lọc.</summary>
    public string? RoomCode { get; set; }

    /// <summary>Tên đặt phòng (chứa, không phân biệt dấu); null = không lọc.</summary>
    public string? BookingName { get; set; }

    /// <summary>Sắp đơn Đang ở trước, rồi Đã đặt, rồi còn lại (cùng nhóm Id giảm dần), THAY cho <see cref="SortBy"/>.</summary>
    public bool InHouseFirst { get; set; }

    /// <summary>Họ tên một khách ĐANG Ở của đơn (chứa, không phân biệt dấu); null = không lọc.</summary>
    public string? GuestName { get; set; }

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

    /// <summary>Chỉ đơn tạm giữ QUÁ HẠN tính tới thời điểm này (UTC+7): <c>IsHold</c>, còn phòng-đơn Booked, <c>HoldUntil</c> không sau thời điểm (R-06-01-10); null = không lọc.</summary>
    public DateTime? OverdueHoldAt { get; set; }

    /// <summary>Lối tắt đang bật (HOẶC giữa các lối tắt); rỗng / null = không lọc. Cần <see cref="SystemDate"/> (Đến / Đi hôm nay), <see cref="Now"/> (tạm giữ quá hạn), <see cref="OwingIds"/> (còn nợ).</summary>
    public IReadOnlyCollection<int>? Shortcuts { get; set; }

    /// <summary>Ô lọc cột «Hôm nay»: 1 Đến hôm nay · 2 Đi hôm nay (VÀ với mọi điều kiện khác); null = không lọc.</summary>
    public int? TodayKind { get; set; }

    /// <summary>Ngày hệ thống của khách sạn (phần ngày) cho lối tắt Đến / Đi hôm nay và Chưa xếp hôm nay.</summary>
    public DateTime SystemDate { get; set; }

    /// <summary>Giờ hiện tại (UTC+7) cho lối tắt Tạm giữ quá hạn.</summary>
    public DateTime Now { get; set; }

    /// <summary>Đơn còn nợ (VW-06 số dư &gt; 0) — chỉ đọc khi lối tắt Còn nợ bật hoặc khi đếm lối tắt.</summary>
    public IReadOnlyCollection<int> OwingIds { get; set; } = [];

    /// <summary>Cột sắp (đã qua danh sách cho phép).</summary>
    public string SortBy { get; set; } = "Id";

    /// <summary>Chiều sắp tăng.</summary>
    public bool Ascending { get; set; }

    /// <summary>Trang (từ 1).</summary>
    public int Page { get; set; } = 1;

    /// <summary>Số dòng mỗi trang (20 / 50 / 100).</summary>
    public int PageSize { get; set; } = 50;
}
