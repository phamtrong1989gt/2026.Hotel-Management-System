namespace App.Modules.PMS.Application;

/// <summary>Kết quả bước kiểm + dựng của khung gửi (R-14-04-7).</summary>
public enum NotificationComposeKind
{
    /// <summary>Đủ điều kiện, nội dung đã dựng.</summary>
    Ready = 0,

    /// <summary>Bỏ qua kèm lý do (Skipped).</summary>
    Skip = 1,

    /// <summary>Không đọc được dữ liệu (Failed KHONG_DOC_DUOC_DU_LIEU).</summary>
    Fail = 2,
}
