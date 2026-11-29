using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Đường GHI THÊM KHÁCH duy nhất (form thêm, Nhập Excel qua form, CMD-04): khách + MỘT dòng đồng ý mặc định mỗi kênh Email, SMS (chưa đồng ý) + MỘT dòng nhật ký không chứa dữ liệu cá nhân (R-03-03-27/58/61, R-03-04-3).
/// Người gọi PHẢI đang ở trong giao dịch (khoá khách chỉ có sau lần lưu đầu). Dịch vụ tự dựng từ repository / nhật ký đã tiêm — không đăng ký DI.
/// </summary>
public sealed class CustomerRegistrar
{
    /// <summary>Dòng nhật ký của lần thêm (key K68 — R-03-03-1/58); không kèm giá trị nào.</summary>
    public const string CreateLogLine = "CreateCustomer: thêm khách";

    private readonly ICustomerRepository _repository;
    private readonly ICustomerChannelConsentRepository _consents;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;

    /// <summary>Hàm làm gì: dựng bộ ghi trên repository / nhật ký của dịch vụ gọi. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="repository">Repository khách (có phạm vi).</param>
    /// <param name="consents">Repository đồng ý (có phạm vi).</param>
    /// <param name="logService">Nhật ký thao tác.</param>
    /// <param name="currentUser">Người dùng đang đăng nhập.</param>
    public CustomerRegistrar(ICustomerRepository repository, ICustomerChannelConsentRepository consents, ILogService logService, ICurrentUserService currentUser)
    {
        _repository = repository;
        _consents = consents;
        _logService = logService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Hàm làm gì: gán TƯỜNG MINH mười hai ô nhập (đã chuẩn hoá, đã kiểm) lên entity — nơi duy nhất ánh xạ lệnh → entity; KHÔNG đụng <c>Id</c>, <c>HotelId</c>, cờ ẩn danh / gộp, <c>IdDocRevision</c>, cột kiểm toán.
    /// </summary>
    /// <param name="input">Dữ liệu nhập (<c>Sex</c> đã kiểm khác trống).</param>
    /// <param name="target">Entity đích.</param>
    public static void Apply(CustomerInputCommand input, Customer target)
    {
        target.FullName = input.FullName;
        target.Sex = input.Sex ?? throw new InvalidOperationException("Giới tính phải được kiểm trước khi gán.");
        target.NationalityId = input.NationalityId;
        target.IdentificationCard = input.IdentificationCard;
        target.IdentificationType = input.IdentificationType;
        target.Phone = input.Phone;
        target.Email = input.Email;
        target.Address = input.Address;
        target.Birthday = input.Birthday;
        target.GuestClassId = input.GuestClassId;
        target.CareStaffId = input.CareStaffId;
        target.Note = input.Note;
    }

    /// <summary>
    /// Hàm làm gì: ghi khách mới đã kiểm hợp lệ cùng hai dòng đồng ý mặc định và nhật ký. Tham số: <paramref name="input"/> — dữ liệu đã chuẩn hoá và đã kiểm; <paramref name="ct"/> — token huỷ.
    /// Trả về: entity đã có Id. Tác dụng phụ: INSERT <c>Customer</c>, 2 × <c>CustomerChannelConsent</c>, 1 dòng <c>adm.Log</c>; <c>HotelId</c> do repository đóng dấu.
    /// </summary>
    /// <param name="input">Dữ liệu khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách vừa ghi.</returns>
    public async Task<Customer> InsertAsync(CustomerInputCommand input, CancellationToken ct)
    {
        var customer = new Customer { CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId };
        Apply(input, customer);

        await _repository.AddAsync(customer, ct);
        await _repository.SaveChangesAsync(ct);

        foreach (var channel in new[] { ENotificationChannel.Email, ENotificationChannel.Sms })
        {
            await _consents.AddAsync(
                new CustomerChannelConsent { CustomerId = customer.Id, Channel = channel, IsAllowed = false, CreatedDate = customer.CreatedDate, CreatedUser = customer.CreatedUser }, ct);
        }
        await _logService.AddLogAsync(nameof(Customer), customer.Id, CreateLogLine);
        await _consents.SaveChangesAsync(ct);
        return customer;
    }
}
