using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Dịch vụ tiêu đề giá theo giờ (MOD-04 · F-04-02) của khách sạn đang mở: danh sách, thêm, sửa / bật / tắt, xoá, hàng loạt, ô chọn.</summary>
public interface ITicketPriceForHourService : IService<TicketPriceForHour>, ICrudServiceSplit<TicketPriceForHourDTO, CreateTicketPriceForHourCommand, EditTicketPriceForHourCommand, TicketPriceForHourSearchPagedCommand>
{
    /// <summary>Hàm làm gì: đếm tiêu đề theo cờ Hoạt động cho hàng chip. Tham số: <paramref name="command"/> — bộ lọc (bỏ cột chip), <paramref name="ct"/>. Trả về: số đếm. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đếm từng chip.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(TicketPriceForHourCountCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ô lọc loại phòng (mọi trạng thái). Tham số: từ khoá. Trả về: tối đa 20 mục. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn.</returns>
    Task<APIResponse<List<TicketPriceForHourRoomTypeOptionDTO>>> SearchRoomTypes(TicketPriceForHourOptionLookupCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ô chọn loại phòng đang Sử dụng khi thêm (R-04-02-2). Tham số: từ khoá. Trả về: tối đa 20 mục. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn.</returns>
    Task<APIResponse<List<TicketPriceForHourRoomTypeOptionDTO>>> SearchActiveRoomTypes(TicketPriceForHourOptionLookupCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ô lọc nhóm nguồn khách, kèm nhãn «(chưa có giá giờ)» (R-04-02-29). Tham số: từ khoá. Trả về: tối đa 20 mục. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn.</returns>
    Task<APIResponse<List<TicketPriceForHourPartnerGroupOptionDTO>>> SearchPartnerGroups(TicketPriceForHourOptionLookupCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ô chọn nhóm nguồn khách đang Sử dụng khi thêm (R-04-02-2/29). Tham số: từ khoá. Trả về: tối đa 20 mục. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn.</returns>
    Task<APIResponse<List<TicketPriceForHourPartnerGroupOptionDTO>>> SearchActivePartnerGroups(TicketPriceForHourOptionLookupCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Ngừng hoạt động hàng loạt (R-04-02-46). Tham số: lô đã chọn. Trả về: kết quả từng dòng. Tác dụng phụ: ghi CSDL, nhật ký, EV-22.</summary>
    /// <param name="req">Lô đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default);
}
