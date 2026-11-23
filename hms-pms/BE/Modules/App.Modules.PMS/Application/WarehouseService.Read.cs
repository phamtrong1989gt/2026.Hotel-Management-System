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
/// Phần ĐỌC của <see cref="WarehouseService"/>: SearchPaged · Count (hàng chip) · GetById · CountReferences · CountReferencesBatch. Không ghi CSDL, không nhật ký. MỌI hàm chỉ thấy kho / dịch vụ / giao dịch / sổ kho / kiểm kê / chuyển kho của khách sạn của vai trò (repository có phạm vi — R-02-16-1);
/// hàm THEO ID gặp bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403 (bộ lọc <c>HotelScopeViolationFilter</c>).
/// </summary>
public partial class WarehouseService
{
    /// <summary>Tìm kiếm phân trang kho theo Mã / Tên / Trạng thái.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="WarehouseDTO"/> kèm tổng số dòng.</returns>
    /// <remarks>
    /// [Rule] Chỉ kho của khách sạn đang làm việc (R-02-16-1), kể cả Ngừng sử dụng. Cỡ trang mặc định 50, tối đa 100 (<c>ListStandard.ClampPageSize</c> — R-02-16-19); thứ tự mặc định Mã tăng dần (R-02-16-19) — entity <c>Warehouse</c> do module Hotel tạo chưa có <c>[SearchDefaultSort]</c>
    /// nên dịch vụ tự đặt Mã tăng dần khi client không gửi cột sắp (hoặc gửi cột ngoài danh sách cho phép); chiều sắp theo <c>ListStandard.IsAscending</c>. [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<WarehouseDTO>>> SearchPagedAsync(WarehouseSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = SearchBuilder.BuildPredicate<Warehouse, WarehouseSearchPagedCommand>(command);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, _sortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);
            if (sortBy.Length == 0)
            {
                sortBy = nameof(Warehouse.Code);   // thứ tự mặc định R-02-16-19: Mã tăng dần (Mã duy nhất trong khách sạn nên thứ tự ổn định)
                ascending = true;
            }

            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => q.OrderByDynamic(sortBy, ascending),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<Warehouse, WarehouseDTO>(data);
            await _userMapping.MapUserObjectsAsync<WarehouseDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<WarehouseDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip trạng thái của lưới (M1): «Tất cả» + Sử dụng + Không sử dụng.</summary>
    /// <param name="command">Bộ lọc Mã / Tên; trường <c>IsActive</c> (cột chip) và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba chip: Tất cả (tổng hai nhóm), Sử dụng, Không sử dụng (nhóm trống = 0).</returns>
    /// <remarks>[Rule] Dùng CHUNG hàm dựng điều kiện với SearchPaged (<see cref="SearchBuilder"/>), xoá giá trị cột chip trước khi dựng để mỗi chip tự đếm nhóm của nó (Rule 16, PRD 5.2); chỉ đếm kho của khách sạn đang làm việc. [Side-effect] Không ghi, không nhật ký.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(WarehouseCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.IsActive = null;   // cột chip: không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn
            var predicate = SearchBuilder.BuildPredicate<Warehouse, WarehouseCountCommand>(command);
            var raw = await _repository.CountByIsActiveAsync(predicate, ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Lấy kho mới nhất theo Id — dùng nạp lại trước khi mở hộp sửa (F-02-16 luồng Sửa bước 1).</summary>
    /// <param name="id">Id kho.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại" khi không còn (PRD 9.11); thuộc khách sạn khác ⇒ 403, không trả dữ liệu (R-02-16-1).</returns>
    public async Task<APIResponse<WarehouseDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);   // khách sạn khác ⇒ HotelAccessDeniedException (403)
            // [Guard] Không còn bản ghi (đã bị xoá bởi người khác) → "Dữ liệu không tồn tại" (PRD 9.11).
            if (entity == null)
                return APIResponseWith<WarehouseDTO>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<WarehouseDTO>.StatusOk(await ToDtoAsync(entity));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<WarehouseDTO>(ex); }
    }

    /// <summary>Đếm số bản ghi đang tham chiếu một kho theo từng bảng (cho hộp xác nhận xoá M3 / cảnh báo ngừng sử dụng M4 / thông báo chặn kho xuất của dịch vụ).</summary>
    /// <param name="id">Id kho.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, tổng, đang Sử dụng, mã dịch vụ) chỉ gồm bảng có tổng &gt; 0 (Service · TransactionItem · StockMovement · StockCount · StockTransfer); rỗng = không còn tham chiếu.</returns>
    /// <remarks>
    /// [Rule] Đếm TRONG khách sạn của vai trò (repository có phạm vi) [AI-PROPOSED]. Id kho của khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, KHÔNG đếm bảng nào (hàm THEO ID nhất quán — A-84 mục 5, test M15 số 4; decisions.md #14);
    /// Id không còn ⇒ danh sách rỗng (không báo lỗi). Dòng <c>Service</c> mang <c>ActiveCount</c> + ≤ 10 mã dịch vụ đang dùng làm kho xuất (R-02-16-11b). [Side-effect] Chỉ đọc, không nhật ký; thêm MỘT truy vấn tồn tại theo Id.
    /// </remarks>
    public async Task<APIResponse<List<WarehouseReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Kho của khách sạn khác ⇒ ExistsAsync ném HotelAccessDeniedException (403); không còn ⇒ không có gì để đếm.
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<WarehouseReferenceCountDTO>>.StatusOk([]);

            var counts = await CountAllReferencesAsync([id], MaxServiceCodesShown, ct);
            return APIResponseWith<List<WarehouseReferenceCountDTO>>.StatusOk(counts.ToItems(id));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<WarehouseReferenceCountDTO>>(ex); }
    }

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-16-12): các dòng ĐANG Sử dụng trong số đã chọn có tham chiếu, là Kho chính hoặc có dịch vụ đang dùng làm kho xuất.</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng (Id, Mã, Tên, tổng, số dịch vụ đang dùng làm kho xuất, cờ Kho chính) thoả điều kiện trên, sắp theo Id; rỗng = ngừng thẳng không cần cảnh báo.</returns>
    /// <remarks>
    /// [Rule] Dòng đã Ngừng sử dụng bị bỏ qua (BatchDeactivate cũng bỏ qua dòng đó); Id không còn bị bỏ qua. Có Id của khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, không trả một phần (<c>GetByIdsAsync</c> có phạm vi — A-84 mục 5; decisions.md #14; giao diện chỉ gửi Id của trang đang xem nên không gặp).
    /// Quá <see cref="MaxBatchSize"/> hoặc rỗng ⇒ từ chối như hàm lô khác. Dòng Kho chính / <c>ActiveCount</c> &gt; 0 vẫn có mặt (BatchDeactivate sẽ chặn dù đã xác nhận) — hộp M6 CÓ tính cả dòng đó vào tổng và nêu «sẽ bị chặn» (điều phối chốt 2026-11-22, thống nhất với Zone / RoomType / ServiceType; decisions.md #10).
    /// [Side-effect] Tải dòng theo Id (<c>GetByIdsAsync</c>) + 6 truy vấn đếm gom (MỘT mỗi bảng, <c>StockTransfer</c> 2); không ghi, không nhật ký. Hình dạng hàm [AI-PROPOSED].
    /// </remarks>
    public async Task<APIResponse<List<WarehouseBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            var ids = (req.SelectedIds ?? []).Distinct().ToList();
            // [Guard] Không chọn dòng nào / vượt trần lô → từ chối (như BatchActionExecutor — R53.G).
            if (ids.Count == 0)
                return APIResponseWith<List<WarehouseBatchReferenceCountDTO>>.WithMessage(false, "Cần cung cấp SelectedIds.");
            if (ids.Count > MaxBatchSize)
                return APIResponseWith<List<WarehouseBatchReferenceCountDTO>>.WithMessage(false, $"Số lượng vượt quá giới hạn cho phép ({MaxBatchSize} dòng/lần).");

            var found = await _repository.GetByIdsAsync(ids, ct);   // THEO ID: Id khách sạn khác ⇒ 403; Id không còn ⇒ bỏ qua
            var active = found.Where(x => x.IsActive).ToList();
            if (active.Count == 0)
                return APIResponseWith<List<WarehouseBatchReferenceCountDTO>>.StatusOk([]);

            var counts = await CountAllReferencesAsync(active.Select(x => x.Id).ToList(), 0, ct);
            var items = active
                .Select(x => new WarehouseBatchReferenceCountDTO
                {
                    Id = x.Id,
                    Code = x.Code,
                    Name = x.Name,
                    Count = counts.Total(x.Id),
                    ActiveCount = counts.ActiveServices(x.Id),
                    IsMain = IsMainCode(x.Code),
                })
                .Where(x => x.Count > 0 || x.IsMain)
                .OrderBy(x => x.Id)
                .ToList();
            return APIResponseWith<List<WarehouseBatchReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<WarehouseBatchReferenceCountDTO>>(ex); }
    }
}
