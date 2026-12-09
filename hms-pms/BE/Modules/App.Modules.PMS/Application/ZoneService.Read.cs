using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC của <see cref="ZoneService"/>: SearchPaged · Count (hàng chip) · GetById · CountReferences · CountReferencesBatch. Không ghi CSDL, không nhật ký. MỌI hàm chỉ thấy khu vực / tầng / phòng của khách sạn của vai trò (repository có phạm vi — R-02-02-1);
/// hàm THEO ID gặp bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403 (bộ lọc <c>HotelScopeViolationFilter</c>).
/// </summary>
public partial class ZoneService
{
    /// <summary>Tìm kiếm phân trang khu vực theo Mã / Tên / Loại / Trạng thái.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="ZoneDTO"/> kèm tổng số dòng.</returns>
    /// <remarks>
    /// [Rule] Chỉ khu vực của khách sạn đang làm việc (R-02-02-1). Cỡ trang mặc định 50, tối đa 100 (R-02-02-18); thứ tự mặc định Code tăng dần (entity <c>[SearchDefaultSort]</c>); cột sắp ngoài danh sách cho phép rơi về mặc định.
    /// Loại lọc CHỌN NHIỀU (danh sách rỗng = không lọc). Xuất Excel (chế độ bộ lọc) gọi lại hàm này từng trang nên cũng theo bộ lọc + thứ tự đang sắp (PRD 5.12). [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<ZoneDTO>>> SearchPagedAsync(ZoneSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = SearchBuilder.BuildPredicate<Zone, ZoneSearchPagedCommand>(command);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => q.OrderByDynamic(ListStandard.ValidateSortBy(command.SortBy, _sortableFields), ListStandard.IsAscending(command.SortType)),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<Zone, ZoneDTO>(data);
            await _userMapping.MapUserObjectsAsync<ZoneDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ZoneDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip trạng thái của lưới (M1): «Tất cả» + Sử dụng + Không sử dụng.</summary>
    /// <param name="command">Bộ lọc Mã / Tên / Loại; trường <c>Status</c> (cột chip) và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba chip: Tất cả (tổng hai nhóm), Sử dụng, Không sử dụng (nhóm trống = 0).</returns>
    /// <remarks>[Rule] Dùng CHUNG hàm dựng điều kiện với SearchPaged (<see cref="SearchBuilder"/>), xoá giá trị cột chip trước khi dựng để mỗi chip tự đếm nhóm của nó (Rule 16, PRD 5.2); chỉ đếm khu vực của khách sạn đang làm việc. [Side-effect] Không ghi, không nhật ký.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(ZoneCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.Status = null;   // cột chip: không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn
            var predicate = SearchBuilder.BuildPredicate<Zone, ZoneCountCommand>(command);
            var raw = await _repository.CountByStatusAsync(predicate, ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Lấy khu vực mới nhất theo Id — dùng nạp lại trước khi mở hộp sửa (F-02-02 luồng Sửa bước 1).</summary>
    /// <param name="id">Id khu vực.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại" khi không còn (PRD 9.10); thuộc khách sạn khác ⇒ 403, không trả dữ liệu (R-02-02-1).</returns>
    public async Task<APIResponse<ZoneDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);   // khách sạn khác ⇒ HotelAccessDeniedException (403)
            // [Guard] Không còn bản ghi (đã bị xoá bởi người khác) → "Dữ liệu không tồn tại" (PRD 9.10).
            if (entity == null)
                return APIResponseWith<ZoneDTO>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<ZoneDTO>.StatusOk(await ToDtoAsync(entity));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ZoneDTO>(ex); }
    }

    /// <summary>Đếm số bản ghi đang tham chiếu một khu vực theo từng bảng (cho hộp xác nhận xoá M3 / cảnh báo ngừng sử dụng M4 / g-note CHILD_ACTIVE).</summary>
    /// <param name="id">Id khu vực.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, tổng, đang Sử dụng) chỉ gồm bảng có tổng &gt; 0 (Floor, Room); rỗng = không còn tham chiếu.</returns>
    /// <remarks>
    /// [Rule] Đếm TRONG khách sạn của vai trò (repository có phạm vi) [AI-PROPOSED]. Id khu vực của khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> ⇒ 403 (hàm THEO ID nhất quán — A-84 mục 5, test M15 số 4; điều phối chốt vòng hai 2026-11-22, lệch chữ «chỉ phép đếm» của PRD 5.7);
    /// Id không còn ⇒ danh sách rỗng (không báo lỗi). [Side-effect] Chỉ đọc, không nhật ký; thêm MỘT truy vấn tồn tại theo Id.
    /// </remarks>
    public async Task<APIResponse<List<ZoneReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Khu vực của khách sạn khác ⇒ ExistsAsync ném HotelAccessDeniedException (403); không còn ⇒ không có gì để đếm.
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<ZoneReferenceCountDTO>>.StatusOk([]);

            return APIResponseWith<List<ZoneReferenceCountDTO>>.StatusOk(await CountReferenceItemsAsync(id, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ZoneReferenceCountDTO>>(ex); }
    }

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-02-13): các dòng ĐANG Sử dụng trong số đã chọn có tổng tham chiếu &gt; 0.</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng (Id, Mã, Tên, tổng, đang Sử dụng) có tổng &gt; 0, sắp theo Id; rỗng = ngừng thẳng không cần cảnh báo.</returns>
    /// <remarks>
    /// [Rule] Dòng đã Ngừng sử dụng bị bỏ qua (BatchDeactivate cũng bỏ qua dòng đó); Id không còn bị bỏ qua. Có Id của khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, không trả một phần (<c>GetByIdsAsync</c> có phạm vi — A-84 mục 5; điều phối chốt vòng hai 2026-11-22, lệch chữ «bị bỏ qua» của PRD 5.8; giao diện chỉ gửi Id của trang đang xem nên không gặp). Quá <see cref="MaxBatchSize"/> hoặc rỗng ⇒ từ chối như hàm lô khác.
    /// Dòng có <c>ActiveCount</c> &gt; 0 vẫn có mặt (BatchDeactivate sẽ chặn CHILD_ACTIVE dù đã xác nhận) — hộp M6 của giao diện CÓ tính cả dòng <c>ActiveCount</c> &gt; 0 vào tổng và nêu «sẽ bị chặn» ở dòng đó; máy chủ chặn CHILD_ACTIVE ở bảng kết quả hàng loạt (điều phối chốt 2026-11-22, thống nhất với RoomType / ServiceType).
    /// [Side-effect] Ba truy vấn đọc (tải dòng đang Sử dụng + MỘT GROUP BY trên Floor + MỘT trên Room); không ghi, không nhật ký. Hình dạng hàm [AI-PROPOSED].
    /// </remarks>
    public async Task<APIResponse<List<ZoneBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            var ids = (req.SelectedIds ?? []).Distinct().ToList();
            // [Guard] Không chọn dòng nào / vượt trần lô → từ chối (như BatchActionExecutor — R53.G).
            if (ids.Count == 0)
                return APIResponseWith<List<ZoneBatchReferenceCountDTO>>.WithMessage(false, "Cần cung cấp SelectedIds.");
            if (ids.Count > MaxBatchSize)
                return APIResponseWith<List<ZoneBatchReferenceCountDTO>>.WithMessage(false, $"Số lượng vượt quá giới hạn cho phép ({MaxBatchSize} dòng/lần).");

            var zones = await _repository.GetByIdsAsync(ids, ct);   // THEO ID: Id khách sạn khác ⇒ 403; Id không còn ⇒ bỏ qua
            var active = zones.Where(x => x.Status).ToList();
            var (floors, rooms) = await CountChildrenAsync(active.Select(x => x.Id).ToList(), ct);

            var items = active
                .Select(x => new ZoneBatchReferenceCountDTO
                {
                    Id = x.Id,
                    Code = x.Code,
                    Name = x.Name,
                    Count = Total(floors, x.Id) + Total(rooms, x.Id),
                    ActiveCount = Active(floors, x.Id) + Active(rooms, x.Id),
                })
                .Where(x => x.Count > 0)
                .OrderBy(x => x.Id)
                .ToList();
            return APIResponseWith<List<ZoneBatchReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ZoneBatchReferenceCountDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: đếm bản ghi đang tham chiếu khu vực theo từng bảng — dùng chung cho <see cref="CountReferences"/> (cho giao diện) và <see cref="Delete"/> (đếm lại ở máy chủ trong giao dịch ghi).
    /// HAI tham chiếu <c>Floor.ZoneId</c> và <c>Room.ZoneId</c> (R-02-02-10/11/13/14, DC-12); danh sách tham chiếu logic chưa chốt nơi giữ [NEEDS CONFIRMATION: QP-5, DC-12] nên thêm bảng mới là thêm MỘT khối ở đây.
    /// </summary>
    /// <param name="zoneId">Id khu vực.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chỉ các bảng có tổng &gt; 0, theo thứ tự Floor rồi Room.</returns>
    private async Task<List<ZoneReferenceCountDTO>> CountReferenceItemsAsync(int zoneId, CancellationToken ct)
    {
        var (floors, rooms) = await CountChildrenAsync([zoneId], ct);
        var items = new List<ZoneReferenceCountDTO>();
        if (Total(floors, zoneId) > 0)
            items.Add(new ZoneReferenceCountDTO { TableName = ReferenceTableFloor, Count = Total(floors, zoneId), ActiveCount = Active(floors, zoneId) });
        if (Total(rooms, zoneId) > 0)
            items.Add(new ZoneReferenceCountDTO { TableName = ReferenceTableRoom, Count = Total(rooms, zoneId), ActiveCount = Active(rooms, zoneId) });
        return items;
    }

    /// <summary>
    /// Hàm làm gì: đếm tầng và phòng theo từng khu vực của cả lô bằng HAI truy vấn gom (MỘT trên Floor, MỘT trên Room) qua repository có phạm vi.
    /// </summary>
    /// <param name="zoneIds">Các Id khu vực cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số tầng và số phòng theo từng Id khu vực có tham chiếu.</returns>
    private async Task<(Dictionary<int, ZoneChildCount> Floors, Dictionary<int, ZoneChildCount> Rooms)> CountChildrenAsync(IReadOnlyCollection<int> zoneIds, CancellationToken ct)
    {
        var floors = await _floorRepository.CountByZoneAsync(zoneIds, ct);
        var rooms = await _roomRepository.CountByZoneAsync(zoneIds, ct);
        return (floors, rooms);
    }

    /// <summary>Hàm làm gì: tổng số dòng con (mọi trạng thái) của một khu vực trong kết quả đếm gom. Trả về: 0 khi không có.</summary>
    /// <param name="counts">Kết quả đếm gom.</param>
    /// <param name="zoneId">Id khu vực.</param>
    /// <returns>Tổng số dòng con.</returns>
    private static int Total(Dictionary<int, ZoneChildCount> counts, int zoneId) => counts.TryGetValue(zoneId, out var c) ? c.Total : 0;

    /// <summary>Hàm làm gì: số dòng con đang Sử dụng của một khu vực trong kết quả đếm gom. Trả về: 0 khi không có.</summary>
    /// <param name="counts">Kết quả đếm gom.</param>
    /// <param name="zoneId">Id khu vực.</param>
    /// <returns>Số dòng con đang Sử dụng.</returns>
    private static int Active(Dictionary<int, ZoneChildCount> counts, int zoneId) => counts.TryGetValue(zoneId, out var c) ? c.Active : 0;
}
