namespace App.Modules.PMS.Application;

/// <summary>
/// Sổ công nợ của MỘT đối tác tại ngày D (R-08-11-10…14) — luôn TÍNH RA, không lưu.
/// </summary>
/// <param name="PartnerId">Đối tác.</param>
/// <param name="AsOf">Ngày D đã dùng.</param>
/// <param name="Debt">Công nợ còn lại (R-08-11-10).</param>
/// <param name="Unallocated">Dư chưa phân bổ (R-08-11-12).</param>
/// <param name="Age0To30">Thẻ tuổi nợ 0–30 ngày.</param>
/// <param name="Age31To60">Thẻ tuổi nợ 31–60 ngày.</param>
/// <param name="Age61To90">Thẻ tuổi nợ 61–90 ngày.</param>
/// <param name="AgeOver90">Thẻ tuổi nợ trên 90 ngày.</param>
/// <param name="Lines">Phần còn nợ từng Receivable gốc (kể cả bằng 0), cũ nhất trước.</param>
/// <param name="KnownTransactionIds">Mọi Receivable của đối tác (kể cả đã huỷ / dòng đối ứng) — phân biệt «không phải công nợ của đối tác» với «đã đổi trạng thái».</param>
public sealed record PartnerDebtLedger(int PartnerId, DateTime AsOf, decimal Debt, decimal Unallocated, decimal Age0To30, decimal Age31To60, decimal Age61To90, decimal AgeOver90,
    IReadOnlyList<PartnerDebtLine> Lines, IReadOnlySet<int> KnownTransactionIds);
