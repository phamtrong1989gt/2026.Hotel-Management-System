using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀM DÙNG CHUNG (riêng) của <see cref="TicketPriceEALCheckInService"/>: phản hồi lỗi, trùng tên và tên mặc định, tắt bảng đang áp dụng khác, chép mốc, nhật ký, EV-22, tra tên loại phòng / nhóm, dựng DTO.
/// </summary>
public partial class TicketPriceEALCheckInService
{
    /// <summary>Độ dài tối đa của tên bảng (R-04-03-5).</summary>
    private const int NameMaxLength = 200;

    /// <summary>Hàm làm gì: dựng phản hồi lỗi kèm khoá trường (nếu có). Tham số: <paramref name="message"/>, <paramref name="field"/>. Trả về: phản hồi <c>Status = false</c>. Tác dụng phụ: không.</summary>
    private static APIResponse<TicketPriceEALTableDTO> Fail(string message, string? field = null)
        => field is null
            ? APIResponseWith<TicketPriceEALTableDTO>.WithMessage(false, message)
            : APIResponseWith<TicketPriceEALTableDTO>.WithMessage(false, message, field);

    /// <summary>
    /// Hàm làm gì: kiểm tên đã dùng trong khách sạn (loại trừ chính bảng), kể cả bảng đã tắt, không phân biệt hoa thường (R-04-03-6) bằng <c>DuplicateValidator</c> của lõi trên repository có phạm vi.
    /// Tham số: <paramref name="name"/> — tên đã cắt khoảng trắng; <paramref name="excludeId"/>. Trả về: true khi trùng. Tác dụng phụ: một lần đọc.
    /// </summary>
    private async Task<bool> IsNameTakenAsync(string name, int? excludeId)
        => await DuplicateValidator.ValidateFields<TicketPriceEALCheckIn>(_repository, (x => x.Name, name, "Tên", excludeId)) != null;

    /// <summary>
    /// Hàm làm gì: tên mặc định «{loại phòng} · {nhóm}», trùng thì thêm « (2)», « (3)»…, cắt cho vừa 200 ký tự. Tham số: hai tên. Trả về: tên chưa dùng, hoặc <c>null</c> khi đã thử quá 50 số. Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<string?> DefaultNameAsync(string? roomTypeName, string? partnerGroupName)
    {
        var stem = $"{roomTypeName} · {partnerGroupName}";
        for (var number = 1; number <= 50; number++)
        {
            var suffix = number == 1 ? string.Empty : $" ({number})";
            var room = NameMaxLength - suffix.Length;
            var candidate = (stem.Length > room ? stem[..room].TrimEnd() : stem) + suffix;
            if (!await IsNameTakenAsync(candidate, excludeId: null))
                return candidate;
        }

        return null;
    }

    /// <summary>
    /// Hàm làm gì: chụp Id (tăng dần) các bảng ĐANG ÁP DỤNG khác của cùng (loại phòng, nhóm) trong khách sạn, NGOÀI giao dịch và trước lượt ghi đầu tiên — mốc để mọi lượt so lại (R-04-03-12, A-213).
    /// Tham số: <paramref name="model"/> — sửa thì lấy loại phòng / nhóm của bảng đã lưu, tạo mới thì lấy từ lệnh; <paramref name="ct"/>.
    /// Trả về: <c>null</c> khi không xác định được loại phòng / nhóm (bảng không còn, lệnh thiếu) — lượt ghi tự báo lỗi đó. Tác dụng phụ: chỉ đọc, không theo dõi thực thể.
    /// </summary>
    private async Task<IReadOnlyList<int>?> ReadActiveSiblingIdsAsync(SaveTicketPriceEALTableCommand model, CancellationToken ct)
    {
        var id = model.Id.GetValueOrDefault();
        var (roomTypeId, partnerGroupId) = (model.RoomTypeId, model.PartnerGroupId);
        if (id > 0)
        {
            var saved = (await _repository.SearchAsync(x => x.Id == id, select: x => new { x.RoomTypeId, x.PartnerGroupId }, cancellationToken: ct)).FirstOrDefault();
            (roomTypeId, partnerGroupId) = (saved?.RoomTypeId, saved?.PartnerGroupId);
        }

        if (roomTypeId is null || partnerGroupId is null)
            return null;

        var active = await _repository.SearchAsync(
            x => x.RoomTypeId == roomTypeId && x.PartnerGroupId == partnerGroupId && x.IsActive && x.Id != id,
            select: x => new { x.Id },
            cancellationToken: ct);
        return active.Select(x => x.Id).Order().ToList();
    }

    /// <summary>
    /// Hàm làm gì: tắt mọi bảng ĐANG ÁP DỤNG khác của cùng (loại phòng, nhóm) trong khách sạn rồi LƯU NGAY, trước khi bật bảng này (R-04-03-11; chỉ mục duy nhất lọc). Gọi TRONG giao dịch của lệnh lưu.
    /// Tham số: <paramref name="target"/> — bảng sắp áp dụng; <paramref name="write"/> — trạng thái giữ qua các lượt chạy lại; <paramref name="ct"/>.
    /// Trả về: <c>false</c> khi bảng đang áp dụng không còn như bản chụp trước lượt đầu — người khác vừa bật / tắt giữa chừng nên KHÔNG tắt bảng của họ (R-04-03-12, A-213).
    /// Tác dụng phụ: UPDATE <c>IsActive</c> + mốc sửa + một dòng nhật ký cho mỗi bảng bị tắt (R-04-03-41).
    /// </summary>
    private async Task<bool> DeactivateSiblingsAsync(TicketPriceEALCheckIn target, TicketPriceEALTableWrite write, CancellationToken ct)
    {
        var siblings = await _repository.SearchAsync(
            false,   // theo dõi để cập nhật
            x => x.RoomTypeId == target.RoomTypeId && x.PartnerGroupId == target.PartnerGroupId && x.IsActive && x.Id != target.Id,
            cancellationToken: ct);
        if (write.ActiveSeen is { } before && !before.SequenceEqual(siblings.Select(x => x.Id).Order()))
            return false;
        if (siblings.Count == 0)
            return true;

        foreach (var sibling in siblings)
        {
            sibling.IsActive = false;
            sibling.UpdatedDate = CatalogEditStamp.Next(sibling.UpdatedDate, sibling.CreatedDate);   // mốc KHÔNG lùi (A-141)
            sibling.UpdatedUser = _currentUser.UserId;
            _repository.Update(sibling);
            await WriteLogAsync(sibling, [RatePriceChangeLog.ActiveChange(true, false)]);
        }

        await _repository.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>Hàm làm gì: xếp mốc đã kiểm theo loại rồi giờ (thứ tự chèn ổn định). Tham số: <paramref name="tiers"/>. Tác dụng phụ: không.</summary>
    private static IEnumerable<TicketPriceEALTierCommand> Ordered(IEnumerable<TicketPriceEALTierCommand> tiers)
        => tiers.OrderBy(x => x.Type).ThenBy(x => x.Hour);

    /// <summary>Hàm làm gì: chép giờ + bảy giá của mốc ĐÃ KIỂM lên bản ghi và đặt cờ NET (R-04-03-20). Tham số: <paramref name="item"/>, <paramref name="tier"/>. Tác dụng phụ: đổi đối tượng trong bộ nhớ.</summary>
    private static void Apply(TicketPriceEALCheckInItem item, TicketPriceEALTierCommand tier)
    {
        item.Hour = tier.Hour!.Value;
        item.PriceMonday = tier.PriceMonday!.Value;
        item.PriceTuesday = tier.PriceTuesday!.Value;
        item.PriceWednesday = tier.PriceWednesday!.Value;
        item.PriceThursday = tier.PriceThursday!.Value;
        item.PriceFriday = tier.PriceFriday!.Value;
        item.PriceSaturday = tier.PriceSaturday!.Value;
        item.PriceSunday = tier.PriceSunday!.Value;
        item.IsNET = true;
    }

    /// <summary>Hàm làm gì: dựng mốc mới của một bảng từ mốc đã kiểm. Tham số: <paramref name="headerId"/>, <paramref name="tier"/>. Trả về: bản ghi chưa lưu. Tác dụng phụ: không.</summary>
    private static TicketPriceEALCheckInItem NewItem(int headerId, TicketPriceEALTierCommand tier)
    {
        var item = new TicketPriceEALCheckInItem { TicketPriceEALCheckInId = headerId, Type = tier.Type!.Value };
        Apply(item, tier);
        return item;
    }

    /// <summary>Hàm làm gì: ghi các dòng nhật ký DƯỚI Id bảng, kể cả dòng của mốc (R-04-03-41; khách sạn của dòng là khách sạn của vai trò). Tham số: <paramref name="header"/>, <paramref name="lines"/>. Tác dụng phụ: ghi adm.Log.</summary>
    private async Task WriteLogAsync(TicketPriceEALCheckIn header, IEnumerable<string> lines)
    {
        foreach (var line in lines)
            await _logService.AddLogAsync(LogObjectName, header.Id, line);
    }

    /// <summary>Hàm làm gì: phát EV-22 — bộ giá EAL, đúng loại phòng và nhóm, khoảng ngày trống (R-04-03-40). Gọi TRONG giao dịch ghi (lỗi ⇒ rollback).</summary>
    private Task PublishPriceChangedAsync(TicketPriceEALCheckIn header, CancellationToken ct)
        => _events.PublishAsync(new RatePriceChangedEvent(header.HotelId, RatePriceChangedEvent.Eal, [header.RoomTypeId], header.PartnerGroupId, null, null), ct);

    /// <summary>
    /// Hàm làm gì: tra tên loại phòng và nhóm đối tác của một tập bảng bằng HAI truy vấn gom (repository có phạm vi; nhóm chỉ đọc Id + Tên — R-04-03-3). Trả về: hai từ điển «Id → Tên». Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<(Dictionary<int, string> RoomTypes, Dictionary<int, string> PartnerGroups)> LoadNamesAsync(IReadOnlyCollection<TicketPriceEALCheckIn> headers, CancellationToken ct)
    {
        var roomTypeIds = headers.Select(x => x.RoomTypeId).Distinct().ToList();
        var partnerGroupIds = headers.Select(x => x.PartnerGroupId).Distinct().ToList();
        if (roomTypeIds.Count == 0)
            return ([], []);

        var roomTypes = await _roomTypeRepository.SearchAsync(x => roomTypeIds.Contains(x.Id), select: x => new { x.Id, x.Name }, cancellationToken: ct);
        var partnerGroups = await _partnerGroupRepository.SearchAsync(x => partnerGroupIds.Contains(x.Id), select: x => new { x.Id, x.Name }, cancellationToken: ct);
        return (roomTypes.ToDictionary(x => x.Id, x => x.Name), partnerGroups.ToDictionary(x => x.Id, x => x.Name));
    }

    /// <summary>Hàm làm gì: dựng DTO của một bảng kèm mốc — đến sớm trước, về muộn sau, giờ tăng dần. Tham số: <paramref name="header"/>, <paramref name="items"/>. Tác dụng phụ: không.</summary>
    private TicketPriceEALTableDTO ToTableDto(TicketPriceEALCheckIn header, IEnumerable<TicketPriceEALCheckInItem> items)
    {
        var dto = _mapper.Map<TicketPriceEALTableDTO>(header);
        dto.Items = items.OrderBy(x => x.Type).ThenBy(x => x.Hour).Select(x => _mapper.Map<TicketPriceEALCheckInItemDTO>(x)).ToList();
        return dto;
    }
}
