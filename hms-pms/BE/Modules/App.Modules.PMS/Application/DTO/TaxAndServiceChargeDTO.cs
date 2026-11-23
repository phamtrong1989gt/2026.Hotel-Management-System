using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một mức thuế / phí dịch vụ trả cho lưới và hộp sửa (F-02-13). KHÔNG mang <c>HotelId</c> (máy chủ suy từ vai trò — A-83). <see cref="IsHotelDefault"/> KHÔNG phải cột: máy chủ tính từ <c>Hotel.DefaultTaxRate</c> / <c>DefaultServiceCharge</c> của khách sạn đang làm việc
/// (R-02-13-10) — nuôi pill «Mặc định của khách sạn» + khoá ô ở giao diện.
/// </summary>
public class TaxAndServiceChargeDTO
{
    /// <summary>Id mức.</summary>
    public int Id { get; set; }

    /// <summary>Loại mức (Thuế / Phí dịch vụ).</summary>
    public ETaxServiceChargeType Type { get; set; }

    /// <summary>Số phần trăm (5 nghĩa là 5%).</summary>
    public decimal Percentage { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }

    /// <summary>true = mức đang là mặc định của khách sạn (không xoá / ngừng / đổi Loại hay Mức được — R-02-13-10); tính ở máy chủ, không lưu.</summary>
    public bool IsHotelDefault { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Id người tạo (0 = Hệ thống — A-59).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người tạo (gắn bởi <c>IUserMappingService</c>).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ngày sửa gần nhất (null tới lần sửa đầu).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Id người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Người sửa gần nhất (gắn bởi <c>IUserMappingService</c>).</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}
