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
/// Phần ĐỌC của <see cref="RoomTypeService"/>: SearchPaged · Count (hàng chip) · GetById · GetNextOrder · CountReferences · CountReferencesBatch. Không ghi CSDL, không nhật ký. MỌI hàm chỉ thấy loại phòng / phòng / đơn / bảng giá của khách sạn của vai trò (repository có phạm vi — R-02-04-1);
/// hàm THEO ID gặp bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403 (bộ lọc <c>HotelScopeViolationFilter</c>).
/// </summary>
public partial class RoomTypeService
{
    /// <summary>Tìm kiếm phân trang loại phòng theo Mã / Tên / Sức chứa / Trạng thái.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="RoomTypeDTO"/> kèm tổng số dòng.</returns>
    /// <remarks>
    /// [Rule] Chỉ loại phòng của khách sạn đang làm việc (R-02-04-1), kể cả Ngừng sử dụng. Cỡ trang mặc định 50, tối đa 100 (R-02-04-17); thứ tự mặc định Thứ tự tăng dần rồi Mã tăng dần (entity <c>[SearchDefaultSort]</c>); cột sắp ngoài danh sách cho phép rơi về mặc định.
    /// Xuất Excel (chế độ bộ lọc) gọi lại hàm này từng trang nên cũng theo bộ lọc + thứ tự đang sắp. [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<RoomTypeDTO>>> SearchPagedAsync(RoomTypeSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = SearchBuilder.BuildPredicate<RoomType, RoomTypeSearchPagedCommand>(command);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => q.OrderByDynamic(ListStandard.ValidateSortBy(command.SortBy, _sortableFields), ListStandard.IsAscending(command.SortType)),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<RoomType, RoomTypeDTO>(data);
            await _userMapping.MapUserObjectsAsync<RoomTypeDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomTypeDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip trạng thái của lưới (M1): «Tất cả» + Sử dụng + Không sử dụng.</summary>
    /// <param name="command">Bộ lọc Mã / Tên / Sức chứa; trường <c>Status</c> (cột chip) và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba chip: Tất cả (tổng hai nhóm), Sử dụng, Không sử dụng (nhóm trống = 0).</returns>
    /// <remarks>[Rule] Dùng CHUNG hàm dựng điều kiện với SearchPaged (<see cref="SearchBuilder"/>), xoá giá trị cột chip trước khi dựng để mỗi chip tự đếm nhóm của nó (Rule 16, PRD 5.2); chỉ đếm loại phòng của khách sạn đang làm việc. [Side-effect] Không ghi, không nhật ký.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(RoomTypeCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.Status = null;   // cột chip: không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn
            var predicate = SearchBuilder.BuildPredicate<RoomType, RoomTypeCountCommand>(command);
            var raw = await _repository.CountByStatusAsync(predicate, ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Lấy loại phòng mới nhất theo Id — dùng nạp lại trước khi mở hộp sửa (F-02-04 luồng Sửa bước 1).</summary>
    /// <param name="id">Id loại phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại" khi không còn; thuộc khách sạn khác ⇒ 403, không trả dữ liệu (R-02-04-1).</returns>
    public async Task<APIResponse<RoomTypeDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);   // khách sạn khác ⇒ HotelAccessDeniedException (403)
            // [Guard] Không còn bản ghi (đã bị xoá bởi người khác) → "Dữ liệu không tồn tại".
            if (entity == null)
                return APIResponseWith<RoomTypeDTO>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<RoomTypeDTO>.StatusOk(await ToDtoAsync(entity));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomTypeDTO>(ex); }
    }

    /// <summary>Thứ tự điền sẵn khi mở hộp THÊM (M2) — Thứ tự lớn nhất của MỌI loại phòng cùng khách sạn + 1 (R-02-04-9).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thứ tự điền sẵn: lớn nhất + 1; chưa có loại phòng ⇒ 1; lớn nhất đã là 9999 ⇒ 9999 (trần miền 0..9999).</returns>
    /// <remarks>
    /// [Rule] Tính trên MỌI loại phòng của khách sạn kể cả Ngừng sử dụng (repository có phạm vi; một câu MAX). Chỉ ĐỌC: lưu KHÔNG tự tăng, KHÔNG điền lại khi người dùng xoá trắng ô (R-02-04-9); hai hộp mở cùng lúc có thể nhận cùng số — Thứ tự không bắt buộc duy nhất (R-02-04-8).
    /// Tên hàm / quyền Index / phép tính / trần 9999 [AI-PROPOSED — api.yaml]. [Side-effect] Không ghi, không nhật ký.
    /// </remarks>
    public async Task<APIResponse<RoomTypeNextOrderDTO>> GetNextOrder(CancellationToken ct = default)
    {
        try
        {
            var max = await _repository.GetMaxOrderAsync(ct);
            var next = max is null ? 1 : Math.Min(max.Value + 1, OrderMax);
            return APIResponseWith<RoomTypeNextOrderDTO>.StatusOk(new RoomTypeNextOrderDTO { Order = next });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomTypeNextOrderDTO>(ex); }
    }

    /// <summary>Đếm số bản ghi đang tham chiếu một loại phòng theo từng bảng (cho hộp xác nhận xoá M3 / cảnh báo ngừng sử dụng M4 / g-note CHILD_ACTIVE).</summary>
    /// <param name="id">Id loại phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, tổng, đang Sử dụng) chỉ gồm bảng có tổng &gt; 0 (Room · ReservationRoom · RoomMoveHistory · TicketPriceForDay · TicketPriceForHour · TicketPriceEALCheckIn · NightAuditAvailability); rỗng = không còn tham chiếu.</returns>
    /// <remarks>
    /// [Rule] Đếm TRONG khách sạn của vai trò (repository có phạm vi) [AI-PROPOSED]. Id loại phòng của khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, KHÔNG đếm bảng nào (hàm THEO ID nhất quán — A-84 mục 3, test M15 số 4; điều phối chốt 2026-11-22, lệch chữ «chỉ phép đếm» của PRD / api.yaml);
    /// kiểm phạm vi TRƯỚC khi đếm còn vì <c>NightAuditAvailability</c> không có <c>HotelId</c> nên đếm trần theo <c>RoomTypeId</c> sẽ lộ số của khách sạn khác. Id không còn ⇒ danh sách rỗng (không báo lỗi).
    /// [Side-effect] Chỉ đọc, không nhật ký; thêm MỘT truy vấn tồn tại theo Id.
    /// </remarks>
    public async Task<APIResponse<List<RoomTypeReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Loại phòng của khách sạn khác ⇒ ExistsAsync ném HotelAccessDeniedException (403); không còn ⇒ không có gì để đếm.
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<RoomTypeReferenceCountDTO>>.StatusOk([]);

            var counts = await CountAllReferencesAsync([id], ct);
            return APIResponseWith<List<RoomTypeReferenceCountDTO>>.StatusOk(counts.ToItems(id));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomTypeReferenceCountDTO>>(ex); }
    }

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-04-12): các dòng ĐANG Sử dụng trong số đã chọn có tổng tham chiếu &gt; 0.</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng (Id, Mã, Tên, tổng, số phòng đang Sử dụng) có tổng &gt; 0, sắp theo Id; rỗng = ngừng thẳng không cần cảnh báo.</returns>
    /// <remarks>
    /// [Rule] Dòng đã Ngừng sử dụng bị bỏ qua (BatchDeactivate cũng bỏ qua dòng đó); Id không còn bị bỏ qua. Có Id của khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, không trả một phần (<c>GetByIdsAsync</c> có phạm vi — A-84 mục 3; điều phối chốt 2026-11-22, lệch chữ «bị bỏ qua» của api.yaml; giao diện chỉ gửi Id của trang đang xem nên không gặp). Quá <see cref="MaxBatchSize"/> hoặc rỗng ⇒ từ chối như hàm lô khác.
    /// Dòng có <c>ActiveRoomCount</c> &gt; 0 vẫn có mặt (BatchDeactivate sẽ chặn CHILD_ACTIVE dù đã xác nhận); tổng ở hộp M6 CÓ tính cả dòng đó và nêu số từng dòng (điều phối chốt 2026-11-22).
    /// [Side-effect] Tải dòng theo Id (<c>GetByIdsAsync</c>) + 8 truy vấn đếm gom (MỘT mỗi bảng, <c>RoomMoveHistory</c> 2); không ghi, không nhật ký. Hình dạng hàm [AI-PROPOSED].
    /// </remarks>
    public async Task<APIResponse<List<RoomTypeBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            var ids = (req.SelectedIds ?? []).Distinct().ToList();
            // [Guard] Không chọn dòng nào / vượt trần lô → từ chối (như BatchActionExecutor — R53.G).
            if (ids.Count == 0)
                return APIResponseWith<List<RoomTypeBatchReferenceCountDTO>>.WithMessage(false, "Cần cung cấp SelectedIds.");
            if (ids.Count > MaxBatchSize)
                return APIResponseWith<List<RoomTypeBatchReferenceCountDTO>>.WithMessage(false, $"Số lượng vượt quá giới hạn cho phép ({MaxBatchSize} dòng/lần).");

            var found = await _repository.GetByIdsAsync(ids, ct);   // THEO ID: Id khách sạn khác ⇒ 403; Id không còn ⇒ bỏ qua
            var active = found.Where(x => x.Status).ToList();
            if (active.Count == 0)
                return APIResponseWith<List<RoomTypeBatchReferenceCountDTO>>.StatusOk([]);

            var counts = await CountAllReferencesAsync(active.Select(x => x.Id).ToList(), ct);
            var items = active
                .Select(x => new RoomTypeBatchReferenceCountDTO
                {
                    Id = x.Id,
                    Code = x.Code,
                    Name = x.Name,
                    Count = counts.Total(x.Id),
                    ActiveRoomCount = counts.ActiveRooms(x.Id),
                })
                .Where(x => x.Count > 0)
                .OrderBy(x => x.Id)
                .ToList();
            return APIResponseWith<List<RoomTypeBatchReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomTypeBatchReferenceCountDTO>>(ex); }
    }
}
