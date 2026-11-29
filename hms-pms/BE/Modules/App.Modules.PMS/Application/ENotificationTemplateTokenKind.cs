namespace App.Modules.PMS.Application;

/// <summary>Loại đoạn mà <see cref="NotificationTemplateTokenizer"/> tìm thấy trong chữ của mẫu thông báo.</summary>
public enum ENotificationTemplateTokenKind
{
    /// <summary>Cặp <c>{{ … }}</c> đủ hai đầu.</summary>
    Variable = 1,

    /// <summary><c>{{</c> không có <c>}}</c> đóng (R-14-01-9).</summary>
    Unclosed = 2,

    /// <summary><c>}}</c> đứng riêng (R-14-01-9).</summary>
    Stray = 3,
}
