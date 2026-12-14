using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀM DÙNG CHUNG (riêng) của <see cref="TicketPriceForHourService"/>: phản hồi lỗi, trùng tên và tên mặc định, tắt bảng đang áp dụng khác, chép mốc, nhật ký, EV-22, tra tên loại phòng / nhóm, dựng DTO.
/// </summary>
public partial class TicketPriceForHourService
{
    /// <summary>Độ dài tối đa của tên bảng (R-04-02-5).</summary>
    private const int NameMaxLength = 200;

    /// <summary>Hàm làm gì: dựng phản hồi lỗi kèm khoá trường (nếu có). Tham số: <paramref name="message"/>, <paramref name="field"/>. Trả về: phản hồi <c>Status = false</c>. Tác dụng phụ: không.</summary>
    private static APIResponse<TicketPriceForHourTableDTO> Fail(string message, string? field = null)
        => field is null
            ? APIResponseWith<TicketPriceForHourTableDTO>.WithMessage(false, message)
            : APIResponseWith<TicketPriceForHourTableDTO>.WithMessage(false, message, field);

    /// <summary>
    /// Hàm làm gì: kiểm tên đã dùng trong khách sạn (loại trừ chính bảng), kể cả bảng đã tắt, không phân biệt hoa thường (R-04-02-6) bằng <c>DuplicateValidator</c> của lõi trên repository có phạm vi.
    /// Tham số: <paramref name="name"/> — tên đã cắt khoảng trắng; <paramref name="excludeId"/>. Trả về: true khi trùng. Tác dụng phụ: một lần đọc.
    /// </summary>
    private async Task<bool> IsNameTakenAsync(string name, int? excludeId)
        => await DuplicateValidator.ValidateFields<TicketPriceForHour>(_repository, (x => x.Name, name, "Tên", excludeId)) != null;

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
    /// Hàm làm gì: tắt mọi bảng ĐANG ÁP DỤNG khác của cùng (loại phòng, nhóm) trong khách sạn rồi LƯU NGAY, trước khi bật bảng này (R-04-02-11; chỉ mục duy nhất lọc). Gọi TRONG giao dịch của lệnh lưu.
    /// Tham số: <paramref name="target"/> — bảng sắp áp dụng; <paramref name="ct"/>. Trả về: tác vụ. Tác dụng phụ: UPDATE <c>IsActive</c> + mốc sửa + một dòng nhật ký cho mỗi bảng bị tắt (R-04-02-42).
    /// </summary>
    private async Task DeactivateSiblingsAsync(TicketPriceForHour target, CancellationToken ct)
    {
        var siblings = await _repository.SearchAsync(
            false,   // theo dõi để cập nhật
            x => x.RoomTypeId == target.RoomTypeId && x.PartnerGroupId == target.PartnerGroupId && x.IsActive && x.Id != target.Id,
            cancellationToken: ct);
        if (siblings.Count == 0)
            return;

        foreach (var sibling in siblings)
        {
            sibling.IsActive = false;
            sibling.UpdatedDate = CatalogEditStamp.Next(sibling.UpdatedDate, sibling.CreatedDate);   // mốc KHÔNG lùi (A-141)
            sibling.UpdatedUser = _currentUser.UserId;
            _repository.Update(sibling);
            await WriteLogAsync(sibling, [RatePriceChangeLog.ActiveChange(true, false)]);
        }

        await _repository.SaveChangesAsync(ct);
    }

    /// <summary>Hàm làm gì: chép giờ + bảy giá của mốc ĐÃ KIỂM lên bản ghi và đặt cờ NET (R-04-02-19). Tham số: <paramref name="item"/>, <paramref name="tier"/>. Tác dụng phụ: đổi đối tượng trong bộ nhớ.</summary>
    private static void Apply(TicketPriceForHourItem item, TicketPriceForHourTierCommand tier)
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
    private static TicketPriceForHourItem NewItem(int headerId, TicketPriceForHourTierCommand tier)
    {
        var item = new TicketPriceForHourItem { TicketPriceForHourId = headerId };
        Apply(item, tier);
        return item;
    }

    /// <summary>Hàm làm gì: ghi các dòng nhật ký DƯỚI Id bảng, kể cả dòng của mốc (R-04-02-42; khách sạn của dòng là khách sạn của vai trò). Tham số: <paramref name="header"/>, <paramref name="lines"/>. Tác dụng phụ: ghi adm.Log.</summary>
    private async Task WriteLogAsync(TicketPriceForHour header, IEnumerable<string> lines)
    {
        foreach (var line in lines)
            await _logService.AddLogAsync(LogObjectName, header.Id, line);
    }

    /// <summary>Hàm làm gì: phát EV-22 — bộ giá Hour, đúng loại phòng và nhóm, khoảng ngày trống (R-04-02-41). Gọi TRONG giao dịch ghi (lỗi ⇒ rollback).</summary>
    private Task PublishPriceChangedAsync(TicketPriceForHour header, CancellationToken ct)
        => _events.PublishAsync(new RatePriceChangedEvent(header.HotelId, RatePriceChangedEvent.Hour, [header.RoomTypeId], header.PartnerGroupId, null, null), ct);

    /// <summary>
    /// Hàm làm gì: tra tên loại phòng và nhóm đối tác của một tập bảng bằng HAI truy vấn gom (repository có phạm vi; nhóm chỉ đọc Id + Tên — R-04-02-3). Trả về: hai từ điển «Id → Tên». Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<(Dictionary<int, string> RoomTypes, Dictionary<int, string> PartnerGroups)> LoadNamesAsync(IReadOnlyCollection<TicketPriceForHour> headers, CancellationToken ct)
    {
        var roomTypeIds = headers.Select(x => x.RoomTypeId).Distinct().ToList();
        var partnerGroupIds = headers.Select(x => x.PartnerGroupId).Distinct().ToList();
        if (roomTypeIds.Count == 0)
            return ([], []);

        var roomTypes = await _roomTypeRepository.SearchAsync(x => roomTypeIds.Contains(x.Id), select: x => new { x.Id, x.Name }, cancellationToken: ct);
        var partnerGroups = await _partnerGroupRepository.SearchAsync(x => partnerGroupIds.Contains(x.Id), select: x => new { x.Id, x.Name }, cancellationToken: ct);
        return (roomTypes.ToDictionary(x => x.Id, x => x.Name), partnerGroups.ToDictionary(x => x.Id, x => x.Name));
    }

    /// <summary>Hàm làm gì: dựng DTO của một bảng kèm mốc, giờ tăng dần. Tham số: <paramref name="header"/>, <paramref name="items"/>. Tác dụng phụ: không.</summary>
    private TicketPriceForHourTableDTO ToTableDto(TicketPriceForHour header, IEnumerable<TicketPriceForHourItem> items)
    {
        var dto = _mapper.Map<TicketPriceForHourTableDTO>(header);
        dto.Items = items.OrderBy(x => x.Hour).Select(x => _mapper.Map<TicketPriceForHourItemDTO>(x)).ToList();
        return dto;
    }
}
