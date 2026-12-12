using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ ĐƠN ĐẶT PHÒNG (MOD-06, module #28, ĐỢT 1): F-06-01 xem / tìm · F-06-02 tạo đơn (K01) · F-06-03 xếp phòng (K04) · F-06-05 Check-in (K05) · F-06-09 khách trong phòng. Một dịch vụ, một controller <c>Reservation</c>.
/// ĐỢT 2 (A-113): F-06-04 sửa đơn · F-06-06 đổi phòng (K06) · F-06-07 Check-out (K07) · F-06-08 Huỷ / NoShow MỘT phòng-đơn (K08 / K09). Đợt 3–4 (hoàn tác, hàng loạt, nhập khách) KHÔNG có ở đây.
/// </summary>
public interface IReservationService : IService<Reservation>
{
    // ── F-06-01 ──
    /// <summary>Danh sách đơn phân trang (R-06-01-3…10).</summary>
    Task<APIResponse<List<ReservationDTO>>> SearchPagedAsync(ReservationSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàng chip LỐI TẮT kèm số của danh sách đơn (decisions #94.2): cùng bộ lọc của <see cref="SearchPagedAsync"/> trừ lối tắt; «Tất cả» + 5 lối tắt theo ngày hệ thống.</summary>
    Task<APIResponse<List<StatusCountDTO<EReservationShortcut>>>> CountAsync(ReservationSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Cửa đọc cho bộ xuất Excel của lõi (cùng bộ lọc / cột với lưới, cỡ trang của bộ xuất — decisions #94.2 mục E).</summary>
    ISearchPagedService<ReservationDTO, ReservationSearchPagedCommand> ExportReader { get; }

    /// <summary>Hộp thoại đơn: đơn mới nhất theo Id, không nạp phòng-đơn (R-06-01-11/12).</summary>
    Task<APIResponse<ReservationDetailDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Số đơn tạm giữ quá hạn (R-06-01-10).</summary>
    Task<APIResponse<ReservationHoldAlertDTO>> GetOverdueHoldCount(CancellationToken ct = default);

    /// <summary>Bảng Danh sách phòng của một đơn (VW-03).</summary>
    Task<APIResponse<List<ReservationRoomDTO>>> SearchRooms(ReservationRoomSearchCommand command, CancellationToken ct = default);

    /// <summary>(A-146) Một phòng-đơn theo Id — CÙNG DTO với một dòng của <see cref="SearchRooms"/>; khách sạn khác ⇒ 403, không còn ⇒ «Dữ liệu không tồn tại».</summary>
    Task<APIResponse<ReservationRoomDTO>> GetRoom(int reservationRoomId, CancellationToken ct = default);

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

    /// <summary>Ô chọn đối tác (≤ 20); <c>ActiveOnly</c> ⇒ chỉ đang Sử dụng (A-146).</summary>
    Task<APIResponse<List<ReservationPartnerOptionDTO>>> SearchPartners(ReservationLookupCommand command, CancellationToken ct = default);

    /// <summary>(A-146) Ô chọn nhóm nguồn khách (≤ 20) của khách sạn đang làm việc; <c>ActiveOnly</c> ⇒ chỉ đang Sử dụng.</summary>
    Task<APIResponse<List<ReservationPartnerGroupOptionDTO>>> SearchPartnerGroups(ReservationLookupCommand command, CancellationToken ct = default);

    /// <summary>Ô chọn khách (VW-09, ≤ 20, chưa ẩn danh hoá).</summary>
    Task<APIResponse<List<ReservationCustomerOptionDTO>>> SearchCustomers(ReservationLookupCommand command, CancellationToken ct = default);

    /// <summary>Tồn theo loại phòng (VW-02).</summary>
    Task<APIResponse<List<ReservationAvailabilityDTO>>> GetAvailability(ReservationAvailabilityQuery query, CancellationToken ct = default);

    /// <summary>Giá tham khảo từng đêm (VW-08).</summary>
    Task<APIResponse<ReservationPriceQuoteDTO>> GetPriceQuote(ReservationPriceQuoteQuery query, CancellationToken ct = default);

    // ── F-06-02 / 03 / 05 (ghi) ──
    /// <summary>K01 tạo đơn theo loại phòng (TX-01). <c>canSetManualPrice</c> = người gọi giữ quyền <c>Reservation/SetManualPrice</c> (giá nhập tay — dev chốt 2026-12-04); false mà lệnh có giá tay ⇒ <c>MANUAL_PRICE_FORBIDDEN</c>, không ghi.</summary>
    Task<APIResponse<ReservationSaveResultDTO>> CreateReservation(CreateReservationCommand model, bool canSetManualPrice, CancellationToken ct = default);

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

    // ═══════════ ĐỢT 2 (A-113): F-06-04 / 06 / 07 / 08 ═══════════

    /// <summary>Sửa thông tin đơn (M06-F04-EDIT).</summary>
    Task<APIResponse<ReservationSaveResultDTO>> Edit(UpdateReservationCommand model, CancellationToken ct = default);

    /// <summary>Xác nhận đặt phòng của đơn tạm giữ (M06-F04-CONFIRM_HOLD).</summary>
    Task<APIResponse<ReservationSaveResultDTO>> ConfirmHold(ConfirmHoldCommand model, CancellationToken ct = default);

    /// <summary>Thêm phòng vào đơn (K03). <c>canSetManualPrice</c> = người gọi giữ quyền <c>Reservation/SetManualPrice</c>; false mà lệnh có giá tay ⇒ <c>MANUAL_PRICE_FORBIDDEN</c>, không ghi.</summary>
    Task<APIResponse<ReservationRoomSaveResultDTO>> AddRoom(AddReservationRoomCommand model, bool canSetManualPrice, CancellationToken ct = default);

    /// <summary>Cập nhật phòng-đơn (đổi ngày, số khách, ghi chú; rút ngắn cần <paramref name="canShortenStay"/> — quyền ShortenStay do controller kiểm).</summary>
    Task<APIResponse<ReservationRoomSaveResultDTO>> EditRoom(EditReservationRoomCommand model, bool canShortenStay, CancellationToken ct = default);

    /// <summary>Đổi nhóm nguồn khách của đơn (nhạy cảm).</summary>
    Task<APIResponse<ReservationSaveResultDTO>> ChangePriceGroup(ChangeReservationPriceGroupCommand model, CancellationToken ct = default);

    /// <summary>Đổi đối tác của đơn (nhạy cảm) — GỘP đổi nhóm (dev 2026-12-04): đối tác phải thuộc nhóm đã chọn; nhóm của đơn đổi cần <paramref name="canChangePriceGroup"/> (quyền ChangePriceGroup).</summary>
    Task<APIResponse<ReservationSaveResultDTO>> ChangePartner(ChangeReservationPartnerCommand model, bool canChangePriceGroup, CancellationToken ct = default);

    /// <summary>Đổi loại phòng của phòng-đơn Booked (nhạy cảm).</summary>
    Task<APIResponse<ReservationRoomSaveResultDTO>> ChangeRoomType(ChangeReservationRoomTypeCommand model, CancellationToken ct = default);

    /// <summary>Phòng đổi được cho phòng-đơn Checkin (F-06-06).</summary>
    Task<APIResponse<ReservationEmptyRoomsDTO>> GetMoveRooms(int reservationRoomId, CancellationToken ct = default);

    /// <summary>Lịch sử đổi phòng của phòng-đơn.</summary>
    Task<APIResponse<List<ReservationRoomMoveDTO>>> GetRoomMoves(int reservationRoomId, CancellationToken ct = default);

    /// <summary>Đổi phòng (K06).</summary>
    Task<APIResponse<ReservationRoomSaveResultDTO>> ChangeRoom(ChangeRoomCommand model, CancellationToken ct = default);

    /// <summary>Dữ liệu hộp Check-out (F-06-07).</summary>
    Task<APIResponse<ReservationCheckOutPrecheckDTO>> GetCheckOutPrecheck(int reservationRoomId, CancellationToken ct = default);

    /// <summary>Check-out (K07); <paramref name="canShortenStay"/> do controller kiểm quyền ShortenStay. Mã EditActualCheckOut BỎ theo dev 2026-12-04 (decisions #102 mục 6) — giờ trả thực tế sửa tuỳ ý trong giới hạn.</summary>
    Task<APIResponse<ReservationRoomSaveResultDTO>> CheckOut(CheckOutCommand model, bool canShortenStay, CancellationToken ct = default);

    /// <summary>Dữ liệu hộp Huỷ / NoShow (F-06-08).</summary>
    Task<APIResponse<ReservationCancelPrecheckDTO>> GetCancelPrecheck(int reservationRoomId, CancellationToken ct = default);

    /// <summary>Huỷ một phòng-đơn (K08); <paramref name="canCancelHoldAny"/> do controller kiểm quyền CancelHoldAny.</summary>
    Task<APIResponse<ReservationRoomSaveResultDTO>> Cancel(CancelReservationRoomCommand model, bool canCancelHoldAny, CancellationToken ct = default);

    /// <summary>Đánh dấu khách không đến một phòng-đơn (K09).</summary>
    Task<APIResponse<ReservationRoomSaveResultDTO>> NoShow(CancelReservationRoomCommand model, CancellationToken ct = default);

    /// <summary>Ghi phí huỷ qua Folio (M06-F08-CHARGE_CANCEL_FEE).</summary>
    Task<APIResponse<FolioPostResultDTO>> ChargeCancelFee(ChargeCancelFeeCommand model, CancellationToken ct = default);

    /// <summary>Số tiền sẽ vào bill khi ghi phí huỷ này (thuế / phí của dịch vụ gán <c>CANCEL_FEE</c>). Chỉ đọc.</summary>
    Task<decimal> QuoteCancelFee(decimal fee, CancellationToken ct = default);

    /// <summary>Dữ liệu hộp hoàn tác một phòng-đơn (ĐỢT 3, A-127; F-06-10 / 14 / 15) — chỉ đọc.</summary>
    Task<APIResponse<ReservationUndoPrecheckDTO>> GetUndoPrecheck(int reservationRoomId, CancellationToken ct = default);

    /// <summary>Hoàn tác Check-in (K10, F-06-10).</summary>
    Task<APIResponse<ReservationRoomSaveResultDTO>> UndoCheckIn(UndoReservationRoomCommand model, CancellationToken ct = default);

    /// <summary>Hoàn tác Check-out (K11, F-06-14).</summary>
    Task<APIResponse<ReservationRoomSaveResultDTO>> UndoCheckOut(UndoReservationRoomCommand model, CancellationToken ct = default);

    /// <summary>Hoàn tác Huỷ hoặc NoShow (K12, F-06-15).</summary>
    Task<APIResponse<ReservationRoomSaveResultDTO>> UndoCancel(UndoReservationRoomCommand model, CancellationToken ct = default);

    // ── Hộp chi tiết đơn thiết kế lại 2026-12-03 (dev chốt UI-06-01-10…15) ──

    /// <summary>B1 — lưới giá phòng-đơn × đêm của MỘT trang (cùng lọc / phân trang SearchRooms), cờ từng đêm, tổng dòng / theo đêm; MỘT lần gọi (Detail).</summary>
    Task<APIResponse<ReservationPriceGridDTO>> GetPriceGrid(ReservationRoomSearchCommand command, CancellationToken ct = default);

    /// <summary>B2 — xem trước sửa giá theo đêm (EditRoomPrice): đêm sẽ đổi + chênh lệch, đêm bị loại, đêm thiếu bảng giá; không khoá, không ghi.</summary>
    Task<APIResponse<ReservationRoomPricesResultDTO>> PreviewRoomPrices(EditRoomPricesCommand model, CancellationToken ct = default);

    /// <summary>B2 — lưu sửa giá theo đêm (EditRoomPrice; R-06-04-17 ĐỔI 2026-12-03): một lý do, nhật ký từng đêm, RequestId, Expected* (A-146).</summary>
    Task<APIResponse<ReservationRoomPricesResultDTO>> EditRoomPrices(EditRoomPricesCommand model, CancellationToken ct = default);

    // ── Hộp vệ tinh nhóm B (dev chốt 2026-12-03, ui-review-ve-tinh-B.md mục 6.4) — CHỈ ĐỌC ──

    /// <summary>Xem trước đổi nhóm đối tác / đổi đối tác / đổi loại phòng (GAP-3 / GAP-4): điều kiện chặn, đêm tính lại / giữ, giá cũ → mới, thiếu giá, bỏ xếp; cùng hàm lập kế hoạch với lệnh ghi; không khoá, không ghi.</summary>
    Task<APIResponse<ReservationChangePreviewDTO>> PreviewChange(ReservationChangePreviewQuery query, CancellationToken ct = default);

    /// <summary>Ô «Chọn khách có sẵn» trong phòng (R-06-09-5, GAP-1b): như SearchCustomers + số giấy tờ đầy đủ, loại, quốc tịch, nhãn ghép — quyền ManageGuest.</summary>
    Task<APIResponse<List<ReservationGuestCustomerOptionDTO>>> SearchGuestCustomers(ReservationLookupCommand command, CancellationToken ct = default);
}
