using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng dịch vụ của hạng khách (<see cref="GuestClass"/>) — đúng các hàm mà <c>api.yaml</c> khai: SearchPaged · Count · GetById · Create · Edit · Delete · CountReferences. Mọi hàm chỉ làm việc trên bản ghi của khách sạn của vai trò; hàm theo Id gặp bản ghi khách sạn khác ⇒ 403 (R-01-02-17, A-97).
/// <para>Chủ ý KHÔNG kế thừa <c>ICrudServiceSplit</c>: hợp đồng đó ép cài <c>BatchDeleteAsync</c> mà spec KHÔNG có thao tác hàng loạt (UI-01-02-2, <c>listStandard.exclude</c>) — theo bảng "CHỌN HỢP ĐỒNG" của bộ sinh,
/// api.yaml thiếu một hàm CRUD thì dùng <see cref="IService{TModel}"/> + khai từng hàm với CÙNG chữ ký.</para>
/// </summary>
public interface IGuestClassService : IService<GuestClass>
{
    /// <summary>Tìm kiếm phân trang (mặc định 50 dòng, tối đa 100, sắp Id giảm dần — R-01-02-18).</summary>
    /// <param name="command">Bộ lọc Mã / Tên / Trạng thái + phân trang + sắp xếp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang hạng khách kèm tổng số dòng.</returns>
    Task<APIResponse<List<GuestClassDTO>>> SearchPagedAsync(GuestClassSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Đếm cho hàng chip trạng thái: «Tất cả» + Sử dụng + Không sử dụng, theo bộ lọc Mã / Tên (bỏ qua cột chip).</summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(GuestClassCountCommand command, CancellationToken ct = default);

    /// <summary>Lấy hạng khách mới nhất theo Id (trước khi mở hộp sửa).</summary>
    /// <param name="id">Id hạng khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi, hoặc "Dữ liệu không tồn tại".</returns>
    Task<APIResponse<GuestClassDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Thêm hạng khách (kiểm trùng Mã / Tên, ghi kiểm toán, ghi nhật ký cùng giao dịch).</summary>
    /// <param name="model">Dữ liệu thêm mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu.</returns>
    Task<APIResponse<GuestClassDTO>> Create(CreateGuestClassCommand model, CancellationToken ct = default);

    /// <summary>Sửa hạng khách (kiểm trùng loại trừ chính nó, nhật ký một dòng mỗi trường đổi).</summary>
    /// <param name="model">Dữ liệu sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu.</returns>
    Task<APIResponse<GuestClassDTO>> Edit(EditGuestClassCommand model, CancellationToken ct = default);

    /// <summary>Xoá THẬT một hạng khách khi không còn khách tham chiếu (đếm lại ngay trước khi xoá, cùng giao dịch).</summary>
    /// <param name="id">Id hạng khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi vừa xoá, hoặc lý do bị chặn.</returns>
    Task<APIResponse<GuestClassDTO>> Delete(int id, CancellationToken ct = default);

    /// <summary>Đếm số bản ghi đang tham chiếu hạng khách theo từng bảng (hiện chỉ <c>Customer</c>) — cho hộp xác nhận xoá / ngừng sử dụng.</summary>
    /// <param name="id">Id hạng khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, số lượng) chỉ gồm bảng có Count &gt; 0; rỗng = không bị cản.</returns>
    Task<APIResponse<List<GuestClassReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default);
}
