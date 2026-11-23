using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO đầy đủ của loại dịch vụ (SearchPaged · GetById · Create · Edit · Delete · Export) — phẳng, ánh xạ 1-1 từ <c>ServiceType</c> (bỏ <c>HotelId</c>: chi tiết nội bộ của phạm vi khách sạn, client không gửi và không cần đọc).
/// Người tạo / người sửa gắn qua <c>IUserMappingService</c> (<see cref="MinApplicationUserDTO"/> — chỉ Id + tên hiển thị + ảnh, không lộ email / điện thoại). <c>Nature</c> / <c>PaymentKind</c> giữ kiểu ENUM để xuất Excel lấy nhãn <c>[Display(Name)]</c> (R47.B.1).
/// </summary>
public class ServiceTypeDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Mã loại dịch vụ.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại dịch vụ.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Bản chất: Doanh thu (0) / Thanh toán (1).</summary>
    public EServiceTypeNature Nature { get; set; }

    /// <summary>Mọi giao dịch của loại này có BẮT BUỘC gắn phòng không.</summary>
    public bool RequireRoom { get; set; }

    /// <summary>Loại thanh toán (chỉ có khi Bản chất = Thanh toán; trống ở loại Doanh thu).</summary>
    public EServiceTypePaymentKind? PaymentKind { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (Id; 0 = Hệ thống — dữ liệu nạp).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người tạo (gắn sau khi ánh xạ).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất (Id).</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Người sửa gần nhất (gắn sau khi ánh xạ).</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}
