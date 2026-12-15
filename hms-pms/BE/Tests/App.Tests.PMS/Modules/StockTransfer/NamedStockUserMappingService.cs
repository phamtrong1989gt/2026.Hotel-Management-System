using App.Modules.PMS.Application.DTO;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Tests.PMS.Modules.StockTransfer;

/// <summary>Giả <see cref="IUserMappingService"/> của test chuyển kho: gắn tên hiển thị theo Id vào <c>CreatedUserObject</c> của phiếu; Id không khai thì để trống (như người dùng không đọc được).</summary>
/// <param name="displayNames">Id → tên hiển thị.</param>
public sealed class NamedStockUserMappingService(Dictionary<int, string> displayNames) : IUserMappingService
{
    /// <inheritdoc />
    public Task MapUserObjectsAsync<T>(List<T> dtos) where T : class => Fill(dtos);

    /// <inheritdoc />
    public Task MapUserObjectAsync<T>(T dto) where T : class => Fill([dto]);

    /// <inheritdoc />
    public Task MapUserObjectsAsync<T, TUserDTO>(List<T> dtos) where T : class where TUserDTO : class => Fill(dtos);

    /// <inheritdoc />
    public Task MapUserObjectAsync<T, TUserDTO>(T dto) where T : class where TUserDTO : class => Fill([dto]);

    private Task Fill<T>(IEnumerable<T> dtos)
    {
        foreach (var dto in dtos.OfType<StockTransferDTO>())
        {
            if (displayNames.TryGetValue(dto.CreatedUser, out var name))
                dto.CreatedUserObject = new MinApplicationUserDTO { Id = dto.CreatedUser, DisplayName = name };
        }

        foreach (var dto in dtos.OfType<StockReceiptDTO>())
        {
            if (displayNames.TryGetValue(dto.CreatedUser, out var name))
                dto.CreatedUserObject = new MinApplicationUserDTO { Id = dto.CreatedUser, DisplayName = name };
        }

        return Task.CompletedTask;
    }
}
