using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Ảnh cấu hình Hotel Link tại một thời điểm — đọc lại trước mỗi lần gửi (R-16-04-11).</summary>
public sealed record ChannelLinkSettings(int HotelId, bool Active, string? PropertyCode, string? AuthKey, EChannelMode Mode, bool PushEnabled, bool PullEnabled, int PushIntervalMinutes, int PushDays, DateTime? SwitchedAt = null)
{
    public bool Configured => !string.IsNullOrWhiteSpace(PropertyCode) && !string.IsNullOrEmpty(AuthKey);

    /// <summary>Công tắc, chế độ, mã khách sạn và khoá còn đúng bản đã dùng.</summary>
    public bool SameConnection(ChannelLinkSettings other)
        => HotelId == other.HotelId && Active == other.Active && PropertyCode == other.PropertyCode && AuthKey == other.AuthKey && Mode == other.Mode;

    public override string ToString() => $"Cấu hình Hotel Link khách sạn {HotelId} ({Mode})";
}
