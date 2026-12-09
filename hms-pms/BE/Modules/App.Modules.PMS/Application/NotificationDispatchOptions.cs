using PTCore.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cấu hình gửi thông báo của PMS — mục <c>Pms:Notification</c> (DEV CHỐT 2, A-147). <see cref="DispatchMode"/> mặc định <see cref="MessageDispatchMode.Fake"/>: lõi KHÔNG gọi nhà cung cấp, trả <c>Simulated</c>;
/// gửi thật chỉ khi môi trường đặt <c>Live</c> (DEV CHỐT 5).
/// </summary>
public sealed class NotificationDispatchOptions
{
    /// <summary>Tên mục cấu hình.</summary>
    public const string Section = "Pms:Notification";

    /// <summary>Chế độ gửi của lõi (Fake · Sandbox · Live).</summary>
    public MessageDispatchMode DispatchMode { get; set; } = MessageDispatchMode.Fake;
}
