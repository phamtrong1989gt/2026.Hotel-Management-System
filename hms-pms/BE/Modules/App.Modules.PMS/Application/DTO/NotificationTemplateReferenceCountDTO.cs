namespace App.Modules.PMS.Application.DTO;

/// <summary>Số bản ghi của khách sạn đang mở trỏ tới một mẫu, theo TỪNG bảng (R-14-01-14) — hình dạng mà bộ «đếm trước rồi xoá» của giao diện đọc (<c>count</c> cộng thành N).</summary>
public class NotificationTemplateReferenceCountDTO
{
    /// <summary>Tên bảng tham chiếu (<c>NotificationRule</c> / <c>NotificationLog</c>).</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Số bản ghi mọi trạng thái.</summary>
    public int Count { get; set; }

    /// <summary>Trong đó đang hoạt động (chỉ dòng <c>NotificationRule</c>; bảng khác 0).</summary>
    public int ActiveCount { get; set; }
}
