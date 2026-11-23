namespace App.Modules.PMS.Persistence.HotelScope;

/// <summary>
/// Dấu hiệu «repository này có phạm vi khách sạn» (chỉ <see cref="HotelScopedRepository{T, TRepo}"/> cài) — để helper dùng chung như <see cref="HotelScopeReferenceExtensions"/> (<c>ExistsInSameHotelAsync</c> / <c>RequireSameHotelAsync</c>)
/// từ chối chạy trên repository KHÔNG có phạm vi (nơi <c>ExistsAsync</c> không ném 403).
/// </summary>
public interface IHotelScopedRepository
{
}
