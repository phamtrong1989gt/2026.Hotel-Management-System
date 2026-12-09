using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC của <see cref="ServiceTypeService"/> — SearchPaged · Count · GetById · CountReferences · CountReferencesBatch. Chỉ đọc, không ghi, không nhật ký; mọi truy vấn qua repository có phạm vi nên chỉ thấy loại dịch vụ của khách sạn đang làm việc (H1).
/// </summary>
public partial class ServiceTypeService
{
    /// <summary>Tìm kiếm phân trang loại dịch vụ theo Mã / Tên / Bản chất / Trạng thái, trong khách sạn đang làm việc.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="ServiceTypeDTO"/> kèm tổng số dòng.</returns>
    /// <remarks>
    /// [Rule] Cỡ trang mặc định 50, tối đa 100 (R-02-09-22); thứ tự mặc định Mã tăng dần (entity <c>[SearchDefaultSort]</c>); cột sắp ngoài danh sách cho phép rơi về mặc định. Chỉ bản ghi của khách sạn đang chọn (repository có phạm vi tự lọc — R-02-09-1).
    /// Xuất Excel (chế độ bộ lọc) gọi lại hàm này từng trang nên cũng theo bộ lọc + thứ tự đang sắp. [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<ServiceTypeDTO>>> SearchPagedAsync(ServiceTypeSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = SearchBuilder.BuildPredicate<ServiceType, ServiceTypeSearchPagedCommand>(command);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => q.OrderByDynamic(ListStandard.ValidateSortBy(command.SortBy, _sortableFields), ListStandard.IsAscending(command.SortType)),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<ServiceType, ServiceTypeDTO>(data);
            await _userMapping.MapUserObjectsAsync<ServiceTypeDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ServiceTypeDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip trạng thái của lưới (M1): «Tất cả» + Sử dụng + Ngừng sử dụng.</summary>
    /// <param name="command">Bộ lọc Mã / Tên / Bản chất; trường <c>Status</c> (cột chip) và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba chip: Tất cả (tổng hai nhóm), Sử dụng, Ngừng sử dụng (nhóm trống = 0).</returns>
    /// <remarks>[Rule] Dùng CHUNG hàm dựng điều kiện với SearchPaged (<see cref="SearchBuilder"/>), xoá giá trị cột chip trước khi dựng để mỗi chip tự đếm nhóm của nó (Rule 16); chỉ khách sạn đang làm việc. [Side-effect] Không ghi, không nhật ký.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(ServiceTypeCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.Status = null;   // cột chip: không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn
            var predicate = SearchBuilder.BuildPredicate<ServiceType, ServiceTypeCountCommand>(command);
            var raw = await _repository.CountByStatusAsync(predicate, ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Lấy loại dịch vụ mới nhất theo Id — dùng nạp lại trước khi mở hộp sửa (F-02-09 luồng Sửa bước 1).</summary>
    /// <param name="id">Id loại dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại" khi không còn.</returns>
    /// <remarks>[Rule] Bản ghi thuộc khách sạn KHÁC ⇒ repository có phạm vi ném <c>HotelAccessDeniedException</c> (ghi vào ngữ cảnh khách sạn ⇒ <c>HotelScopeViolationFilter</c> trả 403 dù dịch vụ bắt ngoại lệ ở đây; không lộ dữ liệu — HOTEL_MISMATCH). [Side-effect] Không ghi.</remarks>
    public async Task<APIResponse<ServiceTypeDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);
            // [Guard] Không còn bản ghi (đã bị xoá bởi người khác) → "Dữ liệu không tồn tại".
            if (entity == null)
                return APIResponseWith<ServiceTypeDTO>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<ServiceTypeDTO>.StatusOk(await ToDtoAsync(entity));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ServiceTypeDTO>(ex); }
    }

    /// <summary>Đếm số bản ghi đang tham chiếu một loại dịch vụ theo từng bảng, kèm số đang Sử dụng (cho khoá ba ô khi mở hộp Sửa, hộp xoá M3 và cảnh báo ngừng sử dụng M4).</summary>
    /// <param name="id">Id loại dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, số lượng, số đang Sử dụng) chỉ gồm bảng có Count &gt; 0 (Service); rỗng = không còn tham chiếu hoặc loại không còn.</returns>
    /// <remarks>
    /// [Rule] Đếm <c>Service.ServiceTypeId</c> theo Id (DC-12, mọi dịch vụ kể cả đã Ngừng sử dụng; ActiveCount = <c>Status</c> true — R-02-09-12/16). Loại thuộc khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> từ repository có phạm vi (403, không lộ số đếm) — kiểm bằng <c>ExistsAsync</c> trước khi đếm;
    /// loại không còn ⇒ rỗng. [Side-effect] Chỉ đọc, không nhật ký.
    /// </remarks>
    public async Task<APIResponse<List<ServiceTypeReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Khách sạn khác ⇒ ném (403); không tồn tại ⇒ rỗng (không đếm gì).
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<ServiceTypeReferenceCountDTO>>.StatusOk([]);

            return APIResponseWith<List<ServiceTypeReferenceCountDTO>>.StatusOk(await CountReferenceItemsAsync(id, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ServiceTypeReferenceCountDTO>>(ex); }
    }

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-09-17): các dòng ĐANG Sử dụng trong số đã chọn có số dịch vụ tham chiếu &gt; 0.</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng (Id, Mã, Tên, số đếm, số đang Sử dụng) có số đếm &gt; 0, sắp theo Id; rỗng = ngừng thẳng không cần cảnh báo.</returns>
    /// <remarks>
    /// [Rule] Dòng đã Ngừng sử dụng bị bỏ qua (BatchDeactivate cũng bỏ qua dòng đó); Id không còn bị bỏ qua; có Id của khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, không trả một phần (<c>GetByIdsAsync</c> có phạm vi — A-84 mục 3; thống nhất với RoomType #10, decisions #18 bản 2026-12-01). Quá <see cref="MaxBatchSize"/> hoặc rỗng ⇒ từ chối như hàm lô khác.
    /// [Side-effect] Hai truy vấn đọc (tải dòng theo Id — có phạm vi + MỘT GROUP BY trên Service); không ghi, không nhật ký. Hình dạng hàm [AI-PROPOSED].
    /// </remarks>
    public async Task<APIResponse<List<ServiceTypeBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            var ids = (req.SelectedIds ?? []).Distinct().ToList();
            // [Guard] Không chọn dòng nào / vượt trần lô → từ chối (như BatchActionExecutor — R53.G).
            if (ids.Count == 0)
                return APIResponseWith<List<ServiceTypeBatchReferenceCountDTO>>.WithMessage(false, "Cần cung cấp SelectedIds.");
            if (ids.Count > MaxBatchSize)
                return APIResponseWith<List<ServiceTypeBatchReferenceCountDTO>>.WithMessage(false, $"Số lượng vượt quá giới hạn cho phép ({MaxBatchSize} dòng/lần).");

            var found = await _repository.GetByIdsAsync(ids, ct);   // THEO ID (fail-closed, như RoomType #10 — A-140 C8, decisions #18): Id khách sạn khác ⇒ HotelAccessDeniedException ⇒ 403, không trả một phần; Id không còn ⇒ bỏ qua
            var active = found.Where(x => x.Status).ToList();
            var counts = active.Count == 0
                ? new Dictionary<int, (int Total, int Active)>()
                : await _serviceRepository.CountByServiceTypeAsync(active.Select(x => x.Id).ToList(), ct);

            var items = active
                .Where(x => counts.TryGetValue(x.Id, out var n) && n.Total > 0)
                .OrderBy(x => x.Id)
                .Select(x => new ServiceTypeBatchReferenceCountDTO { Id = x.Id, Code = x.Code, Name = x.Name, Count = counts[x.Id].Total, ActiveCount = counts[x.Id].Active })
                .ToList();
            return APIResponseWith<List<ServiceTypeBatchReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ServiceTypeBatchReferenceCountDTO>>(ex); }
    }
}
