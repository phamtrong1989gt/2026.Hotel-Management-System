using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng dịch vụ của loại dịch vụ (<see cref="ServiceType"/>) — đúng các hàm mà <c>api.yaml</c> khai: SearchPaged · GetById · Create · Edit · Delete · BatchDelete (thành viên của <see cref="ICrudServiceSplit{TDto, TCreateCmd, TEditCmd, TSearch}"/>)
/// + Count · CountReferences · CountReferencesBatch · BatchActivate · BatchDeactivate (khai thêm ở đây). Export có HAI chế độ: theo bộ lọc dùng chính <c>SearchPagedAsync</c> (dịch vụ là <c>ISearchPagedService</c>); «Xuất đã chọn» (<c>SelectedIds</c>) đọc bằng <c>GetByIdsAsync</c> có phạm vi của repository, không qua dịch vụ này. Import đi qua <c>ServiceTypeImportService</c> → <c>Create</c>.
/// Mọi hàm chỉ thấy / ghi loại dịch vụ của khách sạn đang làm việc (H1, A-84): repository có phạm vi tự lọc; hàm THEO ID với bản ghi khách sạn khác ⇒ 403 (do <c>HotelScopeViolationFilter</c>), hàm lô ⇒ NOT_FOUND.
/// </summary>
public interface IServiceTypeService :
    IService<ServiceType>,
    ICrudServiceSplit<ServiceTypeDTO, CreateServiceTypeCommand, EditServiceTypeCommand, ServiceTypeSearchPagedCommand>
{
    /// <summary>Đếm cho hàng chip trạng thái: «Tất cả» + Sử dụng + Ngừng sử dụng, theo bộ lọc Mã / Tên / Bản chất (bỏ qua cột chip), CHỈ trong khách sạn đang làm việc.</summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(ServiceTypeCountCommand command, CancellationToken ct = default);

    /// <summary>Đếm số bản ghi đang tham chiếu một loại dịch vụ theo từng bảng (<c>Service</c>), kèm số đang Sử dụng — cho khoá ba thuộc tính khi mở hộp Sửa, hộp xoá (M3) và cảnh báo / chặn ngừng sử dụng (M4).</summary>
    /// <param name="id">Id loại dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, số lượng, số đang Sử dụng) chỉ gồm bảng có Count &gt; 0; rỗng = không bị cản.</returns>
    Task<APIResponse<List<ServiceTypeReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default);

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt»: các dòng ĐANG Sử dụng trong số đã chọn có số dịch vụ tham chiếu &gt; 0 (MỘT truy vấn gom).</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng (Id, Mã, Tên, số đếm, số đang Sử dụng) có số đếm &gt; 0; rỗng = có thể ngừng thẳng không cần cảnh báo.</returns>
    Task<APIResponse<List<ServiceTypeBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> từng dòng, bỏ qua dòng đã Sử dụng (non-atomic, idempotent; quyền Edit; không điều kiện cha — R-02-09-18).</summary>
    /// <param name="req">Thân lô (<c>SelectedIds</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> từng dòng, bỏ qua dòng đã Ngừng; dòng còn dịch vụ ĐANG Sử dụng bị chặn HAS_ACTIVE_CHILD (non-atomic, idempotent; quyền Edit). Bước cảnh báo tham chiếu là của giao diện.</summary>
    /// <param name="req">Thân lô (<c>SelectedIds</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default);
}
