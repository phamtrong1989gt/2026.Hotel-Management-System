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
/// Phần HÀM DÙNG CHUNG của <see cref="ZoneService"/> (chỉ hàm riêng — không phải API công khai): câu báo chặn, ánh xạ DTO, kiểm ZONE_HAS_ROOMS / CHILD_ACTIVE của Sửa, dựng dòng nhật ký «trường: cũ → mới» (A-67). Cỡ trang / cột sắp / chữ nhật ký dùng helper CỦA LÕI (<c>ListStandard</c>, <c>ChangeLogText</c> — A-140 C6, lessons #2).
/// </summary>
public partial class ZoneService
{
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
            $"Mã: (trống) → {ChangeLogText.Quote(data.Code)}",
            $"Tên: (trống) → {ChangeLogText.Quote(data.Name)}",
            $"Loại: (trống) → {data.Type.ToDisplayName()}",
            $"Trạng thái: (trống) → {ChangeLogText.FlagText(data.Status, "Sử dụng", "Ngừng sử dụng")}",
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
            lines.Add($"Mã: {ChangeLogText.Quote(before.Code)} → {ChangeLogText.Quote(after.Code)}");
        if (!string.Equals(before.Name, after.Name, StringComparison.Ordinal))
            lines.Add($"Tên: {ChangeLogText.Quote(before.Name)} → {ChangeLogText.Quote(after.Name)}");
        if (after.Type is { } newType && before.Type != newType)
            lines.Add($"Loại: {before.Type.ToDisplayName()} → {newType.ToDisplayName()}");
        if (after.Status is { } newStatus && before.Status != newStatus)
            lines.Add($"Trạng thái: {ChangeLogText.FlagText(before.Status, "Sử dụng", "Ngừng sử dụng")} → {ChangeLogText.FlagText(newStatus, "Sử dụng", "Ngừng sử dụng")}");
        return lines;
    }

    /// <summary>
    /// Hàm làm gì: sau <c>DbUpdateConcurrencyException</c> của Xoá (UpdatedDate là concurrency token) đọc LẠI khu vực để phân biệt «bị sửa chen» với «đã bị xoá» (A-145, khuôn <c>ComplaintCategoryService.StaleOrGoneAsync</c>).
    /// Tham số: <paramref name="id"/> — Id khu vực; <paramref name="ct"/> — token huỷ. Trả về: còn ⇒ ERR-STATE (<c>CatalogEditStamp.StateChangedMessage</c>); mất ⇒ «Dữ liệu không tồn tại».
    /// Tác dụng phụ: MỘT lần đọc CSDL không theo dõi; lỗi đọc ⇒ ghi log kỹ thuật, trả lỗi chung.
    /// </summary>
    private async Task<APIResponse<ZoneDTO>> StaleOrGoneAsync(int id, CancellationToken ct)
    {
        try
        {
            var current = await _repository.GetByIdAsync(id, asNoTracking: true, cancellationToken: ct);
            return current is null
                ? APIResponseWith<ZoneDTO>.WithMessage(false, ResponseMessages.NotFound)
                : APIResponseWith<ZoneDTO>.WithMessage(false, CatalogEditStamp.StateChangedMessage);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ZoneDTO>(ex); }
    }
}
