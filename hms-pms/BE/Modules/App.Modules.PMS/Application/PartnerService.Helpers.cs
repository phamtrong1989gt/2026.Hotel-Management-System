using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Persistence.Base.Validators;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀM DÙNG CHUNG của <see cref="PartnerService"/> (hàm riêng): khách sạn đọc / ghi (A-88, R-03-02-1/2), kiểm bắt buộc / độ dài, trùng Mã, trùng mềm, đếm tham chiếu, gắn tên khách sạn / nhóm và dòng nhật ký.
/// Cỡ trang / cột sắp / chữ nhật ký / email / trùng Mã dùng helper CỦA LÕI (<c>ListStandard</c>, <c>ChangeLogText</c>, <c>EmailRules</c>, <c>DuplicateValidator</c>).
/// </summary>
public partial class PartnerService
{
    /// <summary>Hàm làm gì: xác định khách sạn cần ĐỌC cho SearchPaged / Count / GetDefaultStatus — khách sạn của vai trò (trống / trùng) hay khách sạn KHÁC (đọc chéo CHỈ-ĐỌC; phải tồn tại và đang Sử dụng — R-03-02-2). Tác dụng phụ: một truy vấn khách sạn khi đọc chéo.</summary>
    /// <param name="requested">Khách sạn client chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>(Id khách sạn xem, có đọc chéo không, câu lỗi hoặc null).</returns>
    private async Task<(int HotelId, bool IsCrossHotel, string? Error)> ResolveViewHotelAsync(int? requested, CancellationToken ct)
    {
        var current = await _hotelContext.RequireHotelIdAsync(ct);
        if (requested is not { } id || id <= 0 || id == current)
            return (current, false, null);

        var hotel = await _hotelRepository.GetByIdAsync(id, cancellationToken: ct);
        // [Guard] Khách sạn không tồn tại / Ngừng sử dụng không được xem.
        return hotel == null || !hotel.Status ? (id, true, MSG_HOTEL_INVALID) : (id, true, null);
    }

    /// <summary>
    /// Hàm làm gì: đối chiếu <c>HotelId</c> của LỆNH GHI / XUẤT với khách sạn của vai trò. Tham số: <paramref name="requested"/> — khách sạn lệnh mang (null = khách sạn của vai trò); <paramref name="ct"/> — token huỷ.
    /// Tác dụng phụ: khác ⇒ <c>RecordViolation</c> rồi ném <see cref="HotelAccessDeniedException"/> (403, HOTEL_MISMATCH — R-03-02-1/33).
    /// </summary>
    /// <param name="requested">Khách sạn lệnh mang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private async Task EnsureWriteHotelAsync(int? requested, CancellationToken ct)
    {
        var current = await _hotelContext.RequireHotelIdAsync(ct);
        if (requested is { } hotelId && hotelId != current)
        {
            var denied = new HotelAccessDeniedException($"Lệnh mang khách sạn #{hotelId} khác khách sạn của vai trò — chỉ ghi / xuất ở khách sạn của vai trò (A-88).");
            _hotelContext.RecordViolation(denied);
            throw denied;
        }
    }

    /// <summary>Hàm làm gì: kiểm bắt buộc + độ dài ở MÁY CHỦ (che đường gọi trực tiếp dịch vụ; đường API đã bị chặn bởi DataAnnotations — R-03-02-4/6/11).</summary>
    /// <returns>Lỗi dưới đúng ô, hoặc <c>null</c> = hợp lệ.</returns>
    private static APIResponse<PartnerDTO>? ValidateInput(int partnerGroupId, string code, string name, string? taxCode, string? phone, string? email, string? address)
    {
        if (partnerGroupId <= 0)
            return Invalid(PartnerRules.RequiredMessage, nameof(CreatePartnerCommand.PartnerGroupId));
        if (string.IsNullOrWhiteSpace(code))
            return Invalid(PartnerRules.RequiredMessage, nameof(CreatePartnerCommand.Code));
        if (string.IsNullOrWhiteSpace(name))
            return Invalid(PartnerRules.RequiredMessage, nameof(CreatePartnerCommand.Name));

        (string? Value, int Max, string Field)[] limits =
        [
            (code, 50, nameof(CreatePartnerCommand.Code)),
            (name, 200, nameof(CreatePartnerCommand.Name)),
            (taxCode, 20, nameof(CreatePartnerCommand.TaxCode)),
            (phone, 20, nameof(CreatePartnerCommand.Phone)),
            (email, 100, nameof(CreatePartnerCommand.Email)),
            (address, 200, nameof(CreatePartnerCommand.Address)),
        ];
        foreach (var (value, max, field) in limits)
            if (value is { } text && text.Length > max)
                return Invalid($"Tối đa {max} ký tự", field);
        return null;

        static APIResponse<PartnerDTO> Invalid(string message, string field) => APIResponseWith<PartnerDTO>.WithMessage(false, message, field);
    }

    /// <summary>Hàm làm gì: kiểm trùng Mã trong khách sạn của vai trò, không phân biệt hoa thường, kể cả Ngừng sử dụng (R-03-02-5; <c>DuplicateValidator</c> trên repository có phạm vi, câu «Mã đã tồn tại»).</summary>
    /// <param name="code">Mã đã cắt khoảng trắng.</param>
    /// <param name="excludeId">Id bản ghi đang sửa.</param>
    /// <returns>Lỗi dưới ô Mã, hoặc <c>null</c>.</returns>
    private async Task<APIResponse<PartnerDTO>?> CheckDuplicateCodeAsync(string code, int? excludeId)
    {
        var dup = await DuplicateValidator.CheckDuplicate<Partner, string>(_repository, x => x.Code, code, "Mã đối tác", excludeId, _ => PartnerRules.DuplicateCodeMessage);
        return dup == null ? null : APIResponseWith<PartnerDTO>.WithMessage(dup.Status, dup.Message, dup.Field);
    }

    /// <summary>
    /// Hàm làm gì: tìm đối tác CÙNG khách sạn (kể cả Ngừng sử dụng) trùng Tên (không phân biệt hoa thường) HOẶC Mã số thuế (khi có nhập) HOẶC Điện thoại (khi có nhập) — khớp MỘT trong ba là đủ (R-03-02-8). Tác dụng phụ: một truy vấn, tối đa <see cref="MaxDuplicates"/> dòng, <c>Id</c> giảm dần.
    /// </summary>
    /// <param name="name">Tên đã cắt khoảng trắng.</param>
    /// <param name="taxCode">Mã số thuế đã cắt (null = không xét).</param>
    /// <param name="phone">Điện thoại đã cắt (null = không xét).</param>
    /// <param name="excludeId">Id đang sửa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các đối tác trùng.</returns>
    private async Task<List<Partner>> FindSoftDuplicatesAsync(string? name, string? taxCode, string? phone, int? excludeId, CancellationToken ct)
    {
        var nameKey = PartnerRules.Clean(name)?.ToLower();
        var taxKey = PartnerRules.Clean(taxCode)?.ToLower();
        var phoneKey = PartnerRules.Clean(phone);
        if (nameKey == null && taxKey == null && phoneKey == null)
            return [];

        var skip = excludeId ?? 0;
        return await _repository.SearchTopAsync(
            MaxDuplicates,
            x => x.Id != skip
                && ((nameKey != null && x.Name.ToLower() == nameKey)
                    || (taxKey != null && x.TaxCode != null && x.TaxCode.ToLower() == taxKey)
                    || (phoneKey != null && x.Phone == phoneKey)),
            q => q.OrderByDescending(x => x.Id),
            cancellationToken: ct);
    }

    /// <summary>Hàm làm gì: một trong ba giá trị dùng để cảnh báo trùng (Tên, MST, Điện thoại) có ĐỔI so với bản ghi đang lưu không (R-03-02-10). Tác dụng phụ: không.</summary>
    /// <returns>true khi có đổi.</returns>
    private static bool SoftKeysChanged(Partner before, string? name, string? taxCode, string? phone)
        => !string.Equals(PartnerRules.Clean(before.Name), PartnerRules.Clean(name), StringComparison.Ordinal)
            || !string.Equals(PartnerRules.Clean(before.TaxCode), PartnerRules.Clean(taxCode), StringComparison.Ordinal)
            || !string.Equals(PartnerRules.Clean(before.Phone), PartnerRules.Clean(phone), StringComparison.Ordinal);

    /// <summary>Hàm làm gì: dựng câu cảnh báo trùng mềm (DUPLICATE_SOFT — hộp M4).</summary>
    /// <param name="count">Số đối tác trùng.</param>
    /// <returns>Câu cảnh báo.</returns>
    private static string DuplicateWarningMessage(int count) => $"Đã có {count} đối tác trùng tên, mã số thuế hoặc điện thoại với đối tác này";

    /// <summary>Hàm làm gì: đếm bản ghi tham chiếu các đối tác bằng HAI truy vấn gom (<c>Reservation.PartnerId</c> — R-03-02-20; <c>PartnerReceipt.PartnerId</c> — DC-12 theo DDL). Thêm bảng mới là thêm một khối ở đây (QP-5).</summary>
    /// <param name="partnerIds">Id đối tác đã nạp qua repository có phạm vi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số tham chiếu theo bảng.</returns>
    private async Task<PartnerReferenceCounts> CountReferencesAsync(IReadOnlyCollection<int> partnerIds, CancellationToken ct)
    {
        var reservations = await _reservationRepository.CountByPartnerAsync(partnerIds, ct);
        var receipts = await _receiptRepository.CountByPartnerAsync(partnerIds, ct);
        var eInvoices = await _eInvoiceRepository.CountByBuyerAsync(EInvoiceBuyerSourceType.Partner, partnerIds, ct);   // người mua của hoá đơn điện tử (R-03-02-20, dev 2026-12-09)
        return new PartnerReferenceCounts(reservations, receipts, eInvoices);
    }

    /// <summary>
    /// Hàm làm gì: ĐỌC LẠI nhóm nguồn khách mà lệnh Thêm / Sửa đối tác trỏ tới, gọi TRONG giao dịch ghi SERIALIZABLE (A-145) — khoá đọc dòng nhóm giữ tới commit nên Xoá / Ngừng nhóm chen vào phải chờ (hoặc bế tắc 1205).
    /// Tham số: <paramref name="partnerGroupId"/> nhóm của lệnh; <paramref name="requireActive"/> true ⇒ nhóm phải đang Sử dụng (Thêm, hoặc Sửa có ĐỔI nhóm — R-03-02-3); <paramref name="ct"/> token huỷ.
    /// Trả về: nhóm (không theo dõi) khi còn + cùng khách sạn + đạt điều kiện Sử dụng; null khi không còn / Ngừng. Tác dụng phụ: nhóm của khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403) như lần kiểm đầu.
    /// </summary>
    private async Task<PartnerGroup?> ReloadWritableGroupAsync(int partnerGroupId, bool requireActive, CancellationToken ct)
    {
        var group = await _groupRepository.GetByIdAsync(partnerGroupId, cancellationToken: ct);   // AsNoTracking ⇒ đọc CSDL thật, không lấy bản đã nạp trước giao dịch
        return group == null || (requireActive && !group.Status) ? null : group;
    }

    /// <summary>Hàm làm gì: tên một nhóm nguồn khách của khách sạn của vai trò (rỗng khi không còn) — cho dòng nhật ký.</summary>
    private async Task<string> GroupNameAsync(int partnerGroupId, CancellationToken ct)
        => (await _groupRepository.FirstOrDefaultAsync(x => x.Id == partnerGroupId, cancellationToken: ct))?.Name ?? string.Empty;

    /// <summary>Hàm làm gì: ánh xạ entity sang <see cref="PartnerDTO"/>, gắn tên khách sạn / nhóm, cờ email sai dạng và người tạo / sửa.</summary>
    /// <param name="entity">Entity nguồn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>DTO đầy đủ.</returns>
    private async Task<PartnerDTO> ToDtoAsync(Partner entity, CancellationToken ct)
    {
        var dto = _mapper.Map<PartnerDTO>(entity);
        await HydrateAsync([dto], ct);
        await _userMapping.MapUserObjectAsync<PartnerDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>
    /// Hàm làm gì: gắn <c>HotelName</c>, <c>PartnerGroupName</c> và <c>EmailInvalid</c> cho cả danh sách DTO bằng truy vấn theo lô (không N+1). Dòng của khách sạn KHÁC (đọc chéo) lấy tên nhóm bằng đường đọc chéo tường minh <c>GetAllFromHotelAsync</c>. Tác dụng phụ: chỉ đọc, sửa tại chỗ.
    /// </summary>
    /// <param name="items">Danh sách DTO (có thể null / rỗng).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private async Task HydrateAsync(List<PartnerDTO>? items, CancellationToken ct)
    {
        if (items == null || items.Count == 0)
            return;

        var current = await _hotelContext.RequireHotelIdAsync(ct);
        var hotels = await _hotelRepository.GetByIdsAsync(items.Select(x => x.HotelId).Distinct().ToList(), ct);
        var hotelNames = hotels.ToDictionary(x => x.Id, x => x.Name);

        foreach (var byHotel in items.GroupBy(x => x.HotelId))
        {
            var groupIds = byHotel.Select(x => x.PartnerGroupId).Distinct().ToList();
            var groups = byHotel.Key == current
                ? await _groupRepository.GetAllAsync(x => groupIds.Contains(x.Id), ct)
                : await _groupRepository.GetAllFromHotelAsync(byHotel.Key, x => groupIds.Contains(x.Id), ct);
            var groupNames = groups.ToDictionary(x => x.Id, x => x.Name);
            foreach (var item in byHotel)
            {
                item.HotelName = hotelNames.GetValueOrDefault(item.HotelId, string.Empty);
                item.PartnerGroupName = groupNames.GetValueOrDefault(item.PartnerGroupId, string.Empty);
                item.EmailInvalid = !PartnerRules.IsEmailAcceptable(item.Email);
            }
        }
    }

    /// <summary>Hàm làm gì: dòng nhật ký của lần THÊM — một dòng cho mỗi trường CÓ giá trị, dạng «trường: (trống) → giá trị» (R-03-02-30, A-67); đối tác mặc định thêm một dòng.</summary>
    /// <param name="data">Entity vừa lưu.</param>
    /// <param name="groupName">Tên nhóm nguồn khách.</param>
    /// <returns>Các dòng nhật ký.</returns>
    private static List<string> BuildCreateLogLines(Partner data, string groupName)
    {
        var lines = new List<string>();
        Add("Nhóm đối tác", groupName);
        Add("Mã", data.Code);
        Add("Tên", data.Name);
        Add("Mã số thuế", data.TaxCode);
        Add("Điện thoại", data.Phone);
        Add("Email", data.Email);
        Add("Địa chỉ", data.Address);
        lines.Add($"Trạng thái: {ChangeLogText.Empty} → {StatusText(data.Status)}");
        if (data.IsDefault)
            lines.Add($"Đối tác mặc định: {ChangeLogText.Empty} → Có");
        return lines;

        void Add(string label, string? value)
        {
            if (!string.IsNullOrEmpty(value))
                lines.Add($"{label}: {ChangeLogText.Empty} → {ChangeLogText.Quote(value)}");
        }
    }

    /// <summary>Hàm làm gì: so entity hiện có với lệnh sửa, dựng MỘT dòng «trường: cũ → mới» cho mỗi trường thực sự đổi (R-03-02-30). Phải gọi TRƯỚC khi ánh xạ đè.</summary>
    /// <param name="before">Entity hiện có.</param>
    /// <param name="after">Lệnh sửa (Status đã kiểm khác null).</param>
    /// <param name="oldGroupName">Tên nhóm cũ.</param>
    /// <param name="newGroupName">Tên nhóm mới.</param>
    /// <returns>Các dòng; rỗng = không đổi gì.</returns>
    private static List<string> BuildChangeLines(Partner before, EditPartnerCommand after, string oldGroupName, string newGroupName)
    {
        var lines = new List<string>();
        if (before.PartnerGroupId != after.PartnerGroupId)
            lines.Add($"Nhóm đối tác: {ChangeLogText.Quote(oldGroupName)} → {ChangeLogText.Quote(newGroupName)}");
        Add("Mã", before.Code, after.Code);
        Add("Tên", before.Name, after.Name);
        Add("Mã số thuế", before.TaxCode, after.TaxCode);
        Add("Điện thoại", before.Phone, after.Phone);
        Add("Email", before.Email, after.Email);
        Add("Địa chỉ", before.Address, after.Address);
        if (after.Status is { } status && before.Status != status)
            lines.Add($"Trạng thái: {StatusText(before.Status)} → {StatusText(status)}");
        return lines;

        void Add(string label, string? oldValue, string? newValue)
        {
            if (!string.Equals(oldValue ?? string.Empty, newValue ?? string.Empty, StringComparison.Ordinal))
                lines.Add($"{label}: {ChangeLogText.Quote(oldValue)} → {ChangeLogText.Quote(newValue)}");
        }
    }

    /// <summary>Hàm làm gì: chữ của cờ Trạng thái trong nhật ký.</summary>
    private static string StatusText(bool status) => ChangeLogText.FlagText(status, "Sử dụng", "Không sử dụng");
}
