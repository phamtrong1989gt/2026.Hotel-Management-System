using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng VW-09 phần ĐỐI TÁC do module Partner công bố cho module khác (MOD-06, MOD-08, MOD-09…; A-08) qua DI — KHÔNG endpoint HTTP, CHỈ ĐỌC (R-03-02-25/26). Chỉ cột nhóm (a) (<see cref="PartnerDirectoryItemDTO"/>).
/// <para>[Rule] <c>hotelId</c> BẮT BUỘC (≤ 0 ⇒ từ chối); khác khách sạn của vai trò ⇒ 403 [AI-PROPOSED: giai đoạn 1 bên gọi luôn ở khách sạn đang mở].</para>
/// </summary>
public interface IPartnerDirectory
{
    /// <summary>Tìm nhanh: tối đa 20 đối tác ĐANG SỬ DỤNG khớp chuỗi ở Mã, Tên, Email, Điện thoại hoặc Địa chỉ, <c>Id</c> giảm dần (R-03-02-25).</summary>
    /// <param name="hotelId">Khách sạn (bắt buộc).</param>
    /// <param name="term">Chuỗi tìm (trống = 20 đối tác mới nhất).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách kèm nhóm, mã số thuế, cờ mặc định.</returns>
    Task<APIResponse<List<PartnerDirectoryItemDTO>>> SearchAsync(int hotelId, string? term, CancellationToken ct = default);

    /// <summary>Liệt kê mọi đối tác của khách sạn (kể cả Ngừng sử dụng), phân trang 50 dòng, tối đa 100 (R-03-02-26).</summary>
    /// <param name="hotelId">Khách sạn (bắt buộc).</param>
    /// <param name="pageIndex">Trang (từ 1).</param>
    /// <param name="pageSize">Cỡ trang (≤ 0 = 50).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang kèm tổng số.</returns>
    Task<APIResponse<List<PartnerDirectoryItemDTO>>> ListAsync(int hotelId, int pageIndex, int pageSize, CancellationToken ct = default);

    /// <summary>Tra một đối tác theo Id (kể cả Ngừng sử dụng, để hiện đúng tên ở đơn / báo cáo cũ — R-03-02-19/26).</summary>
    /// <param name="hotelId">Khách sạn (bắt buộc).</param>
    /// <param name="id">Id đối tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đối tác, hoặc «Dữ liệu không tồn tại» khi không thuộc khách sạn.</returns>
    Task<APIResponse<PartnerDirectoryItemDTO>> GetAsync(int hotelId, int id, CancellationToken ct = default);
}
