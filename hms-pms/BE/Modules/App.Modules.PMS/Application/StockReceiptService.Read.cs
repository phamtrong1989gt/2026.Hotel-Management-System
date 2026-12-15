using System.Globalization;
using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC của <see cref="StockReceiptService"/>: SearchPaged · Count · GetFilterOptions · GetFormContext · GetById. Chỉ dữ liệu của khách sạn đang làm việc (repository có phạm vi); KHÔNG ghi gì.
/// </summary>
public partial class StockReceiptService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Từ ngày &gt; Đến ngày ⇒ chặn, không đọc (như chuyển kho); Id / người / sản phẩm / kho ≤ 0, quá 100 kho hoặc trạng thái lạ ⇒ «Bộ lọc không hợp lệ.». Sắp mặc định <c>Id</c> giảm dần; cột sắp lạ ⇒ về mặc định; mặc định 50 dòng, tối đa 100.
    /// [Side-effect] Đọc trang phiếu + MỘT truy vấn dòng sổ + MỘT truy vấn sản phẩm + MỘT truy vấn kho + tên người dùng (không N+1).
    /// </remarks>
    public async Task<APIResponse<List<StockReceiptDTO>>> SearchPagedAsync(StockReceiptSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var invalid = Validate<List<StockReceiptDTO>>(command);
            if (invalid is not null)
                return invalid;

            var predicate = await FilterAsync(command, withStatus: true, ct);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);
            var size = ListStandard.ClampPageSize(command.PageSize, StockRules.DefaultPageSize, StockRules.MaxPageSize);
            var page = Math.Max(1, command.PageIndex);
            var data = await _repository.SearchPagedAsync(
                page, size, predicate,
                q => string.IsNullOrEmpty(sortBy) ? q.OrderByDescending(x => x.Id) : q.OrderByDynamic(sortBy, ascending).ThenByDescending(x => x.Id),
                cancellationToken: ct);
            var rows = (data.Data ?? []).Select(ToDto).ToList();
            await HydrateAsync(rows, ct);
            return APIResponse<List<StockReceiptDTO>>.CreatePaged(rows, data.Total, size, page);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StockReceiptDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Cùng bộ lọc trừ trạng thái; «Tất cả» = Đã nhập + Đã huỷ. [Side-effect] Hai lần đếm ở CSDL; chỉ đọc.</remarks>
    public async Task<APIResponse<StockReceiptCountDTO>> Count(StockReceiptSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var invalid = Validate<StockReceiptCountDTO>(command);
            if (invalid is not null)
                return invalid;

            var predicate = await FilterAsync(command, withStatus: false, ct);
            var posted = await _repository.CountAsync(And(predicate, x => x.Status == EStockReceiptStatus.Posted), ct);
            var cancelled = await _repository.CountAsync(And(predicate, x => x.Status == EStockReceiptStatus.Cancelled), ct);
            return APIResponseWith<StockReceiptCountDTO>.StatusOk(new StockReceiptCountDTO { All = posted + cancelled, Posted = posted, Cancelled = cancelled });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockReceiptCountDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Danh sách NẠP SẴN của các ô lọc (R-12-03-29): MỌI kho (kể cả đã ngừng), MỌI sản phẩm có <c>UseWarehouse</c> (kể cả đã ngừng — để tra phiếu cũ), người = tài khoản đã LẬP hoặc HUỶ ít nhất một phiếu (0 = «Hệ thống»).
    /// [Side-effect] Đọc kho, sản phẩm (chỉ ba cột), hai cột người của phiếu, tên người dùng; không ghi.
    /// </remarks>
    public async Task<APIResponse<StockReceiptFilterOptionsDTO>> GetFilterOptions(CancellationToken ct = default)
    {
        try
        {
            var warehouses = await _warehouses.GetAllAsync(ct);
            var products = await _products.SearchAsync(
                predicate: x => x.UseWarehouse, orderBy: q => q.OrderBy(x => x.Code),
                select: x => new Product { Id = x.Id, Code = x.Code, Name = x.Name }, cancellationToken: ct);
            var userIds = await _repository.DistinctUserIdsAsync(ct);
            var holders = userIds.Select(x => new StockReceiptDTO { CreatedUser = x }).ToList();
            var named = holders.Where(x => x.CreatedUser > 0).ToList();
            if (named.Count > 0)
                await _userMapping.MapUserObjectsAsync<StockReceiptDTO, PTCore.Modules.Identity.Application.DTO.MinApplicationUserDTO>(named);

            return APIResponseWith<StockReceiptFilterOptionsDTO>.StatusOk(new StockReceiptFilterOptionsDTO
            {
                Warehouses = warehouses.OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
                    .Select(x => new StockReceiptFilterWarehouseDTO { Id = x.Id, Name = x.Name, Active = x.IsActive }).ToList(),
                Products = products.Select(x => new StockReceiptFilterProductDTO { Id = x.Id, Code = x.Code, Name = x.Name }).ToList(),
                Users = holders.Select(x => new StockReceiptFilterUserDTO
                {
                    Id = x.CreatedUser,
                    Name = x.CreatedUser == 0 ? StockRules.SystemUserName
                        : string.IsNullOrWhiteSpace(x.CreatedUserObject?.DisplayName) ? x.CreatedUser.ToString(CultureInfo.InvariantCulture) : x.CreatedUserObject.DisplayName,
                }).ToList(),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockReceiptFilterOptionsDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Ngày hệ thống qua VW-01 (trống khi chưa có); CHỈ kho đang Sử dụng (R-12-03-4) và sản phẩm <c>UseWarehouse</c> + <c>Status</c> true (R-12-03-3), sắp theo Mã; <c>Stocks</c> = tồn tại ngày hệ thống của mọi kho đang Sử dụng có tồn khác 0
    /// (MỘT câu GROUP BY, R-12-03-10); chưa có ngày hệ thống ⇒ không tính tồn. [Side-effect] Đọc kho, sản phẩm, đơn vị, tồn; không ghi.
    /// </remarks>
    public async Task<APIResponse<StockReceiptFormContextDTO>> GetFormContext(CancellationToken ct = default)
    {
        try
        {
            var systemDate = (await _timeSystem.GetAsync(ct))?.Date;
            var warehouses = (await _warehouses.GetAllAsync(x => x.IsActive, ct)).OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase).ToList();
            var products = (await _products.GetAllAsync(x => x.UseWarehouse && x.Status, ct)).OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase).ToList();
            var units = await UnitNamesAsync(products, ct);

            var stocks = new Dictionary<int, List<StockReceiptStockDTO>>();
            if (systemDate is { } day && warehouses.Count > 0 && products.Count > 0)
            {
                var known = products.Select(x => x.Id).ToHashSet();
                foreach (var row in await _movements.GetStockTotalsAsync(warehouses.Select(x => x.Id).ToList(), day, byWarehouse: true, ct))
                {
                    if (row.WarehouseId is { } warehouseId && row.Stock != 0 && known.Contains(row.ProductId))
                    {
                        if (!stocks.TryGetValue(row.ProductId, out var list))
                            stocks[row.ProductId] = list = [];
                        list.Add(new StockReceiptStockDTO { WarehouseId = warehouseId, Quantity = row.Stock });
                    }
                }
            }

            return APIResponseWith<StockReceiptFormContextDTO>.StatusOk(new StockReceiptFormContextDTO
            {
                SystemDate = systemDate,
                Warehouses = warehouses.Select(x => new StockReceiptWarehouseOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, IsMain = IsMainWarehouse(x) }).ToList(),
                Products = products.Select(x => new StockReceiptProductOptionDTO
                {
                    Id = x.Id, Code = x.Code, Name = x.Name, UnitName = units.GetValueOrDefault(x.UnitId, string.Empty),
                    Stocks = stocks.GetValueOrDefault(x.Id)?.OrderBy(s => s.WarehouseId).ToList() ?? [],
                }).ToList(),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockReceiptFormContextDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Nạp theo điều kiện trên repository có phạm vi nên phiếu khách sạn khác không thấy ⇒ «Không tìm thấy phiếu nhập» (R-12-03-26). Dòng theo thứ tự dòng sổ (<c>Id</c> tăng); <c>CurrentStock</c> = tồn của (kho của phiếu, sản phẩm) tại ngày hệ thống
    /// (chưa có ngày hệ thống ⇒ tồn mọi dòng) bằng MỘT câu GROUP BY (R-12-03-30). [Side-effect] Đọc dòng sổ, sản phẩm, đơn vị, tồn; không ghi.
    /// </remarks>
    public async Task<APIResponse<StockReceiptDetailDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var receipt = await _repository.FirstOrDefaultAsync(x => x.Id == id, cancellationToken: ct);
            if (receipt == null)
                return APIResponseWith<StockReceiptDetailDTO>.WithMessage(false, StockReceiptRules.MsgNotFound);

            var dto = new StockReceiptDetailDTO
            {
                Id = receipt.Id, Date = receipt.Date, WarehouseId = receipt.WarehouseId, SupplierName = receipt.SupplierName, Note = receipt.Note, Status = receipt.Status,
                CreatedDate = receipt.CreatedDate, CreatedUser = receipt.CreatedUser,
                CancelledDate = receipt.CancelledDate, CancelledUser = receipt.CancelledUser, CancelReason = receipt.CancelReason,
            };
            dto.SystemDate = (await _timeSystem.GetAsync(ct))?.Date;

            var movements = await _movements.GetAllAsync(x => x.StockReceiptId == id && x.Type == EStockMovementType.Import, ct);
            var ordered = movements.OrderBy(x => x.Id).ToList();
            var productIds = ordered.Select(x => x.ProductId).Distinct().ToList();
            var products = productIds.Count == 0 ? [] : (await _products.GetAllAsync(x => productIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            var units = await UnitNamesAsync(products.Values, ct);
            var stocks = await _movements.GetStockByProductsAsync(productIds, receipt.WarehouseId, dto.SystemDate ?? DateTime.MaxValue, ct);
            dto.Lines = ordered.Select(x =>
            {
                products.TryGetValue(x.ProductId, out var product);
                return new StockReceiptLineDTO
                {
                    ProductId = x.ProductId, ProductCode = product?.Code ?? string.Empty, ProductName = product?.Name ?? string.Empty,
                    UnitName = product is null ? string.Empty : units.GetValueOrDefault(product.UnitId, string.Empty),
                    Quantity = x.Quantity, CurrentStock = stocks.GetValueOrDefault(x.ProductId),
                };
            }).ToList();

            await HydrateAsync([dto], ct);
            return APIResponseWith<StockReceiptDetailDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<StockReceiptDetailDTO>(ex); }
    }

    /// <summary>Kiểm bộ lọc danh sách (không đọc CSDL); null = hợp lệ.</summary>
    private static APIResponse<TResult>? Validate<TResult>(StockReceiptSearchPagedCommand command)
    {
        if (command.DateFrom is { } from && command.DateTo is { } to && from > to)
            return APIResponseWith<TResult>.WithMessage(false, StockTransferRules.MsgRangeInvalid, nameof(StockReceiptSearchPagedCommand.DateFrom));
        if (command.Id is <= 0 || command.CreatedUser is <= 0 || command.ProductId is <= 0
            || (command.Status is { } status && !Enum.IsDefined(status))
            || command.WarehouseId is { } warehouses && (warehouses.Any(x => x <= 0) || warehouses.Distinct().Count() > StockReceiptRules.MaxWarehouseFilter))
            return APIResponseWith<TResult>.WithMessage(false, StockTransferRules.MsgFilterInvalid);
        return null;
    }

    /// <summary>
    /// Hàm làm gì: biểu thức lọc danh sách — mọi biến bắt null = không lọc phía đó. Bộ lọc Sản phẩm đổi sang «số phiếu CÓ dòng Nhập của sản phẩm» bằng MỘT truy vấn gộp trên sổ kho (có phạm vi khách sạn).
    /// Tham số: lệnh; <paramref name="withStatus"/> — có lọc theo trạng thái không (Count bỏ qua); token huỷ. Trả về: biểu thức. Tác dụng phụ: một lần đọc sổ khi có lọc sản phẩm.
    /// </summary>
    private async Task<Expression<Func<StockReceipt, bool>>> FilterAsync(StockReceiptSearchPagedCommand command, bool withStatus, CancellationToken ct)
    {
        var id = command.Id;
        var user = command.CreatedUser;
        var status = withStatus ? command.Status : null;
        var warehouses = command.WarehouseId is { Count: > 0 } w ? w.Distinct().ToList() : null;
        var supplier = StockReceiptRules.Clean(command.SupplierName)?.ToLower();
        DateTime? from = command.DateFrom?.ToDateTime(TimeOnly.MinValue);
        DateTime? to = command.DateTo?.ToDateTime(TimeOnly.MinValue);
        List<int>? receiptIds = null;
        if (command.ProductId is { } productId)
        {
            var found = await _movements.SearchAsync<int>(
                predicate: x => x.ProductId == productId && x.StockReceiptId != null && x.Type == EStockMovementType.Import,
                select: x => x.StockReceiptId!.Value, cancellationToken: ct);
            receiptIds = found.Distinct().ToList();
        }

        return x => (id == null || x.Id == id)
            && (status == null || x.Status == status)
            && (user == null || x.CreatedUser == user || x.CancelledUser == user)
            && (warehouses == null || warehouses.Contains(x.WarehouseId))
            && (supplier == null || (x.SupplierName != null && x.SupplierName.ToLower().Contains(supplier)))
            && (from == null || x.Date >= from)
            && (to == null || x.Date <= to)
            && (receiptIds == null || receiptIds.Contains(x.Id));
    }

    /// <summary>Gộp hai biểu thức lọc bằng VÀ.</summary>
    private static Expression<Func<StockReceipt, bool>> And(Expression<Func<StockReceipt, bool>> left, Expression<Func<StockReceipt, bool>> right)
    {
        var body = new ParameterReplacer(right.Parameters[0], left.Parameters[0]).Visit(right.Body);
        return Expression.Lambda<Func<StockReceipt, bool>>(Expression.AndAlso(left.Body, body), left.Parameters[0]);
    }

    /// <summary>Đổi tham số của một cây biểu thức sang tham số khác (để gộp hai biểu thức lọc).</summary>
    private sealed class ParameterReplacer(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : base.VisitParameter(node);
    }
}
