using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Tests.PMS.Modules.DeclarationSetting;

/// <summary>
/// Repository cấu hình mà lần đọc ĐẦU trả «chưa có hàng» dù CSDL đã có: mô phỏng người khác chèn hàng của khách sạn GIỮA lúc dịch vụ đọc và lúc <c>SaveChanges</c> (một kết nối SQLite không cho commit chen vào giữa giao dịch).
/// Mọi thao tác còn lại là repository thật (có phạm vi khách sạn, chỉ mục duy nhất thật).
/// </summary>
public sealed class StaleReadSettingRepository : StayDeclarationSettingRepository
{
    private bool _staleDone;

    /// <summary>Hàm làm gì: dựng như repository thật. Tham số: DbContext, cache, ngữ cảnh khách sạn. Trả về: không.</summary>
    /// <param name="context">DbContext.</param>
    /// <param name="cache">Bộ nhớ đệm.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    public StaleReadSettingRepository(DbContext context, IMemoryCache cache, IHotelContext hotelContext) : base(context, cache, hotelContext)
    {
    }

    /// <inheritdoc />
    public override async Task<StayDeclarationSetting?> FirstOrDefaultAsync(Expression<Func<StayDeclarationSetting, bool>> predicate, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        if (!_staleDone)
        {
            _staleDone = true;
            return null;
        }
        return await base.FirstOrDefaultAsync(predicate, asNoTracking, cancellationToken);
    }
}
