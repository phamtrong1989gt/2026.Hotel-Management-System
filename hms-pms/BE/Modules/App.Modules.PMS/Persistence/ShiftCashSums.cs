namespace App.Modules.PMS.Persistence;

/// <summary>Tổng tiền mặt THẬT của một ca do CSDL cộng (NA-13 R-10-07-28; cùng luật <c>TransactionCashReader</c>: nhóm <c>IsCash</c> + <c>HasRealCash</c>, thu = |Σ Total âm|, chi = Σ Total dương).</summary>
/// <param name="CashIn">Thu tiền mặt.</param>
/// <param name="CashOut">Chi tiền mặt.</param>
public sealed record ShiftCashSums(decimal CashIn, decimal CashOut);
