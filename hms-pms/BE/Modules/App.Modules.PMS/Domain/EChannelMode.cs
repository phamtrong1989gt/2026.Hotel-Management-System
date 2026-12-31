using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Domain;

/// <summary>Chế độ của kết nối kênh bán (<c>ChannelConnection.Mode</c>, <c>tinyint</c>).</summary>
public enum EChannelMode : byte
{
    /// <summary>Chỉ đọc từ Hotel Link: không đẩy số phòng, không tạo đặt phòng.</summary>
    [Display(Name = "Chạy thử")]
    Test = 0,

    [Display(Name = "Chạy thật")]
    Live = 1,
}
