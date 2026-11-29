using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Đơn đặt phòng (MOD-06, module #28, ĐỢT 1) — route <c>api/main/Reservation</c>. Quyền theo <c>Controller/Action</c> (A-09): Index · Detail · Export · Create (K01) · AssignRoom (K04) · CheckIn (K05) · ManageGuest (F-06-09).
/// Action tên ≠ quyền khai TƯỜNG MINH ở <c>[AuthorizePermission]</c> (R67). KHÔNG có Edit / Delete / Import / hàng loạt ở đợt 1. <c>HotelId</c> KHÔNG do client gửi (suy từ vai trò).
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
    public async Task<APIResponse<ReservationSaveResultDTO>> CreateReservation([FromBody] CreateReservationCommand value, CancellationToken ct)
        => await Service.CreateReservation(value, ct);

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
}
