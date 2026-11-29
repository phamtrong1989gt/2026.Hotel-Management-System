using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Mốc giờ lệch của phụ phí đến sớm / về muộn (MOD-04 · F-04-03), con 1-N của <see cref="TicketPriceEALCheckIn"/>: mỗi mốc có bảy giá theo thứ trong tuần (R-04-03-14…20).
/// KHÔNG có <c>HotelId</c>, không cột kiểm toán, không <c>Status</c>: khách sạn của mốc là khách sạn của tiêu đề cha nên MỌI đọc / ghi phải nạp tiêu đề cha bằng repository có phạm vi khách sạn rồi mới chạm mốc (R-04-03-21) — repository của mốc là repository thường.
/// <para>Duy nhất <c>(TicketPriceEALCheckInId, Type, Hour)</c> (R-04-03-16). Không khoá ngoại vật lý (A-60). Nguồn DDL: <c>_architecture/sql-table/TicketPriceEALCheckInItem.sql</c>.</para>
/// Phụ thuộc: <see cref="TicketPriceEALCheckIn"/> (tiêu đề cha).
/// </summary>
public class TicketPriceEALCheckInItem : IAggregateRoot
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Tiêu đề cha (<see cref="TicketPriceEALCheckIn.Id"/>) — không đổi sau khi tạo (R-04-03-21).</summary>
    public int TicketPriceEALCheckInId { get; set; }

    /// <summary>Loại mốc (đến sớm / về muộn) — hệ thống gán theo bảng đang thao tác, không sửa sau khi lưu (R-04-03-14).</summary>
    public ETicketPriceEALCheckInItemType Type { get; set; }

    /// <summary>Số giờ lệch so với giờ chuẩn, 0..24 (R-04-03-15).</summary>
    public int Hour { get; set; }

    /// <summary>Giá Thứ hai — số nguyên đồng 0..9,999,999,999,999 (R-04-03-17/18).</summary>
    [Precision(15, 2)]
    public decimal PriceMonday { get; set; }

    /// <summary>Giá Thứ ba (R-04-03-17/18).</summary>
    [Precision(15, 2)]
    public decimal PriceTuesday { get; set; }

    /// <summary>Giá Thứ tư (R-04-03-17/18).</summary>
    [Precision(15, 2)]
    public decimal PriceWednesday { get; set; }

    /// <summary>Giá Thứ năm (R-04-03-17/18).</summary>
    [Precision(15, 2)]
    public decimal PriceThursday { get; set; }

    /// <summary>Giá Thứ sáu (R-04-03-17/18).</summary>
    [Precision(15, 2)]
    public decimal PriceFriday { get; set; }

    /// <summary>Giá Thứ bảy (R-04-03-17/18).</summary>
    [Precision(15, 2)]
    public decimal PriceSaturday { get; set; }

    /// <summary>Giá Chủ nhật (R-04-03-17/18).</summary>
    [Precision(15, 2)]
    public decimal PriceSunday { get; set; }

    /// <summary>Giá đã gồm thuế phí — mọi lần hệ thống ghi mốc đặt true (R-04-03-20); trống ở mốc nạp từ nguồn ngoài = theo cờ NET của dịch vụ phụ phí.</summary>
    public bool? IsNET { get; set; }
}

/// <summary>
/// Loại mốc phụ phí (<c>tinyint</c>; MOD-04, R-04-03-14, enums.md): giá trị mới chỉ thêm ở cuối, không đổi số (CR-02). Hai bảng «CheckIn sớm» và «CheckOut muộn» là hai cách hiện của một bảng dữ liệu.
/// Gói <c>categoryData.TicketPriceEALCheckInItemTypes</c> nuôi nhãn ở giao diện (enum không phụ thuộc khách sạn).
/// </summary>
[CategoryEnum]
public enum ETicketPriceEALCheckInItemType : byte
{
    /// <summary>Đến sớm: khách đến sớm hơn giờ chuẩn nhận phòng (<c>EalType</c> 0, dịch vụ <c>EAL_IN</c>).</summary>
    [Display(Name = "CheckIn sớm")]
    CheckInSom = 0,

    /// <summary>Về muộn: khách trả phòng muộn hơn giờ chuẩn trả phòng (<c>EalType</c> 1, dịch vụ <c>EAL_OUT</c>).</summary>
    [Display(Name = "CheckOut muộn")]
    CheckOutMuon = 1,
}
