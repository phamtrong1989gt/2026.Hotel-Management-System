namespace App.Modules.PMS.Application;

/// <summary>Khoá của một dòng kết quả kiểm: cặp (mã kiểm, module) trên một cổng (R-11-02-9). Mã kiểm GATE-05 là <c>NA-nn</c> của danh mục NA (MOD-11 làm chủ, R-11-02-11); GATE-06 dùng mã vướng làm mã kiểm.</summary>
/// <param name="CheckCode">Mã kiểm (<c>NA-06</c>, <c>GIAO_DICH_NGAY_MOI</c> …).</param>
/// <param name="Module">Module đăng ký (<c>MOD-08</c> …).</param>
/// <param name="Gate">Cổng.</param>
public sealed record NightAuditCheckDescriptor(string CheckCode, string Module, NightAuditGate Gate);
