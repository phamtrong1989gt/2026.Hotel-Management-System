using App.Modules.PMS.Application.HotelScope;

namespace App.Tests.PMS.HotelScope;

/// <summary>Bộ ba «repository + DbContext + ngữ cảnh» của một request giả trong <see cref="HotelScopeRig"/> (context CÓ phạm vi — lớp 1 + lớp 2).</summary>
/// <typeparam name="TRepo">Repository thử.</typeparam>
/// <param name="Repo">Repository cần kiểm.</param>
/// <param name="Db">DbContext CÓ phạm vi mà repository dùng (cùng kết nối SQLite với các context khác của rig; <c>Ambient</c> đã đặt = <paramref name="Context"/>).</param>
/// <param name="Context">Ngữ cảnh khách sạn thật (<see cref="HotelContext"/>) với resolver + <c>ICurrentUserService</c> + bộ kiểm vai trò giả.</param>
public sealed record RepoScope<TRepo>(TRepo Repo, HotelScopeTestDbContext Db, HotelContext Context);
