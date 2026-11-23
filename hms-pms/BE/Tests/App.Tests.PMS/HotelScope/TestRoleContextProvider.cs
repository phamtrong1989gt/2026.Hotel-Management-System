using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using PTCore.Persistence.Sources;

namespace App.Tests.PMS.HotelScope;

/// <summary>
/// Giả <see cref="IRoleContextProvider"/> cho test đường <c>isReadOnly: true</c>: <see cref="Default"/> và context chỉ đọc là HAI <c>DbContext</c> KHÁC NHAU (cùng kết nối SQLite) — giống cách lõi cấp context VIP và context chỉ đọc;
/// đếm số lần mở bản chỉ đọc để chứng minh đường chỉ đọc có thật sự được dùng. Cả hai context đều là context CÓ phạm vi gắn cùng <see cref="IHotelContext"/> của request (như <c>OperationalContext</c> lấy khách sạn qua <c>IHttpContextAccessor</c>).
/// </summary>
public sealed class TestRoleContextProvider : IRoleContextProvider
{
    private readonly HotelScopeRig _rig;
    private readonly IHotelContext _hotelContext;
    private DbContext? _readOnly;

    /// <summary>Tạo provider trên giàn thử.</summary>
    /// <param name="rig">Giàn thử (giữ kết nối + dispose context).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request mà cả hai context dùng.</param>
    public TestRoleContextProvider(HotelScopeRig rig, IHotelContext hotelContext)
    {
        _rig = rig;
        _hotelContext = hotelContext;
        Default = rig.NewDb();
        Default.Ambient = hotelContext;
    }

    /// <inheritdoc />
    DbContext IRoleContextProvider.Default => Default;

    /// <summary>Context mặc định (VIP) của vai trò.</summary>
    public HotelScopeTestDbContext Default { get; }

    /// <summary>Context chỉ đọc đã tạo (null nếu chưa ai xin).</summary>
    public DbContext? ReadOnly => _readOnly;

    /// <summary>Số lần được xin context chỉ đọc.</summary>
    public int ReadOnlyRequests { get; private set; }

    /// <inheritdoc />
    public ValueTask<DbContext> GetReadOnlyAsync(CancellationToken ct = default)
    {
        ReadOnlyRequests++;
        if (_readOnly is null)
        {
            var db = _rig.NewDb();
            db.Ambient = _hotelContext;
            _readOnly = db;
        }
        return new ValueTask<DbContext>(_readOnly);
    }
}
