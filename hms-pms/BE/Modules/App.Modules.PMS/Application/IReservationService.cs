using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ ĐƠN ĐẶT PHÒNG (MOD-06, module #28, ĐỢT 1): F-06-01 xem / tìm · F-06-02 tạo đơn (K01) · F-06-03 xếp phòng (K04) · F-06-05 Check-in (K05) · F-06-09 khách trong phòng. Một dịch vụ, một controller <c>Reservation</c>.
/// Đợt 2–4 (sửa đơn, đổi phòng, check-out, huỷ / noshow, hoàn tác, hàng loạt, nhập khách) KHÔNG có ở đây.
/// </summary>
public interface IReservationService : IService<Reservation>
{
    // ── F-06-01 ──
    /// <summary>Danh sách đơn phân trang (R-06-01-3…10).</summary>
    Task<APIResponse<List<ReservationDTO>>> SearchPagedAsync(ReservationSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hộp thoại đơn: đơn mới nhất theo Id, không nạp phòng-đơn (R-06-01-11/12).</summary>
    Task<APIResponse<ReservationDetailDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Số đơn tạm giữ quá hạn (R-06-01-10).</summary>
    Task<APIResponse<ReservationHoldAlertDTO>> GetOverdueHoldCount(CancellationToken ct = default);

    /// <summary>Bảng Danh sách phòng của một đơn (VW-03).</summary>
    Task<APIResponse<List<ReservationRoomDTO>>> SearchRooms(ReservationRoomSearchCommand command, CancellationToken ct = default);

    /// <summary>Ô đếm đầu bảng Danh sách phòng.</summary>
    Task<APIResponse<ReservationRoomCountsDTO>> GetRoomCounts(ReservationRoomSearchCommand command, CancellationToken ct = default);

    /// <summary>Lược đồ giá của một phòng-đơn (chỉ đêm hiệu lực).</summary>
    Task<APIResponse<List<ReservationRoomPriceDTO>>> GetRoomPrices(int reservationRoomId, CancellationToken ct = default);

    /// <summary>Khách trong một phòng-đơn (VW-09 + VW-21).</summary>
    Task<APIResponse<ReservationRoomGuestsDTO>> GetRoomGuests(int reservationRoomId, CancellationToken ct = default);

    /// <summary>Banner khách hạng cao của đơn.</summary>
    Task<APIResponse<List<ReservationVipGuestDTO>>> GetHighlightedGuests(int reservationId, CancellationToken ct = default);

    /// <summary>Xuất danh sách phòng-đơn của một đơn (R-06-01-19/20).</summary>
    Task<APIResponse<ExportFileDto>> ExportRooms(ReservationRoomExportCommand command, CancellationToken ct = default);

    // ── F-06-02 (đọc phụ) ──
    /// <summary>Ngữ cảnh form tạo đơn.</summary>
    Task<APIResponse<ReservationFormContextDTO>> GetFormContext(CancellationToken ct = default);

    /// <summary>Ô chọn đối tác (≤ 20, đang Sử dụng).</summary>
    Task<APIResponse<List<ReservationPartnerOptionDTO>>> SearchPartners(ReservationLookupCommand command, CancellationToken ct = default);

    /// <summary>Ô chọn khách (VW-09, ≤ 20, chưa ẩn danh hoá).</summary>
    Task<APIResponse<List<ReservationCustomerOptionDTO>>> SearchCustomers(ReservationLookupCommand command, CancellationToken ct = default);

    /// <summary>Tồn theo loại phòng (VW-02).</summary>
    Task<APIResponse<List<ReservationAvailabilityDTO>>> GetAvailability(ReservationAvailabilityQuery query, CancellationToken ct = default);

    /// <summary>Giá tham khảo từng đêm (VW-08).</summary>
    Task<APIResponse<ReservationPriceQuoteDTO>> GetPriceQuote(ReservationPriceQuoteQuery query, CancellationToken ct = default);

    // ── F-06-02 / 03 / 05 (ghi) ──
    /// <summary>K01 tạo đơn theo loại phòng (TX-01).</summary>
    Task<APIResponse<ReservationSaveResultDTO>> CreateReservation(CreateReservationCommand model, CancellationToken ct = default);

    /// <summary>Danh sách phòng trống của một phòng-đơn Booked.</summary>
    Task<APIResponse<ReservationEmptyRoomsDTO>> GetEmptyRooms(int reservationRoomId, CancellationToken ct = default);

    /// <summary>K04 gán / sửa phòng (TX-02).</summary>
    Task<APIResponse<ReservationRoomSaveResultDTO>> AssignRoom(AssignRoomCommand model, CancellationToken ct = default);

    /// <summary>Kiểm trước Check-in (chỉ đọc).</summary>
    Task<APIResponse<ReservationCheckInPrecheckDTO>> GetCheckInPrecheck(int reservationRoomId, CancellationToken ct = default);

    /// <summary>K05 Check-in một phòng-đơn (TX-03).</summary>
    Task<APIResponse<ReservationRoomSaveResultDTO>> CheckIn(CheckInCommand model, CancellationToken ct = default);

    // ── F-06-09 (ghi, TX-10) ──
    /// <summary>Gán khách có sẵn.</summary>
    Task<APIResponse<ReservationGuestSaveResultDTO>> AddGuest(AddGuestCommand model, CancellationToken ct = default);

    /// <summary>Thêm khách mới qua CMD-04 rồi gán.</summary>
    Task<APIResponse<ReservationGuestSaveResultDTO>> AddNewGuest(AddNewGuestCommand model, CancellationToken ct = default);

    /// <summary>Sửa giờ vào / rời.</summary>
    Task<APIResponse<ReservationGuestSaveResultDTO>> UpdateGuestTime(UpdateGuestTimeCommand model, CancellationToken ct = default);

    /// <summary>Gỡ khách khỏi phòng (ghi giờ rời).</summary>
    Task<APIResponse<ReservationGuestSaveResultDTO>> RemoveGuest(RemoveGuestCommand model, CancellationToken ct = default);

    /// <summary>Bật / tắt Không có giấy tờ.</summary>
    Task<APIResponse<ReservationGuestSaveResultDTO>> ToggleNoIdDocument(ToggleNoIdDocumentCommand model, CancellationToken ct = default);
}
