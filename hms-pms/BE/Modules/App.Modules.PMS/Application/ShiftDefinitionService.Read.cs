using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC của <see cref="ShiftDefinitionService"/>: SearchPaged · Count (hàng chip) · GetById · GetNextOrder · bổ sung cột cho «Xuất» (<see cref="EnrichExportRowsAsync"/>).
/// Chỉ ca của khách sạn đang làm việc (repository có phạm vi — R-10-09-2); KHÔNG ghi gì.
/// </summary>
public partial class ShiftDefinitionService
{
    /// <summary>
    /// Hàm làm gì: danh sách ca phân trang ở máy chủ (R-10-09-21) — lọc Tên / Trạng thái, sắp, đếm tổng, gắn <c>UsedCount</c> + người tạo / sửa. Tham số: <paramref name="command"/> — bộ lọc + phân trang / sắp; <paramref name="ct"/> — token huỷ.
    /// Trả về: một trang <see cref="ShiftDefinitionDTO"/>. Tác dụng phụ: hai lần đọc CSDL (trang + MỘT GROUP BY đếm <c>UsedCount</c>).
    /// </summary>
    /// <param name="command">Bộ lọc + phân trang / sắp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang ca.</returns>
    /// <remarks>[Rule] Mặc định 50 dòng / tối đa 100; sắp mặc định <c>Order</c>, <c>StartTime</c>, <c>Id</c> tăng dần (<c>[SearchDefaultSort]</c> của entity); cột sắp lạ (kể cả cột tính ra) bị bỏ về mặc định (<c>ListStandard</c>).</remarks>
    public async Task<APIResponse<List<ShiftDefinitionDTO>>> SearchPagedAsync(ShiftDefinitionSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = SearchBuilder.BuildPredicate<ShiftDefinition, ShiftDefinitionSearchPagedCommand>(command);
            var sortBy = FirstSortColumn(command.SortBy);
            var ascending = ListStandard.IsAscending(command.SortType);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => q.OrderByDynamic(sortBy, ascending),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<ShiftDefinition, ShiftDefinitionDTO>(data);
            await HydrateAsync(result.Data, ct);
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ShiftDefinitionDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: bổ sung cột cho «Xuất» (lessons #11, R47.K): gán <c>UsedCount</c> + người tạo / sửa cho các dòng dựng từ danh sách Id (cùng hàm điền của SearchPaged). Tham số: <paramref name="rows"/> — các DTO sẽ xuất; <paramref name="ct"/> — token huỷ.
    /// Trả về: không. Tác dụng phụ: đọc đếm + tên người dùng; sửa DTO tại chỗ.
    /// </summary>
    /// <param name="rows">Các DTO sẽ xuất.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    public async Task EnrichExportRowsAsync(List<ShiftDefinitionDTO> rows, CancellationToken ct = default)
        => await HydrateAsync(rows, ct);

    /// <summary>
    /// Hàm làm gì: đếm cho hàng chip (GET Count — Rule 16): «Tất cả» + Đang dùng + Ngừng dùng theo bộ lọc Tên đang bật (BỎ lọc Trạng thái). Tham số: <paramref name="command"/> — bộ lọc như SearchPaged; <paramref name="ct"/> — token huỷ.
    /// Trả về: danh sách chip (<c>StatusCountBuilder.BuildBool</c>). Tác dụng phụ: MỘT câu GROUP BY.
    /// </summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(ShiftDefinitionCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.IsActive = null;   // cột chip: không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn
            var predicate = SearchBuilder.BuildPredicate<ShiftDefinition, ShiftDefinitionCountCommand>(command);
            var raw = await _repository.CountByStatusAsync(predicate, ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: nạp lại MỘT ca mới nhất theo Id (trước khi mở hộp Sửa — F-10-09 luồng Sửa bước 1). Tham số: <paramref name="id"/> — Id ca; <paramref name="ct"/> — token huỷ.
    /// Trả về: ca kèm <c>UsedCount</c> (cho hộp xác nhận); không còn ⇒ «Dữ liệu không tồn tại»; ca của khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403). Tác dụng phụ: hai lần đọc CSDL.
    /// </summary>
    /// <param name="id">Id ca.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ca hoặc lỗi.</returns>
    public async Task<APIResponse<ShiftDefinitionDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);   // khách sạn khác ⇒ HotelAccessDeniedException (403)
            // [Guard] Không còn bản ghi → "Dữ liệu không tồn tại" (F-10-09 luồng Sửa bước 1).
            if (entity == null)
                return APIResponseWith<ShiftDefinitionDTO>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<ShiftDefinitionDTO>.StatusOk(await ToDtoAsync(entity, await CountUsedAsync(entity.Id, ct), ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftDefinitionDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: Thứ tự điền sẵn của hộp THÊM — Order lớn nhất của khách sạn + 1 (R-10-09-9). Tham số: <paramref name="ct"/> — token huỷ.
    /// Trả về: Thứ tự (chưa có ca nào ⇒ 1; đã 9999 ⇒ 9999). Tác dụng phụ: một câu MAX.
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thứ tự điền sẵn.</returns>
    public async Task<APIResponse<ShiftDefinitionNextOrderDTO>> GetNextOrder(CancellationToken ct = default)
    {
        try
        {
            var next = ShiftDefinitionRules.NextOrder(await _repository.GetMaxOrderAsync(ct));
            return APIResponseWith<ShiftDefinitionNextOrderDTO>.StatusOk(new ShiftDefinitionNextOrderDTO { Order = next });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ShiftDefinitionNextOrderDTO>(ex); }
    }
}
