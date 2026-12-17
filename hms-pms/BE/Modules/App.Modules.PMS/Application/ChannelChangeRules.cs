namespace App.Modules.PMS.Application;

/// <summary>Luật thuần của hàng đợi đẩy kênh bán (M16-F04): khoảng đêm bị ảnh hưởng và cửa sổ đồng bộ. Không đọc CSDL, không đọc giờ.</summary>
public static class ChannelChangeRules
{
    /// <summary>Số đêm tối đa của cửa sổ đồng bộ tính từ ngày hệ thống (BR-M16-015). Cấu hình <c>SyncWindowDays</c> chưa có bảng ⇒ dùng mức trần.</summary>
    public const int WindowDays = 720;

    public const string CodeReservationCreated = "EV-01";
    public const string CodeRoomMoved = "EV-04";
    public const string CodeCheckedOut = "EV-08";
    public const string CodeCancelled = "EV-09";
    public const string CodeReservationChanged = "EV-20";
    public const string CodeRoomBlockChanged = "EV-21";
    public const string CodeCheckOutUndone = "EV-27";
    public const string CodeCancelUndone = "EV-28";
    public const string CodeRoomChanged = "EV-31";

    private const int SourceEventIdMaxLength = 50;

    /// <summary>
    /// Loại sửa đơn (EV-20) có làm đổi số phòng trống không: đổi nhóm nguồn khách / đổi đối tác thì KHÔNG; mọi loại khác (kể cả loại thêm sau) coi là CÓ —
    /// ghi thừa chỉ tốn một lượt so của job, ghi thiếu thì kênh lệch.
    /// </summary>
    public static bool AffectsStock(string changeKind)
        => changeKind is not (ReservationEditRules.KindPriceGroup or ReservationEditRules.KindPartner);

    /// <summary>Đêm của một lượt ở thuê ngày: [ngày nhận, ngày trả); nhận và trả cùng ngày ⇒ đêm nhận (khớp <see cref="ReservationStockMath.Nightly"/>). Trả về đêm đầu và đêm cuối (tính cả).</summary>
    public static (DateOnly From, DateOnly To) Nights(DateTime checkIn, DateTime checkOut)
    {
        var first = DateOnly.FromDateTime(checkIn);
        var last = DateOnly.FromDateTime(checkOut).AddDays(-1);
        return (first, last < first ? first : last);
    }

    /// <summary>Cắt khoảng đêm theo cửa sổ [ngày hệ thống, ngày hệ thống + <see cref="WindowDays"/> − 1]; giao rỗng ⇒ <c>null</c> (không ghi dòng — BR-M16-063).</summary>
    public static (DateOnly From, DateOnly To)? Clip(DateOnly from, DateOnly to, DateOnly systemDate)
    {
        var end = systemDate.AddDays(WindowDays - 1);
        var first = from < systemDate ? systemDate : from;
        var last = to > end ? end : to;
        return last < first ? null : (first, last);
    }

    /// <summary>Mốc muộn nhất.</summary>
    public static DateOnly Latest(DateOnly first, params DateOnly[] others)
        => others.Aggregate(first, (max, x) => x > max ? x : max);

    /// <summary>Cắt mã lần thao tác cho vừa cột <c>SourceEventId</c>.</summary>
    public static string? SourceId(string? requestId)
        => requestId is { Length: > SourceEventIdMaxLength } ? requestId[..SourceEventIdMaxLength] : requestId;
}
