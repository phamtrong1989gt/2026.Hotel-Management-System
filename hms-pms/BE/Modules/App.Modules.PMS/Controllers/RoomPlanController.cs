using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// API Sơ đồ phòng (MOD-05 · F-05-01 Lịch phòng, F-05-02 Bảng phòng theo tầng, F-05-04 Tạo đơn kéo thả — module #29, A-119) — route <c>api/main/RoomPlan</c>. Quyền theo <c>Controller/Action</c> ở SSO (A-09):
/// mọi đọc ⇒ <c>Index</c>; hộp tạo đơn (ngữ cảnh, đối tác, kiểm ô, lưu — thao tác con của K02, A-18) ⇒ quyền RIÊNG <c>CreateReservation</c> (tệp luồng §3). KHÔNG Thêm / Sửa / Xoá / Xuất / Nhập (A-119 mục 5).
/// <c>HotelId</c> KHÔNG do client gửi (suy từ vai trò — A-83).
/// </summary>
[Route("api/main/[controller]")]
[ApiController]
public class RoomPlanController : BaseController<Room, IRoomPlanService>
{
    /// <summary>Hàm làm gì: khởi tạo controller. Tham số: <paramref name="service"/> — dịch vụ Sơ đồ phòng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="service">Dịch vụ Sơ đồ phòng.</param>
    public RoomPlanController(IRoomPlanService service) : base(service)
    {
    }

    // ──────────────────────────────────────────
    // ── READ (Index) — F-05-01 / F-05-02
    // ──────────────────────────────────────────

    /// <summary>Ngày hệ thống + khoảng xem + bộ lọc Loại phòng / Khu vực / Tầng.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetContext")]
    public async Task<APIResponse<RoomPlanContextDTO>> GetContext(CancellationToken ct)
        => await Service.GetContext(ct);

    /// <summary>Ô đếm + nhóm khu ▸ tầng + số phòng ngoài tập cho thuê.</summary>
    /// <param name="model">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phần đầu sơ đồ.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetSummary")]
    public async Task<APIResponse<RoomPlanSummaryDTO>> GetSummary([FromQuery] RoomPlanFilterQuery model, CancellationToken ct)
        => await Service.GetSummary(model, ct);

    /// <summary>Phòng của một nhóm tầng (50 / trang) kèm thanh đơn khi là Lịch.</summary>
    /// <param name="model">Bộ lọc + nhóm + hộp chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang phòng.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetRooms")]
    public async Task<APIResponse<List<RoomPlanRoomDTO>>> GetRooms([FromQuery] RoomPlanRoomsQuery model, CancellationToken ct)
        => await Service.GetRooms(model, ct);

    /// <summary>Hàng công suất + khối Chưa gán phòng của Lịch.</summary>
    /// <param name="model">Khoảng xem + Loại phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phần theo ngày.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetCalendar")]
    public async Task<APIResponse<RoomPlanCalendarDTO>> GetCalendar([FromQuery] RoomPlanCalendarQuery model, CancellationToken ct)
        => await Service.GetCalendar(model, ct);

    /// <summary>Ô Tìm phòng trong cả khách sạn.</summary>
    /// <param name="model">Chuỗi tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("SearchRooms")]
    public async Task<APIResponse<List<RoomPlanRoomHitDTO>>> SearchRooms([FromQuery] RoomPlanSearchRoomQuery model, CancellationToken ct)
        => await Service.SearchRooms(model, ct);

    /// <summary>Bảng chi tiết phòng M3.</summary>
    /// <param name="id">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết.</returns>
    [AuthorizePermission("Index")]
    [HttpGet("GetRoomDetail/{id:int}")]
    public async Task<APIResponse<RoomPlanRoomDetailDTO>> GetRoomDetail(int id, CancellationToken ct)
        => await Service.GetRoomDetail(id, ct);

    // ──────────────────────────────────────────
    // ── K02 (CreateReservation) — F-05-04 hộp M5
    // ──────────────────────────────────────────

    /// <summary>Ngữ cảnh hộp tạo đơn.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    [AuthorizePermission("CreateReservation")]
    [HttpGet("GetCreateContext")]
    public async Task<APIResponse<RoomPlanCreateContextDTO>> GetCreateContext(CancellationToken ct)
        => await Service.GetCreateContext(ct);

    /// <summary>Ô chọn đối tác của hộp tạo đơn.</summary>
    /// <param name="model">Chuỗi tìm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đối tác.</returns>
    [AuthorizePermission("CreateReservation")]
    [HttpGet("SearchPartners")]
    public async Task<APIResponse<List<ReservationPartnerOptionDTO>>> SearchPartners([FromQuery] ReservationLookupCommand model, CancellationToken ct)
        => await Service.SearchPartners(model, ct);

    /// <summary>Kiểm từng phòng / ô trước khi mở hộp tạo đơn.</summary>
    /// <param name="model">Phòng + khoảng giờ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng phòng.</returns>
    [AuthorizePermission("CreateReservation")]
    [HttpGet("CheckRooms")]
    public async Task<APIResponse<List<RoomPlanRoomCheckDTO>>> CheckRooms([FromQuery] RoomPlanRoomCheckQuery model, CancellationToken ct)
        => await Service.CheckRooms(model, ct);

    /// <summary>K02 — tạo đơn từ sơ đồ phòng.</summary>
    /// <param name="value">Lệnh theo phòng.</param>
    /// <param name="users">Nguồn quyền (đọc bằng <c>PermissionFilter.Holds</c>: giá tay <c>Reservation/SetManualPrice</c> — cùng cách Tạo đơn của Reservation, decisions #106 mục 4; đặt cọc <c>Reservation/Create</c> — R-05-04-38).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả tạo đơn.</returns>
    [AuthorizePermission("CreateReservation")]
    [HttpPost("CreateReservation")]
    public async Task<APIResponse<ReservationSaveResultDTO>> CreateReservation([FromBody] CreateReservationByRoomCommand value, [FromServices] IAuthorizedUserResolver users, CancellationToken ct)
        => await Service.CreateReservation(value, PermissionFilter.Holds(HttpContext, users, "Reservation", "SetManualPrice"), PermissionFilter.Holds(HttpContext, users, "Reservation", "Create"), ct);
}
