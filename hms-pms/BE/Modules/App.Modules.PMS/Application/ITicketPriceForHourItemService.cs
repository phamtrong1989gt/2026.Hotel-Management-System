using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Dịch vụ mốc giờ của giá theo giờ (F-04-02, R-04-02-14…20, 23, 26) — mọi hàm nối qua tiêu đề cha của khách sạn đang mở.</summary>
public interface ITicketPriceForHourItemService
{
    /// <summary>Hàm làm gì: các mốc của một tiêu đề, giờ tăng dần. Tham số: <paramref name="command"/>. Trả về: một trang; tiêu đề không còn / khách sạn khác ⇒ "Dữ liệu không tồn tại". Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Tiêu đề cha và phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang mốc.</returns>
    Task<APIResponse<List<TicketPriceForHourItemDTO>>> SearchPagedAsync(TicketPriceForHourItemSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: đọc một mốc. Tham số: <paramref name="id"/>. Trả về: mốc hoặc "Dữ liệu không tồn tại". Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="id">Id mốc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mốc.</returns>
    Task<APIResponse<TicketPriceForHourItemDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: thêm mốc. Tham số: <paramref name="model"/>. Trả về: mốc vừa lưu hoặc lỗi. Tác dụng phụ: ghi CSDL, nhật ký, EV-22.</summary>
    /// <param name="model">Giờ và bảy giá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mốc.</returns>
    Task<APIResponse<TicketPriceForHourItemDTO>> Create(CreateTicketPriceForHourItemCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: sửa mốc. Tham số: <paramref name="model"/>. Trả về: mốc đã lưu hoặc lỗi. Tác dụng phụ: ghi CSDL, nhật ký, EV-22 khi có đổi.</summary>
    /// <param name="model">Id, giờ và bảy giá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mốc.</returns>
    Task<APIResponse<TicketPriceForHourItemDTO>> Edit(EditTicketPriceForHourItemCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: xoá thật một mốc. Tham số: <paramref name="id"/>. Trả về: mốc vừa xoá hoặc lỗi. Tác dụng phụ: ghi CSDL, nhật ký, EV-22.</summary>
    /// <param name="id">Id mốc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mốc.</returns>
    Task<APIResponse<TicketPriceForHourItemDTO>> Delete(int id, CancellationToken ct = default);
}
