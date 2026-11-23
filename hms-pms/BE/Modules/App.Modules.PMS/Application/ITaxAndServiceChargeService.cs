using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của Mức thuế phí (MOD-02 · F-02-13) — danh mục THEO KHÁCH SẠN (R-02-13-1). CRUD + tìm phân trang + xoá hàng loạt theo <c>ICrudServiceSplit</c>; THÊM hàng chip (Count) và hai thao tác hàng loạt bật / tắt.
/// KHÔNG đếm tham chiếu (số tham chiếu luôn 0 — R-02-13-8).
/// </summary>
public interface ITaxAndServiceChargeService :
    IService<TaxAndServiceCharge>,
    ICrudServiceSplit<TaxAndServiceChargeDTO, CreateTaxAndServiceChargeCommand, EditTaxAndServiceChargeCommand, TaxAndServiceChargeSearchPagedCommand>
{
    /// <summary>Đếm cho hàng chip trạng thái (Tất cả · Sử dụng · Ngừng sử dụng) theo bộ lọc Loại.</summary>
    /// <param name="command">Bộ lọc (cột Trạng thái và phân trang bị bỏ qua).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các chip kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(TaxAndServiceChargeCountCommand command, CancellationToken ct = default);

    /// <summary>Đặt Sử dụng hàng loạt (<c>Status = true</c>) — bỏ qua dòng đã Sử dụng.</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Ngừng sử dụng hàng loạt (<c>Status = false</c>) — bỏ qua dòng đã Ngừng; dòng là mức mặc định của khách sạn bị chặn (DEFAULT_LEVEL_LOCKED).</summary>
    /// <param name="req">Thân lô: <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default);
}
