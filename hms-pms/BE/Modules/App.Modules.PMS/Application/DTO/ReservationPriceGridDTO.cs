namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Lưới giá phòng-đơn × đêm của MỘT trang phòng-đơn (GET GetPriceGrid — B1, hộp chi tiết đơn thiết kế lại 2026-12-03; quyền Detail): MỘT lần gọi cho cả trang, cờ từng đêm, tổng dòng, tổng theo đêm.
/// Lọc / phân trang GIỐNG <c>SearchRooms</c> (cùng tập dòng, cùng thứ tự Id tăng dần). KHÔNG có giá bảng giá hiện hành (UI-06-01-15 = không).
/// </summary>
public class ReservationPriceGridDTO
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Ngày hệ thống (VW-01) — mốc khoá giá (đêm trước ngày này khoá PAST); null khi khách sạn chưa có ngày hệ thống (mọi ô khoá PAST).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Các đêm (cột) LIÊN TIẾP từ đêm nhỏ nhất tới đêm lớn nhất có dòng giá hiệu lực trong trang (rỗng khi trang chỉ có phòng thuê giờ / không có giá).</summary>
    public List<DateTime> Nights { get; set; } = [];

    /// <summary>Dòng phòng-đơn của trang.</summary>
    public List<ReservationPriceGridRowDTO> Rows { get; set; } = [];

    /// <summary>Tổng giá theo từng đêm của trang (chỉ đêm có trong <see cref="Nights"/>).</summary>
    public List<ReservationPriceGridDayTotalDTO> FooterByDate { get; set; } = [];

    /// <summary>Tổng chung của trang (= tổng <c>rowTotal</c>).</summary>
    public decimal FooterTotal { get; set; }

    /// <summary>Tổng số phòng-đơn khớp bộ lọc (để phân trang).</summary>
    public int Total { get; set; }

    /// <summary>Trang hiện tại (từ 1).</summary>
    public int PageIndex { get; set; }

    /// <summary>Cỡ trang (20 / 50 / 100).</summary>
    public int PageSize { get; set; }
}
