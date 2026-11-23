using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng dịch vụ của khu vực (<see cref="Zone"/>) — đúng các hàm mà <c>api.yaml</c> khai: SearchPaged · GetById · Create · Edit · Delete · BatchDelete (thành viên của <see cref="ICrudServiceSplit{TDto, TCreateCmd, TEditCmd, TSearch}"/>)
/// + Count · CountReferences · CountReferencesBatch · BatchActivate · BatchDeactivate (khai thêm ở đây). Export dùng chính <c>SearchPagedAsync</c> (dịch vụ là <c>ISearchPagedService</c>); Import đi qua <c>ZoneImportService</c> → <c>Create</c>.
/// Mọi hàm chỉ làm việc trong khách sạn của vai trò đang dùng (repository có phạm vi — H1, A-84): KHÔNG có tham số <c>HotelId</c> ở bất kỳ hàm nào (A-83).
/// </summary>
public interface IZoneService :
    IService<Zone>,
    ICrudServiceSplit<ZoneDTO, CreateZoneCommand, EditZoneCommand, ZoneSearchPagedCommand>
{
    /// <summary>Đếm cho hàng chip trạng thái: «Tất cả» + Sử dụng + Không sử dụng, theo bộ lọc Mã / Tên / Loại (bỏ qua cột chip).</summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(ZoneCountCommand command, CancellationToken ct = default);

    /// <summary>Đếm số bản ghi đang tham chiếu khu vực theo từng bảng (<c>Floor</c>, <c>Room</c>; kèm số đang Sử dụng) — cho hộp xác nhận xoá (M3), cảnh báo ngừng sử dụng (M4) và g-note CHILD_ACTIVE của hộp sửa.</summary>
    /// <param name="id">Id khu vực.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, tổng, đang Sử dụng) chỉ gồm bảng có tổng &gt; 0; rỗng = không bị cản.</returns>
    Task<APIResponse<List<ZoneReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default);

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt»: các dòng ĐANG Sử dụng trong số đã chọn có tổng tham chiếu &gt; 0 (MỘT truy vấn gom mỗi bảng).</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng (Id, Mã, Tên, tổng, đang Sử dụng) có tổng &gt; 0; rỗng = có thể ngừng thẳng không cần cảnh báo.</returns>
    Task<APIResponse<List<ZoneBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> từng dòng, bỏ qua dòng đã Sử dụng (non-atomic, idempotent; quyền Edit).</summary>
    /// <param name="req">Thân lô (<c>SelectedIds</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> từng dòng, bỏ qua dòng đã Ngừng; dòng còn tầng / phòng đang Sử dụng bị chặn CHILD_ACTIVE (non-atomic, idempotent; quyền Edit). Bước cảnh báo tham chiếu là của giao diện.</summary>
    /// <param name="req">Thân lô (<c>SelectedIds</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default);
}
