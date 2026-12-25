using App.Modules.PMS.Application.DTO;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Tests.PMS.Modules.RevenueReport;

/// <summary>Giả <see cref="IUserMappingService"/> của test báo cáo Night Audit: gắn tên hiển thị theo mã vào <c>UserObject</c> của người trong cột «Số vướng theo người»; mã không khai thì để trống (như người dùng không đọc được).</summary>
/// <param name="displayNames">Mã → tên hiển thị.</param>
public sealed class NamedCheckUserMappingService(Dictionary<int, string> displayNames) : IUserMappingService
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
        foreach (var dto in dtos.OfType<RevenueReportCheckUserDTO>())
        {
            if (displayNames.TryGetValue(dto.UserId, out var name))
                dto.UserObject = new MinApplicationUserDTO { Id = dto.UserId, DisplayName = name };
        }

        return Task.CompletedTask;
    }
}
