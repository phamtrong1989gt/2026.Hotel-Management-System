using System.Reflection;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>Bộ ánh xạ người dùng GIẢ có điền tên: gắn <see cref="MinApplicationUserDTO"/> «Tên thử» vào mọi thuộc tính <c>UserObject</c> / <c>CreatedUserObject</c> / <c>UpdatedUserObject</c> còn trống — để test thấy dữ liệu cá nhân (tên) có lọt vào <c>ResultJson</c> hay không (A-108 điểm 3).</summary>
public sealed class NamingUserMappingService : IUserMappingService
{
    /// <summary>Tên gắn vào mọi người dùng.</summary>
    public const string Name = "Tên thử";

    /// <inheritdoc />
    public Task MapUserObjectsAsync<T>(List<T> dtos) where T : class => MapUserObjectsAsync<T, ApplicationUserDTO>(dtos);

    /// <inheritdoc />
    public Task MapUserObjectAsync<T>(T dto) where T : class => MapUserObjectAsync<T, ApplicationUserDTO>(dto);

    /// <inheritdoc />
    public Task MapUserObjectsAsync<T, TUserDTO>(List<T> dtos) where T : class where TUserDTO : class
    {
        foreach (var dto in dtos)
            Fill(dto, typeof(TUserDTO));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task MapUserObjectAsync<T, TUserDTO>(T dto) where T : class where TUserDTO : class
    {
        Fill(dto, typeof(TUserDTO));
        return Task.CompletedTask;
    }

    private static void Fill(object dto, Type userType)
    {
        foreach (var name in new[] { "UserObject", "CreatedUserObject", "UpdatedUserObject" })
        {
            var property = dto.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (property is null || property.PropertyType != userType || property.GetValue(dto) is not null)
                continue;
            var user = Activator.CreateInstance(userType)!;
            userType.GetProperty("DisplayName")?.SetValue(user, Name);
            property.SetValue(dto, user);
        }
    }
}
