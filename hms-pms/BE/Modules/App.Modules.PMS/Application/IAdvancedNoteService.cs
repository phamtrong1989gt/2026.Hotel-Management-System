using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng dịch vụ của ghi chú nâng cao (<see cref="AdvancedNote"/>) — đúng các hàm mà <c>api.yaml</c> khai: SearchPaged · GetById · Create · Edit · Delete · BatchDelete (thành viên của <see cref="ICrudServiceSplit{TDto, TCreateCmd, TEditCmd, TSearch}"/>)
/// + Count · CountReferences · CountReferencesBatch · BatchActivate · BatchDeactivate (khai thêm ở đây). KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22) nên không có <c>AdvancedNoteImportService</c>.
/// Phạm vi: danh mục THEO KHÁCH SẠN (A-97) — mọi hàm chỉ làm trên bản ghi của khách sạn của vai trò; gọi theo Id bản ghi khách sạn khác ⇒ 403 (R-01-05-17).
/// </summary>
public interface IAdvancedNoteService :
    IService<AdvancedNote>,
    ICrudServiceSplit<AdvancedNoteDTO, CreateAdvancedNoteCommand, EditAdvancedNoteCommand, AdvancedNoteSearchPagedCommand>
{
    /// <summary>Đếm cho hàng chip trạng thái: «Tất cả» + Sử dụng + Không sử dụng, theo bộ lọc Mã / Tên / Loại (bỏ qua cột chip).</summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(AdvancedNoteCountCommand command, CancellationToken ct = default);

    /// <summary>Đếm số bản ghi đang tham chiếu ghi chú nâng cao theo từng bảng (<c>RoomAdvancedNote</c>) — cho hộp xác nhận xoá (M3) / cảnh báo ngừng sử dụng (M4).</summary>
    /// <param name="id">Id ghi chú nâng cao.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, số lượng) chỉ gồm bảng có Count &gt; 0; rỗng = không bị cản.</returns>
    Task<APIResponse<List<AdvancedNoteReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default);

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt»: các dòng ĐANG Sử dụng trong số đã chọn có số hàng nối &gt; 0 (MỘT truy vấn gom).</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng (Id, Mã, Tên, Số hàng nối) có số đếm &gt; 0; rỗng = có thể ngừng thẳng không cần cảnh báo.</returns>
    Task<APIResponse<List<AdvancedNoteBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> từng dòng, bỏ qua dòng đã Sử dụng (non-atomic, idempotent; quyền Edit).</summary>
    /// <param name="req">Thân lô (<c>SelectedIds</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> từng dòng, bỏ qua dòng đã Ngừng (non-atomic, idempotent; quyền Edit). Bước cảnh báo tham chiếu là của giao diện.</summary>
    /// <param name="req">Thân lô (<c>SelectedIds</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default);
}
