using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀM DÙNG CHUNG của <see cref="FloorService"/> (chỉ hàm riêng — không phải API công khai): kiểm bắt buộc / độ dài / miền Thứ tự, kiểm trùng Mã (theo khách sạn) + Tên (theo khu vực), câu báo chặn, nạp thông tin khu vực theo lô, ánh xạ DTO,
/// kiểm PARENT_INACTIVE / CHILD_ACTIVE của Sửa, dựng dòng nhật ký «trường: cũ → mới» (A-67). Cỡ trang / cột sắp / chữ nhật ký dùng helper CỦA LÕI (<c>ListStandard</c>, <c>ChangeLogText</c> — không chép lại).
/// </summary>
public partial class FloorService
{
    /// <summary>
    /// Hàm làm gì: kiểm bắt buộc + độ dài của Mã, Tên rồi miền Thứ tự (0..9999) ở MÁY CHỦ — rỗng / quá dài / thiếu / ngoài miền ⇒ lỗi dưới đúng ô (R-02-03-3/5/8). Che đường gọi trực tiếp dịch vụ (đường API đã bị chặn bởi <c>[Required]</c> / <c>[MaxLength]</c> / <c>[Range]</c> ở lệnh).
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu của phản hồi.</typeparam>
    /// <param name="code">Mã đã cắt khoảng trắng đầu / cuối.</param>
    /// <param name="name">Tên đã cắt khoảng trắng đầu / cuối.</param>
    /// <param name="order">Thứ tự client gửi (<c>null</c> = bỏ trống).</param>
    /// <returns>Phản hồi lỗi kèm khoá trường (<c>Code</c> / <c>Name</c> / <c>Order</c>), hoặc <c>null</c> = hợp lệ.</returns>
    private static APIResponse<T>? ValidateInput<T>(string code, string name, int? order)
    {
        if (string.IsNullOrWhiteSpace(code))
            return APIResponseWith<T>.WithMessage(false, "Mã không được để trống", nameof(CreateFloorCommand.Code));
        if (code.Length > CodeMaxLength)
            return APIResponseWith<T>.WithMessage(false, $"Mã tối đa {CodeMaxLength} ký tự", nameof(CreateFloorCommand.Code));
        if (string.IsNullOrWhiteSpace(name))
            return APIResponseWith<T>.WithMessage(false, "Tên không được để trống", nameof(CreateFloorCommand.Name));
        if (name.Length > NameMaxLength)
            return APIResponseWith<T>.WithMessage(false, $"Tên tối đa {NameMaxLength} ký tự", nameof(CreateFloorCommand.Name));
        if (order is not (>= OrderMin and <= OrderMax))
            return APIResponseWith<T>.WithMessage(false, MSG_ORDER, nameof(CreateFloorCommand.Order));
        return null;
    }

    /// <summary>
    /// Hàm làm gì: kiểm trùng Mã THEO KHÁCH SẠN rồi Tên THEO (khách sạn, khu vực), không phân biệt hoa thường, kể cả tầng Ngừng sử dụng, loại trừ <paramref name="excludeId"/> khi sửa (R-02-03-4/6/7).
    /// Mã đi qua <c>DuplicateValidator</c> của lõi (câu «{nhãn} 'X' đã tồn tại», khoá trường <c>Code</c> — decisions #11); Tên theo khu vực là pre-check RIÊNG cùng câu mẫu vì <c>DuplicateValidator</c> chỉ so trên cả khách sạn (decisions #12, GAP G6).
    /// </summary>
    /// <param name="code">Mã đã cắt.</param>
    /// <param name="name">Tên đã cắt.</param>
    /// <param name="zoneId">Khu vực của tầng (khu vực đã chọn khi thêm / khu vực HIỆN CỦA tầng khi sửa).</param>
    /// <param name="excludeId">Id loại trừ (chính bản ghi khi sửa), <c>null</c> khi thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>(câu báo, khoá trường) của lỗi trùng đầu tiên; <c>null</c> = không trùng.</returns>
    private async Task<(string Message, string? Field)?> FindDuplicateAsync(string code, string name, int zoneId, int? excludeId, CancellationToken ct)
    {
        var dup = await DuplicateValidator.ValidateFields<Floor>(_repository, (x => x.Code, code, "Mã tầng", excludeId));
        if (dup != null)
            return (dup.Message, dup.Field);

        var lowered = name.ToLower();   // cùng cách so của DuplicateValidator (SQLite phân biệt hoa thường; SQL Server nhờ collation)
        var exclude = excludeId ?? 0;   // Id IDENTITY bắt đầu từ 1 ⇒ 0 không loại trừ dòng nào
        if (await _repository.AnyAsync(x => x.ZoneId == zoneId && x.Name.ToLower() == lowered && x.Id != exclude, ct))
            return ($"Tên tầng '{name}' đã tồn tại", nameof(Floor.Name));

        return null;
    }

    /// <summary>Hàm làm gì: dựng câu báo chặn xoá khi còn phòng tham chiếu (nhãn truy vết IN_USE; R-02-03-14) — nguyên văn của hợp đồng, dùng chung cho Xoá đơn và Xoá hàng loạt.</summary>
    /// <param name="count">Số phòng đang tham chiếu (mọi trạng thái).</param>
    /// <returns>Câu báo "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    private static string InUseMessage(int count) => $"Không thể xoá vì đã có {count} bản ghi khác sử dụng";

    /// <summary>Hàm làm gì: dựng câu báo chặn Ngừng sử dụng khi còn phòng đang Sử dụng (CHILD_ACTIVE; R-02-03-12) — nêu số phòng, KHÔNG kèm lối chuyển màn Phòng (dev chốt 2026-11-22); dùng chung cho Sửa và Ngừng sử dụng hàng loạt. Câu chữ [AI đề xuất — F-02-03].</summary>
    /// <param name="rooms">Số phòng đang Sử dụng.</param>
    /// <returns>Câu báo "Tầng còn N phòng đang Sử dụng, không thể ngừng sử dụng".</returns>
    private static string ChildActiveMessage(int rooms) => $"Tầng còn {rooms} phòng đang Sử dụng, không thể ngừng sử dụng";

    /// <summary>Hàm làm gì: dựng câu báo chặn THÊM tầng dưới khu vực Ngừng sử dụng (PARENT_INACTIVE; R-02-03-11).</summary>
    /// <param name="zoneCode">Mã khu vực.</param>
    /// <returns>Câu báo "Khu vực [Mã] đã ngừng sử dụng".</returns>
    private static string ParentInactiveOnCreateMessage(string zoneCode) => $"Khu vực {zoneCode} đã ngừng sử dụng";

    /// <summary>Hàm làm gì: dựng câu báo chặn BẬT LẠI tầng khi khu vực cha đang Ngừng sử dụng (PARENT_INACTIVE; R-02-03-11) — dùng chung cho Sửa và Đặt Sử dụng hàng loạt.</summary>
    /// <param name="zoneCode">Mã khu vực.</param>
    /// <returns>Câu báo "Hãy dùng lại khu vực [Mã] trước".</returns>
    private static string ParentInactiveOnActivateMessage(string zoneCode) => $"Hãy dùng lại khu vực {zoneCode} trước";

    /// <summary>Hàm làm gì: tổng số phòng (mọi trạng thái) của một tầng trong kết quả đếm gom. Trả về: 0 khi không có.</summary>
    /// <param name="counts">Kết quả đếm gom.</param>
    /// <param name="floorId">Id tầng.</param>
    /// <returns>Tổng số phòng.</returns>
    private static int TotalOf(Dictionary<int, FloorRoomCount> counts, int floorId) => counts.TryGetValue(floorId, out var c) ? c.Total : 0;

    /// <summary>Hàm làm gì: số phòng đang Sử dụng của một tầng trong kết quả đếm gom. Trả về: 0 khi không có.</summary>
    /// <param name="counts">Kết quả đếm gom.</param>
    /// <param name="floorId">Id tầng.</param>
    /// <returns>Số phòng đang Sử dụng.</returns>
    private static int ActiveOf(Dictionary<int, FloorRoomCount> counts, int floorId) => counts.TryGetValue(floorId, out var c) ? c.Active : 0;

    /// <summary>
    /// Hàm làm gì: nạp Mã / Tên / Trạng thái của các khu vực theo lô bằng MỘT truy vấn chiếu 4 cột qua repository CÓ PHẠM VI (<c>SearchAsync</c> chỉ LỌC — không ném 403 khi gặp dữ liệu lệch; khu vực khách sạn khác không bao giờ vào kết quả).
    /// Dùng cho: tên khu vực ở dòng lưới (decisions #13, không N+1), đọc <c>Status</c> khu vực cha (Thêm / bật lại / Đặt Sử dụng hàng loạt), tên khu vực ở nhật ký.
    /// </summary>
    /// <param name="zoneIds">Các Id khu vực cần nạp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Từ điển «Id khu vực → (Mã, Tên, Trạng thái)» chỉ gồm khu vực tìm thấy trong khách sạn của request.</returns>
    private async Task<Dictionary<int, (string Code, string Name, bool Status)>> ZoneInfosAsync(IReadOnlyCollection<int> zoneIds, CancellationToken ct)
    {
        var ids = zoneIds.Distinct().ToList();
        if (ids.Count == 0)
            return [];

        var rows = await _zoneRepository.SearchAsync(x => ids.Contains(x.Id), select: x => new { x.Id, x.Code, x.Name, x.Status }, cancellationToken: ct);
        return rows.ToDictionary(x => x.Id, x => (x.Code, x.Name, x.Status));
    }

    /// <summary>Hàm làm gì: gắn <c>ZoneName</c> cho cả trang DTO bằng MỘT truy vấn khu vực (không N+1; decisions #13). Khu vực không còn / lệch ⇒ để rỗng (PRD 9.12 [AI-PROPOSED]).</summary>
    /// <param name="items">Các dòng DTO của trang (có thể null / rỗng).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private async Task HydrateZoneNamesAsync(List<FloorDTO>? items, CancellationToken ct)
    {
        if (items == null || items.Count == 0)
            return;

        var zones = await ZoneInfosAsync(items.Select(x => x.ZoneId).ToList(), ct);
        foreach (var item in items)
            item.ZoneName = zones.TryGetValue(item.ZoneId, out var zone) ? zone.Name : string.Empty;
    }

    /// <summary>
    /// Hàm làm gì: ánh xạ entity sang <see cref="FloorDTO"/>, gắn tên khu vực (đã biết thì truyền vào, chưa thì tra MỘT truy vấn) và người tạo / sửa (<see cref="MinApplicationUserDTO"/>) qua <see cref="IUserMappingService"/>.
    /// </summary>
    /// <param name="entity">Entity nguồn.</param>
    /// <param name="zoneName">Tên khu vực đã biết, hoặc <c>null</c> để tra.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>DTO đã gắn <c>ZoneName</c> / <c>CreatedUserObject</c> / <c>UpdatedUserObject</c>.</returns>
    private async Task<FloorDTO> ToDtoAsync(Floor entity, string? zoneName, CancellationToken ct)
    {
        var dto = _mapper.Map<FloorDTO>(entity);
        dto.ZoneName = zoneName ?? ((await ZoneInfosAsync([entity.ZoneId], ct)).TryGetValue(entity.ZoneId, out var zone) ? zone.Name : string.Empty);
        await _userMapping.MapUserObjectAsync<FloorDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>
    /// Hàm làm gì: kiểm hai luật CHẶN của Sửa — gọi TRONG giao dịch ghi, TRƯỚC khi ánh xạ lệnh đè lên <paramref name="existing"/> (cần Trạng thái CŨ). (1) Status false → true khi khu vực cha tìm thấy mà đang Ngừng sử dụng ⇒ PARENT_INACTIVE dưới ô Trạng thái (R-02-03-11; đọc lại trong giao dịch — A-85);
    /// (2) Status true → false khi còn phòng ĐANG Sử dụng ⇒ CHILD_ACTIVE nêu số phòng dưới ô Trạng thái (R-02-03-12). Không đổi Trạng thái ⇒ KHÔNG đọc / đếm gì (không tốn truy vấn). Khu vực cha không còn (dữ liệu lệch) ⇒ không chặn việc bật lại [AI-PROPOSED].
    /// </summary>
    /// <param name="existing">Tầng hiện có (chưa đổi).</param>
    /// <param name="newStatus">Trạng thái mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phản hồi lỗi kèm khoá trường, hoặc <c>null</c> = cho qua.</returns>
    private async Task<APIResponse<FloorDTO>?> CheckEditGuardsAsync(Floor existing, bool newStatus, CancellationToken ct)
    {
        if (!existing.Status && newStatus)
        {
            // [Guard] PARENT_INACTIVE: bật lại tầng khi khu vực cha đang Ngừng sử dụng → từ chối dưới ô Trạng thái (R-02-03-11).
            if ((await ZoneInfosAsync([existing.ZoneId], ct)).TryGetValue(existing.ZoneId, out var zone) && !zone.Status)
                return APIResponseWith<FloorDTO>.WithMessage(false, ParentInactiveOnActivateMessage(zone.Code), nameof(EditFloorCommand.Status));
        }
        else if (existing.Status && !newStatus)
        {
            // [Guard] CHILD_ACTIVE: còn phòng ĐANG Sử dụng mà ngừng sử dụng → từ chối dưới ô Trạng thái, nêu số phòng (R-02-03-12).
            var active = ActiveOf(await _roomRepository.CountByFloorAsync([existing.Id], ct), existing.Id);
            if (active > 0)
                return APIResponseWith<FloorDTO>.WithMessage(false, ChildActiveMessage(active), nameof(EditFloorCommand.Status));
        }

        return null;
    }

    /// <summary>
    /// Hàm làm gì: dựng các dòng nhật ký của lần THÊM — MỘT dòng cho mỗi trường theo dạng "trường: (trống) → giá trị" (A-67; module.yaml "Create → INSERT + nhật ký từng trường"). Khu vực ghi bằng TÊN khu vực [AI-PROPOSED].
    /// </summary>
    /// <param name="data">Entity vừa lưu.</param>
    /// <param name="zoneName">Tên khu vực của tầng.</param>
    /// <returns>Các dòng nhật ký, theo thứ tự Khu vực, Mã, Tên, Thứ tự, Trạng thái.</returns>
    private static List<string> BuildCreateLogLines(Floor data, string zoneName)
        =>
        [
            $"Khu vực: (trống) → {ChangeLogText.Quote(zoneName)}",
            $"Mã: (trống) → {ChangeLogText.Quote(data.Code)}",
            $"Tên: (trống) → {ChangeLogText.Quote(data.Name)}",
            $"Thứ tự: (trống) → {data.Order}",
            $"Trạng thái: (trống) → {ChangeLogText.FlagText(data.Status, "Sử dụng", "Ngừng sử dụng")}",
        ];

    /// <summary>
    /// Hàm làm gì: so entity hiện có với lệnh sửa và dựng MỘT dòng nhật ký "trường: cũ → mới" cho mỗi trường thực sự đổi (A-67). Phải gọi TRƯỚC khi ánh xạ lệnh đè lên entity. Khu vực KHÔNG nằm ở đây (bất biến — R-02-03-2).
    /// </summary>
    /// <param name="before">Entity hiện có (giá trị cũ).</param>
    /// <param name="after">Lệnh sửa (giá trị mới; Thứ tự / Trạng thái đã được kiểm khác null ở đầu Edit).</param>
    /// <returns>Các dòng nhật ký; rỗng = không trường nào đổi.</returns>
    private static List<string> BuildChangeLines(Floor before, EditFloorCommand after)
    {
        var lines = new List<string>();
        if (!string.Equals(before.Code, after.Code, StringComparison.Ordinal))
            lines.Add($"Mã: {ChangeLogText.Quote(before.Code)} → {ChangeLogText.Quote(after.Code)}");
        if (!string.Equals(before.Name, after.Name, StringComparison.Ordinal))
            lines.Add($"Tên: {ChangeLogText.Quote(before.Name)} → {ChangeLogText.Quote(after.Name)}");
        if (after.Order is { } order && before.Order != order)
            lines.Add($"Thứ tự: {before.Order} → {order}");
        if (after.Status is { } newStatus && before.Status != newStatus)
            lines.Add($"Trạng thái: {ChangeLogText.FlagText(before.Status, "Sử dụng", "Ngừng sử dụng")} → {ChangeLogText.FlagText(newStatus, "Sử dụng", "Ngừng sử dụng")}");
        return lines;
    }
}
