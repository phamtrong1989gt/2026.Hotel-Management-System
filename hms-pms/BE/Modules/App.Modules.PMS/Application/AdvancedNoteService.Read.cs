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
/// Phần ĐỌC của <see cref="AdvancedNoteService"/>: SearchPaged · Count (hàng chip) · GetById · CountReferences · CountReferencesBatch. Không ghi CSDL, không nhật ký. Danh mục THEO KHÁCH SẠN (A-97, R-01-05-17): repository có phạm vi lọc danh sách / đếm, gọi theo Id bản ghi khách sạn khác ⇒ 403; bảng nối <c>RoomAdvancedNote</c> không có <c>HotelId</c> nên chỉ đếm SAU khi xác nhận ghi chú thuộc khách sạn đang mở (DC-12).
/// </summary>
public partial class AdvancedNoteService
{
    /// <summary>Tìm kiếm phân trang ghi chú nâng cao CỦA KHÁCH SẠN của vai trò theo Mã / Tên / Loại / Trạng thái.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="AdvancedNoteDTO"/> kèm tổng số dòng.</returns>
    /// <remarks>
    /// [Rule] Cỡ trang mặc định 50, tối đa 100 (R-01-05-18); thứ tự mặc định Id giảm dần (entity <c>[SearchDefaultSort]</c>); cột sắp ngoài danh sách cho phép rơi về mặc định.
    /// Loại lọc CHỌN NHIỀU, kể cả «Chưa phân loại» = <c>Type IS NULL</c> (R-01-05-12) — dựng bằng <see cref="BuildPredicate"/> dùng chung với <see cref="Count"/>; danh sách rỗng và không chọn «Chưa phân loại» = không lọc. [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<AdvancedNoteDTO>>> SearchPagedAsync(AdvancedNoteSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = BuildPredicate(command);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => q.OrderByDynamic(ListStandard.ValidateSortBy(command.SortBy, _sortableFields), ListStandard.IsAscending(command.SortType)),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<AdvancedNote, AdvancedNoteDTO>(data);
            await _userMapping.MapUserObjectsAsync<AdvancedNoteDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<AdvancedNoteDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip trạng thái của lưới (M1): «Tất cả» + Sử dụng + Không sử dụng.</summary>
    /// <param name="command">Bộ lọc Mã / Tên / Loại; trường <c>Status</c> (cột chip) và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba chip: Tất cả (tổng hai nhóm), Sử dụng, Không sử dụng (nhóm trống = 0).</returns>
    /// <remarks>[Rule] Dùng CHUNG hàm dựng điều kiện với SearchPaged (<see cref="BuildPredicate"/>), xoá giá trị cột chip trước khi dựng để mỗi chip tự đếm nhóm của nó (Rule 16, PRD 5.2). [Side-effect] Không ghi, không nhật ký.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(AdvancedNoteCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.Status = null;   // cột chip: không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn
            var predicate = BuildPredicate(command);
            var raw = await _repository.CountByStatusAsync(predicate, ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Lấy ghi chú nâng cao mới nhất theo Id — dùng nạp lại trước khi mở hộp sửa (F-01-05 luồng Sửa bước 1).</summary>
    /// <param name="id">Id ghi chú nâng cao.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại" khi không còn (PRD 9.8); bản ghi khách sạn khác ⇒ 403 (R-01-05-17).</returns>
    public async Task<APIResponse<AdvancedNoteDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);
            // [Guard] Không còn bản ghi (đã bị xoá bởi người khác) → "Dữ liệu không tồn tại" (PRD 9.8).
            if (entity == null)
                return APIResponseWith<AdvancedNoteDTO>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<AdvancedNoteDTO>.StatusOk(await ToDtoAsync(entity));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<AdvancedNoteDTO>(ex); }
    }

    /// <summary>Đếm số bản ghi đang tham chiếu một ghi chú nâng cao theo từng bảng (cho hộp xác nhận xoá M3 / cảnh báo ngừng sử dụng M4).</summary>
    /// <param name="id">Id ghi chú nâng cao.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, số lượng) chỉ gồm bảng có Count &gt; 0 (RoomAdvancedNote); rỗng = không còn tham chiếu.</returns>
    /// <remarks>[Rule] Đếm trong khách sạn đang mở (R-01-05-8/9/11, A-97): ghi chú khách sạn khác ⇒ 403 TRƯỚC khi đếm, không còn ⇒ rỗng; bảng nối không có <c>HotelId</c> (DC-12) và nhãn chỉ được gắn cho phòng cùng khách sạn nên đếm theo <c>AdvancedNoteId</c>; mỗi hàng nối (một phòng gắn nhãn) = một tham chiếu. [Side-effect] Chỉ đọc, không nhật ký.</remarks>
    public async Task<APIResponse<List<AdvancedNoteReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Ghi chú của khách sạn khác ⇒ ExistsAsync ném HotelAccessDeniedException (403); không còn ⇒ không có gì để đếm.
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<AdvancedNoteReferenceCountDTO>>.StatusOk([]);

            return APIResponseWith<List<AdvancedNoteReferenceCountDTO>>.StatusOk(await CountReferenceItemsAsync(id, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<AdvancedNoteReferenceCountDTO>>(ex); }
    }

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt» (R-01-05-23): các dòng ĐANG Sử dụng trong số đã chọn có số hàng nối &gt; 0.</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng (Id, Mã, Tên, Số hàng nối) có số đếm &gt; 0, sắp theo Id; rỗng = ngừng thẳng không cần cảnh báo.</returns>
    /// <remarks>
    /// [Rule] Có Id thuộc khách sạn khác ⇒ 403, không trả một phần (nạp THEO ID — R-01-05-21/23, A-97). Dòng đã Ngừng sử dụng bị bỏ qua (BatchDeactivate cũng bỏ qua dòng đó); Id không còn bị bỏ qua (BatchDeactivate sẽ báo NOT_FOUND). Quá <see cref="MaxBatchSize"/> hoặc rỗng ⇒ từ chối như hàm lô khác.
    /// AdvancedNote KHÔNG có «con đang dùng chặn» ⇒ đường mặc định: mọi dòng có số đếm &gt; 0 đều vào danh sách, không có ActiveCount. [Side-effect] Hai truy vấn đọc (tải dòng đang Sử dụng + MỘT GROUP BY trên RoomAdvancedNote); không ghi, không nhật ký. Hình dạng hàm [AI-PROPOSED] (decisions #10).
    /// </remarks>
    public async Task<APIResponse<List<AdvancedNoteBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            var ids = (req.SelectedIds ?? []).Distinct().ToList();
            // [Guard] Không chọn dòng nào / vượt trần lô → từ chối (như BatchActionExecutor — R53.G).
            if (ids.Count == 0)
                return APIResponseWith<List<AdvancedNoteBatchReferenceCountDTO>>.WithMessage(false, "Cần cung cấp SelectedIds.");
            if (ids.Count > MaxBatchSize)
                return APIResponseWith<List<AdvancedNoteBatchReferenceCountDTO>>.WithMessage(false, $"Số lượng vượt quá giới hạn cho phép ({MaxBatchSize} dòng/lần).");

            var selected = await _repository.GetByIdsAsync(ids, ct);   // THEO ID: Id khách sạn khác ⇒ 403; Id không còn ⇒ bỏ qua
            var active = selected.Where(x => x.Status).ToList();
            var counts = active.Count == 0
                ? new Dictionary<int, int>()
                : await _roomAdvancedNoteRepository.CountByAdvancedNoteAsync(active.Select(x => x.Id).ToList(), ct);

            var items = active
                .Where(x => counts.TryGetValue(x.Id, out var n) && n > 0)
                .OrderBy(x => x.Id)
                .Select(x => new AdvancedNoteBatchReferenceCountDTO { Id = x.Id, Code = x.Code, Name = x.Name, Count = counts[x.Id] })
                .ToList();
            return APIResponseWith<List<AdvancedNoteBatchReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<AdvancedNoteBatchReferenceCountDTO>>(ex); }
    }
}
