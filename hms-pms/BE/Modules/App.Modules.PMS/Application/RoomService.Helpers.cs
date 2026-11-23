using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀM DÙNG CHUNG của <see cref="RoomService"/> (chỉ hàm riêng — không phải API công khai): kiểm bắt buộc / miền, nạp + kiểm ba khoá ngoại, kiểm trùng Mã, câu báo chặn, nạp tên cha theo lô, ánh xạ DTO, dựng dòng nhật ký «trường: cũ → mới» (A-67), phát EV-31.
/// Cỡ trang / cột sắp / chữ nhật ký dùng helper CỦA LÕI (<c>ListStandard</c>, <c>ChangeLogText</c> — không chép lại; lessons #2).
/// </summary>
public partial class RoomService
{
    /// <summary>Khu vực rút gọn (chỉ cột cần).</summary>
    private sealed record ZoneRow(int Id, string Code, string Name, bool Status, EZoneType Type);

    /// <summary>Tầng rút gọn (chỉ cột cần).</summary>
    private sealed record FloorRow(int Id, int ZoneId, string Code, string Name, bool Status);

    /// <summary>Loại phòng rút gọn (chỉ cột cần).</summary>
    private sealed record TypeRow(int Id, string Code, string Name, bool Status);

    /// <summary>Bộ ba cha của một phòng (khu vực · tầng · loại phòng).</summary>
    private sealed record RoomParents(ZoneRow Zone, FloorRow Floor, TypeRow RoomType);

    /// <summary>Hàm làm gì: câu báo chặn xoá khi còn tham chiếu (IN_USE; R-02-05-14) — nguyên văn hợp đồng, dùng chung cho Xoá và hộp xác nhận.</summary>
    /// <param name="count">Tổng số dòng tham chiếu.</param>
    /// <returns>Câu «Không thể xoá vì đã có N bản ghi khác sử dụng».</returns>
    private static string InUseMessage(int count) => $"Không thể xoá vì đã có {count} bản ghi khác sử dụng";

    /// <summary>Hàm làm gì: câu báo khoá ô Mã (CODE_LOCKED; R-02-05-13).</summary>
    /// <param name="count">Tổng số dòng tham chiếu.</param>
    /// <returns>Câu «Không thể đổi vì đã có N bản ghi khác sử dụng».</returns>
    private static string CodeLockedMessage(int count) => $"Không thể đổi vì đã có {count} bản ghi khác sử dụng";

    /// <summary>
    /// Hàm làm gì: kiểm bắt buộc + độ dài của Mã rồi miền Thứ tự (0..9999) ở MÁY CHỦ — rỗng / quá dài / thiếu / ngoài miền ⇒ lỗi dưới đúng ô (R-02-05-2/8). Che đường gọi trực tiếp dịch vụ (đường API đã bị chặn bởi <c>[Required]</c> / <c>[MaxLength]</c> / <c>[Range]</c>).
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu của phản hồi.</typeparam>
    /// <param name="code">Mã đã cắt khoảng trắng.</param>
    /// <param name="order">Thứ tự client gửi (<c>null</c> = bỏ trống).</param>
    /// <returns>Phản hồi lỗi kèm khoá trường, hoặc <c>null</c> = hợp lệ.</returns>
    private static APIResponse<T>? ValidateInput<T>(string code, int? order)
    {
        if (string.IsNullOrWhiteSpace(code))
            return APIResponseWith<T>.WithMessage(false, "Mã không được để trống", nameof(CreateRoomCommand.Code));
        if (code.Length > CodeMaxLength)
            return APIResponseWith<T>.WithMessage(false, $"Mã tối đa {CodeMaxLength} ký tự", nameof(CreateRoomCommand.Code));
        if (order is not (>= OrderMin and <= OrderMax))
            return APIResponseWith<T>.WithMessage(false, MSG_ORDER, nameof(CreateRoomCommand.Order));
        return null;
    }

    /// <summary>Hàm làm gì: kiểm ba khoá ngoại có giá trị dương (không âm thầm 0 — decisions Floor #17). Trả về: phản hồi lỗi dưới ô tương ứng hoặc <c>null</c>.</summary>
    /// <typeparam name="T">Kiểu dữ liệu của phản hồi.</typeparam>
    /// <param name="zoneId">Khu vực.</param>
    /// <param name="floorId">Tầng.</param>
    /// <param name="roomTypeId">Loại phòng.</param>
    /// <returns>Lỗi hoặc <c>null</c>.</returns>
    private static APIResponse<T>? RequireForeignKeys<T>(int? zoneId, int? floorId, int? roomTypeId)
    {
        if (zoneId is not > 0)
            return APIResponseWith<T>.WithMessage(false, "Khu vực không được để trống", nameof(CreateRoomCommand.ZoneId));
        if (floorId is not > 0)
            return APIResponseWith<T>.WithMessage(false, "Tầng không được để trống", nameof(CreateRoomCommand.FloorId));
        if (roomTypeId is not > 0)
            return APIResponseWith<T>.WithMessage(false, "Loại phòng không được để trống", nameof(CreateRoomCommand.RoomTypeId));
        return null;
    }

    /// <summary>
    /// Hàm làm gì: kiểm ba khoá ngoại CÙNG KHÁCH SẠN bằng <c>RequireSameHotelAsync</c> (khách sạn khác ⇒ <c>HotelAccessDeniedException</c> ⇒ 403; không tồn tại ⇒ lỗi dưới đúng ô — A-84 mục 2), nạp Mã / Tên / Trạng thái của cha và kiểm TẦNG THUỘC KHU VỰC đã chọn (R-02-05-5).
    /// Tham số: ba Id; <paramref name="ct"/> — token huỷ. Trả về: (lỗi, bộ ba cha) — đúng MỘT trong hai khác <c>null</c>. Tác dụng phụ: ba lần kiểm + ba truy vấn đọc, không ghi.
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu của phản hồi.</typeparam>
    /// <param name="zoneId">Khu vực.</param>
    /// <param name="floorId">Tầng.</param>
    /// <param name="roomTypeId">Loại phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <param name="requireFloorInZone">Có coi «tầng không thuộc khu vực» là lỗi dưới ô Tầng không (Thêm / Sửa: có; Xem trước theo dải: không — thành dòng Chặn, R-02-05-25).</param>
    /// <returns>(lỗi, bộ ba cha).</returns>
    private async Task<(APIResponse<T>? Error, RoomParents? Parents)> LoadParentsAsync<T>(int zoneId, int floorId, int roomTypeId, CancellationToken ct, bool requireFloorInZone = true)
    {
        try { await _zoneRepository.RequireSameHotelAsync(zoneId, ct); }
        catch (HotelReferenceNotFoundException) { return (APIResponseWith<T>.WithMessage(false, "Khu vực không tồn tại", nameof(CreateRoomCommand.ZoneId)), null); }
        try { await _floorRepository.RequireSameHotelAsync(floorId, ct); }
        catch (HotelReferenceNotFoundException) { return (APIResponseWith<T>.WithMessage(false, "Tầng không tồn tại", nameof(CreateRoomCommand.FloorId)), null); }
        try { await _roomTypeRepository.RequireSameHotelAsync(roomTypeId, ct); }
        catch (HotelReferenceNotFoundException) { return (APIResponseWith<T>.WithMessage(false, "Loại phòng không tồn tại", nameof(CreateRoomCommand.RoomTypeId)), null); }

        var parents = await LoadParentNamesAsync(zoneId, floorId, roomTypeId, ct);
        // [Guard] Tầng phải THUỘC khu vực đã chọn — đổi khu vực mà giữ tầng cũ ⇒ từ chối dưới ô Tầng (R-02-05-5).
        if (requireFloorInZone && parents.Floor.ZoneId != zoneId)
            return (APIResponseWith<T>.WithMessage(false, "Tầng không thuộc khu vực đã chọn", nameof(CreateRoomCommand.FloorId)), null);
        return (null, parents);
    }

    /// <summary>
    /// Hàm làm gì: nạp Mã / Tên / Trạng thái của ba cha bằng ba truy vấn chiếu cột qua repository CÓ PHẠM VI (<c>SearchAsync</c> chỉ LỌC — không ném 403; cha không còn ⇒ dòng rỗng). Dùng cho kiểm cha, tên ở DTO / nhật ký.
    /// </summary>
    /// <param name="zoneId">Khu vực.</param>
    /// <param name="floorId">Tầng.</param>
    /// <param name="roomTypeId">Loại phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bộ ba cha (cha không tìm thấy ⇒ dòng rỗng, Trạng thái false).</returns>
    private async Task<RoomParents> LoadParentNamesAsync(int zoneId, int floorId, int roomTypeId, CancellationToken ct)
    {
        var zones = await ZoneRowsAsync([zoneId], ct);
        var floors = await FloorRowsAsync([floorId], ct);
        var types = await TypeRowsAsync([roomTypeId], ct);
        return new RoomParents(
            zones.GetValueOrDefault(zoneId) ?? new ZoneRow(zoneId, string.Empty, string.Empty, false, EZoneType.Hotel),
            floors.GetValueOrDefault(floorId) ?? new FloorRow(floorId, 0, string.Empty, string.Empty, false),
            types.GetValueOrDefault(roomTypeId) ?? new TypeRow(roomTypeId, string.Empty, string.Empty, false));
    }

    /// <summary>Hàm làm gì: nạp khu vực theo lô bằng MỘT truy vấn chiếu cột (có phạm vi). Trả về: «Id → dòng», chỉ gồm khu vực tìm thấy trong khách sạn của request.</summary>
    /// <param name="ids">Các Id khu vực.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Từ điển khu vực.</returns>
    private async Task<Dictionary<int, ZoneRow>> ZoneRowsAsync(IReadOnlyCollection<int> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0)
            return [];
        var rows = await _zoneRepository.SearchAsync(x => list.Contains(x.Id), select: x => new { x.Id, x.Code, x.Name, x.Status, x.Type }, cancellationToken: ct);
        return rows.ToDictionary(x => x.Id, x => new ZoneRow(x.Id, x.Code, x.Name, x.Status, x.Type));
    }

    /// <summary>Hàm làm gì: nạp tầng theo lô bằng MỘT truy vấn chiếu cột (có phạm vi). Trả về: «Id → dòng».</summary>
    /// <param name="ids">Các Id tầng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Từ điển tầng.</returns>
    private async Task<Dictionary<int, FloorRow>> FloorRowsAsync(IReadOnlyCollection<int> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0)
            return [];
        var rows = await _floorRepository.SearchAsync(x => list.Contains(x.Id), select: x => new { x.Id, x.ZoneId, x.Code, x.Name, x.Status }, cancellationToken: ct);
        return rows.ToDictionary(x => x.Id, x => new FloorRow(x.Id, x.ZoneId, x.Code, x.Name, x.Status));
    }

    /// <summary>Hàm làm gì: nạp loại phòng theo lô bằng MỘT truy vấn chiếu cột (có phạm vi). Trả về: «Id → dòng».</summary>
    /// <param name="ids">Các Id loại phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Từ điển loại phòng.</returns>
    private async Task<Dictionary<int, TypeRow>> TypeRowsAsync(IReadOnlyCollection<int> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0)
            return [];
        var rows = await _roomTypeRepository.SearchAsync(x => list.Contains(x.Id), select: x => new { x.Id, x.Code, x.Name, x.Status }, cancellationToken: ct);
        return rows.ToDictionary(x => x.Id, x => new TypeRow(x.Id, x.Code, x.Name, x.Status));
    }

    /// <summary>
    /// Hàm làm gì: kiểm các cha ở trạng thái cho phép. <paramref name="reenable"/> = false (Thêm / Sửa): khu vực mới phải loại <c>Hotel</c> + đang Sử dụng, tầng / loại phòng mới đang Sử dụng — «X [Mã] đã ngừng sử dụng» dưới ô tương ứng (R-02-05-5);
    /// = true (BẬT LẠI phòng): cả ba phải đang Sử dụng — «Hãy dùng lại [khu vực, tầng hoặc loại phòng] [Mã] trước» dưới ô Trạng thái (R-02-05-12).
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu của phản hồi.</typeparam>
    /// <param name="parents">Bộ ba cha đã nạp.</param>
    /// <param name="zone">Có kiểm khu vực không.</param>
    /// <param name="floor">Có kiểm tầng không.</param>
    /// <param name="roomType">Có kiểm loại phòng không.</param>
    /// <param name="reenable">Đang bật lại phòng.</param>
    /// <returns>Lỗi hoặc <c>null</c> = cho qua.</returns>
    private static APIResponse<T>? CheckParentsActive<T>(RoomParents parents, bool zone, bool floor, bool roomType, bool reenable)
    {
        if (zone && !reenable && parents.Zone.Type != EZoneType.Hotel)
            return APIResponseWith<T>.WithMessage(false, "Khu vực phải thuộc loại Hotel (khu phòng nghỉ)", nameof(CreateRoomCommand.ZoneId));
        if (zone && !parents.Zone.Status)
            return reenable
                ? APIResponseWith<T>.WithMessage(false, $"Hãy dùng lại khu vực {parents.Zone.Code} trước", nameof(EditRoomCommand.Status))
                : APIResponseWith<T>.WithMessage(false, $"Khu vực {parents.Zone.Code} đã ngừng sử dụng", nameof(CreateRoomCommand.ZoneId));
        if (floor && !parents.Floor.Status)
            return reenable
                ? APIResponseWith<T>.WithMessage(false, $"Hãy dùng lại tầng {parents.Floor.Code} trước", nameof(EditRoomCommand.Status))
                : APIResponseWith<T>.WithMessage(false, $"Tầng {parents.Floor.Code} đã ngừng sử dụng", nameof(CreateRoomCommand.FloorId));
        if (roomType && !parents.RoomType.Status)
            return reenable
                ? APIResponseWith<T>.WithMessage(false, $"Hãy dùng lại loại phòng {parents.RoomType.Code} trước", nameof(EditRoomCommand.Status))
                : APIResponseWith<T>.WithMessage(false, $"Loại phòng {parents.RoomType.Code} đã ngừng sử dụng", nameof(CreateRoomCommand.RoomTypeId));
        return null;
    }

    /// <summary>
    /// Hàm làm gì: kiểm trùng Mã THEO KHÁCH SẠN, không phân biệt hoa thường, kể cả phòng Ngừng sử dụng, loại trừ <paramref name="excludeId"/> khi sửa (R-02-05-3/4). Đi qua <c>DuplicateValidator</c> của lõi trên repository có phạm vi (câu «Mã phòng 'X' đã tồn tại», khoá trường <c>Code</c>).
    /// </summary>
    /// <param name="code">Mã đã cắt.</param>
    /// <param name="excludeId">Id loại trừ (chính bản ghi khi sửa), <c>null</c> khi thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>(câu báo, khoá trường) của lỗi trùng; <c>null</c> = không trùng.</returns>
    private async Task<(string Message, string? Field)?> FindDuplicateCodeAsync(string code, int? excludeId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var dup = await DuplicateValidator.ValidateFields<Room>(_repository, (x => x.Code, code, "Mã phòng", excludeId));
        return dup == null ? null : (dup.Message, dup.Field);
    }

    /// <summary>Hàm làm gì: dựng các dòng nhật ký của lần THÊM — MỘT dòng cho mỗi trường «trường: (trống) → giá trị» (A-67): Khu vực · Tầng · Loại phòng (ghi bằng Tên) · Mã · Thứ tự · Trạng thái.</summary>
    /// <param name="data">Phòng vừa lưu.</param>
    /// <param name="parents">Bộ ba cha (tên).</param>
    /// <returns>Các dòng nhật ký.</returns>
    private static List<string> BuildCreateLogLines(Room data, RoomParents parents)
        =>
        [
            $"Khu vực: {ChangeLogText.Empty} → {ChangeLogText.Quote(parents.Zone.Name)}",
            $"Tầng: {ChangeLogText.Empty} → {ChangeLogText.Quote(parents.Floor.Name)}",
            $"Loại phòng: {ChangeLogText.Empty} → {ChangeLogText.Quote(parents.RoomType.Name)}",
            $"Mã: {ChangeLogText.Empty} → {ChangeLogText.Quote(data.Code)}",
            $"Thứ tự: {ChangeLogText.Empty} → {data.Order}",
            $"Trạng thái: {ChangeLogText.Empty} → {ChangeLogText.FlagText(data.Status, "Sử dụng", "Ngừng sử dụng")}",
        ];

    /// <summary>
    /// Hàm làm gì: so phòng hiện có với lệnh sửa và dựng MỘT dòng nhật ký «trường: cũ → mới» cho mỗi trường thực sự đổi (A-67). Phải gọi TRƯỚC khi gán lệnh đè lên entity. Khu vực / Tầng / Loại phòng ghi bằng TÊN [AI-PROPOSED].
    /// </summary>
    /// <param name="before">Phòng hiện có (giá trị cũ).</param>
    /// <param name="after">Lệnh sửa (đã kiểm có giá trị).</param>
    /// <param name="oldParents">Cha cũ (tên).</param>
    /// <param name="newParents">Cha mới (tên).</param>
    /// <returns>Các dòng nhật ký; rỗng = không trường nào đổi.</returns>
    private static List<string> BuildChangeLines(Room before, EditRoomCommand after, RoomParents oldParents, RoomParents newParents)
    {
        var lines = new List<string>();
        if (before.ZoneId != after.ZoneId)
            lines.Add($"Khu vực: {ChangeLogText.Quote(oldParents.Zone.Name)} → {ChangeLogText.Quote(newParents.Zone.Name)}");
        if (before.FloorId != after.FloorId)
            lines.Add($"Tầng: {ChangeLogText.Quote(oldParents.Floor.Name)} → {ChangeLogText.Quote(newParents.Floor.Name)}");
        if (before.RoomTypeId != after.RoomTypeId)
            lines.Add($"Loại phòng: {ChangeLogText.Quote(oldParents.RoomType.Name)} → {ChangeLogText.Quote(newParents.RoomType.Name)}");
        if (!string.Equals(before.Code, after.Code, StringComparison.Ordinal))
            lines.Add($"Mã: {ChangeLogText.Quote(before.Code)} → {ChangeLogText.Quote(after.Code)}");
        if (after.Order is { } order && before.Order != order)
            lines.Add($"Thứ tự: {before.Order} → {order}");
        if (after.Status is { } status && before.Status != status)
            lines.Add($"Trạng thái: {ChangeLogText.FlagText(before.Status, "Sử dụng", "Ngừng sử dụng")} → {ChangeLogText.FlagText(status, "Sử dụng", "Ngừng sử dụng")}");
        return lines;
    }

    /// <summary>Hàm làm gì: phát EV-31 cho MỘT phòng qua <see cref="IEventPublisher"/> (R-02-05-16/17; <c>BatchId</c> luôn trống ở #11). Tác dụng phụ: ghi log / hàng đợi sự kiện của bộ phát.</summary>
    /// <param name="room">Phòng (loại phòng HIỆN TẠI của sự kiện lấy từ đây).</param>
    /// <param name="changeType">Một trong <see cref="RoomChangedEvent"/> hằng.</param>
    /// <param name="oldRoomTypeId">Loại phòng cũ (chỉ khi đổi loại).</param>
    /// <param name="oldCode">Mã cũ (chỉ khi xoá).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private Task PublishAsync(Room room, string changeType, int? oldRoomTypeId, string? oldCode, CancellationToken ct)
        => _events.PublishAsync(new RoomChangedEvent(room.HotelId, room.Id, room.RoomTypeId, oldRoomTypeId, changeType, oldCode, BatchId: null), ct);

    /// <summary>
    /// Hàm làm gì: ánh xạ phòng sang <see cref="RoomDTO"/>, gắn tên khu vực / tầng / loại phòng (đã biết thì truyền vào, chưa thì tra), số tham chiếu DC-12 (khi <paramref name="withReferences"/>) và người tạo / sửa qua <see cref="IUserMappingService"/>.
    /// </summary>
    /// <param name="entity">Phòng nguồn.</param>
    /// <param name="parents">Bộ ba cha đã biết, hoặc <c>null</c> để tra.</param>
    /// <param name="withReferences">Có điền <c>ReferenceCount</c> không (chỉ GetById).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>DTO đã gắn tên và người tạo / sửa.</returns>
    private async Task<RoomDTO> ToDtoAsync(Room entity, RoomParents? parents, bool withReferences, CancellationToken ct)
    {
        var dto = _mapper.Map<RoomDTO>(entity);
        var p = parents is { } known && known.Zone.Id == entity.ZoneId && known.Floor.Id == entity.FloorId && known.RoomType.Id == entity.RoomTypeId
            ? known
            : await LoadParentNamesAsync(entity.ZoneId, entity.FloorId, entity.RoomTypeId, ct);
        dto.ZoneName = p.Zone.Name;
        dto.FloorName = p.Floor.Name;
        dto.RoomTypeName = p.RoomType.Name;
        if (withReferences)
            dto.ReferenceCount = (await _referenceCounter.CountAsync([entity.Id], ct)).Total(entity.Id);
        await _userMapping.MapUserObjectAsync<RoomDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>Hàm làm gì: gắn <c>ZoneName</c> / <c>FloorName</c> / <c>RoomTypeName</c> cho cả trang DTO bằng BA truy vấn (không N+1). Cha không còn / lệch ⇒ để rỗng.</summary>
    /// <param name="items">Các dòng DTO (có thể null / rỗng).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private async Task HydrateNamesAsync(List<RoomDTO>? items, CancellationToken ct)
    {
        if (items == null || items.Count == 0)
            return;

        var zones = await ZoneRowsAsync(items.Select(x => x.ZoneId).ToList(), ct);
        var floors = await FloorRowsAsync(items.Select(x => x.FloorId).ToList(), ct);
        var types = await TypeRowsAsync(items.Select(x => x.RoomTypeId).ToList(), ct);
        foreach (var item in items)
        {
            item.ZoneName = zones.TryGetValue(item.ZoneId, out var zone) ? zone.Name : string.Empty;
            item.FloorName = floors.TryGetValue(item.FloorId, out var floor) ? floor.Name : string.Empty;
            item.RoomTypeName = types.TryGetValue(item.RoomTypeId, out var type) ? type.Name : string.Empty;
        }
    }

    /// <summary>Hàm làm gì: lấy cột sắp xếp ĐẦU TIÊN nằm trong danh sách cho phép (cột lạ rơi về mặc định). Trả về: tên cột hoặc rỗng.</summary>
    /// <param name="sortBy">Chuỗi <c>SortBy</c> client gửi.</param>
    /// <returns>Cột sắp xếp hợp lệ đầu tiên.</returns>
    private static string FirstSortColumn(string? sortBy)
    {
        var valid = ListStandard.ValidateSortBy(sortBy, _sortableFields);
        return valid.Length == 0 ? string.Empty : valid.Split(',')[0].Trim();
    }
}
