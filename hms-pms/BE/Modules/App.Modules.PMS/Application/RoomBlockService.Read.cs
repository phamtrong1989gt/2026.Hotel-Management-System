using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC của <see cref="RoomBlockService"/>: danh sách khoá của MỘT phòng (phân trang / lọc / sắp ở máy chủ — R-02-06-28), hàng chip Tất cả · Đang hiệu lực · Đã đóng, ngày hệ thống và bổ sung cột cho «Xuất đã chọn» (lessons #11).
/// </summary>
public partial class RoomBlockService
{
    /// <summary>
    /// Hàm làm gì: danh sách khoá của MỘT phòng (GET SearchPaged) — RoomId bắt buộc, phòng khách sạn khác ⇒ 403, không còn ⇒ «Dữ liệu không tồn tại». Tham số: <paramref name="command"/> — bộ lọc + phân trang; <paramref name="ct"/> — token huỷ.
    /// Trả về: một trang DTO kèm ba cột tính ra, người tạo / đóng. Tác dụng phụ: các lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="command">RoomId · Type · State + phân trang / sắp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang khoá.</returns>
    /// <remarks>[Rule] Mặc định 50 dòng / tối đa 100; sắp <c>StartDate</c> giảm dần rồi <c>Id</c> giảm dần (mới nhất trước); cột sắp lạ bị bỏ (<c>ListStandard</c>). Ngày hệ thống đọc MỘT lần cho cả trang.</remarks>
    public async Task<APIResponse<List<RoomBlockDTO>>> SearchPagedAsync(RoomBlockSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.RoomId is not > 0)
                return APIResponseWith<List<RoomBlockDTO>>.WithMessage(false, "Phòng không được để trống", nameof(RoomBlockSearchPagedCommand.RoomId));
            var (_, error) = await LoadRoomAsync<List<RoomBlockDTO>>(command.RoomId.Value, nameof(RoomBlockSearchPagedCommand.RoomId), ct);
            if (error is not null)
                return error;

            var predicate = BuildPredicate(command, withState: true);
            var sortBy = FirstSortColumn(command.SortBy);
            var ascending = ListStandard.IsAscending(command.SortType);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => sortBy.Length == 0 ? q.OrderByDescending(x => x.StartDate).ThenByDescending(x => x.Id) : q.OrderByDynamic(sortBy, ascending),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<RoomBlock, RoomBlockDTO>(data);
            await HydrateAsync(result.Data, ct);
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomBlockDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: bổ sung cột cho «Xuất đã chọn» (lessons #11, R47.K): gán ba cột tính ra + «Người tạo» cho các dòng dựng từ danh sách Id (cùng hàm điền của SearchPaged). Tham số: <paramref name="rows"/> — các DTO sẽ xuất; <paramref name="ct"/> — token huỷ.
    /// Trả về: không. Tác dụng phụ: đọc ngày hệ thống + tên người dùng; sửa DTO tại chỗ.
    /// </summary>
    /// <param name="rows">Các DTO sẽ xuất.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    public async Task EnrichExportRowsAsync(List<RoomBlockDTO> rows, CancellationToken ct = default)
        => await HydrateAsync(rows, ct);

    /// <summary>
    /// Hàm làm gì: đếm cho hàng chip (GET Count) — «Tất cả» + Đang hiệu lực + Đã đóng trong phạm vi RoomId + lọc Type đang bật (BỎ lọc State). Tham số: <paramref name="command"/> — bộ lọc; <paramref name="ct"/> — token huỷ.
    /// Trả về: danh sách chip (<c>StatusCountBuilder.BuildAllValues</c>). Tác dụng phụ: MỘT câu GROUP BY.
    /// </summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    public async Task<APIResponse<List<StatusCountDTO<ERoomBlockState>>>> Count(RoomBlockCountCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.RoomId is not > 0)
                return APIResponseWith<List<StatusCountDTO<ERoomBlockState>>>.WithMessage(false, "Phòng không được để trống", nameof(RoomBlockSearchPagedCommand.RoomId));
            var (_, error) = await LoadRoomAsync<List<StatusCountDTO<ERoomBlockState>>>(command.RoomId.Value, nameof(RoomBlockSearchPagedCommand.RoomId), ct);
            if (error is not null)
                return error;

            command.State = null;
            var raw = await _repository.CountByClosedAsync(BuildPredicate(command, withState: false), ct);
            var counts = new Dictionary<ERoomBlockState, int>
            {
                [ERoomBlockState.Open] = raw.GetValueOrDefault(false),
                [ERoomBlockState.Closed] = raw.GetValueOrDefault(true),
            };
            return APIResponseWith<List<StatusCountDTO<ERoomBlockState>>>.StatusOk(StatusCountBuilder.BuildAllValues(counts));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<ERoomBlockState>>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: ngày hệ thống của khách sạn đang làm việc (GET GetSystemDate) — cho ô «Ngày bắt đầu» mặc định (R-02-06-4). Tham số: <paramref name="ct"/> — token huỷ.
    /// Trả về: ngày (00:00); chưa có dòng <c>TimeSystem</c> ⇒ «Khách sạn chưa có ngày hệ thống». Tác dụng phụ: một lần đọc CSDL.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngày hệ thống hoặc lỗi.</returns>
    public async Task<APIResponse<RoomBlockSystemDateDTO>> GetSystemDate(CancellationToken ct = default)
    {
        try
        {
            var (date, error) = await RequireSystemDateAsync<RoomBlockSystemDateDTO>(ct);
            return error ?? APIResponseWith<RoomBlockSystemDateDTO>.StatusOk(new RoomBlockSystemDateDTO { Date = date, LagDays = NightAuditDateRules.LagDays(NightAuditDateRules.ClockDate(), date) });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomBlockSystemDateDTO>(ex); }
    }
}
