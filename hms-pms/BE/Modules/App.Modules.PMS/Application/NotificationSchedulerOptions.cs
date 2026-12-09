namespace App.Modules.PMS.Application;

/// <summary>
/// Cấu hình job quét lịch — mục <c>Pms:NotificationScheduler</c> (DEV CHỐT 5, A-147). BẬT mặc định; chu kỳ quét của từng khách sạn theo <c>NotificationHotelSetting.ScanIntervalMinutes</c>, job chỉ thức dậy mỗi <see cref="TickSeconds"/>.
/// <para>GAP khung (H1): ngữ cảnh khách sạn chỉ phân giải từ vai trò của request ⇒ job chạy dưới TÀI KHOẢN DỊCH VỤ <see cref="RunAsUserId"/> + <see cref="RunAsRoleCode"/> (tài khoản phải giữ vai trò đó ở đơn vị của từng khách sạn — H1 vẫn kiểm);
/// chưa cấu hình (0 / trống) ⇒ job không quét và báo trạng thái «chưa cấu hình».</para>
/// </summary>
public sealed class NotificationSchedulerOptions
{
    /// <summary>Tên mục cấu hình.</summary>
    public const string Section = "Pms:NotificationScheduler";

    /// <summary>Bật job (mặc định bật).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Nhịp thức dậy của job (giây, tối thiểu 30).</summary>
    public int TickSeconds { get; set; } = 60;

    /// <summary>Mã người dùng core của tài khoản dịch vụ chạy job (0 = chưa cấu hình).</summary>
    public int RunAsUserId { get; set; }

    /// <summary>Đã đủ cấu hình để job quét (bật + có tài khoản dịch vụ).</summary>
    public bool IsRunnable => Enabled && RunAsUserId > 0 && !string.IsNullOrWhiteSpace(RunAsRoleCode);

    /// <summary>Mã vai trò của tài khoản dịch vụ (không kèm mã đơn vị).</summary>
    public string? RunAsRoleCode { get; set; }
}
