using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng dịch vụ nhóm đối tác (MOD-03 · F-03-01): CRUD tách (<see cref="ICrudServiceSplit{TDto, TCreate, TEdit, TSearch}"/> — SearchPaged · GetById · Create · Edit · Delete · BatchDelete) + hàng chip trạng thái + ô lọc Khách sạn (đọc chéo CHỈ-ĐỌC)
/// + đếm tham chiếu (một dòng / theo lô) + Đặt Sử dụng / Ngừng sử dụng hàng loạt. THEO KHÁCH SẠN: mọi thao tác GHI chỉ ở khách sạn của vai trò (A-83, A-84).
/// </summary>
public interface IPartnerGroupService :
    IService<PartnerGroup>,
    ICrudServiceSplit<PartnerGroupDTO, CreatePartnerGroupCommand, EditPartnerGroupCommand, PartnerGroupSearchPagedCommand>
{
    /// <summary>Hàng chip trạng thái: «Tất cả» · Sử dụng · Không sử dụng kèm số đếm (cùng bộ lọc với SearchPaged, bỏ cột Trạng thái; HotelId khác ⇒ đếm đọc chéo).</summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(PartnerGroupCountCommand command, CancellationToken ct = default);

    /// <summary>Danh sách khách sạn cho ô lọc Khách sạn (VW-07): khách sạn đang Sử dụng + khách sạn của vai trò (<c>IsCurrent</c>); tối đa 10 mục khớp từ khoá.</summary>
    /// <param name="key">Từ khoá Mã / Tên (trống = 10 mục đầu).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các khách sạn chọn được.</returns>
    Task<APIResponse<List<PartnerGroupHotelOptionDTO>>> SearchHotels(string? key, CancellationToken ct = default);

    /// <summary>Đếm tham chiếu một nhóm theo từng bảng (cho hộp xoá G3).</summary>
    /// <param name="id">Id nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chỉ bảng có tổng &gt; 0; rỗng = không còn tham chiếu.</returns>
    Task<APIResponse<List<PartnerGroupReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default);

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp đếm-trước của «Xoá hàng loạt».</summary>
    /// <param name="req">Thân lô — chỉ <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng đã chọn có tổng &gt; 0.</returns>
    Task<APIResponse<List<PartnerGroupBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Sử dụng hàng loạt.</summary>
    /// <param name="req">Thân lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Ngừng sử dụng hàng loạt (KHÔNG chặn, KHÔNG đếm — R-03-01-12).</summary>
    /// <param name="req">Thân lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default);
}
