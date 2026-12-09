using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

public partial class FolioService
{
    private static FolioAttempt<FolioPostResultDTO> Stop(string code, string message)
        => FolioAttempt<FolioPostResultDTO>.Done(Reject<FolioPostResultDTO>(code, message));

    /// <summary>Từ chối cả lệnh kèm danh sách mã giao dịch GỐC vướng (G4): <c>Data.BlockedIds</c>.</summary>
    private static FolioAttempt<FolioPostResultDTO> StopBlocked(string code, string message, IReadOnlyCollection<int> blockedIds)
    {
        var response = Reject<FolioPostResultDTO>(code, message);
        response.Data.BlockedIds = blockedIds.Distinct().Order().ToList();
        return FolioAttempt<FolioPostResultDTO>.Done(response);
    }

    private static FolioAttempt<FolioPostResultDTO> StopAt(string field, string message)
        => FolioAttempt<FolioPostResultDTO>.Done(RejectField<FolioPostResultDTO>(field, message));

    private static FolioAttempt<FolioPostResultDTO> StopWith((string Code, string Message) error) => Stop(error.Code, error.Message);

    /// <summary>
    /// Dựng giao dịch Revenue MỚI (CMD-02 chế độ <c>Normal</c>; R-08-02-3, R-08-02-22, R-08-02-23): chép snapshot dịch vụ lúc ghi, <c>PostMode</c> 0, <c>ShiftId</c> TRỐNG (Revenue không gắn ca), <c>PaymentRef</c> TRỐNG, <c>HasRealCash</c> 1, <c>TaxFormulaVersion</c> 1.
    /// </summary>
    private Transaction NewRevenue(FolioContext ctx, Service service, string? bindingCode, ReservationRoom? useRoom, int? folioRoomId, int page, decimal price, decimal quantity, decimal discountRate, decimal discountPrice, FolioAmounts a, string? note, DateTime date, byte billType)
        => new()
        {
            HotelId = ctx.Reservation.HotelId, ReservationId = ctx.Reservation.Id,
            UseReservationRoomId = useRoom?.Id, FolioReservationRoomId = folioRoomId, RoomId = useRoom?.RoomId,
            ServiceId = service.Id, ServiceName = service.Name.Trim(), BindingCode = bindingCode, IsDiscountTrans = service.IsDiscountTrans,
            Nature = 0, PaymentKind = null, IsCash = false, BillType = billType, Page = page,
            Price = price, Quantity = quantity, TaxRate = service.TaxRate, ServiceRate = service.ServiceCharge,
            DiscountRate = discountRate, DiscountPrice = discountPrice, TotalDiscount = a.TotalDiscount,
            TotalFirstTax = a.TotalFirstTax, TotalService = a.TotalService, TotalTax = a.TotalTax, Total = a.Total, IsNET = service.IsNET,
            DateSystem = date, ShiftId = null, PaymentRef = null, PostMode = 0, HasRealCash = true, TaxFormulaVersion = 1,
            Note = note, CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId,
        };

    /// <summary>Thêm giao dịch (và các dòng sản phẩm) rồi LƯU để có <c>Id</c>; trong giao dịch đang mở của <c>ExecuteAsync</c>.</summary>
    private async Task InsertAsync(Transaction row, List<TransactionItem>? items, CancellationToken ct)
    {
        await _transactions.AddAsync(row, ct);
        await _transactions.SaveChangesAsync(ct);
        if (items is { Count: > 0 })
        {
            foreach (var item in items)
                item.TransactionId = row.Id;
            await _items.AddRangeAsync(items, ct);
            await _items.SaveChangesAsync(ct);
        }

        // K59 (MOD-12, A-118): ghi kho tự động trong CÙNG giao dịch — giao dịch có dòng sản phẩm (EV-05) hoặc giao dịch đảo dấu (EV-06). Bên nhận lỗi ⇒ ném ⇒ hoàn cả giao dịch.
        if (_stockSink is not null && (items is { Count: > 0 } || row.ReferentType == 1))
            await _stockSink.OnTransactionInsertedAsync(row, items ?? [], ct);
    }

    /// <summary>
    /// K59 (MOD-12, A-118; R-12-05-16 / 19): nhờ bên nhận kho khoá TRƯỚC — MỘT lần, theo <c>ProductId</c> tăng dần — hợp sản phẩm của mọi dòng lệnh sắp chèn (dòng sản phẩm của <paramref name="transactionIds"/> + <paramref name="productIds"/>).
    /// Gọi SAU các khoá của Folio (TimeSystem → Reservation → Shift → Transaction) và TRƯỚC lần <c>InsertAsync</c> đầu. Folio KHÔNG biết luật kho: bên nhận tự chọn sản phẩm cần khoá. Không có bên nhận ⇒ không làm gì.
    /// </summary>
    private async Task LockStockProductsAsync(IReadOnlyCollection<int> transactionIds, IEnumerable<int>? productIds, TimeSpan timeout, CancellationToken ct)
    {
        if (_stockSink is null)
            return;
        var ids = new HashSet<int>(productIds ?? []);
        if (transactionIds.Count > 0)
            ids.UnionWith((await _items.GetAllAsync(x => transactionIds.Contains(x.TransactionId), ct)).Select(x => x.ProductId));
        await _stockSink.LockProductsAsync(ids, timeout, ct);
    }

    /// <summary>Kết thúc một lệnh ghi thành công: dựng kết quả MỎNG (chỉ Id và số), lưu <c>CommandRequest</c> OK CÙNG giao dịch, trả phản hồi (R-08-02-18).</summary>
    private async Task<FolioAttempt<FolioPostResultDTO>> FinishAsync(string requestId, List<Transaction> created, decimal billBalance, DateTime date, List<string> warnings, CancellationToken ct, List<int>? cancelled = null, int? replacementId = null)
    {
        var result = new FolioPostResultDTO
        {
            ResultCode = CommandRequestGuard.CodeOk, TransactionIds = created.Select(x => x.Id).ToList(), CancelledIds = cancelled ?? [],
            BillBalance = billBalance, DateSystem = date, Warnings = warnings, ReplacementId = replacementId,
        };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return FolioAttempt<FolioPostResultDTO>.Done(APIResponseWith<FolioPostResultDTO>.StatusOk(result));
    }

    /// <summary>Số dư bill SAU khi ghi: số dư trước cộng <c>Total</c> có dấu của các dòng vừa ghi vào đúng bill đó.</summary>
    private static decimal BalanceAfter(IReadOnlyList<FolioBillTotal> bills, int? folioRoomId, int page, decimal delta)
        => BillBalance(bills, folioRoomId, page) + delta;

    /// <summary>Lý do 1..500 sau khi cắt khoảng trắng (R-08-02-10, R-08-04-17): trả thông điệp lỗi hoặc null.</summary>
    private static string? CheckReason(string? reason, string requiredMessage, string tooLongMessage, int maxLength = FolioRules.ReasonMaxLength)
    {
        var cleaned = FolioRules.Clean(reason);
        if (cleaned is null)
            return requiredMessage;
        return cleaned.Length > maxLength ? tooLongMessage : null;
    }
}
