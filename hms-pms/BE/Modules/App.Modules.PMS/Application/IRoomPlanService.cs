using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ SƠ ĐỒ PHÒNG (MOD-05 · F-05-01 Lịch phòng, F-05-02 Bảng phòng theo tầng, F-05-04 Tạo đơn kéo thả — module #29, A-119). Module KHÔNG sở hữu bảng: mọi hàm đọc chỉ ĐỌC (R-05-01-15, R-05-02-11);
/// <see cref="CreateReservation"/> kiểm phần của MOD-05 rồi gọi CMD-01 theo phòng của MOD-06 (<see cref="IReservationByRoomCreator"/>). Khách sạn suy từ vai trò (A-83), repository có phạm vi (H1).
/// </summary>
public interface IRoomPlanService : IService<Room>
{
    /// <summary>Ngữ cảnh: ngày hệ thống D, khoảng xem, bộ lọc Loại phòng / Khu vực / Tầng (R-05-01-3, 18, 27).</summary>
    Task<APIResponse<RoomPlanContextDTO>> GetContext(CancellationToken ct = default);

    /// <summary>Ô đếm + nhóm khu ▸ tầng + số phòng ngoài tập cho thuê còn đơn mở (R-05-01-25, 37, 38; R-05-02-17, 29).</summary>
    Task<APIResponse<RoomPlanSummaryDTO>> GetSummary(RoomPlanFilterQuery query, CancellationToken ct = default);

    /// <summary>Phòng của một nhóm tầng (hoặc nhóm ngoài tập cho thuê), 50 phòng / trang, kèm thanh đơn khi là Lịch (R-05-01-19, 26, 38; R-05-02-18, 20).</summary>
    Task<APIResponse<List<RoomPlanRoomDTO>>> GetRooms(RoomPlanRoomsQuery query, CancellationToken ct = default);

    /// <summary>Hàng công suất + khối Chưa gán phòng của Lịch (R-05-01-21…24).</summary>
    Task<APIResponse<RoomPlanCalendarDTO>> GetCalendar(RoomPlanCalendarQuery query, CancellationToken ct = default);

    /// <summary>Ô Tìm phòng trong cả khách sạn (R-05-01-39, R-05-02-15).</summary>
    Task<APIResponse<List<RoomPlanRoomHitDTO>>> SearchRooms(RoomPlanSearchRoomQuery query, CancellationToken ct = default);

    /// <summary>Bảng chi tiết phòng M3 (R-05-02-25…28).</summary>
    Task<APIResponse<RoomPlanRoomDetailDTO>> GetRoomDetail(int id, CancellationToken ct = default);

    /// <summary>Ngữ cảnh hộp tạo đơn M5 (R-05-04-5, 9, 11, 18).</summary>
    Task<APIResponse<RoomPlanCreateContextDTO>> GetCreateContext(CancellationToken ct = default);

    /// <summary>Ô chọn đối tác của hộp M5 (R-05-04-9, 31).</summary>
    Task<APIResponse<List<ReservationPartnerOptionDTO>>> SearchPartners(ReservationLookupCommand command, CancellationToken ct = default);

    /// <summary>Kiểm từng phòng / ô trước khi mở hộp tạo đơn (R-05-04-4, 7, 15).</summary>
    Task<APIResponse<List<RoomPlanRoomCheckDTO>>> CheckRooms(RoomPlanRoomCheckQuery query, CancellationToken ct = default);

    /// <summary>
    /// K02 — tạo đơn từ sơ đồ phòng qua CMD-01 theo phòng (R-05-04-21…23, 36). <c>canSetManualPrice</c> = người gọi giữ quyền <c>Reservation/SetManualPrice</c> (giá tay — Reservation decisions #106 mục 4);
    /// <c>canPostDeposit</c> = người gọi giữ quyền <c>Reservation/Create</c> (đặt cọc — R-05-04-38; mặc định false = từ chối lệnh có tiền cọc).
    /// </summary>
    Task<APIResponse<ReservationSaveResultDTO>> CreateReservation(CreateReservationByRoomCommand command, bool canSetManualPrice, bool canPostDeposit = false, CancellationToken ct = default);
}
