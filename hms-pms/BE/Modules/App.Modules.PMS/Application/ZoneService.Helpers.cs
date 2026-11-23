using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀM DÙNG CHUNG của <see cref="ZoneService"/> (chỉ hàm riêng — không phải API công khai): chuẩn hoá cỡ trang / cột sắp, câu báo chặn, ánh xạ DTO, kiểm ZONE_HAS_ROOMS / CHILD_ACTIVE của Sửa, dựng dòng nhật ký «trường: cũ → mới» (A-67).
/// </summary>
public partial class ZoneService
{
    /// <summary>
    /// Hàm làm gì: chuẩn hoá cỡ trang theo R-02-02-18 — không gửi / ≤ 0 → 50; vượt 100 → cắt về 100. Lõi mặc định 20 / trần 1000; số lấy từ <c>model.yaml root.listStandard.pageSize</c> (default 50, max 100).
    /// </summary>
    /// <param name="requested">Cỡ trang client gửi (0 = không gửi).</param>
    /// <returns>Cỡ trang dùng thật (1…100).</returns>
    private static int NormalizePageSize(int requested)
        => requested <= 0 ? DefaultPageSize : Math.Min(requested, MaxPageSize);

    /// <summary>
    /// Hàm làm gì: chỉ cho sắp theo cột trong danh sách cho phép (chặn sắp theo cột lạ).
    /// </summary>
    /// <param name="sortBy">Cột client yêu cầu (có thể rỗng).</param>
    /// <returns>Chính <paramref name="sortBy"/> nếu hợp lệ, ngược lại chuỗi rỗng (<c>OrderByDynamic</c> rơi về sắp mặc định Code tăng dần).</returns>
    private static string ValidateSortBy(string? sortBy)
        => !string.IsNullOrWhiteSpace(sortBy) && _sortableFields.Contains(sortBy.Split(',')[0].Trim()) ? sortBy : string.Empty;

    /// <summary>Hàm làm gì: dựng câu báo chặn xoá khi còn tham chiếu (nhãn truy vết IN_USE; R-02-02-14) — nguyên văn của hợp đồng, dùng chung cho Xoá đơn và Xoá hàng loạt.</summary>
    /// <param name="count">Số bản ghi đang tham chiếu (tầng + phòng).</param>
    /// <returns>Câu báo "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    private static string InUseMessage(int count) => $"Không thể xoá vì đã có {count} bản ghi khác sử dụng";

    /// <summary>Hàm làm gì: dựng câu báo chặn Ngừng sử dụng khi còn tầng / phòng đang Sử dụng (CHILD_ACTIVE; R-02-02-11) — nêu số tầng + số phòng, KHÔNG kèm lối chuyển màn Phòng (dev chốt 2026-11-22); dùng chung cho Sửa và Ngừng sử dụng hàng loạt. Câu chữ [AI đề xuất — F-02-02].</summary>
    /// <param name="floors">Số tầng đang Sử dụng.</param>
    /// <param name="rooms">Số phòng đang Sử dụng.</param>
    /// <returns>Câu báo "Khu vực còn N tầng và M phòng đang Sử dụng, không thể ngừng sử dụng".</returns>
    private static string ChildActiveMessage(int floors, int rooms) => $"Khu vực còn {floors} tầng và {rooms} phòng đang Sử dụng, không thể ngừng sử dụng";

    /// <summary>
    /// Hàm làm gì: ánh xạ entity sang <see cref="ZoneDTO"/> và gắn người tạo / sửa (<see cref="MinApplicationUserDTO"/>) qua <see cref="IUserMappingService"/>.
    /// </summary>
    /// <param name="entity">Entity nguồn.</param>
    /// <returns>DTO đã gắn <c>CreatedUserObject</c> / <c>UpdatedUserObject</c>.</returns>
    private async Task<ZoneDTO> ToDtoAsync(Zone entity)
    {
        var dto = _mapper.Map<ZoneDTO>(entity);
        await _userMapping.MapUserObjectAsync<ZoneDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>
    /// Hàm làm gì: kiểm hai luật CHẶN của Sửa dựa trên số tầng / phòng hiện có — gọi TRONG giao dịch ghi, TRƯỚC khi ánh xạ lệnh đè lên <paramref name="existing"/> (cần Loại / Trạng thái CŨ).
    /// (1) Loại ĐỔI sang khác Hotel mà còn phòng (MỌI trạng thái) ⇒ ZONE_HAS_ROOMS dưới ô Loại (R-02-02-10, OQ-M02-013 chặn cứng); (2) Status true → false mà còn tầng / phòng ĐANG Sử dụng ⇒ CHILD_ACTIVE dưới ô Trạng thái (R-02-02-11).
    /// Không rơi vào hai trường hợp ⇒ KHÔNG đếm (không tốn truy vấn). Đổi Trạng thái false → true: không điều kiện (PRD 9.13).
    /// </summary>
    /// <param name="existing">Khu vực hiện có (chưa đổi).</param>
    /// <param name="newType">Loại mới (đã kiểm miền).</param>
    /// <param name="newStatus">Trạng thái mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phản hồi lỗi kèm khoá trường, hoặc <c>null</c> = cho qua.</returns>
    private async Task<APIResponse<ZoneDTO>?> CheckEditGuardsAsync(Zone existing, EZoneType newType, bool newStatus, CancellationToken ct)
    {
        var leavesHotelType = newType != existing.Type && newType != EZoneType.Hotel;
        var deactivates = existing.Status && !newStatus;
        if (!leavesHotelType && !deactivates)
            return null;

        var (floors, rooms) = await CountChildrenAsync([existing.Id], ct);

        // [Guard] ZONE_HAS_ROOMS: còn phòng (mọi trạng thái) mà đổi Loại sang khác Hotel → từ chối dưới ô Loại (R-02-02-10).
        if (leavesHotelType && Total(rooms, existing.Id) > 0)
            return APIResponseWith<ZoneDTO>.WithMessage(false, MSG_ZONE_HAS_ROOMS, nameof(EditZoneCommand.Type));

        // [Guard] CHILD_ACTIVE: còn tầng hoặc phòng ĐANG Sử dụng mà ngừng sử dụng → từ chối dưới ô Trạng thái, nêu số tầng + số phòng (R-02-02-11).
        if (deactivates && Active(floors, existing.Id) + Active(rooms, existing.Id) > 0)
            return APIResponseWith<ZoneDTO>.WithMessage(false, ChildActiveMessage(Active(floors, existing.Id), Active(rooms, existing.Id)), nameof(EditZoneCommand.Status));

        return null;
    }

    /// <summary>
    /// Hàm làm gì: dựng các dòng nhật ký của lần THÊM — MỘT dòng cho mỗi trường theo dạng "trường: (trống) → giá trị" (A-67; module.yaml "Create → INSERT + nhật ký từng trường").
    /// </summary>
    /// <param name="data">Entity vừa lưu.</param>
    /// <returns>Các dòng nhật ký, theo thứ tự Mã, Tên, Loại, Trạng thái.</returns>
    private static List<string> BuildCreateLogLines(Zone data)
        =>
        [
            $"Mã: (trống) → {Quote(data.Code)}",
            $"Tên: (trống) → {Quote(data.Name)}",
            $"Loại: (trống) → {data.Type.ToDisplayName()}",
            $"Trạng thái: (trống) → {FlagText(data.Status, "Sử dụng", "Ngừng sử dụng")}",
        ];

    /// <summary>
    /// Hàm làm gì: so entity hiện có với lệnh sửa và dựng MỘT dòng nhật ký "trường: cũ → mới" cho mỗi trường thực sự đổi (A-67). Phải gọi TRƯỚC khi ánh xạ lệnh đè lên entity.
    /// </summary>
    /// <param name="before">Entity hiện có (giá trị cũ).</param>
    /// <param name="after">Lệnh sửa (giá trị mới; Loại / Trạng thái đã được kiểm khác null ở đầu Edit).</param>
    /// <returns>Các dòng nhật ký; rỗng = không trường nào đổi.</returns>
    private static List<string> BuildChangeLines(Zone before, EditZoneCommand after)
    {
        var lines = new List<string>();
        if (!string.Equals(before.Code, after.Code, StringComparison.Ordinal))
            lines.Add($"Mã: {Quote(before.Code)} → {Quote(after.Code)}");
        if (!string.Equals(before.Name, after.Name, StringComparison.Ordinal))
            lines.Add($"Tên: {Quote(before.Name)} → {Quote(after.Name)}");
        if (after.Type is { } newType && before.Type != newType)
            lines.Add($"Loại: {before.Type.ToDisplayName()} → {newType.ToDisplayName()}");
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
