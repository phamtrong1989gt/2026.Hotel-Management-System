using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀM DÙNG CHUNG (riêng) của <see cref="TicketPriceEALCheckInService"/>: phản hồi lỗi, trùng tên, tắt tiêu đề đang bật khác, chặn xoá, phát EV-22, tra tên loại phòng / nhóm, dựng DTO chi tiết.
/// </summary>
public partial class TicketPriceEALCheckInService
{
    /// <summary>Hàm làm gì: dựng phản hồi lỗi kèm khoá trường (nếu có) để giao diện đặt lỗi dưới đúng ô. Tham số: <paramref name="message"/>, <paramref name="field"/>. Trả về: phản hồi <c>Status = false</c>. Tác dụng phụ: không.</summary>
    /// <param name="message">Câu báo.</param>
    /// <param name="field">Tên trường (tuỳ chọn).</param>
    /// <returns>Phản hồi lỗi.</returns>
    private static APIResponse<TicketPriceEALCheckInDTO> Fail(string message, string? field = null)
        => field is null
            ? APIResponseWith<TicketPriceEALCheckInDTO>.WithMessage(false, message)
            : APIResponseWith<TicketPriceEALCheckInDTO>.WithMessage(false, message, field);

    /// <summary>
    /// Hàm làm gì: kiểm Tên đã dùng trong khách sạn (loại trừ chính bản ghi), kể cả tiêu đề đã tắt, không phân biệt hoa thường (R-04-03-6) bằng <c>DuplicateValidator</c> của lõi trên repository có phạm vi.
    /// Tham số: <paramref name="name"/> — tên đã cắt khoảng trắng; <paramref name="excludeId"/> — Id loại trừ khi sửa. Trả về: true khi trùng. Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="name">Tên cần kiểm.</param>
    /// <param name="excludeId">Id loại trừ.</param>
    /// <returns>Có trùng hay không.</returns>
    private async Task<bool> IsNameTakenAsync(string name, int? excludeId)
        => await DuplicateValidator.ValidateFields<TicketPriceEALCheckIn>(_repository, (x => x.Name, name, "Tên", excludeId)) != null;

    /// <summary>
    /// Hàm làm gì: tắt mọi tiêu đề ĐANG BẬT khác của cùng (loại phòng, nhóm) trong khách sạn rồi LƯU NGAY, trước khi bật tiêu đề mới (R-04-03-11; chỉ mục duy nhất lọc). Gọi TRONG giao dịch của lệnh bật.
    /// Tham số: <paramref name="target"/> — tiêu đề sắp bật; <paramref name="ct"/>. Trả về: tác vụ. Tác dụng phụ: UPDATE <c>IsActive</c> + <c>UpdatedDate</c> / <c>UpdatedUser</c> + một dòng nhật ký cho mỗi tiêu đề bị tắt (R-04-03-41).
    /// </summary>
    /// <param name="target">Tiêu đề sắp bật.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    private async Task DeactivateSiblingsAsync(TicketPriceEALCheckIn target, CancellationToken ct)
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
            sibling.UpdatedDate = CatalogEditStamp.Next(sibling.UpdatedDate, sibling.CreatedDate);   // mốc KHÔNG lùi (A-141); UpdatedDate là concurrency token ⇒ người khác vừa đổi tiêu đề này ⇒ DbUpdateConcurrencyException ⇒ câu xung đột bật
            sibling.UpdatedUser = _currentUser.UserId;
            _repository.Update(sibling);
            await _logService.AddLogAsync(sibling.Id, RatePriceChangeLog.ActiveChange(true, false));
        }

        await _repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Hàm làm gì: kiểm hai điều chặn xoá một tiêu đề — còn mốc ở một trong hai loại (R-04-03-22, chạy trước) rồi còn bản ghi tham chiếu DC-12 (R-04-03-23). Gọi TRONG giao dịch xoá.
    /// Tham số: <paramref name="headerId"/>, <paramref name="ct"/>. Trả về: «câu báo, mã lỗi» hoặc <c>null</c> = được xoá. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="headerId">Id tiêu đề.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Lý do chặn hoặc <c>null</c>.</returns>
    private async Task<(string Message, string Code)?> CheckDeleteBlockedAsync(int headerId, CancellationToken ct)
    {
        var items = (await _itemRepository.CountByHeaderAsync([headerId], ct)).GetValueOrDefault(headerId);
        if (items > 0)
            return (TicketPriceEALRules.HasItemsMessage(items), CodeHasItems);

        var references = await _referenceCounter.CountHeaderAsync(headerId, ct);
        if (references.Sum(x => x.Count) > 0)
            return (TicketPriceEALRules.InUseMessage(references), CodeInUse);

        return null;
    }

    /// <summary>
    /// Hàm làm gì: phát EV-22 cho một tiêu đề vừa đổi dữ liệu giá — bộ giá EAL, đúng loại phòng và nhóm, khoảng ngày trống (R-04-03-40). Gọi TRONG giao dịch ghi (lỗi ⇒ rollback).
    /// Tham số: <paramref name="header"/>, <paramref name="ct"/>. Trả về: tác vụ. Tác dụng phụ: bên nhận (nếu có) chạy đồng bộ.
    /// </summary>
    /// <param name="header">Tiêu đề đã đổi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất.</returns>
    private Task PublishPriceChangedAsync(TicketPriceEALCheckIn header, CancellationToken ct)
        => _events.PublishAsync(new RatePriceChangedEvent(header.HotelId, RatePriceChangedEvent.Eal, [header.RoomTypeId], header.PartnerGroupId, null, null), ct);

    /// <summary>
    /// Hàm làm gì: tra tên loại phòng và nhóm nguồn khách của một tập tiêu đề bằng HAI truy vấn gom (repository có phạm vi; nhóm chỉ đọc Id + Tên — R-04-03-3).
    /// Tham số: <paramref name="headers"/>, <paramref name="ct"/>. Trả về: hai từ điển «Id → Tên». Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="headers">Các tiêu đề.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tên loại phòng và tên nhóm theo Id.</returns>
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

    /// <summary>
    /// Hàm làm gì: dựng DTO CHI TIẾT: tên tra cứu, người tạo / sửa, cách chọn mốc của khách sạn (chưa có tham số ⇒ mặc định — R-04-03-32), số mốc từng loại và cảnh báo thiếu mốc (R-04-03-31, tính lại mỗi lần gọi).
    /// Tham số: <paramref name="entity"/>, <paramref name="ct"/>. Trả về: DTO. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="entity">Tiêu đề (đã nạp có phạm vi).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>DTO chi tiết.</returns>
    private async Task<TicketPriceEALCheckInDTO> ToDetailDtoAsync(TicketPriceEALCheckIn entity, CancellationToken ct)
    {
        var dto = _mapper.Map<TicketPriceEALCheckInDTO>(entity);
        var (roomTypes, partnerGroups) = await LoadNamesAsync([entity], ct);
        dto.RoomTypeName = roomTypes.GetValueOrDefault(entity.RoomTypeId);
        dto.PartnerGroupName = partnerGroups.GetValueOrDefault(entity.PartnerGroupId);

        var setting = await _hourSettingRepository.FirstOrDefaultAsync(x => x.HotelId == entity.HotelId, cancellationToken: ct);
        var mode = setting?.HourTierMode ?? EHourTierMode.SmallestNotBelow;
        var summary = await _itemRepository.SummarizeByTypeAsync(entity.Id, ct);   // MỘT câu GROUP BY, không nạp dòng mốc (R88)
        var hasEarly = summary.TryGetValue(ETicketPriceEALCheckInItemType.CheckInSom, out var early);   // loại không có mốc ⇒ giá trị mặc định (0 mốc)
        var hasLate = summary.TryGetValue(ETicketPriceEALCheckInItemType.CheckOutMuon, out var late);

        dto.HourTierMode = mode;
        dto.CheckInSomItemCount = early.Count;
        dto.CheckOutMuonItemCount = late.Count;
        dto.CheckInSomMissingToHour = RatePriceRules.MissingToHour(entity.IsActive, mode, hasEarly ? early.MinHour : null);
        dto.CheckOutMuonMissingToHour = RatePriceRules.MissingToHour(entity.IsActive, mode, hasLate ? late.MinHour : null);

        await _userMapping.MapUserObjectAsync<TicketPriceEALCheckInDTO, MinApplicationUserDTO>(dto);
        return dto;
    }
}
