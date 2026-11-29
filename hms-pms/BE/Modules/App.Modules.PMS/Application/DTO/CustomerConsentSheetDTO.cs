namespace App.Modules.PMS.Application.DTO;

/// <summary>Dữ liệu hộp «Đồng ý nhận thông báo» (F-03-04): khách ẩn danh / đã gộp thì KHÔNG có kênh nào (R-03-04-8).</summary>
public class CustomerConsentSheetDTO
{
    /// <summary>Khách.</summary>
    public int CustomerId { get; set; }

    /// <summary>Họ tên (hoặc nhãn ẩn danh / gộp).</summary>
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>Không đổi được đồng ý.</summary>
    public bool IsReadOnly { get; set; }

    /// <summary>Lý do khi chỉ đọc.</summary>
    public string? ReadOnlyReason { get; set; }

    /// <summary>Mỗi kênh đang định nghĩa một hàng.</summary>
    public List<CustomerConsentDTO> Channels { get; set; } = [];
}
