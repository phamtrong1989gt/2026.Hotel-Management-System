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
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC của <see cref="FloorService"/>: SearchPaged · Count (hàng chip) · GetById · GetNextOrder · SearchZones · SearchActiveZones · CountReferences · CountReferencesBatch. Không ghi CSDL, không nhật ký. MỌI hàm chỉ thấy tầng / khu vực / phòng của khách sạn của vai trò (repository có phạm vi — R-02-03-1);
/// hàm THEO ID gặp bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403 (bộ lọc <c>HotelScopeViolationFilter</c>).
/// </summary>
public partial class FloorService
{
    /// <summary>Tìm kiếm phân trang tầng theo Khu vực (chọn một) / Mã / Tên / Trạng thái.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="FloorDTO"/> (kèm tên khu vực) và tổng số dòng.</returns>
    /// <remarks>
    /// [Rule] Chỉ tầng của khách sạn đang làm việc (R-02-03-1), kể cả Ngừng sử dụng. Cỡ trang mặc định 50, tối đa 100 (R-02-03-18; <c>ListStandard.ClampPageSize</c>); thứ tự mặc định Thứ tự tăng dần rồi Mã tăng dần (R-02-03-18, OQ-M02-022) viết TƯỜNG MINH ở đây vì <c>Floor</c> (model dùng nguyên của chuỗi Zone #8)
    /// không mang <c>[SearchDefaultSort]</c>; cột sắp ngoài danh sách cho phép (hoặc <c>SortType</c> lạ) rơi về mặc định. Tên khu vực gắn bằng MỘT truy vấn khu vực cho cả trang (không N+1). [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<FloorDTO>>> SearchPagedAsync(FloorSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = SearchBuilder.BuildPredicate<Floor, FloorSearchPagedCommand>(command);
            var sortBy = FirstSortColumn(command.SortBy);
            var ascending = ListStandard.IsAscending(command.SortType);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => sortBy.Length == 0 ? q.OrderBy(x => x.Order).ThenBy(x => x.Code) : q.OrderByDynamic(sortBy, ascending),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<Floor, FloorDTO>(data);
            await HydrateZoneNamesAsync(result.Data, ct);
            await _userMapping.MapUserObjectsAsync<FloorDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<FloorDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip trạng thái của lưới (M1): «Tất cả» + Sử dụng + Không sử dụng.</summary>
    /// <param name="command">Bộ lọc Khu vực / Mã / Tên; trường <c>Status</c> (cột chip) và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba chip: Tất cả (tổng hai nhóm), Sử dụng, Không sử dụng (nhóm trống = 0).</returns>
    /// <remarks>[Rule] Dùng CHUNG hàm dựng điều kiện với SearchPaged (<see cref="SearchBuilder"/>), xoá giá trị cột chip trước khi dựng để mỗi chip tự đếm nhóm của nó (Rule 16, PRD 5.2); chỉ đếm tầng của khách sạn đang làm việc. [Side-effect] Không ghi, không nhật ký.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(FloorCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.Status = null;   // cột chip: không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn
            var predicate = SearchBuilder.BuildPredicate<Floor, FloorCountCommand>(command);
            var raw = await _repository.CountByStatusAsync(predicate, ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Lấy tầng mới nhất theo Id — dùng nạp lại trước khi mở hộp sửa (F-02-03 luồng Sửa bước 1).</summary>
    /// <param name="id">Id tầng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi (kèm <c>ZoneId</c> + <c>ZoneName</c> cho ô Khu vực chỉ đọc), hoặc "Dữ liệu không tồn tại" khi không còn; thuộc khách sạn khác ⇒ 403, không trả dữ liệu (R-02-03-1).</returns>
    public async Task<APIResponse<FloorDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);   // khách sạn khác ⇒ HotelAccessDeniedException (403)
            // [Guard] Không còn bản ghi (đã bị xoá bởi người khác) → "Dữ liệu không tồn tại" (PRD 9.12).
            if (entity == null)
                return APIResponseWith<FloorDTO>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<FloorDTO>.StatusOk(await ToDtoAsync(entity, zoneName: null, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FloorDTO>(ex); }
    }

    /// <summary>Thứ tự điền sẵn khi mở hộp THÊM (M2) / đổi khu vực trong hộp thêm — Thứ tự lớn nhất của MỌI tầng CÙNG KHU VỰC + 1 (R-02-03-9).</summary>
    /// <param name="command">Khu vực đang chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thứ tự điền sẵn: lớn nhất + 1; khu vực chưa có tầng ⇒ 1; lớn nhất đã là 9999 ⇒ 9999 (trần miền 0..9999).</returns>
    /// <remarks>
    /// [Rule] PHẠM VI TRƯỚC, TÍNH SAU (A-84 mục 2 / 3): <c>ZoneId</c> đi qua <c>RequireSameHotelAsync</c> — khu vực của khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> ⇒ 403 (không có số trả); không còn ⇒ «Dữ liệu không tồn tại» (PRD 5.4).
    /// Tính trên MỌI tầng của khu vực kể cả Ngừng sử dụng (repository có phạm vi; một câu MAX). Chỉ ĐỌC: lưu KHÔNG tự tăng, KHÔNG điền lại khi người dùng xoá trắng ô (R-02-03-9); hai hộp mở cùng lúc có thể nhận cùng số — Thứ tự không bắt buộc duy nhất (R-02-03-8).
    /// Tên hàm / quyền Index / phép tính / trần 9999 [AI-PROPOSED — api.yaml]. [Side-effect] Không ghi, không nhật ký.
    /// </remarks>
    public async Task<APIResponse<FloorNextOrderDTO>> GetNextOrder(FloorNextOrderCommand command, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Chưa chọn khu vực → không có gì để tính (giao diện không gọi khi chưa chọn).
            if (command.ZoneId is not > 0)
                return APIResponseWith<FloorNextOrderDTO>.WithMessage(false, MSG_ZONE_REQUIRED, nameof(FloorNextOrderCommand.ZoneId));
            var zoneId = command.ZoneId.Value;

            await _zoneRepository.RequireSameHotelAsync(zoneId, ct);   // khách sạn khác ⇒ 403; không còn ⇒ HotelReferenceNotFoundException (bắt bên dưới)
            var max = await _repository.GetMaxOrderByZoneAsync(zoneId, ct);
            var next = max is null ? 1 : Math.Min(max.Value + 1, OrderMax);
            return APIResponseWith<FloorNextOrderDTO>.StatusOk(new FloorNextOrderDTO { Order = next });
        }
        catch (HotelReferenceNotFoundException)
        {
            return APIResponseWith<FloorNextOrderDTO>.WithMessage(false, ResponseMessages.NotFound, nameof(FloorNextOrderCommand.ZoneId));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FloorNextOrderDTO>(ex); }
    }

    /// <summary>Ô LỌC Khu vực ở tiêu đề cột M1: khu vực của khách sạn đang mở có Mã hoặc Tên chứa từ khoá, MỌI trạng thái (tầng còn nằm dưới khu vực đã ngừng), tối đa 20 mục.</summary>
    /// <param name="command">Từ khoá (trống ⇒ đầu danh sách theo Mã).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id + Mã + Tên + nhãn «Mã - Tên» — không lộ cột khác của khu vực.</returns>
    public async Task<APIResponse<List<FloorZoneOptionDTO>>> SearchZones(FloorZoneLookupCommand command, CancellationToken ct = default)
        => await SearchZoneOptionsAsync(command, activeOnly: false, ct);

    /// <summary>Ô CHỌN Khu vực của hộp THÊM (M2): như <see cref="SearchZones"/> nhưng CHỈ khu vực <c>Status = true</c> (R-02-03-11); máy chủ vẫn kiểm lại ở Create — không tin ô chọn.</summary>
    /// <param name="command">Từ khoá (trống ⇒ đầu danh sách theo Mã).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Id + Mã + Tên + nhãn «Mã - Tên» của khu vực đang Sử dụng.</returns>
    public async Task<APIResponse<List<FloorZoneOptionDTO>>> SearchActiveZones(FloorZoneLookupCommand command, CancellationToken ct = default)
        => await SearchZoneOptionsAsync(command, activeOnly: true, ct);

    /// <summary>Đếm số bản ghi đang tham chiếu một tầng (<c>Room.FloorId</c>; kèm số đang Sử dụng) — cho hộp xác nhận xoá M3 / cảnh báo ngừng sử dụng M4 / g-note CHILD_ACTIVE.</summary>
    /// <param name="id">Id tầng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, tổng, đang Sử dụng) chỉ gồm bảng có tổng &gt; 0 (Room); rỗng = không còn tham chiếu.</returns>
    /// <remarks>
    /// [Rule] Đếm TRONG khách sạn của vai trò (repository có phạm vi) [AI-PROPOSED]. Id tầng của khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, KHÔNG đếm (hàm THEO ID nhất quán — A-84 mục 3, test M15 số 4; thống nhất Zone / RoomType); Id không còn ⇒ danh sách rỗng (không báo lỗi).
    /// [Side-effect] Chỉ đọc, không nhật ký; thêm MỘT truy vấn tồn tại theo Id.
    /// </remarks>
    public async Task<APIResponse<List<FloorReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            // [Guard] Tầng của khách sạn khác ⇒ ExistsAsync ném HotelAccessDeniedException (403); không còn ⇒ không có gì để đếm.
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<FloorReferenceCountDTO>>.StatusOk([]);

            var items = new List<FloorReferenceCountDTO>();
            var rooms = await _roomRepository.CountByFloorAsync([id], ct);
            if (TotalOf(rooms, id) > 0)
                items.Add(new FloorReferenceCountDTO { TableName = ReferenceTableRoom, Count = TotalOf(rooms, id), ActiveCount = ActiveOf(rooms, id) });
            return APIResponseWith<List<FloorReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<FloorReferenceCountDTO>>(ex); }
    }

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-03-13): các dòng ĐANG Sử dụng trong số đã chọn có tổng tham chiếu &gt; 0.</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c> (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng (Id, Mã, Tên, tổng, số phòng đang Sử dụng) có tổng &gt; 0, sắp theo Id; rỗng = ngừng thẳng không cần cảnh báo.</returns>
    /// <remarks>
    /// [Rule] Dòng đã Ngừng sử dụng bị bỏ qua (BatchDeactivate cũng bỏ qua dòng đó); Id không còn bị bỏ qua. Có Id của khách sạn KHÁC ⇒ <c>HotelAccessDeniedException</c> ⇒ 403, không trả một phần (<c>GetByIdsAsync</c> có phạm vi — A-84 mục 3; điều phối chốt 2026-11-22; giao diện chỉ gửi Id của trang đang xem nên không gặp).
    /// Quá <see cref="MaxBatchSize"/> hoặc rỗng ⇒ từ chối như hàm lô khác. Dòng có <c>ActiveRoomCount</c> &gt; 0 vẫn có mặt (BatchDeactivate sẽ chặn CHILD_ACTIVE dù đã xác nhận); tổng ở hộp M6 CÓ tính cả dòng đó và nêu số từng dòng (điều phối chốt 2026-11-22).
    /// [Side-effect] Tải dòng theo Id (<c>GetByIdsAsync</c>) + MỘT truy vấn đếm gom (GROUP BY <c>FloorId</c>); không ghi, không nhật ký. Hình dạng hàm [AI-PROPOSED].
    /// </remarks>
    public async Task<APIResponse<List<FloorBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            var ids = (req.SelectedIds ?? []).Distinct().ToList();
            // [Guard] Không chọn dòng nào / vượt trần lô → từ chối (như BatchActionExecutor — R53.G).
            if (ids.Count == 0)
                return APIResponseWith<List<FloorBatchReferenceCountDTO>>.WithMessage(false, "Cần cung cấp SelectedIds.");
            if (ids.Count > MaxBatchSize)
                return APIResponseWith<List<FloorBatchReferenceCountDTO>>.WithMessage(false, $"Số lượng vượt quá giới hạn cho phép ({MaxBatchSize} dòng/lần).");

            var found = await _repository.GetByIdsAsync(ids, ct);   // THEO ID: Id khách sạn khác ⇒ 403; Id không còn ⇒ bỏ qua
            var active = found.Where(x => x.Status).ToList();
            if (active.Count == 0)
                return APIResponseWith<List<FloorBatchReferenceCountDTO>>.StatusOk([]);

            var rooms = await _roomRepository.CountByFloorAsync(active.Select(x => x.Id).ToList(), ct);
            var items = active
                .Select(x => new FloorBatchReferenceCountDTO
                {
                    Id = x.Id,
                    Code = x.Code,
                    Name = x.Name,
                    Count = TotalOf(rooms, x.Id),
                    ActiveRoomCount = ActiveOf(rooms, x.Id),
                })
                .Where(x => x.Count > 0)
                .OrderBy(x => x.Id)
                .ToList();
            return APIResponseWith<List<FloorBatchReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<FloorBatchReferenceCountDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: chung cho <see cref="SearchZones"/> và <see cref="SearchActiveZones"/> — tối đa <see cref="MaxZoneOptions"/> khu vực của khách sạn đang mở theo Mã tăng dần, lọc theo từ khoá (Mã hoặc Tên chứa, không phân biệt hoa thường) và (tuỳ chọn) chỉ Status = true,
    /// qua <c>IZoneRepository</c> CÓ PHẠM VI (khu vực khách sạn khác không bao giờ xuất hiện). Chỉ Id + Mã + Tên + nhãn «Mã - Tên».
    /// </summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="activeOnly"><c>true</c> = chỉ khu vực đang Sử dụng (ô chọn của hộp Thêm).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn.</returns>
    private async Task<APIResponse<List<FloorZoneOptionDTO>>> SearchZoneOptionsAsync(FloorZoneLookupCommand command, bool activeOnly, CancellationToken ct)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim().ToLower();
            var zones = await _zoneRepository.SearchTopAsync(
                MaxZoneOptions,
                x => (!activeOnly || x.Status) && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Code),
                cancellationToken: ct);
            var options = zones
                .Select(x => new FloorZoneOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, DisplayName = $"{x.Code} - {x.Name}" })
                .ToList();
            return APIResponseWith<List<FloorZoneOptionDTO>>.StatusOk(options);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<FloorZoneOptionDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: lấy CỘT SẮP ĐẦU TIÊN hợp lệ từ chuỗi client gửi — chỉ cột trong danh sách cho phép (<c>model.yaml search.sortableFields</c>) được giữ (<c>ListStandard.ValidateSortBy</c>), chuỗi nhiều cột («Code,Name») chỉ lấy cột đầu vì <c>OrderByDynamic</c> sắp theo MỘT cột.
    /// </summary>
    /// <param name="sortBy">Cột client yêu cầu (có thể null / rỗng).</param>
    /// <returns>Tên cột hợp lệ, hoặc chuỗi rỗng = dùng thứ tự mặc định (Thứ tự rồi Mã).</returns>
    private static string FirstSortColumn(string? sortBy)
    {
        var valid = ListStandard.ValidateSortBy(sortBy, _sortableFields);
        return valid.Length == 0 ? string.Empty : valid.Split(',')[0].Trim();
    }
}
