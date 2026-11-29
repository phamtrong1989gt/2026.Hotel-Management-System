using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của TIÊU ĐỀ phụ phí đến sớm / về muộn (F-04-03): danh sách, hàng chip, thêm / sửa / xoá, bật tắt, hàng loạt và bốn ô chọn. Mọi thao tác chỉ trong khách sạn của vai trò đang dùng (R-04-03-1).
/// </summary>
public interface ITicketPriceEALCheckInService : IService<TicketPriceEALCheckIn>, ICrudServiceSplit<TicketPriceEALCheckInDTO, CreateTicketPriceEALCheckInCommand, EditTicketPriceEALCheckInCommand, TicketPriceEALCheckInSearchPagedCommand>
{
    /// <summary>Hàm làm gì: đếm cho hàng chip theo cờ Hoạt động. Tham số: <paramref name="command"/> — bộ lọc (bỏ cột chip); <paramref name="ct"/>. Trả về: ba chip. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đếm theo chip.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(TicketPriceEALCheckInCountCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ô LỌC loại phòng (mọi trạng thái). Tham số: <paramref name="command"/> — từ khoá; <paramref name="ct"/>. Trả về: tối đa 20 mục. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn.</returns>
    Task<APIResponse<List<TicketPriceEALRoomTypeOptionDTO>>> SearchRoomTypes(TicketPriceEALOptionLookupCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ô CHỌN loại phòng khi thêm — chỉ loại đang Sử dụng (R-04-03-2). Tham số: <paramref name="command"/> — từ khoá; <paramref name="ct"/>. Trả về: tối đa 20 mục. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn.</returns>
    Task<APIResponse<List<TicketPriceEALRoomTypeOptionDTO>>> SearchActiveRoomTypes(TicketPriceEALOptionLookupCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ô LỌC nhóm nguồn khách (mọi trạng thái), nhãn «(chưa có phụ phí)» (R-04-03-30). Tham số: <paramref name="command"/> — từ khoá; <paramref name="ct"/>. Trả về: tối đa 20 mục. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn.</returns>
    Task<APIResponse<List<TicketPriceEALPartnerGroupOptionDTO>>> SearchPartnerGroups(TicketPriceEALOptionLookupCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ô CHỌN nhóm nguồn khách khi thêm — chỉ nhóm đang Sử dụng (R-04-03-2/30). Tham số: <paramref name="command"/> — từ khoá; <paramref name="ct"/>. Trả về: tối đa 20 mục. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách rút gọn.</returns>
    Task<APIResponse<List<TicketPriceEALPartnerGroupOptionDTO>>> SearchActivePartnerGroups(TicketPriceEALOptionLookupCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Ngừng hoạt động hàng loạt, từng dòng một giao dịch (R-04-03-45). Tham số: <paramref name="req"/> — dòng đã chọn; <paramref name="ct"/>. Trả về: kết quả từng dòng. Tác dụng phụ: ghi tiêu đề, nhật ký, EV-22.</summary>
    /// <param name="req">Lô đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default);
}
