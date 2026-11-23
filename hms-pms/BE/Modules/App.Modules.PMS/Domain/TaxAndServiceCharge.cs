using System.ComponentModel.DataAnnotations;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;
using App.Modules.PMS.Domain.HotelScope;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Mức thuế / phí dịch vụ của một khách sạn (MOD-02 · F13) — bảng DO MODULE KHÁC SỞ HỮU (chức năng F-02-13, sinh sau); ở module <c>Hotel</c> chỉ có model + repository (luật B1–B2, KHÔNG controller / dịch vụ / DTO) để
/// (a) K77 ghi ba dòng mặc định cho khách sạn MỚI (R-02-01-31) bằng <c>AddForNewHotelAsync</c> (H1b), (b) hai ô «Phí dịch vụ / Thuế mặc định» đọc các dòng <c>Percentage</c> đang Sử dụng của khách sạn đang mở (R-02-01-45), (c) DC-12 đếm tham chiếu.
/// Entity THEO KHÁCH SẠN: cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục (README H1). Duy nhất <c>(HotelId, Type, Percentage)</c>; không khoá ngoại vật lý (A-60). Nguồn DDL: <c>_architecture/sql-table/TaxAndServiceCharge.sql</c>.
/// </summary>
public class TaxAndServiceCharge : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh; K77 đặt = Id khách sạn vừa thêm; bất biến sau khi tạo (BR-M02-002).</summary>
    public int HotelId { get; set; }

    /// <summary>Loại mức: Tax (thuế) hay ServiceCharge (phí dịch vụ) — <see cref="ETaxServiceChargeType"/> (enums.md).</summary>
    [SearchDefaultSort(order: 1, direction: "asc")]   // thứ tự mặc định Loại rồi Mức tăng dần (R-02-13-15)
    public ETaxServiceChargeType Type { get; set; }

    /// <summary>Phần trăm: Tax chỉ 0 / 5 / 8 / 10 (D92); ServiceCharge 0–100 (DDL <c>CK_TaxAndServiceCharge_Percentage</c>).</summary>
    [SearchDefaultSort(order: 2, direction: "asc")]   // R-02-13-15
    public decimal Percentage { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false) — mặc định bật.</summary>
    public bool Status { get; set; } = true;

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — K77: người đang đăng nhập; dữ liệu nạp 0 (= Hệ thống).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất — NULL tới lần sửa đầu.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất — NULL tới lần sửa đầu.</summary>
    public int? UpdatedUser { get; set; }
}

/// <summary>
/// Loại mức thuế / phí (<c>tinyint</c>; enums.md · BR-M02-085): 0 = thuế, 1 = phí dịch vụ. Gói <c>categoryData.TaxServiceChargeTypes</c> nuôi ô lọc / ô chọn / pill cột Loại của màn Mức thuế phí (F-02-13, module #17);
/// nhãn tiếng Việt do <see cref="DisplayAttribute"/> (enum không phụ thuộc khách sạn). Giá trị mới chỉ thêm ở cuối, không đổi số (CR-02).
/// </summary>
[CategoryEnum]
public enum ETaxServiceChargeType : byte
{
    /// <summary>Thuế — Percentage chỉ 0, 5, 8, 10 (D92).</summary>
    [Display(Name = "Thuế")]
    Tax = 0,

    /// <summary>Phí dịch vụ — Percentage 0–100.</summary>
    [Display(Name = "Phí dịch vụ")]
    ServiceCharge = 1,
}
