namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dịch vụ của danh sách chọn ở các hộp ghi (R-08-02-4, R-08-03-4): chỉ dịch vụ Sử dụng cùng khách sạn, đúng loại hộp; kèm giá niêm yết, thuế, phí và cờ để giao diện điền sẵn và khoá ô.</summary>
public class FolioServiceOptionDTO
{
    /// <summary>Id dịch vụ.</summary>
    public int Id { get; set; }

    /// <summary>Mã dịch vụ.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên dịch vụ.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Id loại dịch vụ (nhóm danh sách).</summary>
    public int ServiceTypeId { get; set; }

    /// <summary>Tên loại dịch vụ.</summary>
    public string ServiceTypeName { get; set; } = string.Empty;

    /// <summary>Giá niêm yết (dịch vụ thanh toán: 0 — ô Số tiền luôn nhập tay, R-08-03-6).</summary>
    public decimal Price { get; set; }

    /// <summary>Thuế suất (%).</summary>
    public decimal TaxRate { get; set; }

    /// <summary>Phí phục vụ (%).</summary>
    public decimal ServiceCharge { get; set; }

    /// <summary>Giá đã gồm thuế phí («Đã gồm thuế phí» / «Chưa gồm thuế phí»).</summary>
    public bool IsNET { get; set; }

    /// <summary>0 Default · 1 BillItems (bán theo từng sản phẩm).</summary>
    public byte BillType { get; set; }

    /// <summary>Cho sửa giá khi ghi (<c>IsAllowEditPrice</c>).</summary>
    public bool IsAllowEditPrice { get; set; }

    /// <summary>Loại dịch vụ bắt buộc chọn phòng (<c>RequireRoom</c>).</summary>
    public bool RequireRoom { get; set; }

    /// <summary>Thu / chi tiền mặt (cần ca mở).</summary>
    public bool IsCash { get; set; }

    /// <summary>Bắt buộc mã tham chiếu thanh toán.</summary>
    public bool RequirePaymentRef { get; set; }

    /// <summary>Hiệu lực từ ngày (dịch vụ giảm giá).</summary>
    public DateOnly? ValidFrom { get; set; }

    /// <summary>Hiệu lực đến ngày (dịch vụ giảm giá).</summary>
    public DateOnly? ValidTo { get; set; }

    /// <summary>Sản phẩm của dịch vụ <c>BillType</c> 1.</summary>
    // R88-OK: số sản phẩm gắn MỘT dịch vụ do khách sạn cấu hình (ProductsService), nhỏ; danh sách chọn của hộp ghi, không phải con 1-N tăng theo thời gian.
    public List<FolioProductOptionDTO> Products { get; set; } = [];
}
