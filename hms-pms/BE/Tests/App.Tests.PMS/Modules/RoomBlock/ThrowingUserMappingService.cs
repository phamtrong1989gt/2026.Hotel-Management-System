using PTCore.Modules.Identity.Application;

namespace App.Tests.PMS.Modules.RoomBlock;

/// <summary>
/// Giả <see cref="IUserMappingService"/> của test khoá phòng: NÉM lỗi ở mọi lần ánh xạ người dùng — mô phỏng bước dựng DTO (<c>ToDtoAsync</c>) hỏng SAU lần lưu đầu trong giao dịch,
/// để kiểm «EV-21 phát CUỐI giao dịch: dựng DTO / lưu CommandRequest lỗi ⇒ rollback mà KHÔNG để lại sự kiện đã phát» (R-02-06-24).
/// </summary>
public sealed class ThrowingUserMappingService : IUserMappingService
{
    /// <inheritdoc />
    public Task MapUserObjectsAsync<T>(List<T> dtos) where T : class => throw new InvalidOperationException("Ánh xạ người dùng lỗi (thử)");

    /// <inheritdoc />
    public Task MapUserObjectAsync<T>(T dto) where T : class => throw new InvalidOperationException("Ánh xạ người dùng lỗi (thử)");

    /// <inheritdoc />
    public Task MapUserObjectsAsync<T, TUserDTO>(List<T> dtos) where T : class where TUserDTO : class => throw new InvalidOperationException("Ánh xạ người dùng lỗi (thử)");

    /// <inheritdoc />
    public Task MapUserObjectAsync<T, TUserDTO>(T dto) where T : class where TUserDTO : class => throw new InvalidOperationException("Ánh xạ người dùng lỗi (thử)");
}
