using PTCore.Application;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// Giả <see cref="ICurrentUserService"/> có MÓC khi đọc <see cref="UserId"/> — <c>HotelService.CreateHotel</c> đọc <c>UserId</c> SAU mọi bước kiểm trước và NGAY TRƯỚC khi mở giao dịch ghi, nên móc này là «khe» để chèn một thay đổi CSDL (hàng cạnh tranh)
/// giữa «kiểm trước đã qua» và «chỉ mục duy nhất của CSDL bắt» — ca TOCTOU (PRD Hotel 9.1, 9.2).
/// </summary>
public sealed class HookableCurrentUserService : ICurrentUserService
{
    /// <summary>Tạo bản giả với đơn vị cho trước.</summary>
    /// <param name="departmentId">Đơn vị đang chọn.</param>
    public HookableCurrentUserService(int departmentId) => DepartmentId = departmentId;

    /// <summary>Chạy MỘT LẦN ở lần đọc <see cref="UserId"/> kế tiếp rồi tự gỡ.</summary>
    public Action? OnUserIdRead { get; set; }

    /// <inheritdoc />
    public int UserId
    {
        get
        {
            var hook = OnUserIdRead;
            OnUserIdRead = null;
            hook?.Invoke();
            return _userId;
        }
        set => _userId = value;
    }

    private int _userId = 1;

    /// <inheritdoc />
    public string? RoleCode { get; set; } = "admin";

    /// <inheritdoc />
    public int DepartmentId { get; set; }
}
