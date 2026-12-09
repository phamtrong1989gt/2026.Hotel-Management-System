namespace App.Modules.PMS.Application;

/// <summary>
/// Một vướng của bốn kiểm toàn vẹn kho / kiểm GATE-06 của MOD-12 (F-12-05 R-12-05-25…39) — dạng ĐẦY ĐỦ (mọi cột của tab Kiểm toàn vẹn kho); kiểm của cổng đổi sang <see cref="NightAuditIssue"/> bằng <see cref="ToIssue"/>.
/// </summary>
/// <param name="CheckCode">Mã kiểm (NA-21 · NA-27 · NA-28 · NA-29 · GATE-06).</param>
/// <param name="IssueCode">Mã vướng.</param>
/// <param name="Level">Mức khi Đóng ngày.</param>
/// <param name="Message">Thông điệp của đối tượng vướng.</param>
/// <param name="Date">Ngày của đối tượng.</param>
/// <param name="ProductId">Sản phẩm.</param>
/// <param name="ObjectId">Mã đối tượng (dòng kho / phiếu / giao dịch).</param>
/// <param name="ActorUser">Người thực hiện (null = «Không xác định»).</param>
/// <param name="ActedAt">Thời điểm ghi.</param>
/// <param name="FixLink">Đường dẫn mở chỗ sửa.</param>
public sealed record StockIntegrityFinding(
    string CheckCode, string IssueCode, NightAuditIssueLevel Level, string Message, DateTime? Date, int? ProductId, int? ObjectId, int? ActorUser, DateTime? ActedAt, string? FixLink)
{
    /// <summary>Đổi sang dòng vướng của cổng MOD-11 (nhóm theo sản phẩm).</summary>
    /// <returns>Dòng vướng.</returns>
    public NightAuditIssue ToIssue() => new(IssueCode, Message, Level, ProductId is { } p ? "Sản phẩm " + p.ToString(System.Globalization.CultureInfo.InvariantCulture) : null, ActorUser, ActedAt, FixLink);
}
