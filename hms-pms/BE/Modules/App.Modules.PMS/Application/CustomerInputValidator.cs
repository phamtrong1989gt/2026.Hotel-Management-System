using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Modules.Category.Persistence;
using PTCore.Modules.Identity.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bộ kiểm MỘT hồ sơ khách ở máy chủ — dùng CHUNG cho Thêm, Sửa, mỗi dòng Nhập Excel (cả lượt Kiểm tra) và CMD-04 nên bốn đường cho cùng kết quả (R-03-03-6…16, 22).
/// Che cả đường gọi trực tiếp dịch vụ (không qua DataAnnotations của pipeline MVC). Câu lỗi KHÔNG chứa giá trị nhập.
/// </summary>
public class CustomerInputValidator
{
    private readonly INationalityRepository _nationalities;
    private readonly IGuestClassRepository _guestClasses;
    private readonly IUserRepository _users;

    /// <summary>Hàm làm gì: khởi tạo bộ kiểm. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="nationalities">Danh mục quốc tịch của lõi (A-58).</param>
    /// <param name="guestClasses">Danh mục hạng khách.</param>
    /// <param name="users">Người dùng của lõi (nhân viên chăm sóc).</param>
    public CustomerInputValidator(INationalityRepository nationalities, IGuestClassRepository guestClasses, IUserRepository users)
    {
        _nationalities = nationalities;
        _guestClasses = guestClasses;
        _users = users;
    }

    /// <summary>
    /// Hàm làm gì: kiểm giá trị thuần (bắt buộc, độ dài, miền, cặp giấy tờ, ngày sinh, email) — không đọc CSDL.
    /// Tham số: <paramref name="input"/> — lệnh đã chuẩn hoá; <paramref name="storedEmail"/> — email đang lưu khi Sửa (email KHÔNG đổi thì không kiểm dạng — R-03-03-15).
    /// Trả về: lỗi đầu tiên (câu, ô) hoặc <c>null</c>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="input">Dữ liệu nhập.</param>
    /// <param name="storedEmail">Email đang lưu, hoặc null khi thêm.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static (string Message, string Field)? ValidateValues(CustomerInputCommand input, string? storedEmail = null)
    {
        if (input.FullName.Length == 0)
            return (CustomerRules.RequiredMessage, nameof(CustomerInputCommand.FullName));
        if (input.Sex is not { } sex)
            return (CustomerRules.RequiredMessage, nameof(CustomerInputCommand.Sex));
        if (input.NationalityId <= 0)
            return (CustomerRules.RequiredMessage, nameof(CustomerInputCommand.NationalityId));

        (string? Value, int Max, string Field)[] limits =
        [
            (input.FullName, 100, nameof(CustomerInputCommand.FullName)),
            (input.IdentificationCard, 50, nameof(CustomerInputCommand.IdentificationCard)),
            (input.Phone, 20, nameof(CustomerInputCommand.Phone)),
            (input.Email, 100, nameof(CustomerInputCommand.Email)),
            (input.Address, 200, nameof(CustomerInputCommand.Address)),
            (input.Note, 2000, nameof(CustomerInputCommand.Note)),
        ];
        foreach (var (value, max, field) in limits)
            if (value is { } text && text.Length > max)
                return (CustomerRules.LengthMessage(max), field);

        if (input.IdentificationCard?.Contains(IdentityNumberMask.HiddenChar) == true)
            return (CustomerRules.IdCardMaskedMessage, nameof(CustomerInputCommand.IdentificationCard));
        if (!Enum.IsDefined(sex))
            return (CustomerRules.ValueInvalidMessage, nameof(CustomerInputCommand.Sex));
        if (input.IdentificationType is { } type && !Enum.IsDefined(type))
            return (CustomerRules.ValueInvalidMessage, nameof(CustomerInputCommand.IdentificationType));
        if (input.IdentificationCard is not null && input.IdentificationType is null)
            return (CustomerRules.IdTypeRequiredMessage, nameof(CustomerInputCommand.IdentificationType));
        if (input.IdentificationCard is null && input.IdentificationType is not null)
            return (CustomerRules.IdTypeWithoutNumberMessage, nameof(CustomerInputCommand.IdentificationType));
        if (!CustomerRules.IsBirthdayValid(input.Birthday, CustomerRules.TodayVietnam()))
            return (CustomerRules.BirthdayInvalidMessage, nameof(CustomerInputCommand.Birthday));
        if (!string.Equals(input.Email, CustomerRules.Clean(storedEmail), StringComparison.Ordinal) && !CustomerRules.IsEmailAcceptable(input.Email))
            return (CustomerRules.EmailInvalidMessage, nameof(CustomerInputCommand.Email));
        return null;
    }

    /// <summary>
    /// Hàm làm gì: kiểm ba tham chiếu — quốc tịch (R-03-03-8), hạng khách và nhân viên chăm sóc (R-03-03-16). Giá trị CHỌN MỚI phải đang Sử dụng; giá trị giữ nguyên khi Sửa không bị đòi (khách cũ gắn danh mục đã ngừng dùng vẫn lưu được).
    /// Hạng khách là danh mục THEO KHÁCH SẠN (A-97): luôn phải CÙNG khách sạn, kể cả giá trị giữ nguyên — hạng của khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403), không tồn tại ⇒ lỗi dưới ô.
    /// Tham số: <paramref name="input"/> — dữ liệu; <paramref name="existing"/> — hồ sơ đang sửa (null = thêm); <paramref name="requireActive"/> — false chỉ kiểm TỒN TẠI (CMD-04 trước khi biết có tạo hay không); <paramref name="ct"/> — token huỷ.
    /// Trả về: lỗi hoặc <c>null</c>. Tác dụng phụ: tối đa bốn lần đọc.
    /// </summary>
    /// <param name="input">Dữ liệu nhập.</param>
    /// <param name="existing">Hồ sơ đang sửa.</param>
    /// <param name="requireActive">Đòi giá trị đang Sử dụng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public async Task<(string Message, string Field)?> ValidateReferencesAsync(CustomerInputCommand input, Customer? existing, bool requireActive, CancellationToken ct)
    {
        if (existing is null || existing.NationalityId != input.NationalityId)
        {
            var nationality = await _nationalities.GetByIdAsync(input.NationalityId, cancellationToken: ct);
            if (nationality is null || (requireActive && !nationality.Status))
                return (CustomerRules.NationalityInvalidMessage, nameof(CustomerInputCommand.NationalityId));
        }
        if (input.GuestClassId is { } guestClassId)
        {
            // [Guard] Khoá ngoại tới entity theo khách sạn: cùng khách sạn ở MỌI đường ghi (R-03-03-16, A-84 mục 2) — khách sạn khác ⇒ 403; không tồn tại ⇒ lỗi dưới ô.
            if (!await _guestClasses.ExistsInSameHotelAsync(guestClassId, ct))
                return (CustomerRules.GuestClassInvalidMessage, nameof(CustomerInputCommand.GuestClassId));
            // [Guard] Hạng CHỌN MỚI phải đang Sử dụng (R-03-03-16).
            if (requireActive && existing?.GuestClassId != guestClassId
                && await _guestClasses.GetByIdAsync(guestClassId, cancellationToken: ct) is not { Status: true })
                return (CustomerRules.GuestClassInvalidMessage, nameof(CustomerInputCommand.GuestClassId));
        }
        if (input.CareStaffId is { } staffId && existing?.CareStaffId != staffId)
        {
            if (staffId <= 0 || !await _users.AnyAsync(x => x.Id == staffId, ct))
                return (CustomerRules.CareStaffInvalidMessage, nameof(CustomerInputCommand.CareStaffId));
        }
        return null;
    }
}
