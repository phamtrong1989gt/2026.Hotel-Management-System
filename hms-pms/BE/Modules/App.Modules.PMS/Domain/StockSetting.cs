using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Cấu hình kho theo khách sạn (MOD-12 · F06 — CF-21 ngưỡng giá trị lệch kiểm kê cần duyệt; BR-M12-062). MỘT dòng mỗi khách sạn (<c>UX_StockSetting_HotelId</c>).
/// Module #38 Stock TỰ TẠO model + cấu hình EF + repository (prompt 38: «StockSetting → TỰ TẠO»); dịch vụ / màn ngưỡng thuộc F-12-06 (#39). Entity THEO KHÁCH SẠN (A-10): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>;
/// KHÔNG <c>[CategorySql]</c> / cache danh mục (A-84 mục 4). Cột theo <c>_architecture/sql-table/StockSetting.sql</c> (AUD4, không <c>Status</c>, không khoá ngoại vật lý — A-60).
/// </summary>
public class StockSetting : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — duy nhất (BR-M12-062); repository đặt từ ngữ cảnh.</summary>
    public int HotelId { get; set; }

    /// <summary>CF-21: ngưỡng giá trị lệch kiểm kê cần duyệt — số nguyên đồng ≥ 0 (DC-11); NULL = không có ngưỡng (không phiếu nào cần duyệt — CR-07).</summary>
    [Precision(15, 2)]
    public decimal? CountApprovalThreshold { get; set; }

    /// <summary>Thời điểm tạo dòng — giờ Việt Nam (BR-M12-007).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo dòng — 0 = Hệ thống (A-59).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Thời điểm đổi ngưỡng gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người đổi ngưỡng gần nhất (BR-M12-062).</summary>
    public int? UpdatedUser { get; set; }
}
