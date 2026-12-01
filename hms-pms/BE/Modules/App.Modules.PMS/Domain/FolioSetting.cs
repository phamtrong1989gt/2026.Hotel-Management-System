using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Cấu hình Folio của khách sạn (MOD-08 · F-08-10; DDL <c>sql-table/FolioSetting.sql</c>): CF-08 số trang tối đa, CF-43 số lượng tối đa của một dòng, CF-46 cho nhập tay tiền giờ khi thiếu mốc giờ.
/// Tối đa MỘT dòng mỗi khách sạn (<c>UX_FolioSetting_HotelId</c>); thiếu dòng thì mọi chức năng dùng 6 / 100 / tắt (R-08-10-3) — KHÔNG tạo dòng tự động. THEO KHÁCH SẠN: cài <see cref="IHotelScoped"/>.
/// <see cref="UpdatedDate"/> trống tới lần sửa đầu; phiên bản so sánh <c>ExpectedUpdatedDate</c> là <c>UpdatedDate ?? CreatedDate</c> (R-08-10-13).
/// </summary>
public class FolioSetting : IAggregateRoot, IHotelScoped
{
    /// <summary>Số trang mặc định khi chưa có dòng (R-08-10-3).</summary>
    public const int DefaultMaxPage = 6;

    /// <summary>Số lượng tối đa mặc định khi chưa có dòng (R-08-10-3).</summary>
    public const decimal DefaultMaxQuantity = 100m;

    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — duy nhất, bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>CF-08: số trang (bill) tối đa của một Folio, 1..99 (R-08-10-4).</summary>
    public int MaxPage { get; set; } = DefaultMaxPage;

    /// <summary>CF-43: số lượng tối đa của một dòng giao dịch, 1..9,999.999 (R-08-10-7).</summary>
    [Precision(15, 3)]
    public decimal MaxQuantity { get; set; } = DefaultMaxQuantity;

    /// <summary>CF-46: cho nhập tay tiền giờ ở hộp Check-out khi thiếu mốc giờ (R-08-10-9).</summary>
    public bool AllowManualHourPrice { get; set; }

    /// <summary>Thời điểm tạo dòng (AUD4).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo dòng.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Lần sửa gần nhất; trống tới lần sửa đầu.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
