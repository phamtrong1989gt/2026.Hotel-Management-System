using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO dịch vụ (SearchPaged / GetById / Export / Create / Edit / ChangePricing): mọi cột của <c>Service</c> trừ <c>HotelId</c> (không lộ ra giao diện — A-83), kèm thuộc tính PHẲNG do dịch vụ gắn theo lô (không N+1):
/// tên loại / đơn vị / kho, Nature / PaymentKind / RequireRoom của loại cha (bố cục hộp M2 — R-02-10-7) và ba nhãn trên dòng — «Chưa hiệu lực» / «Hết hiệu lực» (so ngày <c>TimeSystem</c>, R-02-10-33), «Chưa gắn sản phẩm» (R-02-10-19).
/// </summary>
public class ServiceDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Loại dịch vụ (bất biến sau khi tạo — R-02-10-5).</summary>
    public int ServiceTypeId { get; set; }

    /// <summary>Tên loại dịch vụ (phẳng, gắn theo lô).</summary>
    public string ServiceTypeName { get; set; } = string.Empty;

    /// <summary>Bản chất của loại cha: Revenue / Payment (quyết định ô hiện — R-02-10-7).</summary>
    public EServiceTypeNature? Nature { get; set; }

    /// <summary>Loại thanh toán của loại cha (chỉ Payment).</summary>
    public EServiceTypePaymentKind? PaymentKind { get; set; }

    /// <summary>Loại cha có yêu cầu gắn phòng (R-02-12-4).</summary>
    public bool RequireRoom { get; set; }

    /// <summary>Mã dịch vụ.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên dịch vụ.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Đơn vị tính (NULL ở Payment).</summary>
    public int? UnitId { get; set; }

    /// <summary>Tên đơn vị tính (phẳng).</summary>
    public string UnitName { get; set; } = string.Empty;

    /// <summary>Giá niêm yết.</summary>
    public decimal Price { get; set; }

    /// <summary>Thuế suất (%).</summary>
    public decimal TaxRate { get; set; }

    /// <summary>Phí dịch vụ (%).</summary>
    public decimal ServiceCharge { get; set; }

    /// <summary>true = giá đã gồm thuế và phí.</summary>
    public bool IsNET { get; set; }

    /// <summary>Cách ghi bill.</summary>
    public EBillType BillType { get; set; }

    /// <summary>Cho sửa giá tay khi ghi giao dịch.</summary>
    public bool IsAllowEditPrice { get; set; }

    /// <summary>Dịch vụ giảm giá toàn đơn («Giao dịch Discount»).</summary>
    public bool IsDiscountTrans { get; set; }

    /// <summary>Vào tiền mặt của ca.</summary>
    public bool IsCash { get; set; }

    /// <summary>Bắt buộc mã tham chiếu thanh toán.</summary>
    public bool RequirePaymentRef { get; set; }

    /// <summary>Kho xuất khi bán (NULL = Kho chính).</summary>
    public int? WarehouseId { get; set; }

    /// <summary>Tên kho xuất (phẳng; trống khi dùng Kho chính).</summary>
    public string WarehouseName { get; set; } = string.Empty;

    /// <summary>Có hiệu lực từ ngày.</summary>
    public DateOnly? ValidFrom { get; set; }

    /// <summary>Có hiệu lực đến ngày.</summary>
    public DateOnly? ValidTo { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }

    /// <summary>Nhãn «Chưa hiệu lực»: <c>ValidFrom</c> lớn hơn ngày hệ thống (chỉ để nhìn — R-02-10-33).</summary>
    public bool IsNotYetValid { get; set; }

    /// <summary>Nhãn «Hết hiệu lực»: <c>ValidTo</c> nhỏ hơn ngày hệ thống (chỉ để nhìn — R-02-10-33).</summary>
    public bool IsExpired { get; set; }

    /// <summary>Nhãn «Chưa gắn sản phẩm»: <c>BillType</c> = BillItems mà chưa có dòng <c>ProductsService</c> (R-02-10-19).</summary>
    public bool NoProduct { get; set; }

    /// <summary>Số sản phẩm đang liên kết (chỉ dịch vụ BillItems; khoá đổi BillType — R-02-10-20).</summary>
    public int ProductCount { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người tạo (hiển thị).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Người sửa (hiển thị).</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}
