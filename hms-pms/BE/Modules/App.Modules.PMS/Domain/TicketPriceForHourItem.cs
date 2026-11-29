using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Mốc giờ của giá theo giờ (MOD-04 · F-04-02), con 1-N của <see cref="TicketPriceForHour"/>: mỗi mốc có bảy giá theo thứ trong tuần (R-04-02-14…19).
/// KHÔNG có <c>HotelId</c>, không cột kiểm toán, không <c>Status</c>: khách sạn của mốc là khách sạn của tiêu đề cha nên MỌI đọc / ghi phải nạp tiêu đề cha bằng repository có phạm vi khách sạn rồi mới chạm mốc (R-04-02-20) — repository của mốc là repository thường.
/// <para>Duy nhất <c>(TicketPriceForHourId, Hour)</c> (R-04-02-15). Không khoá ngoại vật lý (A-60). Nguồn DDL: <c>_architecture/sql-table/TicketPriceForHourItem.sql</c>.</para>
/// Phụ thuộc: <see cref="TicketPriceForHour"/> (tiêu đề cha).
/// </summary>
public class TicketPriceForHourItem : IAggregateRoot
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Tiêu đề cha (<see cref="TicketPriceForHour.Id"/>) — không đổi sau khi tạo (R-04-02-20).</summary>
    public int TicketPriceForHourId { get; set; }

    /// <summary>Số giờ của mốc, 0..24; 0 hợp lệ (R-04-02-14).</summary>
    public int Hour { get; set; }

    /// <summary>Giá Thứ hai — số nguyên đồng 0..9,999,999,999,999 (R-04-02-16/17).</summary>
    [Precision(15, 2)]
    public decimal PriceMonday { get; set; }

    /// <summary>Giá Thứ ba (R-04-02-16/17).</summary>
    [Precision(15, 2)]
    public decimal PriceTuesday { get; set; }

    /// <summary>Giá Thứ tư (R-04-02-16/17).</summary>
    [Precision(15, 2)]
    public decimal PriceWednesday { get; set; }

    /// <summary>Giá Thứ năm (R-04-02-16/17).</summary>
    [Precision(15, 2)]
    public decimal PriceThursday { get; set; }

    /// <summary>Giá Thứ sáu (R-04-02-16/17).</summary>
    [Precision(15, 2)]
    public decimal PriceFriday { get; set; }

    /// <summary>Giá Thứ bảy (R-04-02-16/17).</summary>
    [Precision(15, 2)]
    public decimal PriceSaturday { get; set; }

    /// <summary>Giá Chủ nhật (R-04-02-16/17).</summary>
    [Precision(15, 2)]
    public decimal PriceSunday { get; set; }

    /// <summary>Giá đã gồm thuế phí — mọi lần hệ thống ghi mốc đặt true (R-04-02-19); trống ở mốc nạp từ nguồn ngoài = theo cờ NET của dịch vụ tiền giờ.</summary>
    public bool? IsNET { get; set; }
}
