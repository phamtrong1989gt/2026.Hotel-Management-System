namespace App.Modules.PMS.Application;

/// <summary>
/// Luật thuần của lượt đối soát kênh bán (A-212): đêm càng gần càng soát dày. Đối soát chỉ để VỚT thay đổi không có sự kiện (khách ở quá giờ, khoá phòng quá hạn, sang ngày, ngừng loại phòng)
/// và thay đổi bị sót; thay đổi có sự kiện đã vào hàng đợi ngay. Ba mức KHÔNG chồng nhau, cố định trong phần mềm — người dùng chỉ chọn «Số ngày đẩy trước». Không đọc CSDL, không đọc giờ.
/// </summary>
public static class ChannelReconcileRules
{
    /// <summary>Mã ghi ở <c>ChannelChange.SourceEventCode</c> cho dòng do lượt đối soát sinh ra.</summary>
    public const string SourceCode = "RECON";

    /// <summary>«Số ngày đẩy trước» khi chưa có cấu hình theo khách sạn (bảng cấu hình ghép nối chưa dựng).</summary>
    public const int DefaultPushDays = 365;

    /// <summary>Giờ bắt đầu lượt «mỗi đêm».</summary>
    public const int NightHour = 2;

    public static IReadOnlyList<ChannelReconcileTier> Tiers { get; } =
    [
        new(0, 7, TimeSpan.FromMinutes(15)),
        new(8, 30, TimeSpan.FromHours(1)),
        new(31, int.MaxValue, null),
    ];

    /// <summary>
    /// Mức đã tới hạn chưa. Chưa chạy lần nào ⇒ tới hạn. Mức theo chu kỳ: đủ khoảng cách từ lần trước. Mức mỗi đêm: đã sang một «đêm» khác, đêm bắt đầu lúc <see cref="NightHour"/> giờ.
    /// </summary>
    public static bool IsDue(ChannelReconcileTier tier, DateTime? lastRun, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(tier);
        if (lastRun is not { } last)
            return true;
        return tier.Every is { } every ? now - last >= every : Night(now) > Night(last);
    }

    /// <summary>
    /// Khoảng đêm của mức, cắt theo «Số ngày đẩy trước» (đêm cuối = ngày hệ thống + số ngày − 1, kẹp 1..<see cref="ChannelChangeRules.WindowDays"/>). Mức nằm ngoài cửa sổ ⇒ <c>null</c>.
    /// </summary>
    public static (DateOnly From, DateOnly To)? Window(ChannelReconcileTier tier, DateOnly systemDate, int pushDays)
    {
        ArgumentNullException.ThrowIfNull(tier);
        var lastOffset = Math.Min(tier.LastOffset, Math.Clamp(pushDays, 1, ChannelChangeRules.WindowDays) - 1);
        return lastOffset < tier.FirstOffset ? null : (systemDate.AddDays(tier.FirstOffset), systemDate.AddDays(lastOffset));
    }

    private static DateOnly Night(DateTime at) => DateOnly.FromDateTime(at.AddHours(-NightHour));
}
