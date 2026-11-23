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
/// Phần ĐỌC của <see cref="TaxAndServiceChargeService"/>: SearchPaged · Count (hàng chip) · GetById. Không ghi CSDL, không nhật ký. MỌI hàm chỉ thấy mức của khách sạn của vai trò (repository có phạm vi — R-02-13-1);
/// hàm THEO ID gặp bản ghi khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403 (bộ lọc <c>HotelScopeViolationFilter</c>). KHÔNG có CountReferences (số tham chiếu luôn 0 — R-02-13-8).
/// </summary>
public partial class TaxAndServiceChargeService
{
    /// <summary>Tìm kiếm phân trang mức thuế phí theo Loại / Trạng thái.</summary>
    /// <param name="command">Bộ lọc + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang <see cref="TaxAndServiceChargeDTO"/> kèm tổng số dòng; mỗi dòng mang <c>IsHotelDefault</c>.</returns>
    /// <remarks>
    /// [Rule] Chỉ mức của khách sạn đang làm việc (R-02-13-1). Cỡ trang mặc định 50, tối đa 100 (R-02-13-15; <see cref="ListStandard.ClampPageSize"/>); thứ tự mặc định Loại rồi Mức tăng dần (entity <c>[SearchDefaultSort]</c>); cột sắp ngoài danh sách cho phép rơi về mặc định.
    /// KHÔNG tìm theo mã / tên (R-02-13-5). Loại lọc là danh sách (rỗng = không lọc). <c>IsHotelDefault</c> tính bằng MỘT lần đọc Hotel cho cả trang (R-02-13-10). Xuất Excel (chế độ bộ lọc) gọi lại hàm này từng trang nên cũng theo bộ lọc + thứ tự đang sắp. [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<List<TaxAndServiceChargeDTO>>> SearchPagedAsync(TaxAndServiceChargeSearchPagedCommand command, CancellationToken ct = default)
    {
        try
        {
            var predicate = SearchBuilder.BuildPredicate<TaxAndServiceCharge, TaxAndServiceChargeSearchPagedCommand>(command);
            var data = await _repository.SearchPagedAsync(
                command.PageIndex, ListStandard.ClampPageSize(command.PageSize, DefaultPageSize, MaxPageSize), predicate,
                q => q.OrderByDynamic(ListStandard.ValidateSortBy(command.SortBy, _sortableFields), ListStandard.IsAscending(command.SortType)),
                cancellationToken: ct);
            var result = await _response.WithSearchPaged<TaxAndServiceCharge, TaxAndServiceChargeDTO>(data);
            await MarkHotelDefaultsAsync(result.Data, ct);
            await _userMapping.MapUserObjectsAsync<TaxAndServiceChargeDTO, MinApplicationUserDTO>(result.Data);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
            return result;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<TaxAndServiceChargeDTO>>(ex); }
    }

    /// <summary>Đếm cho hàng chip trạng thái của lưới: «Tất cả» + Sử dụng + Không sử dụng.</summary>
    /// <param name="command">Bộ lọc Loại; trường <c>Status</c> (cột chip) và phân trang bị bỏ qua.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ba chip: Tất cả (tổng hai nhóm), Sử dụng, Không sử dụng (nhóm trống = 0).</returns>
    /// <remarks>[Rule] Dùng CHUNG hàm dựng điều kiện với SearchPaged (<see cref="SearchBuilder"/>), xoá giá trị cột chip trước khi dựng để mỗi chip tự đếm nhóm của nó; chỉ đếm mức của khách sạn đang làm việc. [Side-effect] Không ghi, không nhật ký.</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(TaxAndServiceChargeCountCommand command, CancellationToken ct = default)
    {
        try
        {
            command.Status = null;   // cột chip: không lọc theo chính nó — nếu không số đếm co về đúng chip đang chọn
            var predicate = SearchBuilder.BuildPredicate<TaxAndServiceCharge, TaxAndServiceChargeCountCommand>(command);
            var raw = await _repository.CountByStatusAsync(predicate, ct);
            return APIResponseWith<List<StatusCountDTO<EFlagStatus>>>.StatusOk(StatusCountBuilder.BuildBool(raw));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EFlagStatus>>>(ex); }
    }

    /// <summary>Lấy mức mới nhất theo Id — dùng nạp lại trước khi mở hộp sửa (F-02-13 luồng Sửa bước 1).</summary>
    /// <param name="id">Id mức.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi (kèm <c>IsHotelDefault</c>), hoặc "Dữ liệu không tồn tại" khi không còn; thuộc khách sạn khác ⇒ 403, không trả dữ liệu (R-02-13-1).</returns>
    public async Task<APIResponse<TaxAndServiceChargeDTO>> GetById(int id, CancellationToken ct = default)
    {
        try
        {
            var entity = await _repository.GetByIdAsync(id, cancellationToken: ct);   // khách sạn khác ⇒ HotelAccessDeniedException (403)
            // [Guard] Không còn bản ghi (đã bị xoá bởi người khác) → "Dữ liệu không tồn tại".
            if (entity == null)
                return APIResponseWith<TaxAndServiceChargeDTO>.WithMessage(false, ResponseMessages.NotFound);

            return APIResponseWith<TaxAndServiceChargeDTO>.StatusOk(await ToDtoAsync(entity, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TaxAndServiceChargeDTO>(ex); }
    }
}
