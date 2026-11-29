using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng dịch vụ đối tác (MOD-03 · F-03-02): CRUD tách (SearchPaged · GetById · Create · Edit · Delete · BatchDelete) + hàng chip + ô chọn khách sạn / nhóm + dải đối tác mặc định + tìm trùng mềm + đếm tham chiếu + bật / tắt hàng loạt + chặn xuất khách sạn khác.
/// THEO KHÁCH SẠN: mọi thao tác GHI chỉ ở khách sạn của vai trò (A-83, A-84). <c>Create</c> là ĐƯỜNG THÊM DUY NHẤT — module khác (Customer, R-03-03-56) tạo đối tác bằng đúng hàm này.
/// </summary>
public interface IPartnerService :
    IService<Partner>,
    ICrudServiceSplit<PartnerDTO, CreatePartnerCommand, EditPartnerCommand, PartnerSearchPagedCommand>
{
    /// <summary>Hàng chip trạng thái: «Tất cả» · Sử dụng · Không sử dụng kèm số đếm (cùng bộ lọc với SearchPaged, bỏ cột Trạng thái; HotelId khác ⇒ đếm đọc chéo).</summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(PartnerCountCommand command, CancellationToken ct = default);

    /// <summary>Khách sạn cho ô lọc Khách sạn (VW-07): khách sạn đang Sử dụng + khách sạn của vai trò (<c>IsCurrent</c>); tối đa 10 mục khớp từ khoá.</summary>
    /// <param name="key">Từ khoá Mã / Tên (trống = 10 mục đầu).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các khách sạn chọn được.</returns>
    Task<APIResponse<List<PartnerHotelOptionDTO>>> SearchHotels(string? key, CancellationToken ct = default);

    /// <summary>Nhóm nguồn khách ĐANG SỬ DỤNG của khách sạn của vai trò cho ô chọn của hộp đối tác (R-03-02-3); tối đa 10 mục khớp từ khoá.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các nhóm chọn được.</returns>
    Task<APIResponse<List<PartnerSourceGroupOptionDTO>>> SearchGroups(PartnerLookupCommand command, CancellationToken ct = default);

    /// <summary>Khách sạn đang xem đã có đối tác mặc định chưa (dải cảnh báo R-03-02-27).</summary>
    /// <param name="hotelId">Khách sạn đang xem (trống = khách sạn của vai trò).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Cờ có / chưa.</returns>
    Task<APIResponse<PartnerDefaultStatusDTO>> GetDefaultStatus(int? hotelId, CancellationToken ct = default);

    /// <summary>Đối tác trùng mềm (Tên / Mã số thuế / Điện thoại) của khách sạn của vai trò cho hộp cảnh báo M4 (R-03-02-8…10).</summary>
    /// <param name="command">Ba giá trị đang nhập + Id khi sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các đối tác trùng (rỗng = không trùng / khi sửa ba giá trị không đổi).</returns>
    Task<APIResponse<List<PartnerDuplicateDTO>>> FindDuplicates(FindPartnerDuplicatesCommand command, CancellationToken ct = default);

    /// <summary>Đếm tham chiếu một đối tác theo từng bảng (hộp xoá M3 — R-03-02-20).</summary>
    /// <param name="id">Id đối tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>(Bảng, số) chỉ gồm bảng có tham chiếu.</returns>
    Task<APIResponse<List<PartnerReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default);

    /// <summary>Đếm tham chiếu theo lô cho hộp đếm-trước của «Xoá hàng loạt».</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng có tổng tham chiếu &gt; 0.</returns>
    Task<APIResponse<List<PartnerBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Sử dụng hàng loạt (R-03-02-35).</summary>
    /// <param name="req">Thân lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Ngừng sử dụng hàng loạt — đối tác mặc định bị loại (R-03-02-24).</summary>
    /// <param name="req">Thân lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Chặn xuất khi đang xem khách sạn khác (R-03-02-33): <paramref name="hotelId"/> khác khách sạn của vai trò ⇒ ghi vi phạm + ném <c>HotelAccessDeniedException</c> (403).</summary>
    /// <param name="hotelId">Khách sạn của bộ lọc xuất (trống = khách sạn của vai trò).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    Task EnsureExportHotelAsync(int? hotelId, CancellationToken ct = default);
}
