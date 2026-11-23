using App.Modules.PMS.Application.DTO;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Tests.PMS.Modules.ShiftDefinition;

/// <summary>
/// Giả <see cref="IUserMappingService"/> của test danh mục ca: GẮN tên hiển thị + ảnh đại diện (dữ liệu cá nhân) vào <c>CreatedUserObject</c> / <c>UpdatedUserObject</c> của <see cref="ShiftDefinitionDTO"/> —
/// để kiểm «bảng nền tảng <c>CommandRequest</c> KHÔNG lưu dữ liệu cá nhân, phát lại ERR-DUP thì dựng lại» (R-10-09-15).
/// </summary>
public sealed class NamedShiftUserMappingService : IUserMappingService
{
    /// <summary>Tên hiển thị giả được gắn.</summary>
    public const string DisplayName = "Nguyen Van Thu Nghiem";

    /// <summary>Ảnh đại diện giả được gắn.</summary>
    public const string Avatar = "avatar-thu-nghiem.png";

    /// <inheritdoc />
    public Task MapUserObjectsAsync<T>(List<T> dtos) where T : class => Fill(dtos);

    /// <inheritdoc />
    public Task MapUserObjectAsync<T>(T dto) where T : class => Fill([dto]);

    /// <inheritdoc />
    public Task MapUserObjectsAsync<T, TUserDTO>(List<T> dtos) where T : class where TUserDTO : class => Fill(dtos);

    /// <inheritdoc />
    public Task MapUserObjectAsync<T, TUserDTO>(T dto) where T : class where TUserDTO : class => Fill([dto]);

    private static Task Fill<T>(IEnumerable<T> dtos)
    {
        foreach (var dto in dtos.OfType<ShiftDefinitionDTO>())
        {
            dto.CreatedUserObject = new MinApplicationUserDTO { Id = dto.CreatedUser, DisplayName = DisplayName, Avatar = Avatar };
            if (dto.UpdatedUser is { } updated)
                dto.UpdatedUserObject = new MinApplicationUserDTO { Id = updated, DisplayName = DisplayName, Avatar = Avatar };
        }

        return Task.CompletedTask;
    }
}
