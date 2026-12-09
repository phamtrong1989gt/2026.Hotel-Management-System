using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀM DÙNG CHUNG của <see cref="PartnerGroupService"/> (chỉ hàm riêng — không phải API công khai): chọn khách sạn đọc / đối chiếu khách sạn ghi (A-88, R-03-01-2), kiểm bắt buộc / độ dài, câu báo chặn xoá, đếm tham chiếu năm bảng, ánh xạ DTO,
/// dựng dòng nhật ký «trường: cũ → mới» (A-67). Cỡ trang / cột sắp / chữ nhật ký dùng helper CỦA LÕI (<c>ListStandard</c>, <c>ChangeLogText</c> — không chép lại).
/// </summary>
public partial class PartnerGroupService
{
    /// <summary>
    /// Hàm làm gì: xác định khách sạn cần ĐỌC cho SearchPaged / Count — khách sạn của vai trò (khi trống hoặc trùng) hay khách sạn KHÁC (đọc chéo CHỈ-ĐỌC, R-03-01-2). Khách sạn khác phải tồn tại và đang Sử dụng (VW-07).
    /// Tham số: <paramref name="requested"/> — <c>HotelId</c> của ô lọc (null / ≤ 0 = khách sạn của vai trò); <paramref name="ct"/> — token huỷ.
    /// Trả về: (Id khách sạn xem, có phải đọc chéo không, câu lỗi hoặc null). Tác dụng phụ: một truy vấn khách sạn khi đọc chéo; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="requested">Khách sạn client chọn ở ô lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách sạn sẽ đọc.</returns>
    private async Task<(int HotelId, bool IsCrossHotel, string? Error)> ResolveViewHotelAsync(int? requested, CancellationToken ct)
    {
        var current = await _hotelContext.RequireHotelIdAsync(ct);
        if (requested is not { } id || id <= 0 || id == current)
            return (current, false, null);

        var hotel = await _hotelRepository.GetByIdAsync(id, cancellationToken: ct);
        // [Guard] Khách sạn không tồn tại / đã Ngừng sử dụng không được xem (danh sách chọn chỉ có khách sạn Sử dụng — R-03-01-2).
        return hotel == null || !hotel.Status ? (id, true, MSG_HOTEL_INVALID) : (id, true, null);
    }

    /// <summary>
    /// Hàm làm gì: đối chiếu <c>HotelId</c> của LỆNH GHI (lựa chọn của giao diện — A-88) với khách sạn của vai trò. Tham số: <paramref name="requested"/> — khách sạn lệnh mang (null = khách sạn của vai trò); <paramref name="ct"/> — token huỷ.
    /// Trả về: không. Tác dụng phụ: khác khách sạn của vai trò ⇒ ghi <see cref="IHotelContext.RecordViolation"/> rồi ném <see cref="HotelAccessDeniedException"/> (⇒ 403, HOTEL_MISMATCH — R-03-01-1, A-84); KHÔNG ghi gì.
    /// </summary>
    /// <param name="requested">Khách sạn lệnh mang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private async Task EnsureWriteHotelAsync(int? requested, CancellationToken ct)
    {
        var current = await _hotelContext.RequireHotelIdAsync(ct);
        if (requested is { } hotelId && hotelId != current)
        {
            var denied = new HotelAccessDeniedException($"Lệnh ghi mang khách sạn #{hotelId} khác khách sạn của vai trò — chỉ ghi ở khách sạn của vai trò (hotelId chỉ là lựa chọn — A-88).");
            _hotelContext.RecordViolation(denied);
            throw denied;
        }
    }

    /// <summary>
    /// Hàm làm gì: kiểm bắt buộc + độ dài của Mã, Tên ở MÁY CHỦ — rỗng / quá dài ⇒ lỗi dưới đúng ô (R-03-01-3/4). Che đường gọi trực tiếp dịch vụ (đường API đã bị chặn bởi DataAnnotations của lệnh).
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu của phản hồi.</typeparam>
    /// <param name="code">Mã đã cắt khoảng trắng đầu / cuối.</param>
    /// <param name="name">Tên đã cắt khoảng trắng đầu / cuối.</param>
    /// <returns>Phản hồi lỗi kèm khoá trường (<c>Code</c> / <c>Name</c>), hoặc <c>null</c> = hợp lệ.</returns>
    private static APIResponse<T>? ValidateInput<T>(string code, string name)
    {
        if (string.IsNullOrWhiteSpace(code))
            return APIResponseWith<T>.WithMessage(false, "Mã không được để trống", nameof(CreatePartnerGroupCommand.Code));
        if (code.Length > CodeMaxLength)
            return APIResponseWith<T>.WithMessage(false, $"Mã tối đa {CodeMaxLength} ký tự", nameof(CreatePartnerGroupCommand.Code));
        if (string.IsNullOrWhiteSpace(name))
            return APIResponseWith<T>.WithMessage(false, "Tên không được để trống", nameof(CreatePartnerGroupCommand.Name));
        if (name.Length > NameMaxLength)
            return APIResponseWith<T>.WithMessage(false, $"Tên tối đa {NameMaxLength} ký tự", nameof(CreatePartnerGroupCommand.Name));
        return null;
    }

    /// <summary>Hàm làm gì: dựng câu báo chặn xoá khi còn tham chiếu (nhãn truy vết IN_USE; R-03-01-13) — nguyên văn của hợp đồng, dùng chung cho Xoá đơn và Xoá hàng loạt.</summary>
    /// <param name="count">Số bản ghi đang tham chiếu (năm bảng).</param>
    /// <returns>Câu báo "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    private static string InUseMessage(int count) => $"Không thể xoá vì đã có {count} bản ghi khác sử dụng";

    /// <summary>Mã lỗi truy vết khi ngừng sử dụng nhóm đang chứa đối tác mặc định (R-03-01-23) — dùng ở dòng thất bại của lô.</summary>
    private const string DefaultPartnerInGroupCode = "DEFAULT_PARTNER_IN_GROUP";

    /// <summary>Hàm làm gì: dựng câu báo chặn ngừng sử dụng nhóm đang chứa đối tác mặc định (R-03-01-23, dev 2026-12-09) — [AI-PROPOSED] câu chữ, dùng chung cho Sửa và Ngừng sử dụng hàng loạt.</summary>
    /// <param name="partnerName">Tên đối tác mặc định đang nằm trong nhóm.</param>
    /// <returns>Câu báo kèm tên đối tác mặc định.</returns>
    private static string DefaultPartnerInGroupMessage(string partnerName)
        => $"Nhóm đang chứa đối tác mặc định «{partnerName}» nên không ngừng sử dụng được; hãy chuyển đối tác này sang nhóm khác trước";

    /// <summary>
    /// Hàm làm gì: tìm đối tác MẶC ĐỊNH (<c>Partner.IsDefault</c>, mọi trạng thái) của khách sạn nằm trong các nhóm đã cho bằng MỘT truy vấn gom (R-03-01-23). Phạm vi khách sạn do repository có phạm vi ép (fail-closed).
    /// Gọi TRONG giao dịch ghi để khoá khoảng đọc (SERIALIZABLE) khi nhóm đang bị ngừng sử dụng.
    /// </summary>
    /// <param name="partnerGroupIds">Các Id nhóm cần xét.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>«Id nhóm → tên đối tác mặc định»; chỉ gồm nhóm CÓ đối tác mặc định.</returns>
    private async Task<Dictionary<int, string>> FindDefaultPartnerInGroupsAsync(IReadOnlyCollection<int> partnerGroupIds, CancellationToken ct)
    {
        var ids = partnerGroupIds.ToList();
        var partners = await _partnerRepository.GetAllAsync(x => x.IsDefault && ids.Contains(x.PartnerGroupId), ct);
        return partners
            .GroupBy(x => x.PartnerGroupId)
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Id).First().Name);
    }

    /// <summary>
    /// Hàm làm gì: đếm bản ghi đang tham chiếu các nhóm theo từng bảng bằng NĂM truy vấn gom (MỘT trên Partner, Reservation, TicketPriceForDay, TicketPriceForHour, TicketPriceEALCheckIn) — dùng chung cho <see cref="CountReferences"/>, <see cref="CountReferencesBatch"/>,
    /// <see cref="Delete"/> (đếm lại ở máy chủ trong giao dịch ghi) và BatchDelete. Danh sách tham chiếu logic chưa chốt nơi giữ [NEEDS CONFIRMATION: QP-5, DC-12] nên thêm bảng mới là thêm MỘT khối ở đây.
    /// </summary>
    /// <param name="partnerGroupIds">Các Id nhóm cần đếm (đã được nạp qua repository có phạm vi).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số tham chiếu theo từng bảng và từng nhóm.</returns>
    private async Task<PartnerGroupReferenceCounts> CountReferencesAsync(IReadOnlyCollection<int> partnerGroupIds, CancellationToken ct)
    {
        var partners = await _partnerRepository.CountByPartnerGroupAsync(partnerGroupIds, ct);
        var reservations = await _reservationRepository.CountByPartnerGroupAsync(partnerGroupIds, ct);
        var pricesPerDay = await _ticketPriceForDayRepository.CountByPartnerGroupAsync(partnerGroupIds, ct);
        var pricesPerHour = await _ticketPriceForHourRepository.CountByPartnerGroupAsync(partnerGroupIds, ct);
        var earlyLate = await _ticketPriceEALCheckInRepository.CountByPartnerGroupAsync(partnerGroupIds, ct);
        return new PartnerGroupReferenceCounts(partners, reservations, pricesPerDay, pricesPerHour, earlyLate);
    }

    /// <summary>
    /// Hàm làm gì: ánh xạ entity sang <see cref="PartnerGroupDTO"/>, gắn tên khách sạn và người tạo / sửa (<see cref="MinApplicationUserDTO"/>) qua <see cref="IUserMappingService"/>.
    /// </summary>
    /// <param name="entity">Entity nguồn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>DTO đã gắn <c>HotelName</c> / <c>CreatedUserObject</c> / <c>UpdatedUserObject</c>.</returns>
    private async Task<PartnerGroupDTO> ToDtoAsync(PartnerGroup entity, CancellationToken ct)
    {
        var dto = _mapper.Map<PartnerGroupDTO>(entity);
        await HydrateHotelNamesAsync([dto], ct);
        await _userMapping.MapUserObjectAsync<PartnerGroupDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>Hàm làm gì: gắn <c>HotelName</c> cho cả trang DTO bằng MỘT truy vấn khách sạn (không N+1; mọi dòng của một trang cùng một khách sạn). Khách sạn không còn ⇒ để rỗng.</summary>
    /// <param name="items">Các dòng DTO của trang (có thể null / rỗng).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private async Task HydrateHotelNamesAsync(List<PartnerGroupDTO>? items, CancellationToken ct)
    {
        if (items == null || items.Count == 0)
            return;

        var hotels = await _hotelRepository.GetByIdsAsync(items.Select(x => x.HotelId).Distinct().ToList(), ct);
        var names = hotels.ToDictionary(x => x.Id, x => x.Name);
        foreach (var item in items)
            item.HotelName = names.TryGetValue(item.HotelId, out var name) ? name : string.Empty;
    }

    /// <summary>
    /// Hàm làm gì: dựng các dòng nhật ký của lần THÊM — MỘT dòng cho mỗi trường theo dạng "trường: (trống) → giá trị" (A-67; R-03-01-19).
    /// </summary>
    /// <param name="data">Entity vừa lưu.</param>
    /// <returns>Các dòng nhật ký, theo thứ tự Mã, Tên, Nhóm OTA, Trạng thái.</returns>
    private static List<string> BuildCreateLogLines(PartnerGroup data)
        =>
        [
            $"Mã: {ChangeLogText.Empty} → {ChangeLogText.Quote(data.Code)}",
            $"Tên: {ChangeLogText.Empty} → {ChangeLogText.Quote(data.Name)}",
            $"Nhóm OTA: {ChangeLogText.Empty} → {ChangeLogText.FlagText(data.IsOta, "Có", "Không")}",
            $"Trạng thái: {ChangeLogText.Empty} → {ChangeLogText.FlagText(data.Status, "Sử dụng", "Ngừng sử dụng")}",
        ];

    /// <summary>
    /// Hàm làm gì: so entity hiện có với lệnh sửa và dựng MỘT dòng nhật ký "trường: cũ → mới" cho mỗi trường thực sự đổi (A-67, R-03-01-19; kể cả <c>IsOta</c>). Phải gọi TRƯỚC khi ánh xạ lệnh đè lên entity.
    /// </summary>
    /// <param name="before">Entity hiện có (giá trị cũ).</param>
    /// <param name="after">Lệnh sửa (giá trị mới; IsOta / Status đã được kiểm khác null ở đầu Edit).</param>
    /// <returns>Các dòng nhật ký; rỗng = không trường nào đổi.</returns>
    private static List<string> BuildChangeLines(PartnerGroup before, EditPartnerGroupCommand after)
    {
        var lines = new List<string>();
        if (!string.Equals(before.Code, after.Code, StringComparison.Ordinal))
            lines.Add($"Mã: {ChangeLogText.Quote(before.Code)} → {ChangeLogText.Quote(after.Code)}");
        if (!string.Equals(before.Name, after.Name, StringComparison.Ordinal))
            lines.Add($"Tên: {ChangeLogText.Quote(before.Name)} → {ChangeLogText.Quote(after.Name)}");
        if (after.IsOta is { } newIsOta && before.IsOta != newIsOta)
            lines.Add($"Nhóm OTA: {ChangeLogText.FlagText(before.IsOta, "Có", "Không")} → {ChangeLogText.FlagText(newIsOta, "Có", "Không")}");
        if (after.Status is { } newStatus && before.Status != newStatus)
            lines.Add($"Trạng thái: {ChangeLogText.FlagText(before.Status, "Sử dụng", "Ngừng sử dụng")} → {ChangeLogText.FlagText(newStatus, "Sử dụng", "Ngừng sử dụng")}");
        return lines;
    }
}
