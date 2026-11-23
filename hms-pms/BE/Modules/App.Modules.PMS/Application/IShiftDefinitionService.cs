using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng dịch vụ ca định nghĩa (<see cref="ShiftDefinition"/>; module <c>ShiftDefinition</c>, MOD-10 · F-10-09) — đúng các hàm mà <c>api.yaml</c> khai: SearchPaged (qua <see cref="ISearchPagedService{TDTO, TSearch}"/>) · Count · GetById · GetNextOrder ·
/// <see cref="CreateShiftDefinition"/> · <see cref="Edit"/> · <see cref="DeactivateShiftDefinition"/> · <see cref="ReactivateShiftDefinition"/>. KHÔNG xoá (R-10-09-3), KHÔNG hàng loạt. Nhập Excel ở <c>ShiftDefinitionImportService</c> (đi qua <see cref="CreateShiftDefinition"/>).
/// Xuất Excel dùng <c>SearchPagedAsync</c> + <c>IExportRowsEnricher&lt;ShiftDefinitionDTO&gt;</c> (lessons #11 — cột <c>UsedCount</c> tính ra).
/// </summary>
public interface IShiftDefinitionService : IService<ShiftDefinition>, ISearchPagedService<ShiftDefinitionDTO, ShiftDefinitionSearchPagedCommand>
{
    /// <summary>Đếm cho hàng chip trạng thái: «Tất cả» + Đang dùng + Ngừng dùng theo bộ lọc hiện tại (bỏ lọc <c>IsActive</c>).</summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(ShiftDefinitionCountCommand command, CancellationToken ct = default);

    /// <summary>Nạp lại MỘT ca mới nhất (trước khi mở hộp Sửa); <c>UpdatedDate</c> trả về là <c>ExpectedUpdatedDate</c> của lệnh; ca khách sạn khác ⇒ 403 (R-10-09-2).</summary>
    /// <param name="id">Id ca.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ca (kèm <c>UsedCount</c>) hoặc «Dữ liệu không tồn tại».</returns>
    Task<APIResponse<ShiftDefinitionDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Thứ tự điền sẵn của hộp THÊM: Order lớn nhất của khách sạn + 1 (R-10-09-9).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thứ tự điền sẵn.</returns>
    Task<APIResponse<ShiftDefinitionNextOrderDTO>> GetNextOrder(CancellationToken ct = default);

    /// <summary>Thêm ca (R-10-09-4…10, 15, 17…19).</summary>
    /// <param name="model">Lệnh thêm (kèm <c>RequestId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ca vừa ghi, hoặc kết quả CŨ của cùng <c>RequestId</c>, hoặc lỗi.</returns>
    Task<APIResponse<ShiftDefinitionSaveResultDTO>> CreateShiftDefinition(CreateShiftDefinitionCommand model, CancellationToken ct = default);

    /// <summary>Sửa ca (R-10-09-4…9, 13…19): khoá lạc quan <c>ExpectedUpdatedDate</c> + xác nhận <c>ConfirmUsed</c> khi đổi nhãn ca đã được chọn.</summary>
    /// <param name="model">Lệnh sửa (kèm <c>ExpectedUpdatedDate</c>, <c>ConfirmUsed</c>, <c>RequestId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ca sau khi sửa, hoặc kết quả CŨ của cùng <c>RequestId</c>, hoặc lỗi (<c>ERR-STATE</c> khi lệch mốc).</returns>
    Task<APIResponse<ShiftDefinitionSaveResultDTO>> Edit(EditShiftDefinitionCommand model, CancellationToken ct = default);

    /// <summary>Ngừng dùng ca (R-10-09-10, 15, 16): chỉ đổi <c>IsActive</c> = false; ca ĐÃ ngừng dùng ⇒ <c>ERR-STATE</c>.</summary>
    /// <param name="model">Lệnh (Id, <c>ExpectedUpdatedDate</c>, <c>RequestId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ca sau khi ghi, hoặc kết quả CŨ của cùng <c>RequestId</c>, hoặc lỗi.</returns>
    Task<APIResponse<ShiftDefinitionSaveResultDTO>> DeactivateShiftDefinition(SetShiftDefinitionActiveCommand model, CancellationToken ct = default);

    /// <summary>Dùng lại ca (R-10-09-10, 15, 16): chỉ đổi <c>IsActive</c> = true; ca ĐANG dùng ⇒ <c>ERR-STATE</c>.</summary>
    /// <param name="model">Lệnh (Id, <c>ExpectedUpdatedDate</c>, <c>RequestId</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ca sau khi ghi, hoặc kết quả CŨ của cùng <c>RequestId</c>, hoặc lỗi.</returns>
    Task<APIResponse<ShiftDefinitionSaveResultDTO>> ReactivateShiftDefinition(SetShiftDefinitionActiveCommand model, CancellationToken ct = default);
}
