using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Kết quả một lượt việc ở nhật ký Hotel Link (<c>ChannelSyncLog.Result</c>).</summary>
public enum EChannelSyncResult : byte
{
    [Display(Name = "Thành công")]
    Success = 1,

    [Display(Name = "Lỗi")]
    Failed = 2,

    /// <summary>Lượt chạy ở chế độ thử, không ghi lên kênh.</summary>
    [Display(Name = "Chạy thử")]
    Test = 3,
}
