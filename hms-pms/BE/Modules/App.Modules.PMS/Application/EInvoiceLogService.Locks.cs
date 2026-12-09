using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class EInvoiceLogService
{
    private static readonly EInvoiceStatus[] _notLocking = [EInvoiceStatus.Draft, EInvoiceStatus.Cancelled, EInvoiceStatus.Replaced];

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-09-06-28, 29: mã đặt phòng (khớp đủ) HOẶC mã giao dịch (quy ra bill chứa nó — VW-05; trang 100 ⇒ «Giao dịch đã huỷ…»); mã không thuộc khách sạn ⇒ «Không tìm thấy bill nào».
    /// Mỗi bill có giao dịch doanh thu (Nature 0, không ở trang 100) kèm hoá đơn giữ khoá (<c>IsLocked</c> + trạng thái Signed / Issued / Adjusted) hoặc «Chưa lập hoá đơn còn hiệu lực». [Side-effect] Chỉ đọc.
    /// </remarks>
    public async Task<APIResponse<List<EInvoiceLockBillDTO>>> SearchLocks(EInvoiceLockSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(command);
            var reference = command.BookingReference?.Trim();
            if (string.IsNullOrEmpty(reference) && command.TransactionId is null)
                return Reject<List<EInvoiceLockBillDTO>>(EInvoiceLogRules.MsgLockRequired);

            List<EInvoiceBillKey> keys;
            if (command.TransactionId is { } transactionId)
            {
                var tx = await _transactions.FirstOrDefaultAsync(x => x.Id == transactionId, cancellationToken: ct);
                // R-09-06-28: kết quả là bill có giao dịch Nature Revenue ⇒ mã không có / thuộc khách sạn khác / không phải doanh thu (thanh toán, đặt cọc…) ⇒ «Không tìm thấy bill nào».
                if (tx is null || tx.Nature != EInvoiceLogRules.NatureRevenue)
                    return Reject<List<EInvoiceLockBillDTO>>(EInvoiceLogRules.MsgLockNotFound);
                if (tx.Page == EInvoiceRules.CancelledPage)
                    return Reject<List<EInvoiceLockBillDTO>>(EInvoiceLogRules.MsgTransactionCancelled);
                keys = [new EInvoiceBillKey(tx.ReservationId, tx.FolioReservationRoomId, tx.Page)];
            }
            else
            {
                var reservationId = (await _reservations.SearchAsync(x => x.BookingReference == reference, select: x => x.Id, cancellationToken: ct)).FirstOrDefault();
                if (reservationId == 0)
                    return Reject<List<EInvoiceLockBillDTO>>(EInvoiceLogRules.MsgLockNotFound);
                keys = (await _transactions.SearchAsync(x => x.ReservationId == reservationId && x.Nature == EInvoiceLogRules.NatureRevenue && x.Page != EInvoiceRules.CancelledPage,
                        select: x => new { x.FolioReservationRoomId, x.Page }, cancellationToken: ct))
                    .Select(x => new EInvoiceBillKey(reservationId, x.FolioReservationRoomId, x.Page)).Distinct().ToList();
                if (keys.Count == 0)
                    return Reject<List<EInvoiceLockBillDTO>>(EInvoiceLogRules.MsgLockNotFound);
            }

            var facts = (await _bills.LoadAsync(keys, [], ct)).ToDictionary(x => x.Key);
            var reservationIds = keys.Select(x => x.ReservationId).Distinct().ToList();
            var locks = await _invoiceBills.GetAllAsync(x => reservationIds.Contains(x.ReservationId) && x.IsLocked, ct);
            var invoiceIds = locks.Select(x => x.EInvoiceId).Distinct().ToList();
            var live = invoiceIds.Count == 0 ? new Dictionary<int, (string? Number, EInvoiceStatus Status)>()
                : (await _invoices.SearchAsync(x => invoiceIds.Contains(x.Id) && !_notLocking.Contains(x.Status), select: x => new { x.Id, x.InvoiceNumber, x.Status }, cancellationToken: ct))
                    .ToDictionary(x => x.Id, x => (x.InvoiceNumber, x.Status));
            var result = keys.OrderBy(x => x.FolioReservationRoomId.HasValue).ThenBy(x => x.FolioReservationRoomId).ThenBy(x => x.Page).Select(key =>
            {
                var fact = facts.GetValueOrDefault(key);
                var hold = locks.Where(x => x.ReservationId == key.ReservationId && x.FolioReservationRoomId == key.FolioReservationRoomId && x.Page == key.Page && live.ContainsKey(x.EInvoiceId))
                    .OrderBy(x => x.EInvoiceId).FirstOrDefault();
                var dto = new EInvoiceLockBillDTO
                {
                    ReservationId = key.ReservationId, BookingReference = fact?.BookingReference ?? reference ?? string.Empty, FolioReservationRoomId = key.FolioReservationRoomId,
                    FolioName = fact?.FolioName ?? FolioRules.FolioName(key.FolioReservationRoomId), Page = key.Page,
                };
                if (hold is not null)
                {
                    var (number, status) = live[hold.EInvoiceId];
                    dto.IsLocked = true;
                    dto.InvoiceId = hold.EInvoiceId;
                    dto.InvoiceDisplayNumber = EInvoiceRules.DisplayNumber(number, hold.EInvoiceId);
                    dto.InvoiceStatus = status;
                    dto.LockedAt = hold.LockedAt;
                }

                return dto;
            }).ToList();
            return APIResponseWith<List<EInvoiceLockBillDTO>>.StatusOk(result);
        }
        catch (Exception ex) when (ex is Domain.HotelScope.HotelAccessDeniedException or Domain.HotelScope.HotelReferenceNotFoundException)
        {
            return Reject<List<EInvoiceLockBillDTO>>(EInvoiceLogRules.MsgLockNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<EInvoiceLockBillDTO>>(ex); }
    }
}
