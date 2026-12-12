using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PTCore.Application;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Đơn đặt phòng (MOD-06, module #28, ĐỢT 1) — route <c>api/main/Reservation</c>. Quyền theo <c>Controller/Action</c> (A-09): Index · Detail · Export · Create (K01) · AssignRoom (K04) · CheckIn (K05) · ManageGuest (F-06-09).
/// ĐỢT 2 (A-113): Edit · AddRoom (K03) · EditRoom · ChangePriceGroup · ChangePartner · ChangeRoomType · ChangeRoom (K06) · CheckOut (K07) · Cancel (K08) · NoShow (K09) · ChargeCancelFee; mã gắn tham số ShortenStay · EditActualCheckOut · CancelHoldAny kiểm bằng <c>PermissionFilter.Holds</c>.
/// ĐỢT 4 (A-137): BatchPreview · BatchRun (kèm BatchResume kế thừa) · BatchRetry · BatchLog · SuggestRooms · ImportGuestsPreview · ImportGuestsApply — mỗi dòng lô còn kiểm quyền của lệnh đơn lẻ gốc.
/// Action tên ≠ quyền khai TƯỜNG MINH ở <c>[AuthorizePermission]</c> (R67). KHÔNG có Delete. <c>HotelId</c> KHÔNG do client gửi (suy từ vai trò).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class ReservationController : BaseController<Reservation, IReservationService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ đơn đặt phòng.</param>
    public ReservationController(IReservationService service) : base(service)
    {
    }

    // ── F-06-01 Xem và tìm đơn ──────────────────────────────────────────
    [AuthorizePermission("Index")]
    [HttpGet("SearchPaged")]
    public async Task<APIResponse<List<ReservationDTO>>> SearchPaged([FromQuery] ReservationSearchPagedCommand model, CancellationToken ct)
        => await Service.SearchPagedAsync(model, ct);

    /// <summary>Hàng chip LỐI TẮT của danh sách đơn (decisions #94.2): số đơn theo Đến hôm nay · Đi hôm nay · Đang ở · Tạm giữ quá hạn · Còn nợ · Chưa xếp hôm nay với CÙNG bộ lọc của SearchPaged — quyền như SearchPaged.</summary>
    /// <param name="model">Lệnh tìm (cùng khoá với SearchPaged; <c>Shortcut</c> / trang / sắp bị bỏ qua).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chip «Tất cả» rồi sáu lối tắt.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("Count")]
    public async Task<APIResponse<List<StatusCountDTO<EReservationShortcut>>>> Count([FromQuery] ReservationSearchPagedCommand model, CancellationToken ct)
        => await Service.CountAsync(model, ct);

    /// <summary>Xuất Excel DANH SÁCH đơn theo bộ lọc hiện tại (decisions #94.2 mục E, chuẩn xuất R83 của lõi: <c>Export/ReservationList/export.json</c>, một dòng nhật ký thao tác, quyền Export; KHÔNG số giấy tờ,
    /// điện thoại, email). Chỉ chế độ «theo bộ lọc» — danh sách không chọn dòng (UI-06-01-6) ⇒ <c>selectedIds</c> bị từ chối.</summary>
    /// <param name="request">Thân xuất chuẩn (<c>search</c> = tham số lưới).</param>
    /// <param name="exportService">Bộ xuất của lõi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp .xlsx hoặc lỗi.</returns>
    [AuthorizePermission("Export")]
    [HttpPost("Export")]
    public async Task<IActionResult> Export([FromBody] ExportRequest<ReservationSearchPagedCommand> request, [FromServices] IExportService exportService, CancellationToken ct = default)
    {
        if (request?.SelectedIds is { Count: > 0 })
            return BadRequest(APIResponseWith<ExportFileDto>.WithMessage(false, "Danh sách đơn chỉ xuất theo bộ lọc hiện tại"));
        return ExportResultHelper.ToFileOrBadRequest(
            await exportService.ExportAsync<Reservation, ReservationDTO, ReservationSearchPagedCommand>(request!, Service.ExportReader, module: "ReservationList", action: "export", ct: ct));
    }

    [AuthorizePermission("Detail")]
    [HttpGet("GetById/{id}")]
    public async Task<APIResponse<ReservationDetailDTO>> GetById(int id, CancellationToken ct)
        => await Service.GetById(id, ct);

    [AuthorizePermission("Index")]
    [HttpGet("GetOverdueHoldCount")]
    public async Task<APIResponse<ReservationHoldAlertDTO>> GetOverdueHoldCount(CancellationToken ct)
        => await Service.GetOverdueHoldCount(ct);

    [AuthorizePermission("Detail")]
    [HttpGet("SearchRooms")]
    public async Task<APIResponse<List<ReservationRoomDTO>>> SearchRooms([FromQuery] ReservationRoomSearchCommand model, CancellationToken ct)
        => await Service.SearchRooms(model, ct);

    /// <summary>(A-146) Một phòng-đơn theo Id — cùng DTO một dòng của SearchRooms (hộp con đọc theo Id); quyền như SearchRooms.</summary>
    [AuthorizePermission("Detail")]
    [HttpGet("GetRoom/{reservationRoomId}")]
    public async Task<APIResponse<ReservationRoomDTO>> GetRoom(int reservationRoomId, CancellationToken ct)
        => await Service.GetRoom(reservationRoomId, ct);

    [AuthorizePermission("Detail")]
    [HttpGet("GetRoomCounts")]
    public async Task<APIResponse<ReservationRoomCountsDTO>> GetRoomCounts([FromQuery] ReservationRoomSearchCommand model, CancellationToken ct)
        => await Service.GetRoomCounts(model, ct);

    [AuthorizePermission("Detail")]
    [HttpGet("GetRoomPrices/{reservationRoomId}")]
    public async Task<APIResponse<List<ReservationRoomPriceDTO>>> GetRoomPrices(int reservationRoomId, CancellationToken ct)
        => await Service.GetRoomPrices(reservationRoomId, ct);

    [AuthorizePermission("Detail")]
    [HttpGet("GetRoomGuests/{reservationRoomId}")]
    public async Task<APIResponse<ReservationRoomGuestsDTO>> GetRoomGuests(int reservationRoomId, CancellationToken ct)
        => await Service.GetRoomGuests(reservationRoomId, ct);

    [AuthorizePermission("Detail")]
    [HttpGet("GetHighlightedGuests/{reservationId}")]
    public async Task<APIResponse<List<ReservationVipGuestDTO>>> GetHighlightedGuests(int reservationId, CancellationToken ct)
        => await Service.GetHighlightedGuests(reservationId, ct);

    [AuthorizePermission("Export")]
    [HttpPost("ExportRooms")]
    public async Task<IActionResult> ExportRooms([FromBody] ReservationRoomExportCommand model, CancellationToken ct)
    {
        var result = await Service.ExportRooms(model, ct);
        return result.Status && result.Data is { } file
            ? File(file.Content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.FileName)
            : Ok(result);
    }

    // ── F-06-02 Tạo đơn ─────────────────────────────────────────────────
    [AuthorizePermission("Index")]
    [HttpGet("GetFormContext")]
    public async Task<APIResponse<ReservationFormContextDTO>> GetFormContext(CancellationToken ct)
        => await Service.GetFormContext(ct);

    [AuthorizePermission("Index")]
    [HttpGet("SearchPartners")]
    public async Task<APIResponse<List<ReservationPartnerOptionDTO>>> SearchPartners([FromQuery] ReservationLookupCommand model, CancellationToken ct)
        => await Service.SearchPartners(model, ct);

    /// <summary>(A-146) Ô chọn nhóm nguồn khách của khách sạn đang làm việc (≤ 20, <c>activeOnly</c>); quyền như SearchPartners.</summary>
    [AuthorizePermission("Index")]
    [HttpGet("SearchPartnerGroups")]
    public async Task<APIResponse<List<ReservationPartnerGroupOptionDTO>>> SearchPartnerGroups([FromQuery] ReservationLookupCommand model, CancellationToken ct)
        => await Service.SearchPartnerGroups(model, ct);

    [AuthorizePermission("Index")]
    [HttpGet("SearchCustomers")]
    public async Task<APIResponse<List<ReservationCustomerOptionDTO>>> SearchCustomers([FromQuery] ReservationLookupCommand model, CancellationToken ct)
        => await Service.SearchCustomers(model, ct);

    [AuthorizePermission("Index")]
    [HttpGet("GetAvailability")]
    public async Task<APIResponse<List<ReservationAvailabilityDTO>>> GetAvailability([FromQuery] ReservationAvailabilityQuery model, CancellationToken ct)
        => await Service.GetAvailability(model, ct);

    [AuthorizePermission("Index")]
    [HttpGet("GetPriceQuote")]
    public async Task<APIResponse<ReservationPriceQuoteDTO>> GetPriceQuote([FromQuery] ReservationPriceQuoteQuery model, CancellationToken ct)
        => await Service.GetPriceQuote(model, ct);

    /// <summary>K01 tạo đơn theo loại phòng — quyền RIÊNG <c>Create</c> (tên action chuẩn <c>Create</c> bị bảng R67 ép về <c>Edit</c> nên đặt tên <c>CreateReservation</c>).</summary>
    [AuthorizePermission("Create")]
    [HttpPost("CreateReservation")]
    public async Task<APIResponse<ReservationSaveResultDTO>> CreateReservation([FromBody] CreateReservationCommand value, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await Service.CreateReservation(value, PermissionFilter.Holds(HttpContext, users, "Reservation", "SetManualPrice"), ct);   // giá tay: quyền RIÊNG kiểm ở máy chủ (sso-122)

    // ── F-06-03 Xếp phòng ───────────────────────────────────────────────
    [AuthorizePermission("Detail")]
    [HttpGet("GetEmptyRooms/{reservationRoomId}")]
    public async Task<APIResponse<ReservationEmptyRoomsDTO>> GetEmptyRooms(int reservationRoomId, CancellationToken ct)
        => await Service.GetEmptyRooms(reservationRoomId, ct);

    [AuthorizePermission("AssignRoom")]
    [HttpPost("AssignRoom")]
    public async Task<APIResponse<ReservationRoomSaveResultDTO>> AssignRoom([FromBody] AssignRoomCommand value, CancellationToken ct)
        => await Service.AssignRoom(value, ct);

    // ── F-06-05 Check-in ────────────────────────────────────────────────
    [AuthorizePermission("Detail")]
    [HttpGet("GetCheckInPrecheck/{reservationRoomId}")]
    public async Task<APIResponse<ReservationCheckInPrecheckDTO>> GetCheckInPrecheck(int reservationRoomId, CancellationToken ct)
        => await Service.GetCheckInPrecheck(reservationRoomId, ct);

    [AuthorizePermission("CheckIn")]
    [HttpPost("CheckIn")]
    public async Task<APIResponse<ReservationRoomSaveResultDTO>> CheckIn([FromBody] CheckInCommand value, CancellationToken ct)
        => await Service.CheckIn(value, ct);

    // ── F-06-09 Khách trong phòng (MỘT quyền ManageGuest) ───────────────
    [AuthorizePermission("ManageGuest")]
    [HttpPost("AddGuest")]
    public async Task<APIResponse<ReservationGuestSaveResultDTO>> AddGuest([FromBody] AddGuestCommand value, CancellationToken ct)
        => await Service.AddGuest(value, ct);

    [AuthorizePermission("ManageGuest")]
    [HttpPost("AddNewGuest")]
    public async Task<APIResponse<ReservationGuestSaveResultDTO>> AddNewGuest([FromBody] AddNewGuestCommand value, CancellationToken ct)
        => await Service.AddNewGuest(value, ct);

    [AuthorizePermission("ManageGuest")]
    [HttpPost("UpdateGuestTime")]
    public async Task<APIResponse<ReservationGuestSaveResultDTO>> UpdateGuestTime([FromBody] UpdateGuestTimeCommand value, CancellationToken ct)
        => await Service.UpdateGuestTime(value, ct);

    [AuthorizePermission("ManageGuest")]
    [HttpPost("RemoveGuest")]
    public async Task<APIResponse<ReservationGuestSaveResultDTO>> RemoveGuest([FromBody] RemoveGuestCommand value, CancellationToken ct)
        => await Service.RemoveGuest(value, ct);

    [AuthorizePermission("ManageGuest")]
    [HttpPost("ToggleNoIdDocument")]
    public async Task<APIResponse<ReservationGuestSaveResultDTO>> ToggleNoIdDocument([FromBody] ToggleNoIdDocumentCommand value, CancellationToken ct)
        => await Service.ToggleNoIdDocument(value, ct);

    // ═══════════ ĐỢT 2 (A-113) ═══════════
    // Mã nhạy cảm GẮN THAM SỐ (ShortenStay · CancelHoldAny; EditActualCheckOut bỏ theo dev 2026-12-04) kiểm thêm bằng PermissionFilter.Holds của lõi (cùng nguồn băm với bộ lọc) rồi truyền cờ cho dịch vụ — decisions #33.

    // ── F-06-04 Sửa đơn ─────────────────────────────────────────────────
    [AuthorizePermission("Edit")]
    [HttpPost("Edit")]
    public async Task<APIResponse<ReservationSaveResultDTO>> Edit([FromBody] UpdateReservationCommand value, CancellationToken ct)
        => await Service.Edit(value, ct);

    [AuthorizePermission("Edit")]
    [HttpPost("ConfirmHold")]
    public async Task<APIResponse<ReservationSaveResultDTO>> ConfirmHold([FromBody] ConfirmHoldCommand value, CancellationToken ct)
        => await Service.ConfirmHold(value, ct);

    [AuthorizePermission("AddRoom")]
    [HttpPost("AddRoom")]
    public async Task<APIResponse<ReservationRoomSaveResultDTO>> AddRoom([FromBody] AddReservationRoomCommand value, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await Service.AddRoom(value, PermissionFilter.Holds(HttpContext, users, "Reservation", "SetManualPrice"), ct);

    [AuthorizePermission("EditRoom")]
    [HttpPost("EditRoom")]
    public async Task<APIResponse<ReservationRoomSaveResultDTO>> EditRoom([FromBody] EditReservationRoomCommand value, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await Service.EditRoom(value, PermissionFilter.Holds(HttpContext, users, "Reservation", "ShortenStay"), ct);

    [AuthorizePermission("ChangePriceGroup")]
    [HttpPost("ChangePriceGroup")]
    public async Task<APIResponse<ReservationSaveResultDTO>> ChangePriceGroup([FromBody] ChangeReservationPriceGroupCommand value, CancellationToken ct)
        => await Service.ChangePriceGroup(value, ct);

    [AuthorizePermission("ChangePartner")]
    [HttpPost("ChangePartner")]
    public async Task<APIResponse<ReservationSaveResultDTO>> ChangePartner([FromBody] ChangeReservationPartnerCommand value, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await Service.ChangePartner(value, PermissionFilter.Holds(HttpContext, users, "Reservation", "ChangePriceGroup"), ct);   // dev 2026-12-04: hộp gộp — đổi nhóm cần thêm ChangePriceGroup

    [AuthorizePermission("ChangeRoomType")]
    [HttpPost("ChangeRoomType")]
    public async Task<APIResponse<ReservationRoomSaveResultDTO>> ChangeRoomType([FromBody] ChangeReservationRoomTypeCommand value, CancellationToken ct)
        => await Service.ChangeRoomType(value, ct);

    // ── F-06-06 Đổi phòng ───────────────────────────────────────────────
    [AuthorizePermission("Detail")]
    [HttpGet("GetMoveRooms/{reservationRoomId}")]
    public async Task<APIResponse<ReservationEmptyRoomsDTO>> GetMoveRooms(int reservationRoomId, CancellationToken ct)
        => await Service.GetMoveRooms(reservationRoomId, ct);

    [AuthorizePermission("Detail")]
    [HttpGet("GetRoomMoves/{reservationRoomId}")]
    public async Task<APIResponse<List<ReservationRoomMoveDTO>>> GetRoomMoves(int reservationRoomId, CancellationToken ct)
        => await Service.GetRoomMoves(reservationRoomId, ct);

    [AuthorizePermission("ChangeRoom")]
    [HttpPost("ChangeRoom")]
    public async Task<APIResponse<ReservationRoomSaveResultDTO>> ChangeRoom([FromBody] ChangeRoomCommand value, CancellationToken ct)
        => await Service.ChangeRoom(value, ct);

    // ── F-06-07 Check-out ───────────────────────────────────────────────
    [AuthorizePermission("Detail")]
    [HttpGet("GetCheckOutPrecheck/{reservationRoomId}")]
    public async Task<APIResponse<ReservationCheckOutPrecheckDTO>> GetCheckOutPrecheck(int reservationRoomId, CancellationToken ct)
        => await Service.GetCheckOutPrecheck(reservationRoomId, ct);

    [AuthorizePermission("CheckOut")]
    [HttpPost("CheckOut")]
    public async Task<APIResponse<ReservationRoomSaveResultDTO>> CheckOut([FromBody] CheckOutCommand value, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await Service.CheckOut(value, PermissionFilter.Holds(HttpContext, users, "Reservation", "ShortenStay"), ct);   // EditActualCheckOut BỎ theo dev 2026-12-04 (#102 mục 6)

    // ── F-06-08 Huỷ / NoShow MỘT phòng-đơn + phí huỷ qua Folio ─────────
    [AuthorizePermission("Detail")]
    [HttpGet("GetCancelPrecheck/{reservationRoomId}")]
    public async Task<APIResponse<ReservationCancelPrecheckDTO>> GetCancelPrecheck(int reservationRoomId, CancellationToken ct)
        => await Service.GetCancelPrecheck(reservationRoomId, ct);

    [AuthorizePermission("Cancel")]
    [HttpPost("Cancel")]
    public async Task<APIResponse<ReservationRoomSaveResultDTO>> Cancel([FromBody] CancelReservationRoomCommand value, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await Service.Cancel(value, PermissionFilter.Holds(HttpContext, users, "Reservation", "CancelHoldAny"), ct);

    [AuthorizePermission("NoShow")]
    [HttpPost("NoShow")]
    public async Task<APIResponse<ReservationRoomSaveResultDTO>> NoShow([FromBody] CancelReservationRoomCommand value, CancellationToken ct)
        => await Service.NoShow(value, ct);

    [AuthorizePermission("ChargeCancelFee")]
    [HttpPost("ChargeCancelFee")]
    public async Task<APIResponse<FolioPostResultDTO>> ChargeCancelFee([FromBody] ChargeCancelFeeCommand value, CancellationToken ct)
        => await Service.ChargeCancelFee(value, ct);

    // ── ĐỢT 3 (A-127) F-06-10 / F-06-14 / F-06-15 Hoàn tác MỘT phòng-đơn (tệp luồng §3 K10–K12) ──
    [AuthorizePermission("Detail")]
    [HttpGet("GetUndoPrecheck/{reservationRoomId}")]
    public async Task<APIResponse<ReservationUndoPrecheckDTO>> GetUndoPrecheck(int reservationRoomId, CancellationToken ct)
        => await Service.GetUndoPrecheck(reservationRoomId, ct);

    [AuthorizePermission("UndoCheckIn")]
    [HttpPost("UndoCheckIn")]
    public async Task<APIResponse<ReservationRoomSaveResultDTO>> UndoCheckIn([FromBody] UndoReservationRoomCommand value, CancellationToken ct)
        => await Service.UndoCheckIn(value, ct);

    [AuthorizePermission("UndoCheckOut")]
    [HttpPost("UndoCheckOut")]
    public async Task<APIResponse<ReservationRoomSaveResultDTO>> UndoCheckOut([FromBody] UndoReservationRoomCommand value, CancellationToken ct)
        => await Service.UndoCheckOut(value, ct);

    [AuthorizePermission("UndoCancel")]
    [HttpPost("UndoCancel")]
    public async Task<APIResponse<ReservationRoomSaveResultDTO>> UndoCancel([FromBody] UndoReservationRoomCommand value, CancellationToken ct)
        => await Service.UndoCancel(value, ct);

    // ── ĐỢT 4 (A-137) F-06-11 thao tác hàng loạt · F-06-12 xếp phòng tự động · F-06-13 nhập danh sách khách ──
    // Mỗi dòng của lô còn phải được phép theo quyền của LỆNH ĐƠN LẺ gốc (R-06-11-6): controller đọc các quyền đó bằng PermissionFilter.Holds rồi chuyển cho dịch vụ.
    [AuthorizePermission("BatchPreview")]
    [HttpPost("BatchPreview")]
    public async Task<APIResponse<ReservationBatchPreviewDTO>> BatchPreview([FromBody] ReservationBatchPreviewCommand value, [FromServices] IReservationBatchService batch, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await batch.Preview(value, BatchPermissions(users), ct);

    [AuthorizePermission("BatchRun")]
    [HttpPost("BatchRun")]
    public async Task<APIResponse<ReservationBatchResultDTO>> BatchRun([FromBody] ReservationBatchRunCommand value, [FromServices] IReservationBatchService batch, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await batch.Run(value, BatchPermissions(users), ct);

    [AuthorizePermission("BatchRetry")]
    [HttpPost("BatchRetry")]
    public async Task<APIResponse<ReservationBatchResultDTO>> BatchRetry([FromBody] ReservationBatchRetryCommand value, [FromServices] IReservationBatchService batch, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await batch.Retry(value, BatchPermissions(users), ct);

    /// <summary>Tiếp tục lô Dừng do ERR-DAY — kế thừa quyền Chạy lô (M06-F11-RESUME inherit_from M06-F11-RUN, CR-13): KHÔNG có quyền riêng.</summary>
    [AuthorizePermission("BatchRun")]
    [HttpPost("BatchResume")]
    public async Task<APIResponse<ReservationBatchResultDTO>> BatchResume([FromBody] ReservationBatchResumeCommand value, [FromServices] IReservationBatchService batch, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await batch.Resume(value, BatchPermissions(users), ct);

    [AuthorizePermission("BatchLog")]
    [HttpGet("BatchLog")]
    public async Task<APIResponse<List<ReservationBatchDTO>>> BatchLog([FromQuery] ReservationBatchLogCommand model, [FromServices] IReservationBatchService batch, CancellationToken ct)
        => await batch.SearchBatches(model, ct);

    [AuthorizePermission("BatchLog")]
    [HttpGet("GetBatch/{batchId}")]
    public async Task<APIResponse<ReservationBatchResultDTO>> GetBatch(int batchId, [FromServices] IReservationBatchService batch, CancellationToken ct)
        => await batch.GetBatch(batchId, ct);

    [AuthorizePermission("SuggestRooms")]
    [HttpGet("SuggestRooms/{reservationId}")]
    public async Task<APIResponse<ReservationRoomSuggestionDTO>> SuggestRooms(int reservationId, [FromServices] IReservationBatchService batch, CancellationToken ct)
        => await batch.SuggestRooms(reservationId, ct);

    [AuthorizePermission("ImportGuestsPreview")]
    [HttpGet("ImportGuestsTemplate")]
    public IActionResult ImportGuestsTemplate()
        => File(ReservationGuestImportReader.CsvTemplate(), "text/csv", "mau-nhap-danh-sach-khach.csv");

    [AuthorizePermission("ImportGuestsPreview")]
    [HttpPost("ImportGuestsUpload/{reservationId}")]
    [RequestSizeLimit(ReservationBatchRules.ImportMaxBytes + 64 * 1024)]
    public async Task<APIResponse<ReservationGuestImportPreviewDTO>> ImportGuestsUpload(int reservationId, IFormFile? file, [FromServices] IReservationBatchService batch, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return APIResponseWith<ReservationGuestImportPreviewDTO>.WithMessage(false, string.Format(System.Globalization.CultureInfo.InvariantCulture, ReservationBatchRules.MsgFileInvalid, "chưa chọn file"));
        if (file.Length > ReservationBatchRules.ImportMaxBytes)
            return APIResponseWith<ReservationGuestImportPreviewDTO>.WithMessage(false, string.Format(System.Globalization.CultureInfo.InvariantCulture, ReservationBatchRules.MsgFileInvalid, "quá 2 MB"));
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        return await batch.UploadGuestImport(reservationId, file.FileName, buffer.ToArray(), ct);
    }

    [AuthorizePermission("ImportGuestsPreview")]
    [HttpPost("ImportGuestsPreview")]
    public async Task<APIResponse<ReservationGuestImportPreviewDTO>> ImportGuestsPreview([FromBody] ReservationGuestImportPreviewCommand value, [FromServices] IReservationBatchService batch, CancellationToken ct)
        => await batch.PreviewGuestImport(value, ct);

    [AuthorizePermission("ImportGuestsApply")]
    [HttpPost("ImportGuestsApply")]
    public async Task<APIResponse<ReservationBatchResultDTO>> ImportGuestsApply([FromBody] ReservationGuestImportApplyCommand value, [FromServices] IReservationBatchService batch, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await batch.ApplyGuestImport(value, BatchPermissions(users), ct);

    /// <summary>Quyền của các lệnh đơn lẻ gốc + mã gắn tham số mà người gọi đang có (kiểm ở máy chủ — R-06-11-6, decisions #33).</summary>
    // ── Hộp CHI TIẾT ĐƠN thiết kế lại 2026-12-03 (dev chốt UI-06-01-10…15; ui-design-detail mục 4: B1–B5) ──
    // Đọc theo quyền Detail (UI-06-01-13: tiền + Thanh toán KHÔNG cần quyền Folio). Sửa giá theo đêm: quyền RIÊNG EditRoomPrice (M06-F04-EDIT_ROOM_PRICE, nhạy cảm — sso-121), Xem trước cùng quyền.

    /// <summary>B1 — lưới giá phòng-đơn × đêm của một trang (cùng lọc / phân trang SearchRooms). Trả về: lưới. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="model">Truy vấn phòng-đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Lưới giá.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetPriceGrid")]
    public async Task<APIResponse<ReservationPriceGridDTO>> GetPriceGrid([FromQuery] ReservationRoomSearchCommand model, CancellationToken ct)
        => await Service.GetPriceGrid(model, ct);

    /// <summary>B2 — xem trước sửa giá theo đêm (không ghi). Trả về: đêm sẽ đổi / bị loại / thiếu bảng giá. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="value">Lệnh sửa giá (RequestId / Reason bỏ qua).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả xem trước.</returns>
    [AuthorizePermission("EditRoomPrice")]
    [HttpPost("PreviewRoomPrices")]
    public async Task<APIResponse<ReservationRoomPricesResultDTO>> PreviewRoomPrices([FromBody] EditRoomPricesCommand value, CancellationToken ct)
        => await Service.PreviewRoomPrices(value, ct);

    /// <summary>B2 — lưu sửa giá theo đêm (R-06-04-17 ĐỔI 2026-12-03). Trả về: các đêm đã đổi hoặc từ chối kèm danh sách. Tác dụng phụ: ghi giá, phòng-đơn, nhật ký, CommandRequest.</summary>
    /// <param name="value">Lệnh sửa giá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả lưu.</returns>
    [AuthorizePermission("EditRoomPrice")]
    [HttpPost("EditRoomPrices")]
    public async Task<APIResponse<ReservationRoomPricesResultDTO>> EditRoomPrices([FromBody] EditRoomPricesCommand value, CancellationToken ct)
        => await Service.EditRoomPrices(value, ct);

    /// <summary>B3 — ô «Tiền của đơn» (VW-06 / VW-05; không dựng thẻ Folio). Trả về: số tiền. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="detail">Dịch vụ đọc hộp chi tiết.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số tiền của đơn.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetMoneySummary/{reservationId}")]
    public async Task<APIResponse<ReservationMoneySummaryDTO>> GetMoneySummary(int reservationId, [FromServices] IReservationDetailService detail, CancellationToken ct)
        => await detail.GetMoneySummary(reservationId, ct);

    /// <summary>B4 — tab «Giao dịch» CHỈ XEM (mọi giao dịch của mọi Folio của đơn). Trả về: danh sách Folio + giao dịch. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="detail">Dịch vụ đọc hộp chi tiết.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Folio và giao dịch của đơn.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetTransactions/{reservationId}")]
    public async Task<APIResponse<ReservationTransactionListDTO>> GetTransactions(int reservationId, [FromServices] IReservationDetailService detail, CancellationToken ct)
        => await detail.GetTransactions(reservationId, ct);

    /// <summary>B5 — tab Lịch sử gộp (adm.Log của đơn cần ActivityLogs/Index; lô cần BatchLog — kiểm bằng PermissionFilter.Holds). Trả về: một lượt dòng thời gian. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="model">Truy vấn.</param>
    /// <param name="detail">Dịch vụ đọc hộp chi tiết.</param>
    /// <param name="users">Bộ đọc quyền người dùng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng thời gian.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("GetHistory")]
    public async Task<APIResponse<ReservationHistoryPageDTO>> GetHistory([FromQuery] ReservationHistoryQuery model, [FromServices] IReservationDetailService detail, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await detail.GetHistory(model, PermissionFilter.Holds(HttpContext, users, "ActivityLogs", "Index"), PermissionFilter.Holds(HttpContext, users, "Reservation", "BatchLog"), ct);

    /// <summary>Hộp vệ tinh nhóm B — xem trước đổi nhóm đối tác / đối tác / loại phòng (GAP-3 / GAP-4, dev 2026-12-03). Trả về: điều kiện chặn + ảnh hưởng giá. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="model">Truy vấn xem trước.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả xem trước.</returns>
    [AuthorizePermission("Detail")]
    [HttpGet("PreviewChange")]
    public async Task<APIResponse<ReservationChangePreviewDTO>> PreviewChange([FromQuery] ReservationChangePreviewQuery model, CancellationToken ct)
        => await Service.PreviewChange(model, ct);

    /// <summary>Ô «Chọn khách có sẵn» trong phòng (R-06-09-5, GAP-1b): kèm số giấy tờ đầy đủ — quyền ManageGuest (D90). Trả về: tối đa 20 khách. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách khách.</returns>
    [AuthorizePermission("ManageGuest")]
    [HttpGet("SearchGuestCustomers")]
    public async Task<APIResponse<List<ReservationGuestCustomerOptionDTO>>> SearchGuestCustomers([FromQuery] ReservationLookupCommand model, CancellationToken ct)
        => await Service.SearchGuestCustomers(model, ct);

    /// <summary>Như <see cref="SearchGuestCustomers"/> nhưng từ khoá đi trong THÂN yêu cầu: số giấy tờ không nằm trên URL (log IIS / proxy ghi cả chuỗi truy vấn). Gợi ý hồ sơ của hộp «Khách mới» dùng đường này. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="model">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách khách.</returns>
    [AuthorizePermission("ManageGuest")]
    [HttpPost("SearchGuestCustomers")]
    public async Task<APIResponse<List<ReservationGuestCustomerOptionDTO>>> SearchGuestCustomersByBody([FromBody] ReservationLookupCommand model, CancellationToken ct)
        => await Service.SearchGuestCustomers(model, ct);

    private ReservationBatchPermissions BatchPermissions(IAuthorizedUserResolver users)
        => new(ReservationBatchPermissions.Names.Where(name => PermissionFilter.Holds(HttpContext, users, "Reservation", name)).ToHashSet(StringComparer.OrdinalIgnoreCase));
}
