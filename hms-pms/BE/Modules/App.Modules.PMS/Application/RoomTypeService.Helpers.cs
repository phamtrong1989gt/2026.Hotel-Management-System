using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀM DÙNG CHUNG của <see cref="RoomTypeService"/> (chỉ hàm riêng — không phải API công khai): chuẩn hoá cỡ trang / cột sắp, kiểm miền Sức chứa / Thứ tự, câu báo chặn, ánh xạ DTO, đếm tham chiếu 8 cột, kiểm CHILD_ACTIVE của Sửa, dựng dòng nhật ký «trường: cũ → mới» (A-67).
/// </summary>
public partial class RoomTypeService
{
    /// <summary>
    /// Hàm làm gì: chuẩn hoá cỡ trang theo R-02-04-17 — không gửi / ≤ 0 → 50; vượt 100 → cắt về 100. Lõi mặc định 20 / trần 1000; số lấy từ <c>model.yaml root.listStandard.pageSize</c> (default 50, max 100).
    /// </summary>
    /// <param name="requested">Cỡ trang client gửi (0 = không gửi).</param>
    /// <returns>Cỡ trang dùng thật (1…100).</returns>
    private static int NormalizePageSize(int requested)
        => requested <= 0 ? DefaultPageSize : Math.Min(requested, MaxPageSize);

    /// <summary>
    /// Hàm làm gì: chỉ cho sắp theo cột trong danh sách cho phép (chặn sắp theo cột lạ).
    /// </summary>
    /// <param name="sortBy">Cột client yêu cầu (có thể rỗng).</param>
    /// <returns>Chính <paramref name="sortBy"/> nếu hợp lệ, ngược lại chuỗi rỗng (<c>OrderByDynamic</c> rơi về sắp mặc định Thứ tự rồi Mã tăng dần).</returns>
    private static string ValidateSortBy(string? sortBy)
        => !string.IsNullOrWhiteSpace(sortBy) && _sortableFields.Contains(sortBy.Split(',')[0].Trim()) ? sortBy : string.Empty;

    /// <summary>
    /// Hàm làm gì: kiểm miền Sức chứa (1..20) rồi Thứ tự (0..9999) ở MÁY CHỦ — thiếu (<c>null</c>) hoặc ngoài miền ⇒ lỗi dưới đúng ô (R-02-04-7/8). Che đường gọi trực tiếp dịch vụ (Nhập Excel đã kiểm bằng DataAnnotations ở lệnh; đường API bị chặn bởi <c>[Required]</c> / <c>[Range]</c>).
    /// </summary>
    /// <param name="guestNumber">Sức chứa client gửi (<c>null</c> = bỏ trống).</param>
    /// <param name="order">Thứ tự client gửi (<c>null</c> = bỏ trống).</param>
    /// <returns>Phản hồi lỗi kèm khoá trường (<c>GuestNumber</c> / <c>Order</c>), hoặc <c>null</c> = hợp lệ.</returns>
    private static APIResponse<RoomTypeDTO>? ValidateRanges(int? guestNumber, int? order)
    {
        if (guestNumber is not (>= GuestNumberMin and <= GuestNumberMax))
            return APIResponseWith<RoomTypeDTO>.WithMessage(false, MSG_GUEST_NUMBER, nameof(CreateRoomTypeCommand.GuestNumber));
        if (order is not (>= OrderMin and <= OrderMax))
            return APIResponseWith<RoomTypeDTO>.WithMessage(false, MSG_ORDER, nameof(CreateRoomTypeCommand.Order));
        return null;
    }

    /// <summary>Hàm làm gì: dựng câu báo chặn xoá khi còn tham chiếu (nhãn truy vết IN_USE; R-02-04-13) — nguyên văn của hợp đồng, dùng chung cho Xoá đơn và Xoá hàng loạt.</summary>
    /// <param name="count">Số bản ghi đang tham chiếu (cộng 8 cột của 7 bảng).</param>
    /// <returns>Câu báo "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    private static string InUseMessage(int count) => $"Không thể xoá vì đã có {count} bản ghi khác sử dụng";

    /// <summary>Hàm làm gì: dựng câu báo chặn Ngừng sử dụng khi còn phòng đang Sử dụng (CHILD_ACTIVE; R-02-04-11) — nêu số phòng; dùng chung cho Sửa và Ngừng sử dụng hàng loạt. Câu chữ [AI đề xuất — F-02-04].</summary>
    /// <param name="rooms">Số phòng đang Sử dụng.</param>
    /// <returns>Câu báo "Loại phòng còn N phòng đang Sử dụng, không thể ngừng sử dụng".</returns>
    private static string ChildActiveMessage(int rooms) => $"Loại phòng còn {rooms} phòng đang Sử dụng, không thể ngừng sử dụng";

    /// <summary>
    /// Hàm làm gì: ánh xạ entity sang <see cref="RoomTypeDTO"/> và gắn người tạo / sửa (<see cref="MinApplicationUserDTO"/>) qua <see cref="IUserMappingService"/>.
    /// </summary>
    /// <param name="entity">Entity nguồn.</param>
    /// <returns>DTO đã gắn <c>CreatedUserObject</c> / <c>UpdatedUserObject</c>.</returns>
    private async Task<RoomTypeDTO> ToDtoAsync(RoomType entity)
    {
        var dto = _mapper.Map<RoomTypeDTO>(entity);
        await _userMapping.MapUserObjectAsync<RoomTypeDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>
    /// Hàm làm gì: đếm tham chiếu DC-12 của cả lô loại phòng bằng 8 truy vấn đếm gom (MỘT trên mỗi bảng — <c>Room</c>, <c>ReservationRoom</c>, <c>TicketPriceForDay</c>, <c>TicketPriceForHour</c>, <c>TicketPriceEALCheckIn</c>, <c>NightAuditAvailability</c> — RIÊNG <c>RoomMoveHistory</c> 2 truy vấn: GROUP BY cột From rồi cột To, cộng theo HÀNG);
    /// dùng chung cho đếm một dòng, đếm theo lô, xoá đơn và xoá hàng loạt (R-02-04-13/20). Bảng có <c>HotelId</c> đếm qua repository có phạm vi ⇒ chỉ trong khách sạn của vai trò; <c>NightAuditAvailability</c> đếm theo <c>RoomTypeId</c>
    /// — NƠI GỌI phải chỉ đưa vào Id loại phòng đã nạp bằng repository có phạm vi (Id khách sạn khác không được lọt vào đây để khỏi lộ số của khách sạn khác). Các truy vấn chạy TUẦN TỰ vì cùng một DbContext.
    /// </summary>
    /// <param name="roomTypeIds">Các Id loại phòng (của khách sạn đang làm việc) cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bộ kết quả đếm theo từng bảng.</returns>
    private async Task<RoomTypeReferenceCounts> CountAllReferencesAsync(IReadOnlyCollection<int> roomTypeIds, CancellationToken ct)
    {
        var rooms = await _roomRepository.CountByRoomTypeAsync(roomTypeIds, ct);
        var reservationRooms = await _reservationRoomRepository.CountByRoomTypeAsync(roomTypeIds, ct);
        var roomMoves = await _roomMoveHistoryRepository.CountByRoomTypeAsync(roomTypeIds, ct);
        var pricesPerDay = await _ticketPriceForDayRepository.CountByRoomTypeAsync(roomTypeIds, ct);
        var pricesPerHour = await _ticketPriceForHourRepository.CountByRoomTypeAsync(roomTypeIds, ct);
        var earlyLate = await _ticketPriceEALCheckInRepository.CountByRoomTypeAsync(roomTypeIds, ct);
        var audits = await _nightAuditAvailabilityRepository.CountByRoomTypeAsync(roomTypeIds, ct);
        return new RoomTypeReferenceCounts(rooms, reservationRooms, roomMoves, pricesPerDay, pricesPerHour, earlyLate, audits);
    }

    /// <summary>
    /// Hàm làm gì: kiểm luật CHẶN của Sửa dựa trên số phòng hiện có — gọi TRONG giao dịch ghi, TRƯỚC khi ánh xạ lệnh đè lên <paramref name="existing"/> (cần Trạng thái CŨ).
    /// Status true → false mà còn phòng ĐANG Sử dụng ⇒ CHILD_ACTIVE dưới ô Trạng thái, nêu số phòng (R-02-04-11). Không rơi vào trường hợp đó ⇒ KHÔNG đếm (không tốn truy vấn). Đổi Trạng thái false → true: không điều kiện.
    /// </summary>
    /// <param name="existing">Loại phòng hiện có (chưa đổi).</param>
    /// <param name="newStatus">Trạng thái mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phản hồi lỗi kèm khoá trường, hoặc <c>null</c> = cho qua.</returns>
    private async Task<APIResponse<RoomTypeDTO>?> CheckEditGuardsAsync(RoomType existing, bool newStatus, CancellationToken ct)
    {
        var deactivates = existing.Status && !newStatus;
        if (!deactivates)
            return null;

        var rooms = await _roomRepository.CountByRoomTypeAsync([existing.Id], ct);
        var active = rooms.TryGetValue(existing.Id, out var count) ? count.Active : 0;

        // [Guard] CHILD_ACTIVE: còn phòng ĐANG Sử dụng mà ngừng sử dụng → từ chối dưới ô Trạng thái, nêu số phòng (R-02-04-11).
        if (active > 0)
            return APIResponseWith<RoomTypeDTO>.WithMessage(false, ChildActiveMessage(active), nameof(EditRoomTypeCommand.Status));

        return null;
    }

    /// <summary>
    /// Hàm làm gì: dựng các dòng nhật ký của lần THÊM — MỘT dòng cho mỗi trường theo dạng "trường: (trống) → giá trị" (A-67; module.yaml "Create → INSERT + nhật ký từng trường").
    /// </summary>
    /// <param name="data">Entity vừa lưu.</param>
    /// <returns>Các dòng nhật ký, theo thứ tự Mã, Tên, Sức chứa, Thứ tự, Trạng thái.</returns>
    private static List<string> BuildCreateLogLines(RoomType data)
        =>
        [
            $"Mã: (trống) → {Quote(data.Code)}",
            $"Tên: (trống) → {Quote(data.Name)}",
            $"Sức chứa: (trống) → {data.GuestNumber}",
            $"Thứ tự: (trống) → {data.Order}",
            $"Trạng thái: (trống) → {FlagText(data.Status, "Sử dụng", "Ngừng sử dụng")}",
        ];

    /// <summary>
    /// Hàm làm gì: so entity hiện có với lệnh sửa và dựng MỘT dòng nhật ký "trường: cũ → mới" cho mỗi trường thực sự đổi (A-67). Phải gọi TRƯỚC khi ánh xạ lệnh đè lên entity.
    /// </summary>
    /// <param name="before">Entity hiện có (giá trị cũ).</param>
    /// <param name="after">Lệnh sửa (giá trị mới; Sức chứa / Thứ tự / Trạng thái đã được kiểm khác null ở đầu Edit).</param>
    /// <returns>Các dòng nhật ký; rỗng = không trường nào đổi.</returns>
    private static List<string> BuildChangeLines(RoomType before, EditRoomTypeCommand after)
    {
        var lines = new List<string>();
        if (!string.Equals(before.Code, after.Code, StringComparison.Ordinal))
            lines.Add($"Mã: {Quote(before.Code)} → {Quote(after.Code)}");
        if (!string.Equals(before.Name, after.Name, StringComparison.Ordinal))
            lines.Add($"Tên: {Quote(before.Name)} → {Quote(after.Name)}");
        if (after.GuestNumber is { } guestNumber && before.GuestNumber != guestNumber)
            lines.Add($"Sức chứa: {before.GuestNumber} → {guestNumber}");
        if (after.Order is { } order && before.Order != order)
            lines.Add($"Thứ tự: {before.Order} → {order}");
        if (after.Status is { } newStatus && before.Status != newStatus)
            lines.Add($"Trạng thái: {FlagText(before.Status, "Sử dụng", "Ngừng sử dụng")} → {FlagText(newStatus, "Sử dụng", "Ngừng sử dụng")}");
        return lines;
    }

    /// <summary>Hàm làm gì: hiện một giá trị chuỗi trong dòng nhật ký — trong dấu nháy đơn, hoặc "(trống)" khi không có.</summary>
    /// <param name="value">Giá trị.</param>
    /// <returns>Chuỗi hiển thị.</returns>
    private static string Quote(string? value) => string.IsNullOrEmpty(value) ? "(trống)" : $"'{value}'";

    /// <summary>Hàm làm gì: hiện một cờ bit trong dòng nhật ký bằng chữ tiếng Việt.</summary>
    /// <param name="value">Giá trị cờ.</param>
    /// <param name="whenTrue">Chữ khi true.</param>
    /// <param name="whenFalse">Chữ khi false.</param>
    /// <returns>Chữ tương ứng.</returns>
    private static string FlagText(bool value, string whenTrue, string whenFalse) => value ? whenTrue : whenFalse;
}
