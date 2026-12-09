using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Xem trước tiền của MỘT dòng sắp ghi (dev 2026-12-03: mọi hộp chọn dịch vụ hiện Trước thuế phí · Phí · Thuế suất · Tiền thuế · Tổng như dòng bill). KHÔNG có công thức riêng: chọn đơn giá / thuế suất / phí / IsNET
/// theo ĐÚNG luật của đường ghi tương ứng (K13 <see cref="PostService"/>, K18 <see cref="ReplaceTransaction"/>, M8 đền bù, M9 giảm giá) rồi gọi <see cref="FolioMath.Compute"/> — MỘT hàm cho mọi đường ghi (DEV CHỐT 5, R-08-02-15).
/// Chỉ đọc, không khoá, không nhật ký; không thay các kiểm của lệnh ghi.
/// </summary>
public partial class FolioService
{
    /// <summary>Kiểu dòng xem trước: ghi dịch vụ.</summary>
    public const byte PreviewCharge = 0;

    /// <summary>Kiểu dòng xem trước: khoản giảm theo số tiền (số lượng −1).</summary>
    public const byte PreviewReduce = 1;

    /// <summary>Kiểu dòng xem trước: giảm giá phần trăm của bill.</summary>
    public const byte PreviewReducePercent = 2;

    /// <inheritdoc />
    public async Task<APIResponse<FolioAmountPreviewDTO>> AmountPreview(FolioAmountPreviewQuery query, CancellationToken ct = default)
    {
        try
        {
            if (query.Kind > PreviewReducePercent)
                return APIResponseWith<FolioAmountPreviewDTO>.WithMessage(false, "Kiểu dòng không hợp lệ", nameof(query.Kind));
            var service = await PreviewServiceAsync(query, ct);
            if (service is null)
                return query.ServiceId is null && query.BindingCode is not null
                    ? APIResponseWith<FolioAmountPreviewDTO>.WithMessage(false, "Khách sạn chưa cấu hình dịch vụ đền bù", nameof(query.BindingCode))   // cùng câu lệnh ghi đền bù (M8)
                    : APIResponseWith<FolioAmountPreviewDTO>.WithMessage(false, FolioRules.MsgNotFound, nameof(query.ServiceId));

            // Thuế suất / phí / IsNET / giá niêm yết: theo dịch vụ; M14 cùng dịch vụ ⇒ snapshot của giao dịch cũ (R-08-04-33, như FolioService.Replace).
            var (taxRate, serviceRate, isNet, listPrice) = (service.TaxRate, service.ServiceCharge, service.IsNET, service.Price);
            if (query.TransactionId is { } oldId)
            {
                await _transactions.RequireSameHotelAsync(oldId, ct);
                var old = await _transactions.FirstOrDefaultAsync(x => x.Id == oldId, cancellationToken: ct);
                if (old is not null && old.ServiceId == service.Id)
                    (taxRate, serviceRate, isNet, listPrice) = (old.TaxRate, old.ServiceRate, old.IsNET, old.Price);
            }

            var dto = new FolioAmountPreviewDTO { ServiceId = service.Id, ServiceName = service.Name, TaxRate = taxRate, ServiceRate = serviceRate, IsNET = isNet };
            var line = query.Kind switch
            {
                PreviewCharge => await ChargeLineAsync(query, service, listPrice, ct),
                PreviewReduce => ReduceLine(query.Amount),
                _ => await PercentLineAsync(query, isNet, dto, ct),
            };
            if (line.Error is { } error)
            {
                dto.Message = error;
                return APIResponseWith<FolioAmountPreviewDTO>.StatusOk(dto);
            }

            var amounts = FolioMath.Compute(line.Price, line.Quantity, line.DiscountRate, line.DiscountPrice, taxRate, serviceRate, isNet);
            dto.Ready = true;
            dto.Price = line.Price;
            dto.Quantity = line.Quantity;
            dto.TotalDiscount = amounts.TotalDiscount;
            dto.TotalFirstTax = amounts.TotalFirstTax;
            dto.TotalService = amounts.TotalService;
            dto.TotalTax = amounts.TotalTax;
            dto.Total = amounts.Total;
            if (Math.Abs(amounts.Total) > FolioRules.MaxTotal)
                dto.Message = FolioRules.MsgTotalLimit;
            return APIResponseWith<FolioAmountPreviewDTO>.StatusOk(dto);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return APIResponseWith<FolioAmountPreviewDTO>.WithMessage(false, FolioRules.MsgNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioAmountPreviewDTO>(ex); }
    }

    /// <summary>Một dòng đã chọn đơn giá / số lượng / chiết khấu; <see cref="Error"/> khác null ⇒ chưa tính được.</summary>
    private sealed record PreviewLine(decimal Price, decimal Quantity, decimal DiscountRate, decimal DiscountPrice, string? Error)
    {
        public static PreviewLine Fail(string error) => new(0, 0, 0, 0, error);
    }

    /// <summary>Dịch vụ theo Id (H1) hoặc dịch vụ gán <c>COMPENSATION</c> (như M8).</summary>
    private async Task<Service?> PreviewServiceAsync(FolioAmountPreviewQuery query, CancellationToken ct)
    {
        if (query.ServiceId is { } id)
        {
            await _services.RequireSameHotelAsync(id, ct);
            return await _services.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
        }

        if (!string.Equals(query.BindingCode?.Trim(), FolioRules.BindingCompensation, StringComparison.OrdinalIgnoreCase))
            return null;
        var binding = await _bindings.FirstOrDefaultAsync(x => x.BindingCode == FolioRules.BindingCompensation, cancellationToken: ct);
        return binding is null ? null : await _services.FirstOrDefaultAsync(x => x.Id == binding.ServiceId, cancellationToken: ct);
    }

    /// <summary>Ghi dịch vụ: giá chỉ sửa được khi IsAllowEditPrice (R-08-02-10); bán theo sản phẩm ⇒ số lượng 1, giá = tổng dòng sản phẩm (CHUNG <see cref="BuildItemsAsync"/>); chiết khấu như K13.</summary>
    private async Task<PreviewLine> ChargeLineAsync(FolioAmountPreviewQuery m, Service service, decimal listPrice, CancellationToken ct)
    {
        if (m.Price is < 0)
            return PreviewLine.Fail(FolioRules.MsgPriceNegative);
        if (m.Price is > FolioRules.MaxPrice)
            return PreviewLine.Fail(FolioRules.MsgPriceLimit);
        if (m.Price is { } typedPrice && !FolioRules.IsWhole(typedPrice))
            return PreviewLine.Fail("Giá phải là số nguyên đồng");
        if (m.DiscountRate is < 0 or > 100 || (m.DiscountRate is { } r && FolioRules.Scale(r) > 3))
            return PreviewLine.Fail("Chiết khấu phần trăm phải từ 0 đến 100, tối đa 3 chữ số thập phân");
        if (m.DiscountPrice is { } dp && (dp < 0 || !FolioRules.IsWhole(dp)))
            return PreviewLine.Fail("Chiết khấu theo số tiền phải là số nguyên đồng không âm");
        if (m.DiscountRate is > 0 && m.DiscountPrice is > 0)
            return PreviewLine.Fail("Chỉ nhập chiết khấu theo phần trăm hoặc theo số tiền, không nhập đồng thời");

        var price = service.IsAllowEditPrice && m.Price is { } typed ? typed : listPrice;
        decimal quantity;
        var (_, maxQuantity) = await LimitsAsync(ct);
        if (service.BillType == EBillType.BillItems)
        {
            var built = await BuildItemsAsync(service, m.Products, maxQuantity, ct);
            if (built.Error is { } itemError)
                return PreviewLine.Fail(itemError);
            quantity = 1;
            price = built.Items!.Sum(x => x.Total);
        }
        else
        {
            var q = m.Quantity ?? 0;
            if (q == 0)
                return PreviewLine.Fail(FolioRules.MsgQuantityZero);
            if (q < 0)
                return PreviewLine.Fail(FolioRules.MsgQuantityNegative);
            if (FolioRules.Scale(q) > 3)
                return PreviewLine.Fail("Số lượng tối đa 3 chữ số thập phân");
            if (q > maxQuantity)
                return PreviewLine.Fail($"Số lượng vượt giới hạn {FolioRules.Num(maxQuantity)}");
            quantity = q;
        }

        var discountPrice = m.DiscountPrice ?? 0;
        if (discountPrice > Math.Abs(FolioMath.Round(price * quantity)))
            return PreviewLine.Fail("Chiết khấu theo số tiền không được vượt Giá × Số lượng");
        return new PreviewLine(price, quantity, m.DiscountRate ?? 0, discountPrice, null);
    }

    /// <summary>Khoản giảm theo số tiền: <c>Compute(số tiền, −1, …)</c> như M8 đền bù / M9 giảm giá số tiền.</summary>
    private static PreviewLine ReduceLine(decimal? amount)
    {
        if (amount is not { } a || a <= 0)
            return PreviewLine.Fail(FolioRules.MsgAmountZero);
        if (!FolioRules.IsWhole(a))
            return PreviewLine.Fail("Số tiền phải là số nguyên đồng");
        if (a > FolioRules.MaxPrice)
            return PreviewLine.Fail(FolioRules.MsgPriceLimit);
        return new PreviewLine(a, -1, 0, 0, null);
    }

    /// <summary>Giảm giá %: chỉ dịch vụ IsNET; số giảm = làm tròn(cơ sở × % ÷ 100) với cơ sở đọc bằng CHUNG <see cref="DiscountBasisAsync"/> (R-08-02-43, 45).</summary>
    private async Task<PreviewLine> PercentLineAsync(FolioAmountPreviewQuery m, bool isNet, FolioAmountPreviewDTO dto, CancellationToken ct)
    {
        if (!isNet)
            return PreviewLine.Fail(FolioRules.MsgDiscountNotNet);
        if (m.Percent is not { } percent || percent <= 0 || percent > 100)
            return PreviewLine.Fail(FolioRules.MsgDiscountPercentRange);
        if (FolioRules.Scale(percent) > 3)
            return PreviewLine.Fail(FolioRules.MsgDiscountPercentScale);
        if (m.ReservationId is not { } reservationId || m.Page is not { } page)
            return PreviewLine.Fail("Chọn Folio và trang của bill");
        await _reservations.RequireSameHotelAsync(reservationId, ct);
        if (m.FolioReservationRoomId is { } folio)
            await _reservationRooms.RequireSameHotelAsync(folio, ct);

        var basis = await DiscountBasisAsync(reservationId, m.FolioReservationRoomId, page, ct);
        dto.Basis = basis;
        if (basis <= 0)
            return PreviewLine.Fail(FolioRules.MsgDiscountNoBase);
        var amount = FolioMath.Round(basis * percent / 100m);
        return amount == 0 ? PreviewLine.Fail(FolioRules.MsgAmountZero) : new PreviewLine(amount, -1, 0, 0, null);
    }
}
