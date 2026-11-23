using App.Modules.PMS.Domain.HotelScope;

namespace App.Modules.PMS.Application.HotelScope;

/// <summary>
/// Bản MẶC ĐỊNH của <see cref="IHotelResolver"/> (đăng ký bằng <c>TryAdd</c> trong <c>AddHotelScope</c>): chưa có module <c>Hotel</c> (#7) nên KHÔNG đơn vị nào được ánh xạ khách sạn ⇒ luôn trả <c>null</c> ⇒ mọi repository có phạm vi bị CHẶN
/// (fail-closed, A-83) cho tới khi module Hotel cài bản thật (đọc <c>Hotel.DepartmentMappingId</c>) và đăng ký đè.
/// </summary>
public sealed class NotConfiguredHotelResolver : IHotelResolver
{
    /// <inheritdoc />
    public Task<int?> ResolveHotelIdAsync(int departmentId, CancellationToken cancellationToken = default)
        => Task.FromResult<int?>(null);
}
