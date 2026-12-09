namespace App.Modules.PMS.Application;

/// <summary>Kết quả bước kiểm + dựng (R-14-04-7, 14…17): loại, lý do của kiểm đầu tiên không đạt, địa chỉ đã chuẩn hoá, nội dung đã dựng, mã mẫu.</summary>
/// <param name="Kind">Loại kết quả.</param>
/// <param name="ReasonCode">Mã lý do (Skip / Fail).</param>
/// <param name="Address">Địa chỉ đã chuẩn hoá.</param>
/// <param name="Subject">Tiêu đề đã dựng.</param>
/// <param name="Body">Nội dung đã dựng.</param>
/// <param name="TemplateCode">Mã mẫu (TemplateCode của lõi).</param>
public sealed record NotificationComposeResult(NotificationComposeKind Kind, string? ReasonCode, string? Address, string? Subject, string? Body, string? TemplateCode)
{
    /// <summary>Hàm làm gì: kết quả bỏ qua. Tham số: mã lý do. Trả về: kết quả. Tác dụng phụ: không.</summary>
    /// <param name="reason">Mã lý do.</param>
    /// <returns>Kết quả Skip.</returns>
    public static NotificationComposeResult Skip(string reason) => new(NotificationComposeKind.Skip, reason, null, null, null, null);
}
