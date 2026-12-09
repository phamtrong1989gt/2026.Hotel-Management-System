using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC của <see cref="HousekeepingService"/>: lưới phòng (phân trang / lọc / sắp ở máy chủ), hàng chip, hộp M1, ngữ cảnh lô, «Chọn tất cả theo bộ lọc», bảng kết quả lô. Mọi đọc qua repository CÓ PHẠM VI
/// (bản ghi khách sạn khác ⇒ 403 với hàm theo Id, không thấy với truy vấn theo điều kiện — H1).
/// </summary>
public partial class HousekeepingService
{
    /// <summary>
    /// Hàm làm gì: lưới phòng của khách sạn đang mở (tập hiển thị — R-05-03-6), phân trang + lọc + sắp ở máy chủ. Tham số: <paramref name="command"/> — bộ lọc / trang / sắp; <paramref name="ct"/> — token huỷ.
    /// Trả về: trang DTO kèm tổng. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="command">Bộ lọc, trang, sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang phòng.</returns>
    /// <remarks>[Rule] Cỡ trang kẹp (50 / 100) bằng <c>ListStandard</c>; cột sắp ngoài danh sách ⇒ mặc định theo Mã. Tên vị trí gắn theo lô.</remarks>
    public async Task<APIResponse<List<HousekeepingRoomDTO>>> SearchPagedAsync(HousekeepingSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = await BuildFilterAsync(command, withStatus: true, ct);
            var sortBy = ListStandard.ValidateSortBy(command.SortBy, SortableFields);
            var ascending = ListStandard.IsAscending(command.SortType);
            var data = await _rooms.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => sortBy.Length == 0 ? q.OrderBy(x => x.Code) : q.OrderByDynamic(sortBy, ascending),
                cancellationToken: ct);
            var rows = (data.Data ?? []).Select(ToDto).ToList();
            await HydrateNamesAsync(rows, ct);
            return new APIResponse<List<HousekeepingRoomDTO>>
            {
                Status = data.Status,
                Message = data.Message,
                ErrorCode = data.ErrorCode,
                Data = rows,
                Total = data.Total,
                PageIndex = data.PageIndex,
                PageSize = data.PageSize,
            };
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<HousekeepingRoomDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: đếm phòng theo trạng thái buồng phòng cho hàng chip («Tất cả» + 5 trạng thái) theo bộ lọc đang bật. Tham số: <paramref name="command"/> — bộ lọc; <paramref name="ct"/> — token huỷ.
    /// Trả về: danh sách chip. Tác dụng phụ: chỉ đọc (một truy vấn có phạm vi).
    /// </summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các chip.</returns>
    /// <remarks>[Rule] BỎ lọc trạng thái buồng phòng khi đếm (cột chip không lọc theo chính nó).</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EHousekeepingStatus>>>> Count(HousekeepingCountCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = await BuildFilterAsync(command, withStatus: false, ct);
            // MỘT truy vấn có phạm vi chỉ chiếu cột trạng thái rồi gom nhóm (review #30 minor — thay năm câu COUNT); không sửa repository của module Phòng.
            var counts = (await _rooms.SearchAsync<EHousekeepingStatus>(predicate, null, x => x.HousekeepingStatus, ct))
                .GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
            return APIResponseWith<List<StatusCountDTO<EHousekeepingStatus>>>.StatusOk(StatusCountBuilder.BuildAllValues(counts));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EHousekeepingStatus>>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: nạp lại phòng mới nhất cho hộp M1 (R-05-03-13; luồng K65 bước 1). Tham số: <paramref name="id"/> — Id phòng; <paramref name="ct"/> — token huỷ.
    /// Trả về: DTO kèm tên vị trí + tên nhãn Ghi chú nâng cao (mọi Type), hoặc «Dữ liệu không tồn tại» khi không còn / ngừng sử dụng / ngoài tập hiển thị. Tác dụng phụ: chỉ đọc. Phòng khách sạn khác ⇒ 403.
    /// </summary>
    /// <param name="id">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng hoặc lỗi.</returns>
    public async Task<APIResponse<HousekeepingRoomDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var room = await _rooms.GetByIdAsync(id, cancellationToken: ct);
            if (room is null || !room.Status || !(await HotelZoneIdsAsync(ct)).Contains(room.ZoneId))
                return APIResponseWith<HousekeepingRoomDTO>.WithMessage(false, ResponseMessages.NotFound);
            var dto = ToDto(room);
            await HydrateNamesAsync([dto], ct);
            var noteIds = (await _roomNotes.GetByRoomAsync(room.Id, ct)).Select(x => x.AdvancedNoteId).Distinct().ToList();
            dto.AdvancedNoteNames = noteIds.Count == 0
                ? []
                : (await _advancedNotes.GetByIdsAsync(noteIds, ct)).Select(x => x.Name).OrderBy(x => x, StringComparer.CurrentCulture).ToList();
            return APIResponseWith<HousekeepingRoomDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HousekeepingRoomDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: ngữ cảnh của hộp lô — ngày hệ thống D (VW-01), cỡ lô CF-10, cỡ lô con CF-11. Tham số: <paramref name="ct"/> — token huỷ. Trả về: ngữ cảnh. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    public async Task<APIResponse<HousekeepingContextDTO>> GetContext(CancellationToken ct = default)
    {
        try
        {
            var hotel = await CurrentHotelAsync(ct);
            return APIResponseWith<HousekeepingContextDTO>.StatusOk(new HousekeepingContextDTO
            {
                SystemDate = await SystemDateAsync(ct),
                BatchSize = Math.Max(1, hotel?.MaxRoomsPerReservation ?? HotelDefaults.MaxRoomsPerReservation),
                ChunkSize = Math.Max(1, hotel?.BatchChunkSize ?? HotelDefaults.BatchChunkSize),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HousekeepingContextDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: «Chọn tất cả theo bộ lọc» (R-05-03-16) — phòng khớp bộ lọc (tập hiển thị) kèm trạng thái ĐANG LƯU lúc bấm, theo Mã tăng dần, tối đa <see cref="HousekeepingRules.SelectAllLimit"/>;
    /// CSDL chỉ chiếu (Id, Mã, trạng thái), sắp + cắt ngay ở câu truy vấn (lấy thừa MỘT dòng để biết có bị cắt). Tham số: <paramref name="command"/> — bộ lọc; <paramref name="ct"/> — token huỷ.
    /// Trả về: các phòng + cờ «bị cắt». Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="command">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các phòng và cờ bị cắt.</returns>
    public async Task<APIResponse<HousekeepingSelectAllDTO>> SelectAll(HousekeepingSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = await BuildFilterAsync(command, withStatus: true, ct);
            var rows = await _rooms.SearchTopAsync(HousekeepingRules.SelectAllLimit + 1, predicate, q => q.OrderBy(x => x.Code).ThenBy(x => x.Id),
                x => new Room { Id = x.Id, Code = x.Code, HousekeepingStatus = x.HousekeepingStatus }, ct);
            return APIResponseWith<HousekeepingSelectAllDTO>.StatusOk(new HousekeepingSelectAllDTO
            {
                Truncated = rows.Count > HousekeepingRules.SelectAllLimit,
                Rooms = rows.Take(HousekeepingRules.SelectAllLimit)
                    .Select(x => new HousekeepingSelectionDTO { RoomId = x.Id, Code = x.Code, HousekeepingStatus = x.HousekeepingStatus })
                    .ToList(),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HousekeepingSelectAllDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: bảng kết quả gộp của MỘT ý định lô (mở lại hộp / sau khi đóng hộp khi lô còn chạy — UI-05-03-9). Tham số: <paramref name="command"/> — mã ý định gốc; <paramref name="ct"/> — token huỷ.
    /// Trả về: bảng kết quả hoặc «Dữ liệu không tồn tại». Tác dụng phụ: chỉ đọc (lô khách sạn khác không thấy).
    /// </summary>
    /// <param name="command">Mã ý định gốc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    public async Task<APIResponse<HousekeepingBatchResultDTO>> GetBatch(HousekeepingBatchQueryCommand command, CancellationToken ct = default)
    {
        try
        {
            var requestId = CommandRequestGuard.Normalize(command.RequestId);
            var result = await BuildBatchResultAsync(requestId, HousekeepingRules.CodeOk, ct);
            return result.Batches.Count == 0
                ? APIResponseWith<HousekeepingBatchResultDTO>.WithMessage(false, ResponseMessages.NotFound)
                : APIResponseWith<HousekeepingBatchResultDTO>.StatusOk(result);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<HousekeepingBatchResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: dựng bảng kết quả gộp từ CSDL (không theo dõi): các lô của ý định (số lô = hậu tố «#k», gốc = 1), mọi dòng, mã + trạng thái HIỆN TẠI của phòng (decisions #4), tổng, ngày hệ thống.
    /// Tham số: mã ý định gốc; mã kết quả; token huỷ. Trả về: bảng. Tác dụng phụ: bốn lần đọc có phạm vi.
    /// </summary>
    private async Task<HousekeepingBatchResultDTO> BuildBatchResultAsync(string rootRequestId, string resultCode, CancellationToken ct)
    {
        var result = new HousekeepingBatchResultDTO { RequestId = rootRequestId, ResultCode = resultCode, SystemDate = await SystemDateAsync(ct) };
        var batches = (await _batches.GetByRootRequestIdAsync(rootRequestId, tracking: false, ct))
            .Where(x => HousekeepingRules.IsHousekeepingOperation(x.OperationType)).ToList();   // bảng DÙNG CHUNG: lô của module khác cùng mã KHÔNG lộ (review #30 mục 3)
        if (batches.Count == 0)
            return result;

        var batchNo = batches.ToDictionary(x => x.Id, x => BatchNumber(rootRequestId, x.RequestId));
        result.Batches = batches
            .Select(x => new HousekeepingBatchInfoDTO
            {
                BatchNo = batchNo[x.Id],
                BatchId = x.Id,
                Status = x.Status,
                ExpectedDate = x.ExpectedDate,
                TargetStatus = HousekeepingRules.TryParseTarget(x.OperationType, out var target) ? target : default,
            })
            .OrderBy(x => x.BatchNo)
            .ToList();

        var items = await _batchItems.GetByBatchIdsAsync(batches.Select(x => x.Id).ToList(), tracking: false, ct);
        var rooms = (await _rooms.GetByIdsAsync(items.Select(x => (int)x.TargetId).Distinct().ToList(), ct)).ToDictionary(x => x.Id);
        result.Items = items
            .Select(x =>
            {
                var room = rooms.GetValueOrDefault((int)x.TargetId);
                return new HousekeepingBatchItemDTO
                {
                    BatchNo = batchNo[x.BatchId],
                    BatchId = x.BatchId,
                    ItemNo = x.ItemNo,
                    RoomId = (int)x.TargetId,
                    RoomCode = room?.Code ?? string.Empty,
                    Result = x.Result,
                    ResultCode = x.ResultCode,
                    CurrentStatus = room?.HousekeepingStatus,
                };
            })
            .OrderBy(x => x.BatchNo).ThenBy(x => x.ItemNo)
            .ToList();
        result.ProcessedCount = items.Count(x => x.Result == EBatchItemResult.Processed);
        result.SkippedCount = items.Count(x => x.Result == EBatchItemResult.Skipped);
        result.ErrorCount = items.Count(x => x.Result == EBatchItemResult.Error);
        result.NotProcessedCount = items.Count(x => x.Result == EBatchItemResult.NotProcessed);
        return result;
    }

    /// <summary>Số thứ tự lô từ mã: đúng mã gốc ⇒ 1; «gốc#k» ⇒ k (decisions #5).</summary>
    private static int BatchNumber(string rootRequestId, string? requestId)
    {
        if (requestId is null || requestId == rootRequestId) return 1;
        var suffix = requestId[(rootRequestId.Length + 1)..];
        return int.TryParse(suffix, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var k) ? k : 1;
    }
}
