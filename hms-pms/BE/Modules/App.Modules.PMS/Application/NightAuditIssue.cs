namespace App.Modules.PMS.Application;

/// <summary>
/// Một vướng do một kiểm trả (R-11-02-27): mã vướng, thông điệp (do module đăng ký viết — MOD-11 hiện nguyên văn, R-11-02-11), mức, nhóm (đơn / tầng / ca …), người thực hiện, thời điểm ghi (UTC+7) và lối sửa.
/// <c>FixLink</c> trống mà có <see cref="GroupKey"/> ⇒ giao diện hiện «Cần hỗ trợ kỹ thuật» (R-11-02-16).
/// </summary>
/// <param name="IssueCode">Mã vướng (<c>THIEU_TIEN_PHONG</c> …).</param>
/// <param name="Message">Thông điệp.</param>
/// <param name="Level">Mức.</param>
/// <param name="GroupKey">Nhóm / đối tượng vướng (mã đơn, mã ca …); trống khi vướng không có đối tượng cụ thể.</param>
/// <param name="ActorUser">Người thực hiện (mã người dùng của lõi); trống = «Không xác định».</param>
/// <param name="ActedAt">Thời điểm ghi của đối tượng vướng (UTC+7).</param>
/// <param name="FixLink">Đường dẫn mở chỗ sửa (tương đối, do module đăng ký đặt).</param>
public sealed record NightAuditIssue(string IssueCode, string Message, NightAuditIssueLevel Level, string? GroupKey = null, int? ActorUser = null, DateTime? ActedAt = null, string? FixLink = null);
