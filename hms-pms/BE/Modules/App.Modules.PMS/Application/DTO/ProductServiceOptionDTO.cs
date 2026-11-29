using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một dịch vụ ở ô chọn «Dịch vụ liên kết» hoặc ở danh sách liên kết của sản phẩm (R-02-11-12 / 21). <see cref="Status"/> / <see cref="BillType"/> để giao diện đánh dấu dịch vụ đã liên kết nay không còn hợp lệ.
/// </summary>
public class ProductServiceOptionDTO
{
    /// <summary>Id dịch vụ.</summary>
    public int Id { get; set; }

    /// <summary>Mã dịch vụ.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên dịch vụ.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Chữ hiện ở ô chọn: «Mã - Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Cách ghi bill hiện tại của dịch vụ.</summary>
    public EBillType BillType { get; set; }

    /// <summary>Dịch vụ đang Sử dụng.</summary>
    public bool Status { get; set; }
}
