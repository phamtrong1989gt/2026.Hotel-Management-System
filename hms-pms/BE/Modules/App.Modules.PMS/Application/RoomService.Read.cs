using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC của <see cref="RoomService"/>: danh sách phân trang / lọc / sắp ở máy chủ (R-02-05-19, DC-14), hàng chip, theo Id (kèm số tham chiếu), Thứ tự điền sẵn, bốn ô chọn rút gọn có phạm vi, đếm tham chiếu DC-12 và điền cột tra cứu cho «Xuất đã chọn» (lessons #11).
/// Mọi đọc đi qua repository CÓ PHẠM VI: bản ghi khách sạn khác ⇒ 403 (hàm theo Id) hoặc không thấy (truy vấn theo điều kiện).
/// </summary>
public partial class RoomService
{
    /// <summary>
    /// Hàm làm gì: danh sách phòng của khách sạn đang mở, phân trang + lọc + sắp ở máy chủ (R-02-05-19). Tham số: <paramref name="command"/> — bộ lọc / trang / sắp; <paramref name="ct"/> — token huỷ.
    /// Trả về: trang DTO kèm tổng số dòng. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="command">Bộ lọc, trang, sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang phòng.</returns>
    /// <remarks>[Rule] Cỡ trang kẹp (mặc định 50, tối đa 100) bằng <c>ListStandard</c>; cột sắp ngoài danh sách (cột lạ) ⇒ thứ tự mặc định <c>Order</c> rồi <c>Code</c>; lọc theo Khu vực / Tầng / Loại phòng / Trạng thái / Mã (chứa). Tên khu vực / tầng / loại phòng gắn theo lô — BA truy vấn, không N+1.</remarks>
    public async Task<APIResponse<List<RoomDTO>>> SearchPagedAsync(RoomSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = SearchBuilder.BuildPredicate<Room, RoomSearchPagedCommand>(command);
            var sortBy = FirstSortColumn(command.SortBy);
            var ascending = ListStandard.IsAscending(command.SortType);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => sortBy.Length == 0 ? q.OrderBy(x => x.Order).ThenBy(x => x.Code) : q.OrderByDynamic(sortBy, ascending),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<Room, RoomDTO>(data);
            await HydrateNamesAsync(result.Data, ct);
            await _userMapping.MapUserObjectsAsync<RoomDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomDTO>>(ex); }
    }

    /// <summary>Hàm làm gì: điền cột tra cứu (tên khu vực / tầng / loại phòng) cho «Xuất đã chọn» — cùng hàm điền tên của <c>SearchPagedAsync</c> (lessons #11; review §10 R47.K). Tham số: <paramref name="rows"/> — các dòng DTO (sửa tại chỗ). Tác dụng phụ: ba truy vấn đọc.</summary>
    /// <param name="rows">Các dòng DTO cần điền.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    public async Task EnrichExportRowsAsync(List<RoomDTO> rows, CancellationToken ct = default)
        => await HydrateNamesAsync(rows, ct);

    /// <summary>
    /// Hàm làm gì: đếm phòng theo Trạng thái cho hàng chip («Tất cả» + Sử dụng + Ngừng sử dụng) theo bộ lọc đang bật (R-02-05-19). Tham số: <paramref name="command"/> — bộ lọc; <paramref name="ct"/> — token huỷ.
    /// Trả về: danh sách chip. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các chip kèm số đếm.</returns>
    /// <remarks>[Rule] BỎ lọc Trạng thái khi đếm (cột chip không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn).</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(RoomCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.Status = null;
            var predicate = SearchBuilder.BuildPredicate<Room, RoomCountCommand>(command);
            var raw = await _repository.CountByStatusAsync(predicate, ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: nạp phòng mới nhất theo Id trước khi mở hộp Sửa; KHÔNG đếm tham chiếu DC-12 (ô Mã luôn khoá khi Sửa — R-02-05-13; đếm chỉ ở <c>CountReferences</c> / <c>CountReferencesBatch</c> / <c>Delete</c>). Tham số: <paramref name="id"/> — Id phòng; <paramref name="ct"/> — token huỷ.
    /// Trả về: DTO, hoặc «Dữ liệu không tồn tại». Tác dụng phụ: chỉ đọc. Phòng khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403).
    /// </summary>
    /// <param name="id">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng hoặc lỗi.</returns>
    public async Task<APIResponse<RoomDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);
            if (entity == null)
                return APIResponseWith<RoomDTO>.WithMessage(false, ResponseMessages.NotFound);
            return APIResponseWith<RoomDTO>.StatusOk(await ToDtoAsync(entity, parents: null, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: Thứ tự điền sẵn = <c>Order</c> lớn nhất của các phòng CÙNG TẦNG (mọi trạng thái) + 1, tối đa 9999; tầng chưa có phòng ⇒ 1 (R-02-05-8). Tham số: <paramref name="command"/> — tầng; <paramref name="ct"/> — token huỷ.
    /// Trả về: Thứ tự gợi ý, hoặc lỗi thiếu / không còn tầng. Tác dụng phụ: chỉ đọc. Tầng khách sạn khác ⇒ 403.
    /// </summary>
    /// <param name="command">Tầng cần tính.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thứ tự gợi ý.</returns>
    public async Task<APIResponse<RoomNextOrderDTO>> GetNextOrder(RoomNextOrderCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.FloorId is not > 0)
                return APIResponseWith<RoomNextOrderDTO>.WithMessage(false, "Tầng không được để trống", nameof(RoomNextOrderCommand.FloorId));
            var floorId = command.FloorId.Value;
            await _floorRepository.RequireSameHotelAsync(floorId, ct);   // khách sạn khác ⇒ 403; không còn ⇒ HotelReferenceNotFoundException (bắt bên dưới)
            var max = await _repository.GetMaxOrderByFloorAsync(floorId, ct);
            return APIResponseWith<RoomNextOrderDTO>.StatusOk(new RoomNextOrderDTO { Order = max is null ? 1 : Math.Min(max.Value + 1, OrderMax) });
        }
        catch (HotelReferenceNotFoundException)
        {
            return APIResponseWith<RoomNextOrderDTO>.WithMessage(false, ResponseMessages.NotFound, nameof(RoomNextOrderCommand.FloorId));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomNextOrderDTO>(ex); }
    }

    /// <summary>Hàm làm gì: ô chọn / ô lọc Khu vực — CHỈ khu vực loại <c>Hotel</c> (R-02-05-5), tìm Mã / Tên chứa từ khoá, tối đa 20 mục, sắp theo Mã. Tham số: <paramref name="command"/> — từ khoá. Trả về: danh sách rút gọn. Tác dụng phụ: chỉ đọc (có phạm vi).</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khu vực rút gọn.</returns>
    /// <remarks>[Rule] CHỈ khu vực loại <c>Hotel</c> (R-02-05-5); đang Sử dụng khi <c>ActiveOnly</c> (mặc định — hộp Thêm / Sửa), mọi trạng thái khi ô lọc gửi <c>ActiveOnly=false</c>; máy chủ vẫn kiểm lại khi lưu (không tin ô chọn).</remarks>
    public async Task<APIResponse<List<RoomZoneOptionDTO>>> SearchZones(RoomLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim().ToLower();
            var activeOnly = command.ActiveOnly;   // ô lọc lưới gửi false để chọn được cả khu vực đã Ngừng sử dụng
            var zones = await _zoneRepository.SearchTopAsync(
                MaxOptions,
                x => x.Type == EZoneType.Hotel && (!activeOnly || x.Status) && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Code),
                cancellationToken: ct);
            return APIResponseWith<List<RoomZoneOptionDTO>>.StatusOk(zones.Select(x => new RoomZoneOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, DisplayName = $"{x.Code} - {x.Name}" }).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomZoneOptionDTO>>(ex); }
    }

    /// <summary>Hàm làm gì: ô chọn Tầng PHỤ THUỘC Khu vực — chỉ tầng của khu vực đã chọn (đang Sử dụng khi <c>ActiveOnly</c>); chưa chọn khu vực ⇒ rỗng (R-02-05-5). Tối đa 20 mục. Tham số: <paramref name="command"/> — khu vực + từ khoá. Trả về: danh sách rút gọn.</summary>
    /// <param name="command">Khu vực + từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tầng rút gọn.</returns>
    public async Task<APIResponse<List<RoomFloorOptionDTO>>> SearchFloors(RoomFloorLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.ZoneId is not > 0)
                return APIResponseWith<List<RoomFloorOptionDTO>>.StatusOk([]);
            var zoneId = command.ZoneId.Value;
            var activeOnly = command.ActiveOnly;
            var key = (command.Key ?? string.Empty).Trim().ToLower();
            var floors = await _floorRepository.SearchTopAsync(
                MaxOptions,
                x => x.ZoneId == zoneId && (!activeOnly || x.Status) && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Order).ThenBy(x => x.Code),
                cancellationToken: ct);
            return APIResponseWith<List<RoomFloorOptionDTO>>.StatusOk(floors.Select(x => new RoomFloorOptionDTO { Id = x.Id, ZoneId = x.ZoneId, Code = x.Code, Name = x.Name, DisplayName = $"{x.Code} - {x.Name}" }).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomFloorOptionDTO>>(ex); }
    }

    /// <summary>Hàm làm gì: ô chọn / ô lọc Loại phòng — loại đang Sử dụng của khách sạn, tìm Mã / Tên chứa từ khoá, tối đa 20 mục, sắp theo Thứ tự rồi Mã. Tham số: <paramref name="command"/> — từ khoá. Trả về: danh sách rút gọn.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Loại phòng rút gọn.</returns>
    public async Task<APIResponse<List<RoomTypeLookupDTO>>> SearchRoomTypes(RoomLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim().ToLower();
            var activeOnly = command.ActiveOnly;   // ô lọc lưới gửi false để chọn được cả loại phòng đã Ngừng sử dụng
            var types = await _roomTypeRepository.SearchTopAsync(
                MaxOptions,
                x => (!activeOnly || x.Status) && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Order).ThenBy(x => x.Code),
                cancellationToken: ct);
            return APIResponseWith<List<RoomTypeLookupDTO>>.StatusOk(types.Select(x => new RoomTypeLookupDTO { Id = x.Id, Code = x.Code, Name = x.Name, DisplayName = $"{x.Code} - {x.Name}" }).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomTypeLookupDTO>>(ex); }
    }

    /// <summary>Hàm làm gì: ô chọn Ghi chú nâng cao cho hộp «Gán ghi chú» — chỉ ghi chú đang Sử dụng CỦA KHÁCH SẠN đang mở (repository có phạm vi — A-97; R-02-05-38), tối đa 20 mục, sắp theo Mã. Tham số: <paramref name="command"/> — từ khoá. Trả về: danh sách rút gọn.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ghi chú rút gọn.</returns>
    public async Task<APIResponse<List<RoomNoteOptionDTO>>> SearchAdvancedNotes(RoomLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            var key = (command.Key ?? string.Empty).Trim().ToLower();
            var notes = await _advancedNoteRepository.SearchTopAsync(
                MaxOptions,
                x => x.Status && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Code),
                cancellationToken: ct);
            return APIResponseWith<List<RoomNoteOptionDTO>>.StatusOk(notes.Select(x => new RoomNoteOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, Type = x.Type, DisplayName = $"{x.Code} - {x.Name}" }).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomNoteOptionDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: đếm tham chiếu DC-12 của MỘT phòng — nuôi hộp xác nhận Xoá / cảnh báo Ngừng sử dụng (R-02-05-14/15). Tham số: <paramref name="id"/> — Id phòng; <paramref name="ct"/> — token huỷ.
    /// Trả về: các dòng «bảng — số dòng» (chỉ bảng &gt; 0); phòng không còn ⇒ rỗng. Tác dụng phụ: chỉ đọc. Phòng khách sạn khác ⇒ 403 (kiểm phạm vi TRƯỚC khi đếm — A-84 §3).
    /// </summary>
    /// <param name="id">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng đếm theo bảng.</returns>
    public async Task<APIResponse<List<RoomReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default)
    {
        try
        {
            if (!await _repository.ExistsAsync(id, ct))
                return APIResponseWith<List<RoomReferenceCountDTO>>.StatusOk([]);
            return APIResponseWith<List<RoomReferenceCountDTO>>.StatusOk((await _referenceCounter.CountAsync([id], ct)).ToItems(id));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomReferenceCountDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: đếm tham chiếu của nhiều phòng đã chọn bằng MỘT lượt gom — nuôi MỘT hộp B24 «Ngừng sử dụng hàng loạt» (R-02-05-15, recipe B24). Tham số: <paramref name="req"/> — lô phòng đã chọn; <paramref name="ct"/> — token huỷ.
    /// Trả về: các phòng ĐANG Sử dụng còn tham chiếu (Id, Mã, tổng). Tác dụng phụ: chỉ đọc. Id khách sạn khác ⇒ 403 CẢ LÔ; quá 100 phòng ⇒ từ chối như hàm lô khác (R53.G).
    /// </summary>
    /// <param name="req">Lô phòng đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách phòng còn tham chiếu.</returns>
    public async Task<APIResponse<List<RoomBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default)
    {
        try
        {
            var ids = (req.SelectedIds ?? []).Distinct().ToList();
            if (ids.Count == 0)
                return APIResponseWith<List<RoomBatchReferenceCountDTO>>.WithMessage(false, "Cần cung cấp SelectedIds.");
            if (ids.Count > MaxBatchSize)
                return APIResponseWith<List<RoomBatchReferenceCountDTO>>.WithMessage(false, $"Số lượng vượt quá giới hạn cho phép ({MaxBatchSize} dòng/lần).");
            var found = await _repository.GetByIdsAsync(ids, ct);   // THEO ID: Id khách sạn khác ⇒ 403; Id không còn ⇒ bỏ qua
            var active = found.Where(x => x.Status).ToList();
            if (active.Count == 0)
                return APIResponseWith<List<RoomBatchReferenceCountDTO>>.StatusOk([]);
            var counts = await _referenceCounter.CountAsync(active.Select(x => x.Id).ToList(), ct);
            var items = active
                .Select(x => new RoomBatchReferenceCountDTO { Id = x.Id, Code = x.Code, Count = counts.Total(x.Id) })
                .Where(x => x.Count > 0)
                .OrderBy(x => x.Id)
                .ToList();
            return APIResponseWith<List<RoomBatchReferenceCountDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomBatchReferenceCountDTO>>(ex); }
    }
}
