using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Persistence.Base;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀM DÙNG CHUNG của <see cref="CustomerService"/>: khách sạn đọc / ghi (A-88, R-03-03-3…5), gắn tên tra cứu theo lô, nhật ký sửa, mốc đồng thời.
/// </summary>
public partial class CustomerService
{
    /// <summary>Hàm làm gì: khách sạn cần ĐỌC — của vai trò (trống / trùng) hay khách sạn KHÁC (đọc chéo CHỈ-ĐỌC; phải tồn tại và đang Sử dụng — R-03-03-4).</summary>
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
    /// Hàm làm gì: đối chiếu <c>HotelId</c> của LỆNH GHI với khách sạn của vai trò (HOTEL_MISMATCH / READ_ONLY_HOTEL). Trả về: khách sạn của vai trò.
    /// Tác dụng phụ: khác ⇒ <c>RecordViolation</c> rồi ném <see cref="HotelAccessDeniedException"/> (403).
    /// </summary>
    /// <param name="requested">Khách sạn lệnh mang (null = khách sạn của vai trò).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách sạn của vai trò.</returns>
    private async Task<int> EnsureWriteHotelAsync(int? requested, CancellationToken ct)
    {
        var current = await _hotelContext.RequireHotelIdAsync(ct);
        if (requested is { } hotelId && hotelId != current)
        {
            var denied = new HotelAccessDeniedException($"Lệnh mang khách sạn #{hotelId} khác khách sạn của vai trò — chỉ ghi ở khách sạn của vai trò (A-88).");
            _hotelContext.RecordViolation(denied);
            throw denied;
        }
        return current;
    }

    /// <summary>Hàm làm gì: dựng DTO đầy đủ của một hồ sơ (người tạo / sửa + tên tra cứu).</summary>
    private async Task<CustomerDTO> ToDtoAsync(Customer entity, int? crossHotelId, CancellationToken ct)
    {
        var dto = _mapper.Map<CustomerDTO>(entity);
        await _userMapping.MapUserObjectAsync<CustomerDTO, MinApplicationUserDTO>(dto);
        await HydrateAsync([dto], crossHotelId, ct);
        return dto;
    }

    /// <summary>
    /// Hàm làm gì: gắn theo LÔ tên khách sạn, quốc tịch, hạng khách, nhân viên chăm sóc, hồ sơ giữ, hai cờ đồng ý và các cờ trạng thái (R-03-03-35/42). Tham số: <paramref name="crossHotelId"/> — khách sạn đang đọc chéo (null = của vai trò).
    /// Tác dụng phụ: chỉ đọc; đọc chéo đi đường tường minh <c>GetAllFromHotelAsync</c>.
    /// </summary>
    private async Task HydrateAsync(List<CustomerDTO>? rows, int? crossHotelId, CancellationToken ct)
    {
        if (rows is not { Count: > 0 })
            return;

        var ids = rows.Select(x => x.Id).ToList();
        var hotels = (await _hotelRepository.GetByIdsAsync(rows.Select(x => x.HotelId).Distinct().ToList(), ct)).ToDictionary(x => x.Id, x => x.Name);
        var nationalities = await CustomerLookups.NationalityNamesAsync(_nationalities, rows.Select(x => x.NationalityId), ct);
        var guestClasses = await CustomerLookups.GuestClassNamesAsync(_guestClasses, rows.Select(x => x.GuestClassId), crossHotelId, ct);
        var staff = await UserNamesAsync(rows.Select(x => x.CareStaffId).OfType<int>(), ct);

        var keeperIds = rows.Select(x => x.MergedIntoId).OfType<int>().Distinct().ToList();
        var keepers = keeperIds.Count == 0
            ? []
            : crossHotelId is { } source
                ? await _repository.GetAllFromHotelAsync(source, x => keeperIds.Contains(x.Id), ct)
                : await _repository.GetAllAsync(x => keeperIds.Contains(x.Id), ct);

        var consents = crossHotelId is { } other
            ? await _consents.GetAllFromHotelAsync(other, x => ids.Contains(x.CustomerId) && x.IsAllowed, ct)
            : await _consents.GetAllAsync(x => ids.Contains(x.CustomerId) && x.IsAllowed, ct);
        var allowed = consents.Select(x => (x.CustomerId, x.Channel)).ToHashSet();

        foreach (var row in rows)
        {
            row.HotelName = hotels.GetValueOrDefault(row.HotelId) ?? string.Empty;
            row.NationalityName = nationalities.GetValueOrDefault(row.NationalityId) ?? string.Empty;
            row.GuestClassName = row.GuestClassId is { } g ? guestClasses.GetValueOrDefault(g) ?? string.Empty : string.Empty;
            row.CareStaffName = row.CareStaffId is { } s ? staff.GetValueOrDefault(s) ?? string.Empty : string.Empty;
            row.ListName = CustomerRules.ListName(row.IsAnonymized, row.MergedIntoId, row.FullName, keepers.FirstOrDefault(x => x.Id == row.MergedIntoId)?.FullName);
            row.IsReadOnly = crossHotelId is not null || row.IsAnonymized || row.MergedIntoId is not null;
            row.EmailInvalid = !CustomerRules.IsEmailAcceptable(CustomerRules.Clean(row.Email));
            row.ConsentEmail = allowed.Contains((row.Id, ENotificationChannel.Email));
            row.ConsentSms = allowed.Contains((row.Id, ENotificationChannel.Sms));
        }
    }

    /// <summary>Hàm làm gì: Id người dùng lõi → tên hiển thị.</summary>
    private async Task<Dictionary<int, string>> UserNamesAsync(IEnumerable<int> ids, CancellationToken ct)
    {
        var wanted = ids.Where(x => x > 0).Distinct().ToList();
        if (wanted.Count == 0)
            return [];
        var users = await _users.GetAllAsync(x => wanted.Contains(x.Id), ct);
        return users.ToDictionary(x => x.Id, x => string.IsNullOrWhiteSpace(x.DisplayName) ? x.UserName ?? string.Empty : x.DisplayName);
    }

    /// <summary>Hàm làm gì: dòng nhật ký của lần Sửa; chỉ tra tên danh mục khi danh mục đó đổi.</summary>
    private async Task<List<string>> BuildEditLinesAsync(Customer before, EditCustomerCommand after, CancellationToken ct)
    {
        var nationalities = before.NationalityId == after.NationalityId
            ? []
            : await CustomerLookups.NationalityNamesAsync(_nationalities, [before.NationalityId, after.NationalityId], ct);
        var guestClasses = before.GuestClassId == after.GuestClassId
            ? []
            : await CustomerLookups.GuestClassNamesAsync(_guestClasses, [before.GuestClassId, after.GuestClassId], crossHotelId: null, ct);   // chỉ sửa ở khách sạn của vai trò
        string? Class(int? id) => id is { } value ? guestClasses.GetValueOrDefault(value) : null;

        return CustomerChangeLog.EditLines(
            before, after,
            (nationalities.GetValueOrDefault(before.NationalityId), nationalities.GetValueOrDefault(after.NationalityId)),
            (Class(before.GuestClassId), Class(after.GuestClassId)));
    }

    /// <summary>Hàm làm gì: số giấy tờ hoặc điện thoại (so sau chuẩn hoá) có đổi so với hồ sơ đang lưu không (R-03-03-31).</summary>
    private static bool DuplicateKeysChanged(Customer before, string? card, string? phone)
        => CustomerRules.NormalizeIdentificationCard(before.IdentificationCard) != card
            || CustomerRules.NormalizePhone(before.Phone) != CustomerRules.NormalizePhone(phone);

    /// <summary>
    /// Hàm làm gì: cặp «số giấy tờ + quốc tịch» (khoá CHẶN trùng — R-03-03-26) của lệnh Sửa có khác hồ sơ đang lưu không. Số giấy tờ trống ⇒ không có khoá ⇒ false.
    /// Chỉ khi đổi mới kiểm chặn, để hồ sơ CŨ đã trùng sẵn (dữ liệu trước luật) vẫn sửa được các ô khác [AI-PROPOSED]. Tham số: hồ sơ đang lưu, số giấy tờ đã chuẩn hoá, quốc tịch của lệnh. Tác dụng phụ: không.
    /// </summary>
    /// <param name="before">Hồ sơ đang lưu.</param>
    /// <param name="card">Số giấy tờ của lệnh (đã chuẩn hoá).</param>
    /// <param name="nationalityId">Quốc tịch của lệnh.</param>
    /// <returns>true khi phải kiểm chặn trùng.</returns>
    private static bool SameDocumentKeyChanged(Customer before, string? card, int nationalityId)
        => card is not null && (CustomerRules.NormalizeIdentificationCard(before.IdentificationCard) != card || before.NationalityId != nationalityId);

    /// <summary>Hàm làm gì: sau khi mất cuộc đua cập nhật — còn bản ghi ⇒ ERR-STATE (gắn <paramref name="field"/> để hộp Sửa nạp lại), không còn ⇒ «Dữ liệu không tồn tại».</summary>
    /// <param name="id">Id khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <param name="field">Trường gắn vào phong bì ERR-STATE (<see cref="CatalogEditStamp.Field"/> cho Sửa; null cho Xoá).</param>
    private async Task<APIResponse<CustomerDTO>> StaleAsync(int id, CancellationToken ct, string? field = null)
        => await _repository.AnyAsync(x => x.Id == id, ct)
            ? Invalid(CustomerRules.StateChangedMessage, field)
            : Invalid(ResponseMessages.NotFound, null);

    /// <summary>Hàm làm gì: có phải nạn nhân bế tắc 1205 của giao dịch SERIALIZABLE không (nhận diện bằng helper LÕI <see cref="SqlConcurrencyErrors.IsDeadlock"/>); huỷ yêu cầu KHÔNG tính. Trả về: true khi là bế tắc.</summary>
    /// <param name="ex">Ngoại lệ bắt được.</param>
    internal static bool IsDeadlockVictim(Exception ex) => ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex);

    /// <summary>Hàm làm gì: phản hồi «thử lại» cho nạn nhân bế tắc — SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ <see cref="ResponseMessages.ConcurrentWrite"/>, không phải lỗi hệ thống. Tác dụng phụ: log mức Information (không dữ liệu cá nhân — R-03-03-61).</summary>
    /// <param name="action">Chữ thao tác cho log (thêm / sửa / xoá).</param>
    private APIResponse<CustomerDTO> DeadlockResponse(string action)
    {
        _logger.LogInformation("Bế tắc khi {Action} khách — giao dịch đã huỷ, báo người dùng thử lại.", action);
        return Invalid(ResponseMessages.ConcurrentWrite, null);
    }

    private static string DuplicateWarningMessage(int count) => $"Đã có {count} khách trùng số giấy tờ hoặc điện thoại";

    private static APIResponse<CustomerDTO> Invalid(string message, string? field) => APIResponseWith<CustomerDTO>.WithMessage(false, message, field);
}
