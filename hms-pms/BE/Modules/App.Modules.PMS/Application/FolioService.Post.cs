using App.Modules.PMS.Application.Command;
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
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] K13 (R-08-02-1…25): tra <c>RequestId</c> → kiểm đầu vào → TX-05 { khoá <c>TimeSystem</c> chia sẻ → so <c>ExpectedDate</c> → khoá <c>Reservation</c> chia sẻ → khoá ngoại cùng khách sạn → kiểm dịch vụ (Revenue, Sử dụng, không mã gán đặc biệt, không giảm giá) → Folio / trang / phòng →
    /// số lượng ≤ CF-43 → giá / chiết khấu → MỘT hàm tính thuế phí → ghi <c>Transaction</c> (+ <c>TransactionItem</c>) → nhật ký <c>PostService</c> → <c>CommandRequest</c> OK }. Revenue KHÔNG gắn ca, KHÔNG <c>PaymentRef</c>.
    /// [Side-effect] INSERT <c>Transaction</c>, <c>TransactionItem</c>, <c>adm.Log</c>, <c>CommandRequest</c>. KHÔNG phát EV-05, KHÔNG trừ kho (A-110 mục 3, 4).
    /// </remarks>
    public Task<APIResponse<FolioPostResultDTO>> PostService(PostFolioServiceCommand model, CancellationToken ct = default)
        => ExecuteAsync<FolioPostResultDTO>(model.RequestId, () => ValidatePostService(model), timeout => RunPostServiceAsync(model, timeout, ct), ct);

    private static APIResponse<FolioPostResultDTO>? ValidatePostService(PostFolioServiceCommand m)
    {
        if (ValidateExpectedDate<FolioPostResultDTO>(m.ExpectedDate) is { } input)
            return input;
        if (m.Note is { } note && note.Trim().Length > FolioRules.ReasonMaxLength)
            return RejectField<FolioPostResultDTO>(nameof(m.Note), "Ghi chú tối đa 500 ký tự");
        if (m.Price is < 0)
            return RejectField<FolioPostResultDTO>(nameof(m.Price), FolioRules.MsgPriceNegative);
        if (m.Price is > FolioRules.MaxPrice)
            return RejectField<FolioPostResultDTO>(nameof(m.Price), FolioRules.MsgPriceLimit);
        if (m.Price is { } p && !FolioRules.IsWhole(p))
            return RejectField<FolioPostResultDTO>(nameof(m.Price), "Giá phải là số nguyên đồng");
        if (m.DiscountRate is > 0 && m.DiscountPrice is > 0)
            return RejectField<FolioPostResultDTO>(nameof(m.DiscountPrice), "Chỉ nhập chiết khấu theo phần trăm hoặc theo số tiền, không nhập đồng thời");
        if (m.DiscountRate is < 0 or > 100 || (m.DiscountRate is { } r && FolioRules.Scale(r) > 3))
            return RejectField<FolioPostResultDTO>(nameof(m.DiscountRate), "Chiết khấu phần trăm phải từ 0 đến 100, tối đa 3 chữ số thập phân");
        if (m.DiscountPrice is { } dp && (dp < 0 || !FolioRules.IsWhole(dp)))
            return RejectField<FolioPostResultDTO>(nameof(m.DiscountPrice), "Chiết khấu theo số tiền phải là số nguyên đồng không âm");
        return null;
    }

    /// <param name="requireCheckin">ĐỢT 3 (M7, R-08-02-31): dòng của lô «ghi theo số phòng» ⇒ phòng-đơn phát sinh PHẢI còn Checkin, đọc DƯỚI khoá phòng-đơn (mặc định false: K13 thường nhận Giữ chỗ / Đang ở).</param>
    private async Task<FolioAttempt<FolioPostResultDTO>> RunPostServiceAsync(PostFolioServiceCommand m, TimeSpan timeout, CancellationToken ct, bool requireCheckin = false)
    {
        var requestId = CommandRequestGuard.Normalize(m.RequestId);
        var (context, date, stop) = await BeginAsync<FolioPostResultDTO>(m.ReservationId!.Value, m.ExpectedDate, exclusive: false, timeout, ct);
        if (stop is not null)
            return FolioAttempt<FolioPostResultDTO>.Done(stop);
        var ctx = context!;

        await _services.RequireSameHotelAsync(m.ServiceId!.Value, ct);
        if (m.UseReservationRoomId is { } use)
            await _reservationRooms.RequireSameHotelAsync(use, ct);
        if (m.FolioReservationRoomId is { } folio)
            await _reservationRooms.RequireSameHotelAsync(folio, ct);

        var service = await _services.FirstOrDefaultAsync(x => x.Id == m.ServiceId.Value, cancellationToken: ct);
        var type = service is null ? null : await _serviceTypes.FirstOrDefaultAsync(x => x.Id == service.ServiceTypeId, cancellationToken: ct);
        if (service is null || type is null)
            return Stop(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
        if (!service.Status || !type.Status || type.Nature != EServiceTypeNature.Revenue)
            return StopAt(nameof(m.ServiceId), "Dịch vụ không dùng được để ghi giao dịch doanh thu");

        var bindingCode = await BindingCodeOfAsync(service.Id, ct);
        if (FolioRules.RouteMessage(bindingCode, service.IsDiscountTrans) is { } route)
            return Stop(FolioRules.CodeServiceRoute, route);

        var (maxPage, maxQuantity) = await LimitsAsync(ct);
        var page = m.Page!.Value;
        if (CheckTarget(ctx, m.FolioReservationRoomId, page, maxPage) is { } blocked)
            return StopWith(blocked);
        if (await InvoiceLockedTargetAsync(ctx.Reservation.Id, m.FolioReservationRoomId, page, ct) is { } invoiced)   // GATE-09 phần hoá đơn MOD-09 (F-09-06 R-09-06-45, #35)
            return StopWith(invoiced);
        if (type.RequireRoom && m.UseReservationRoomId is null)
            return StopAt(nameof(m.UseReservationRoomId), FolioRules.MsgRoomRequired);
        if (CheckUseRoom(ctx, m.UseReservationRoomId, anyStatus: false) is { } roomBlocked)
            return StopWith(roomBlocked);
        var useRoom = m.UseReservationRoomId is { } useId ? ctx.Rooms.First(x => x.Id == useId) : null;
        if (requireCheckin && useRoom?.Status != EReservationRoomStatus.Checkin)
            return Stop(FolioRules.RowNotCheckin, "Phòng-đơn không còn đang Checkin");

        // ── Giá (R-08-02-10): chỉ sửa khi IsAllowEditPrice; khác niêm yết không hỏi lý do, chỉ ghi nhật ký hai giá ──
        var listPrice = service.Price;
        var price = service.IsAllowEditPrice && m.Price is { } typed ? typed : listPrice;

        decimal quantity;
        decimal itemSum = 0;
        List<TransactionItem>? items = null;
        if (service.BillType == EBillType.BillItems)
        {
            var built = await BuildItemsAsync(service, m.Products, maxQuantity, ct);
            if (built.Error is { } itemError)
                return StopAt(nameof(m.Products), itemError);
            items = built.Items;
            itemSum = built.Items!.Sum(x => x.Total);
            quantity = 1;
            price = itemSum;
        }
        else
        {
            var q = m.Quantity ?? 0;
            if (q == 0)
                return StopAt(nameof(m.Quantity), FolioRules.MsgQuantityZero);
            if (q < 0)
                return StopAt(nameof(m.Quantity), FolioRules.MsgQuantityNegative);
            if (FolioRules.Scale(q) > 3)
                return StopAt(nameof(m.Quantity), "Số lượng tối đa 3 chữ số thập phân");
            if (q > maxQuantity)
                return StopAt(nameof(m.Quantity), $"Số lượng vượt giới hạn {FolioRules.Num(maxQuantity)}");
            quantity = q;
        }

        var gross = FolioMath.Round(price * quantity);
        var discountRate = m.DiscountRate ?? 0;
        var discountPrice = m.DiscountPrice ?? 0;
        if (discountPrice > Math.Abs(gross))
            return StopAt(nameof(m.DiscountPrice), "Chiết khấu theo số tiền không được vượt Giá × Số lượng");
        var amounts = FolioMath.Compute(price, quantity, discountRate, discountPrice, service.TaxRate, service.ServiceCharge, service.IsNET);
        if (Math.Abs(amounts.Total) > FolioRules.MaxTotal)
            return StopAt(nameof(m.Quantity), FolioRules.MsgTotalLimit);

        var row = NewRevenue(ctx, service, bindingCode, useRoom, m.FolioReservationRoomId, page, price, quantity, discountRate, discountPrice, amounts, FolioRules.Clean(m.Note), date, (byte)service.BillType);
        await LockStockProductsAsync([], items?.Select(x => x.ProductId), timeout, ct);   // K59 (A-118, R-12-05-16): khoá Product TRƯỚC lần ghi đầu
        await InsertAsync(row, items, ct);

        var lines = new List<string> { $"Folio: {FolioRules.FolioName(m.FolioReservationRoomId)}, trang {page}", $"Total: {FolioRules.FormatMoney(row.Total)}" };
        if (price != listPrice && service.BillType == EBillType.Default)
            lines.Add($"Giá khác niêm yết: niêm yết {FolioRules.FormatMoney(listPrice)}, dùng {FolioRules.FormatMoney(price)}");
        await LogAsync("Transaction", row.Id, "PostService", lines);

        var bills = await _transactions.SumByBillAsync(ctx.Reservation.Id, ct);
        return await FinishAsync(requestId, [row], BillBalance(bills, m.FolioReservationRoomId, page), date, [], ct);
    }

    /// <summary>Dựng các dòng sản phẩm của dịch vụ <c>BillType</c> 1 (R-08-02-14, R-08-02-25): sản phẩm Sử dụng đã liên kết với dịch vụ; số lượng dương ≤ CF-43, ≤ 3 chữ số lẻ; giá mặc định <c>Product.Price</c> (sửa chỉ khi dịch vụ cho sửa giá); kho = kho của dịch vụ hoặc Kho chính.</summary>
    private async Task<(List<TransactionItem>? Items, string? Error)> BuildItemsAsync(Service service, List<FolioProductLine>? lines, decimal maxQuantity, CancellationToken ct)
    {
        var linked = (await _productsServices.GetAllAsync(x => x.ServiceId == service.Id, ct)).Select(x => x.ProductId).ToHashSet();
        if (linked.Count == 0)
            return (null, FolioRules.MsgNoProductLinked);
        if (lines is not null && lines.Any(x => x is null))   // phần tử null trong JSON ⇒ từ chối, không để chạm NullReference (lỗi 500)
            return (null, FolioRules.MsgNullLine);
        var wanted = (lines ?? []).Where(x => x.Quantity != 0).ToList();
        if (wanted.Count == 0)
            return (null, "Cần ít nhất một sản phẩm có số lượng khác 0");
        if (wanted.Select(x => x.ProductId).Distinct().Count() != wanted.Count)
            return (null, "Mỗi sản phẩm chỉ nhập một dòng");

        foreach (var id in wanted.Select(x => x.ProductId))
            await _products.RequireSameHotelAsync(id, ct);
        var ids = wanted.Select(x => x.ProductId).ToList();
        var products = (await _products.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var warehouse = await SaleWarehouseAsync(service, ct);
        var now = AppClock.Now;
        var result = new List<TransactionItem>();
        foreach (var line in wanted)
        {
            if (!linked.Contains(line.ProductId) || !products.TryGetValue(line.ProductId, out var product) || !product.Status)
                return (null, "Sản phẩm không thuộc dịch vụ hoặc đã ngừng sử dụng");
            if (line.Quantity < 0)
                return (null, FolioRules.MsgQuantityNegative);
            if (FolioRules.Scale(line.Quantity) > 3 || line.Quantity > maxQuantity)
                return (null, $"Số lượng vượt giới hạn {FolioRules.Num(maxQuantity)} (tối đa 3 chữ số thập phân)");
            var price = service.IsAllowEditPrice && line.Price is { } typed ? typed : product.Price;
            if (price < 0)
                return (null, FolioRules.MsgPriceNegative);
            if (price > FolioRules.MaxPrice)
                return (null, FolioRules.MsgPriceLimit);
            if (!FolioRules.IsWhole(price))
                return (null, "Giá phải là số nguyên đồng");
            result.Add(new TransactionItem
            {
                HotelId = service.HotelId, ProductId = product.Id, ProductName = product.Name.Trim(), WarehouseId = warehouse,
                Quantity = line.Quantity, Price = price, Total = FolioMath.Round(price * line.Quantity), CreatedDate = now, CreatedUser = _currentUser.UserId,
            });
        }

        return (result, null);
    }

    private static string ChangeLogTextQuote(string? value) => PTCore.Common.ChangeLogText.Quote(value);
}
