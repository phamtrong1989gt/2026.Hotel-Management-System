using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng dịch vụ của tầng (<see cref="Floor"/>) — đúng các hàm mà <c>api.yaml</c> khai: SearchPaged · GetById · Create · Edit · Delete · BatchDelete (thành viên của <see cref="ICrudServiceSplit{TDto, TCreateCmd, TEditCmd, TSearch}"/>)
/// + Count · GetNextOrder · SearchZones · SearchActiveZones · CountReferences · CountReferencesBatch · BatchActivate · BatchDeactivate (khai thêm ở đây). KHÔNG Export / Import (dev chốt 2026-11-22 — <c>listStandard.exclude</c>).
/// Mọi hàm chỉ làm việc trong khách sạn của vai trò đang dùng (repository có phạm vi — H1, A-84): KHÔNG có tham số <c>HotelId</c> ở bất kỳ hàm nào (A-83).
/// </summary>
public interface IFloorService :
    IService<Floor>,
    ICrudServiceSplit<FloorDTO, CreateFloorCommand, EditFloorCommand, FloorSearchPagedCommand>
{
    /// <summary>Đếm cho hàng chip trạng thái: «Tất cả» + Sử dụng + Không sử dụng, theo bộ lọc Khu vực / Mã / Tên (bỏ qua cột chip).</summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(FloorCountCommand command, CancellationToken ct = default);

    /// <summary>Thứ tự điền sẵn cho hộp THÊM theo KHU VỰC: lớn nhất của mọi tầng cùng khu vực (kể cả Ngừng sử dụng) + 1; chưa có ⇒ 1; lớn nhất 9999 ⇒ 9999.</summary>
    /// <param name="command">Khu vực đang chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thứ tự điền sẵn; khu vực khách sạn khác ⇒ 403, không còn ⇒ «Dữ liệu không tồn tại».</returns>
    Task<APIResponse<FloorNextOrderDTO>> GetNextOrder(FloorNextOrderCommand command, CancellationToken ct = default);

    /// <summary>Ô LỌC Khu vực: khu vực của khách sạn đang mở, MỌI trạng thái, mã / tên chứa từ khoá, tối đa 20 mục.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn (Id, Mã, Tên, nhãn).</returns>
    Task<APIResponse<List<FloorZoneOptionDTO>>> SearchZones(FloorZoneLookupCommand command, CancellationToken ct = default);

    /// <summary>Ô CHỌN Khu vực của hộp THÊM: như <see cref="SearchZones"/> nhưng CHỈ khu vực đang Sử dụng.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn (Id, Mã, Tên, nhãn).</returns>
    Task<APIResponse<List<FloorZoneOptionDTO>>> SearchActiveZones(FloorZoneLookupCommand command, CancellationToken ct = default);

    /// <summary>Đếm số bản ghi đang tham chiếu tầng (<c>Room.FloorId</c>; kèm số đang Sử dụng) — cho hộp xác nhận xoá (M3), cảnh báo ngừng sử dụng (M4) và g-note CHILD_ACTIVE của hộp sửa.</summary>
    /// <param name="id">Id tầng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, tổng, đang Sử dụng) chỉ gồm bảng có tổng &gt; 0; rỗng = không bị cản.</returns>
    Task<APIResponse<List<FloorReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default);

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt»: các dòng ĐANG Sử dụng trong số đã chọn có tổng tham chiếu &gt; 0 (MỘT truy vấn gom).</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng (Id, Mã, Tên, tổng, số phòng đang Sử dụng) có tổng &gt; 0; rỗng = có thể ngừng thẳng không cần cảnh báo.</returns>
    Task<APIResponse<List<FloorBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Sử dụng hàng loạt — <c>Status = true</c> từng dòng, bỏ qua dòng đã Sử dụng; dòng dưới khu vực Ngừng sử dụng bị chặn PARENT_INACTIVE theo dòng (non-atomic, idempotent; quyền Edit).</summary>
    /// <param name="req">Thân lô (<c>SelectedIds</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>Status = false</c> từng dòng, bỏ qua dòng đã Ngừng; dòng còn phòng đang Sử dụng bị chặn CHILD_ACTIVE (non-atomic, idempotent; quyền Edit). Bước cảnh báo tham chiếu là của giao diện.</summary>
    /// <param name="req">Thân lô (<c>SelectedIds</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default);
}
