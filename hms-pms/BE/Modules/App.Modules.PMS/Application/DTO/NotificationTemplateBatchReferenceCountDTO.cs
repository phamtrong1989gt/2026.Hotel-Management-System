namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mẫu đang hoạt động đã chọn còn quy tắc hoạt động dùng — cho hộp xác nhận Tắt hàng loạt (R-14-01-37).</summary>
public class NotificationTemplateBatchReferenceCountDTO
{
    /// <summary>Id mẫu.</summary>
    public int Id { get; set; }

    /// <summary>Mã mẫu.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên mẫu.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Số quy tắc hoạt động dùng mẫu.</summary>
    public int Count { get; set; }
}
