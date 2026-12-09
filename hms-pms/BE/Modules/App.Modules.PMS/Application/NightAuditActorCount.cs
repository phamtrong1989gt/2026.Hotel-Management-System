namespace App.Modules.PMS.Application;

/// <summary>Số vướng của một kiểm theo (mức, người thực hiện) — đếm THẬT, không bị cắt ở 200 dòng chi tiết (R-11-02-27); dùng cho phần «số vướng theo người» của <c>CheckSummary</c> (R-11-02-43).</summary>
/// <param name="Level">Mức.</param>
/// <param name="UserId">Người thực hiện; trống = không xác định.</param>
/// <param name="Count">Số vướng.</param>
public sealed record NightAuditActorCount(NightAuditIssueLevel Level, int? UserId, int Count);
