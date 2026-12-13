using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

public partial class ShiftService
{
    /// <summary>Trần số trang nhận từ máy khách — giữ phép tính «số dòng bỏ qua» trong tầm <c>int</c>.</summary>
    private const int CashLineMaxPageIndex = 1_000_000;

    private static readonly string[] _sortableCashLineFields = [ShiftCashLineFilter.SortTime, ShiftCashLineFilter.SortWho, ShiftCashLineFilter.SortAmount];

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] decisions #41 / #52: CHỈ ca đang mở của CHÍNH người đăng nhập (không nhận mã ca) — ca chờ duyệt thì từ chối nên số két không lộ qua ô lọc hay số đếm; loại khoản 0…3 và ô lọc hợp lệ (khác ⇒ «Bộ lọc không hợp lệ»);
    /// giao dịch lọc cùng điều kiện với tổng thu / hoàn, khoản nộp két / chi lọc bằng <see cref="ShiftMovementTotals"/> (cùng luật với tổng) nên tổng cả khoản = số trên phiếu; sắp + phân trang 10 / tối đa 50 ở máy chủ. [Side-effect] Chỉ đọc.
    /// </remarks>
    public async Task<APIResponse<ShiftCashLinesPageDTO>> GetCashLines(ShiftCashLinesCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.Kind is < 0 or > 3 || ToCashLineFilter(command) is not { } filter)
                return APIResponseWith<ShiftCashLinesPageDTO>.WithMessage(false, ShiftRules.MsgFilterInvalid);
            var shift = await FindMyUnclosedAsync(ct);
            if (shift is null)
                return APIResponseWith<ShiftCashLinesPageDTO>.WithMessage(false, ShiftRules.MsgNoOpenShift);
            if (shift.Status != EShiftStatus.Open)
                return APIResponseWith<ShiftCashLinesPageDTO>.WithMessage(false, ShiftRules.MsgStateFallback);

            var page = command.Kind <= 1
                ? await _cash.ListCashLinesAsync(shift.Id, command.Kind == 0, filter, ct)
                : await MovementLinesAsync(shift.Id, command.Kind == 2, filter, ct);
            return APIResponseWith<ShiftCashLinesPageDTO>.StatusOk(page);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftCashLinesPageDTO>(ex); }
    }

    /// <summary>Chuẩn hoá lời gọi của máy khách; null khi một ô chữ quá dài hoặc số tiền ngoài khoảng tiền của ca.</summary>
    private static ShiftCashLineFilter? ToCashLineFilter(ShiftCashLinesCommand command)
    {
        var who = ShiftRules.Clean(command.Who);
        var content = ShiftRules.Clean(command.Content);
        var reference = ShiftRules.Clean(command.Ref);
        if (who?.Length > ShiftRules.CashLineFindMaxLength || content?.Length > ShiftRules.CashLineFindMaxLength || reference?.Length > ShiftRules.CashLineFindMaxLength)
            return null;
        if (command.Amount is < 0 or > ShiftRules.CashMax)
            return null;

        var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableCashLineFields).ToLowerInvariant();
        return new ShiftCashLineFilter(
            who, content, reference, command.Amount, sortBy.Length == 0 ? ShiftCashLineFilter.SortTime : sortBy, ListStandard.IsAscending(command.SortType),
            Math.Clamp(command.PageIndex, 1, CashLineMaxPageIndex), ListStandard.ClampPageSize(command.PageSize, ShiftRules.CashLinePageSize, ShiftRules.CashLineMaxPageSize));
    }

    /// <summary>Một trang khoản nộp két (<paramref name="drop"/>) hoặc chi: ô «người nhận», «lý do», «số tiền»; không có đơn và mã tham chiếu.</summary>
    private async Task<ShiftCashLinesPageDTO> MovementLinesAsync(int shiftId, bool drop, ShiftCashLineFilter filter, CancellationToken ct)
    {
        int[] ids = [shiftId];
        var all = drop ? ShiftMovementTotals.Drop(ids) : ShiftMovementTotals.Payout(ids);
        var matched = all;
        if (AccentInsensitiveFilter.Contains<ShiftCashMovement>(filter.Who, x => x.Recipient) is { } who)
            matched = SearchBuilder.Combine(matched, who);
        if (AccentInsensitiveFilter.Contains<ShiftCashMovement>(filter.Content, x => x.Reason) is { } content)
            matched = SearchBuilder.Combine(matched, content);
        if (filter.Amount is { } amount)
            matched = SearchBuilder.Combine(matched, x => x.Amount == amount);
        var filtered = filter.Who is not null || filter.Content is not null || filter.Amount is not null;   // ô «Mã tham chiếu» không áp cho khoản của ca

        var page = new ShiftCashLinesPageDTO
        {
            AllCount = await _cashMovements.CountAsync(all, ct),
            AllAmount = await _cashMovements.SumAsync(all, x => x.Amount, ct),
        };
        page.Total = filtered ? await _cashMovements.CountAsync(matched, ct) : page.AllCount;
        page.Amount = filtered ? await _cashMovements.SumAsync(matched, x => x.Amount, ct) : page.AllAmount;

        var data = await _cashMovements.SearchPagedAsync(
            filter.PageIndex, filter.PageSize, matched,
            q => filter.SortBy switch
            {
                ShiftCashLineFilter.SortWho => filter.Sort(q, x => x.Recipient, x => x.Id),
                ShiftCashLineFilter.SortAmount => filter.Sort(q, x => x.Amount, x => x.Id),
                _ => filter.Sort(q, x => x.CreatedDate, x => x.Id),
            },
            cancellationToken: ct);
        page.Items = (data.Data ?? []).Select(x => new ShiftCashLineDTO { Id = x.Id, CreatedDate = x.CreatedDate, DateSystem = x.BusinessDate, Content = x.Reason, Note = x.Recipient, Amount = x.Amount }).ToList();
        return page;
    }
}
