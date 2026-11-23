using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Đầu phiếu kiểm kê kho (MOD-12 · F04, F06) — bảng DO MODULE KHÁC SỞ HỮU (MOD-12, sinh sau); ở module <see cref="Warehouse"/> chỉ là mô hình CHỈ ĐỌC để đếm tham chiếu <c>StockCount.WarehouseId</c> (R-02-16-12/14, DC-12, luật B1–B2).
/// KHÔNG có controller, dịch vụ, DTO ở đây (việc của MOD-12). Entity THEO KHÁCH SẠN (<see cref="HotelId"/>, A-10, BR-M12-001): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục.
/// <para>Cột theo <c>_architecture/sql-table/StockCount.sql</c> (chép đủ cột để MOD-12 dùng nguyên model); kiểu <c>tinyint</c> có enum thì dùng <see cref="EStockCountStatus"/> (enums.md ◐). Bảng KHÔNG có khoá ngoại vật lý (A-60);
/// <see cref="WarehouseId"/> bất biến sau khi tạo (BR-M12-082).</para>
/// </summary>
public class StockCount : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY) — số phiếu (BR-M12-049).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh; bất biến sau khi tạo (BR-M12-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Kho của phiếu (<see cref="Warehouse.Id"/>) cùng khách sạn; không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 của Kho (chỉ mục <c>IX_StockCount_WarehouseId</c>).</summary>
    public int WarehouseId { get; set; }

    /// <summary>Trạng thái phiếu — mặc định Nháp (<c>DF_StockCount_Status</c>).</summary>
    public EStockCountStatus Status { get; set; } = EStockCountStatus.Draft;

    /// <summary>Ngày kiểm kê (ngày thuần, giờ 00:00:00 — BR-M12-051).</summary>
    public DateTime CountDate { get; set; }

    /// <summary>Lý do kiểm kê — 1…400 ký tự sau khi bỏ khoảng trắng đầu cuối (BR-M12-033).</summary>
    [MaxLength(400)]
    public string Reason { get; set; } = string.Empty;

    /// <summary>Người bấm Ghi phiếu làm phiếu sang Chờ duyệt (BR-M12-053); NULL khi phiếu còn Nháp.</summary>
    public int? SubmittedUser { get; set; }

    /// <summary>Thời điểm phiếu sang Chờ duyệt (BR-M12-053); NULL khi phiếu còn Nháp.</summary>
    public DateTime? SubmittedDate { get; set; }

    /// <summary>Ngưỡng CF-21 lúc phiếu sang Chờ duyệt (BR-M12-053, BR-M12-062); NULL khi phiếu còn Nháp.</summary>
    [Precision(15, 2)]
    public decimal? ThresholdAtSubmit { get; set; }

    /// <summary>Người duyệt hoặc từ chối (BR-M12-059); NULL khi chưa xử lý.</summary>
    public int? ResolvedUser { get; set; }

    /// <summary>Thời điểm duyệt hoặc từ chối (BR-M12-060/061); NULL khi chưa xử lý.</summary>
    public DateTime? ResolvedDate { get; set; }

    /// <summary>Ghi chú duyệt hoặc lý do từ chối — 1…500 ký tự (BR-M12-060/061); NULL khi chưa xử lý.</summary>
    [MaxLength(500)]
    public string? ResolveNote { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59) — thời điểm lập phiếu, giờ Việt Nam.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người lập (AUD4, A-59) — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất — NULL tới lần sửa đầu (BR-M12-073).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất — NULL tới lần sửa đầu.</summary>
    public int? UpdatedUser { get; set; }
}

/// <summary>Trạng thái phiếu kiểm kê (<c>tinyint</c>; MOD-12, BR-M12-049, SM-10, enums.md ◐ tên enum do AI đặt; giá trị mới chỉ thêm ở cuối, không đổi số — CR-02).</summary>
public enum EStockCountStatus : byte
{
    /// <summary>Nháp — sửa và xoá được (BR-M12-050).</summary>
    [Display(Name = "Nháp")]
    Draft = 0,

    /// <summary>Chờ duyệt — đã gửi vì có dòng cần ghi vượt CF-21 (BR-M12-053).</summary>
    [Display(Name = "Chờ duyệt")]
    PendingApproval = 1,

    /// <summary>Đã ghi — trạng thái cuối.</summary>
    [Display(Name = "Đã ghi")]
    Posted = 2,

    /// <summary>Từ chối — trạng thái cuối, không ghi dòng kho nào.</summary>
    [Display(Name = "Từ chối")]
    Rejected = 3,
}
