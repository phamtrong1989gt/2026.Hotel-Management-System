using App.Modules.PMS.Application.HotelScope;

namespace App.Tests.PMS.HotelScope;

/// <summary>Như <see cref="RepoScope{TRepo}"/> nhưng repository chạy trên context THÔ (<see cref="HotelScopeRawDbContext"/> — KHÔNG lớp 1): chỉ lớp phòng thủ thứ hai của repository đứng giữa dữ liệu và người gọi.</summary>
/// <typeparam name="TRepo">Repository thử.</typeparam>
/// <param name="Repo">Repository cần kiểm.</param>
/// <param name="Db">Context thô mà repository dùng.</param>
/// <param name="Context">Ngữ cảnh khách sạn thật của request giả.</param>
public sealed record RawRepoScope<TRepo>(TRepo Repo, HotelScopeRawDbContext Db, HotelContext Context);
