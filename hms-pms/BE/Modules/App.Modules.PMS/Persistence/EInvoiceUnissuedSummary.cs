namespace App.Modules.PMS.Persistence;

/// <summary>Hoá đơn đã ký chưa phát hành của khách sạn (R-09-04-14): tổng số và các mã đầu theo <c>Id</c>.</summary>
/// <param name="Total">Tổng số hoá đơn.</param>
/// <param name="Ids">Các mã đầu tiên (nháp số …).</param>
public sealed record EInvoiceUnissuedSummary(int Total, List<int> Ids);
