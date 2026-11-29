using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của MỐC giờ lệch (F-04-03; R88 — con 1-N có API riêng): mọi hàm nối qua tiêu đề cha thuộc khách sạn đang mở (R-04-03-21). Không có xoá hàng loạt.
/// </summary>
public interface ITicketPriceEALCheckInItemService : IService<TicketPriceEALCheckInItem>
{
    /// <summary>Hàm làm gì: danh sách mốc của một tiêu đề, một loại. Tham số: <paramref name="command"/>, <paramref name="ct"/>. Trả về: trang mốc, hoặc "Dữ liệu không tồn tại". Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Tiêu đề, loại, phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang mốc.</returns>
    Task<APIResponse<List<TicketPriceEALCheckInItemDTO>>> SearchPagedAsync(TicketPriceEALCheckInItemSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: một mốc theo Id. Tham số: <paramref name="id"/>, <paramref name="ct"/>. Trả về: mốc hoặc "Dữ liệu không tồn tại". Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="id">Id mốc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mốc.</returns>
    Task<APIResponse<TicketPriceEALCheckInItemDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: thêm mốc. Tham số: <paramref name="model"/>, <paramref name="ct"/>. Trả về: mốc đã lưu hoặc lỗi. Tác dụng phụ: ghi mốc, nhật ký, EV-22.</summary>
    /// <param name="model">Lệnh thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mốc đã lưu.</returns>
    Task<APIResponse<TicketPriceEALCheckInItemDTO>> Create(CreateTicketPriceEALCheckInItemCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: sửa mốc. Tham số: <paramref name="model"/>, <paramref name="ct"/>. Trả về: mốc đã lưu hoặc lỗi. Tác dụng phụ: ghi mốc, nhật ký, EV-22 khi có đổi.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mốc đã lưu.</returns>
    Task<APIResponse<TicketPriceEALCheckInItemDTO>> Edit(EditTicketPriceEALCheckInItemCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: xoá thật mốc. Tham số: <paramref name="id"/>, <paramref name="ct"/>. Trả về: mốc vừa xoá hoặc lỗi. Tác dụng phụ: xoá, nhật ký, EV-22.</summary>
    /// <param name="id">Id mốc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mốc vừa xoá.</returns>
    Task<APIResponse<TicketPriceEALCheckInItemDTO>> Delete(int id, CancellationToken ct = default);
}
