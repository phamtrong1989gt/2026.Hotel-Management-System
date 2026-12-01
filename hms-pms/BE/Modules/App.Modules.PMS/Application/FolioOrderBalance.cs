namespace App.Modules.PMS.Application;

/// <summary>VW-06 theo ĐƠN (F-08-09 R-08-09-4…8, 16, 17, 20): <c>Balance</c> của đơn và từng Folio, đơn đã hoàn tất theo DC-16 chưa, và công nợ đối tác treo. Số dư luôn tính ra, KHÔNG có cột lưu.</summary>
/// <param name="ReservationId">Id đơn.</param>
/// <param name="Balance">Tổng <c>Total</c> mọi Folio của đơn (kể cả trang 100, sổ quỹ chung); có <c>AsOfDate</c> thì chỉ giao dịch có <c>DateSystem</c> không sau ngày đó.</param>
/// <param name="Folios">Số dư từng Folio có giao dịch hoặc có phòng-đơn (sổ quỹ chung luôn có).</param>
/// <param name="IsCompleted">Đơn hoàn tất theo DC-16 (mọi phòng-đơn nhóm Cuối và mọi bill bằng 0).</param>
/// <param name="ReceivableOutstanding">Tổng <c>Total</c> CÓ DẤU của Receivable hiệu lực (khác 0 nghĩa là còn công nợ đối tác treo).</param>
/// <param name="EverHadReceivable">Đơn từng có bất kỳ giao dịch Receivable nào, kể cả đã đảo dấu hoặc huỷ.</param>
public sealed record FolioOrderBalance(int ReservationId, decimal Balance, IReadOnlyList<FolioFolioBalance> Folios, bool IsCompleted, decimal ReceivableOutstanding, bool EverHadReceivable);
