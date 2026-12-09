namespace App.Modules.PMS.Application;

/// <summary>Một phiếu thu / phiếu đảo ở VW-20 (R-08-11-46): <c>Kind</c>, <c>Amount</c>, <c>DateSystem</c>.</summary>
/// <param name="Id">Số phiếu.</param>
/// <param name="Kind">0 Phiếu thu · 1 Phiếu đảo.</param>
/// <param name="Amount">Số tiền (dương).</param>
/// <param name="DateSystem">Ngày hệ thống của phiếu.</param>
public sealed record PartnerDebtViewReceipt(int Id, byte Kind, decimal Amount, DateTime DateSystem);
