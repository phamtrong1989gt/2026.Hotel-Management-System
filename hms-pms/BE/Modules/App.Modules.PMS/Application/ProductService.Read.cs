using System.Globalization;
using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>Phần ĐỌC của <see cref="ProductService"/>: danh sách, chip, theo Id, đếm tham chiếu, ô chọn dịch vụ / đơn vị tính và gắn dữ liệu cho Xuất Excel.</summary>
public partial class ProductService
{
    /// <summary>Thứ tự tên của ô chọn đơn vị tính — tăng dần theo bảng so sánh tiếng Việt (R-01-03-18).</summary>
    private static readonly StringComparer _unitNameOrder = StringComparer.Create(CultureInfo.GetCultureInfo("vi-VN"), ignoreCase: true);

    /// <inheritdoc />
    public async Task<APIResponse<List<ProductDTO>>> SearchPagedAsync(ProductSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = BuildPredicate(command);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);
            if (sortBy.Length == 0)
            {
                sortBy = nameof(Product.Code);   // thứ tự mặc định R-02-11-24: Mã tăng dần (Mã duy nhất trong khách sạn nên thứ tự ổn định)
                ascending = true;
            }

            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => q.OrderByDynamic(sortBy, ascending),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<Product, ProductDTO>(data);
            await HydrateAsync(result.Data, ct);
            await _userMapping.MapUserObjectsAsync<ProductDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ProductDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(ProductCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.Status = null;   // cột chip: không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn
            var raw = await _repository.CountByStatusAsync(BuildPredicate(command), ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<ProductDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);   // khách sạn khác ⇒ HotelAccessDeniedException (403)
            // [Guard] Không còn bản ghi (đã bị xoá bởi người khác) → "Dữ liệu không tồn tại".
            if (entity == null)
                return Fail(ResponseMessages.NotFound);
            return APIResponseWith<ProductDTO>.StatusOk(await ToDtoAsync(entity, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ProductDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<List<ProductReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Id khách sạn khác ⇒ 403; không còn ⇒ danh sách rỗng.
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<ProductReferenceCountDTO>>.StatusOk([]);
            var counts = await CountAllReferencesAsync([id], ct);
            var items = counts.ToItems(id);
            // Phần ĐANG MỞ cho hộp cảnh báo Ngừng sử dụng (A-241): dòng bán ở đơn đang mở + dòng của phiếu kiểm kê chưa ghi; sổ kho và phiếu chuyển kho ghi là xong nên không có «đang mở».
            if (items.Find(x => x.TableName == ProductReferenceCounts.TableTransactionItem) is { } sold)
                sold.OpenCount = (await _transactionItemRepository.CountOpenByProductAsync([id], ct)).GetValueOrDefault(id);
            if (items.Find(x => x.TableName == ProductReferenceCounts.TableStockCountLine) is { } counted)
                counted.OpenCount = (await _stockCountLineRepository.CountOpenByProductAsync([id], ct)).GetValueOrDefault(id);
            return APIResponseWith<List<ProductReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ProductReferenceCountDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<List<ProductBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            var ids = (req.SelectedIds ?? []).Distinct().ToList();
            // [Guard] Không chọn dòng nào / vượt trần lô → từ chối (như BatchActionExecutor — R53.G).
            if (ids.Count == 0)
                return APIResponseWith<List<ProductBatchReferenceCountDTO>>.WithMessage(false, "Cần cung cấp SelectedIds.");
            if (ids.Count > MaxBatchSize)
                return APIResponseWith<List<ProductBatchReferenceCountDTO>>.WithMessage(false, $"Số lượng vượt quá giới hạn cho phép ({MaxBatchSize} dòng/lần).");

            var found = await _repository.GetByIdsAsync(ids, ct);   // THEO ID: Id khách sạn khác ⇒ 403; Id không còn ⇒ bỏ qua
            var active = found.Where(x => x.Status).ToList();
            if (active.Count == 0)
                return APIResponseWith<List<ProductBatchReferenceCountDTO>>.StatusOk([]);

            var activeIds = active.Select(x => x.Id).ToList();
            var counts = await CountAllReferencesAsync(activeIds, ct);
            var openSold = await _transactionItemRepository.CountOpenByProductAsync(activeIds, ct);   // A-241: phần ĐANG MỞ
            var openCounted = await _stockCountLineRepository.CountOpenByProductAsync(activeIds, ct);
            var items = active
                .Select(x => new ProductBatchReferenceCountDTO { Id = x.Id, Code = x.Code, Name = x.Name, Count = counts.Total(x.Id), OpenCount = openSold.GetValueOrDefault(x.Id) + openCounted.GetValueOrDefault(x.Id) })
                .Where(x => x.Count > 0)
                .OrderBy(x => x.Id)
                .ToList();
            return APIResponseWith<List<ProductBatchReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ProductBatchReferenceCountDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<List<ProductServiceOptionDTO>>> SearchServices(ProductServiceLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim().ToLower();
            var services = await _serviceRepository.SearchTopAsync(
                MaxLookupItems,
                x => x.Status && x.BillType == EBillType.BillItems && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Code),
                cancellationToken: ct);
            return APIResponseWith<List<ProductServiceOptionDTO>>.StatusOk(services.Select(ToOption).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ProductServiceOptionDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Danh mục theo khách sạn (A-97): đọc theo yêu cầu qua repository CÓ PHẠM VI, KHÔNG cache dùng chung (A-84 mục 4). Đơn vị chưa gán khách sạn ⇒ bị chặn. [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<List<MinUnitDTO>>> SearchUnits(CancellationToken ct = default)
    {
        // Trần của ô chọn (A-140 «SearchUnits có trần»): đơn vị của MỘT khách sạn — 1000 là giới hạn an toàn bộ nhớ, không phải luật nghiệp vụ [AI-PROPOSED].
        const int maxUnits = 1000;
        try
        {
            // Chỉ chiếu 4 cột của MinUnitDTO; CSDL sắp theo Id để Take lặp lại được, thứ tự Tên tiếng Việt vẫn sắp trong bộ nhớ như cũ.
            var units = await _unitRepository.SearchTopAsync(maxUnits, orderBy: q => q.OrderBy(x => x.Id),
                select: x => new Unit { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status }, cancellationToken: ct);
            var ordered = units.OrderBy(x => x.Name, _unitNameOrder).ThenBy(x => x.Id).ToList();
            return APIResponseWith<List<MinUnitDTO>>.StatusOk(_mapper.Map<List<MinUnitDTO>>(ordered));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<MinUnitDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: gắn tên đơn vị + dịch vụ liên kết cho dòng Xuất Excel (kể cả «Xuất đã chọn») bằng CÙNG hàm của danh sách (R-02-11-25, R47.K). Tham số: <paramref name="rows"/> — các dòng; <paramref name="ct"/>. Trả về: không. Tác dụng phụ: đọc CSDL, sửa dòng tại chỗ.
    /// </summary>
    /// <param name="rows">Dòng xuất.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    public async Task EnrichExportRowsAsync(List<ProductDTO> rows, CancellationToken ct = default)
        => await HydrateAsync(rows, ct);

    /// <summary>Điều kiện lọc dùng chung của SearchPaged và Count: lọc chuẩn theo lệnh cộng danh sách đơn vị tính chọn nhiều (R-02-11-24).</summary>
    private static Expression<Func<Product, bool>> BuildPredicate(ProductSearchPagedCommand command)
    {
        var predicate = SearchBuilder.BuildPredicate<Product, ProductSearchPagedCommand>(command);
        var unitIds = command.UnitIds is { Count: > 0 } ? command.UnitIds.Distinct().ToList() : null;
        if (unitIds == null)
            return predicate;
        Expression<Func<Product, bool>> byUnit = x => unitIds.Contains(x.UnitId);
        return SearchBuilder.Combine(predicate, byUnit);
    }
}
