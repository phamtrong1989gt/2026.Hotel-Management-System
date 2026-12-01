namespace App.Modules.PMS.Application.DTO;

/// <summary>Một nhóm loại dịch vụ ở thân phiếu: các dòng giao dịch hiệu lực và tổng nhóm (R-08-07-8).</summary>
public class FolioReceiptGroupDTO
{
    /// <summary>Tên loại dịch vụ.</summary>
    public string ServiceTypeName { get; set; } = string.Empty;

    /// <summary>Các dòng giao dịch của nhóm (không gồm trang 100). // R88-OK: dòng tính toán của một nhóm trong MỘT bill để in, không phải danh sách con có API riêng.</summary>
    public List<FolioReceiptLineDTO> Lines { get; set; } = [];

    /// <summary>Tổng <c>Total</c> của nhóm (giữ dấu).</summary>
    public decimal Total { get; set; }
}
