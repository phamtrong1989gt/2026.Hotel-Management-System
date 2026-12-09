using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỐI SOÁT + KIỂM TOÀN VẸN của <see cref="StockService"/> (F-12-05 M5 / M6 / M7). Chỉ đọc (R-12-05-38, 42): không ghi, không khoá, không sự kiện, không nhật ký.
/// </summary>
public partial class StockService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] CHỈ dòng tự sinh (R-12-05-21). Từ &gt; Đến ⇒ «Từ ngày không được lớn hơn Đến ngày.»; Loại ngoài 0 / 1, sản phẩm / kho khách sạn khác ⇒ «Bộ lọc không hợp lệ.». Giao dịch nguồn đọc MỘT lượt mỗi bảng cho cả trang (≤ 100 mã — R-12-05-22).
    /// [Side-effect] Chỉ đọc.
    /// </remarks>
    public async Task<APIResponse<List<StockReconciliationDTO>>> SearchReconciliation(StockReconciliationSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.DateFrom is { } fromDay && command.DateTo is { } toDay && fromDay > toDay)
                return APIResponseWith<List<StockReconciliationDTO>>.WithMessage(false, StockTransferRules.MsgRangeInvalid, nameof(StockReconciliationSearchCommand.DateFrom));
            if (command.Type is not (null or (int)EStockMovementType.Import or (int)EStockMovementType.Export)
                || !await ProductValidAsync(command.ProductId, ct) || !await WarehousesValidAsync(command.WarehouseId, ct))
                return APIResponseWith<List<StockReconciliationDTO>>.WithMessage(false, StockTransferRules.MsgFilterInvalid);

            var productId = command.ProductId;
            var warehouses = command.WarehouseId is { Count: > 0 } w ? w.Distinct().ToList() : null;
            EStockMovementType? type = command.Type is { } t ? (EStockMovementType)(byte)t : null;
            DateTime? from = command.DateFrom?.ToDateTime(TimeOnly.MinValue);
            DateTime? to = command.DateTo?.ToDateTime(TimeOnly.MinValue);
            var (page, size) = Paging(command.PageIndex, command.PageSize);
            var data = await _movements.SearchPagedAsync(
                page, size,
                x => x.ReferenceTransactionItemId != null && (x.Type == EStockMovementType.Import || x.Type == EStockMovementType.Export)
                    && (productId == null || x.ProductId == productId) && (warehouses == null || warehouses.Contains(x.WarehouseId))
                    && (type == null || x.Type == type) && (from == null || x.Date >= from) && (to == null || x.Date <= to),
                q => q.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id),
                cancellationToken: ct);
            var rows = await ToReconciliationAsync(data.Data ?? [], ct);
            return APIResponse<List<StockReconciliationDTO>>.CreatePaged(rows, data.Total, size, page);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StockReconciliationDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Dòng thủ công / không còn / khách sạn khác ⇒ «Dữ liệu không tồn tại». [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<StockReconciliationDTO>> GetReconciliationById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _movements.FirstOrDefaultAsync(x => x.Id == id && x.ReferenceTransactionItemId != null, cancellationToken: ct);
            if (entity == null)
                return APIResponseWith<StockReconciliationDTO>.WithMessage(false, ResponseMessages.NotFound);
            return APIResponseWith<StockReconciliationDTO>.StatusOk((await ToReconciliationAsync([entity], ct))[0]);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockReconciliationDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Chưa có ngày hệ thống ⇒ «Khách sạn chưa có ngày hệ thống», không chạy (R-12-05-39); Ngày kiểm &gt; ngày hệ thống hoặc Mã kiểm lạ ⇒ «Bộ lọc không hợp lệ.». Chạy lại đúng bộ thu vướng của bốn kiểm (R-12-05-38),
    /// trả MỌI vướng; sắp Mã kiểm tăng dần rồi Thời điểm ghi giảm dần (trống cuối). [Side-effect] Chỉ đọc.
    /// </remarks>
    public async Task<APIResponse<List<StockIntegrityIssueDTO>>> SearchIntegrity(StockIntegritySearchCommand command, CancellationToken ct = default)
    {
        try
        {
            if (await SystemDateAsync(ct) is not { } systemDate)
            {
                var none = APIResponseWith<List<StockIntegrityIssueDTO>>.WithMessage(false, StockTransferRules.MsgNoSystemDate);
                none.Data = [];
                return none;
            }

            var day = command.Date?.ToDateTime(TimeOnly.MinValue) ?? systemDate;
            var checkCode = string.IsNullOrWhiteSpace(command.CheckCode) ? null : command.CheckCode.Trim().ToUpperInvariant();
            if (day > systemDate || (checkCode is not null && !StockIntegrityCollector.CloseChecks.Contains(checkCode)))
                return APIResponseWith<List<StockIntegrityIssueDTO>>.WithMessage(false, StockTransferRules.MsgFilterInvalid);

            var lastClose = await _nightAuditLogs.SearchTopAsync(1, x => x.Action == ENightAuditAction.Close, q => q.OrderByDescending(x => x.CreatedDate), cancellationToken: ct);
            var findings = await _integrity.CollectAllAsync(day, systemDate, lastClose.FirstOrDefault()?.CreatedDate, checkCode, ct);
            var sorted = findings
                .OrderBy(x => x.CheckCode, StringComparer.Ordinal)
                .ThenBy(x => x.ActedAt is null)
                .ThenByDescending(x => x.ActedAt)
                .ToList();
            var (page, size) = Paging(command.PageIndex, command.PageSize);
            var slice = sorted.Skip((page - 1) * size).Take(size).ToList();

            var productIds = slice.Where(x => x.ProductId != null).Select(x => x.ProductId!.Value).Distinct().ToList();
            var products = productIds.Count == 0 ? [] : (await _products.GetAllAsync(x => productIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            var rows = slice.Select(x => new StockIntegrityIssueDTO
            {
                CheckCode = x.CheckCode, IssueCode = x.IssueCode, Level = (byte)x.Level, Message = x.Message, Date = x.Date, ProductId = x.ProductId,
                ProductName = x.ProductId is { } p && products.TryGetValue(p, out var product) ? product.Name : null,
                ObjectId = x.ObjectId, UserId = x.ActorUser, ActedAt = x.ActedAt, FixLink = x.FixLink,
            }).ToList();
            await _userMapping.MapUserObjectsAsync<StockIntegrityIssueDTO, MinApplicationUserDTO>(rows);
            return APIResponse<List<StockIntegrityIssueDTO>>.CreatePaged(rows, sorted.Count, size, page);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StockIntegrityIssueDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: dựng dòng đối soát kèm giao dịch nguồn — MỘT lượt <c>TransactionItem</c>, MỘT lượt <c>Transaction</c>, MỘT lượt <c>Service</c> cho cả trang (R-12-05-22); mã không thấy ⇒ ô nguồn trống.
    /// Tham số: các dòng kho tự sinh. Trả về: DTO đã gắn sản phẩm / kho / người ghi. Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<List<StockReconciliationDTO>> ToReconciliationAsync(List<StockMovement> movements, CancellationToken ct)
    {
        if (movements.Count == 0)
            return [];
        var itemIds = movements.Select(x => x.ReferenceTransactionItemId!.Value).Distinct().ToList();
        var items = (await _items.GetAllAsync(x => itemIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var transactionIds = items.Values.Select(x => x.TransactionId).Distinct().ToList();
        var transactions = transactionIds.Count == 0 ? [] : (await _transactions.GetAllAsync(x => transactionIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var serviceIds = transactions.Values.Select(x => x.ServiceId).Distinct().ToList();
        var services = serviceIds.Count == 0 ? [] : (await _services.GetAllAsync(x => serviceIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);

        var rows = movements.Select(x =>
        {
            var item = items.GetValueOrDefault(x.ReferenceTransactionItemId!.Value);
            var transaction = item is null ? null : transactions.GetValueOrDefault(item.TransactionId);
            return new StockReconciliationDTO
            {
                Id = x.Id, Date = x.Date, ProductId = x.ProductId, WarehouseId = x.WarehouseId, Type = x.Type, Quantity = x.Quantity, Note = x.Note,
                ReferenceTransactionItemId = x.ReferenceTransactionItemId, SourceKind = StockRules.SourceKind(x.Type, item?.Quantity),
                TransactionId = item?.TransactionId, TransactionDate = transaction?.DateSystem, ItemQuantity = item?.Quantity, Page = transaction?.Page,
                ServiceName = transaction is null ? null : services.GetValueOrDefault(transaction.ServiceId)?.Name ?? transaction.ServiceName,
                CreatedDate = x.CreatedDate, CreatedUser = x.CreatedUser,
            };
        }).ToList();

        var productIds = rows.Select(x => x.ProductId).Distinct().ToList();
        var warehouseIds = rows.Select(x => x.WarehouseId).Distinct().ToList();
        var products = (await _products.GetAllAsync(x => productIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var warehouses = (await _warehouses.GetAllAsync(x => warehouseIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        foreach (var row in rows)
        {
            if (products.TryGetValue(row.ProductId, out var product))
            {
                row.ProductCode = product.Code;
                row.ProductName = product.Name;
            }

            if (warehouses.TryGetValue(row.WarehouseId, out var warehouse))
            {
                row.WarehouseName = warehouse.Name;
                row.WarehouseActive = warehouse.IsActive;
            }
        }

        await _userMapping.MapUserObjectsAsync<StockReconciliationDTO, MinApplicationUserDTO>(rows);
        return rows;
    }
}
