using System.Collections.Concurrent;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.AspNetCore;

namespace App.Modules.PMS.Application.HotelScope;

/// <summary>
/// Cài đặt <see cref="IHotelContext"/> (scoped — một thể hiện mỗi request; A-82 mục 2, A-83, A-84). Lấy <c>DepartmentId</c> / <c>RoleCode</c> / <c>UserId</c> từ lõi (<see cref="ICurrentUserService"/> — đơn vị là số cuối header <c>RoleCode</c>
/// «{mã vai trò}-{mã đơn vị}», 0 khi không có), XÁC NHẬN tài khoản thật sự giữ vai trò đó ở đơn vị đó bằng chính hàm của <c>PermissionFilter</c> (<see cref="IAuthorizedUserResolver.GetRoleActionHashes"/> — trả <c>null</c> khi không giữ;
/// kết quả đã nằm trong bộ nhớ đệm của lõi và ở đây còn được nhớ cả request), rồi đổi sang khách sạn qua <see cref="IHotelResolver"/>.
/// <para><b>Thời điểm phân giải:</b> <c>HotelScopeViolationFilter</c> gọi <see cref="PrefetchAsync"/> ở ĐẦU MỌI action (bất đồng bộ, trước khi EF / repository cần) nên với request có <c>RoleCode</c> hợp lệ, bộ kiểm vai trò + resolver chạy ở MỌI action kể cả action không đụng dữ liệu có phạm vi
/// (resolver thật phải cache theo đơn vị); <see cref="GetHotelIdAsync"/> vẫn tự phân giải nếu chưa ai gọi (job / middleware). Kết quả — kể cả «rỗng» — được nhớ nên resolver chỉ được gọi MỘT lần mỗi request; request sau (đổi vai trò / đơn vị ⇒ <c>RoleCode</c> khác) có scope mới nên khách sạn đổi theo.</para>
/// <para>Bảo mật: header <c>RoleCode</c> do client gửi nên KHÔNG đủ tin; endpoint chỉ <c>[Authorize]</c> / <c>[AuthorizeActiveUser]</c> không có <c>PermissionFilter</c> để kiểm hộ — vì vậy việc kiểm vai trò nằm ngay ở đây (A-84 mục 2).
/// Giai đoạn 1 không ép «chỉ vào khách sạn mình có vai trò» ngoài điều đó (A-57 mục 3, D12): tài khoản giữ vai trò ở đơn vị nào thì thấy khách sạn của đơn vị đó.</para>
/// </summary>
public sealed class HotelContext : IHotelContext, IDisposable
{
    private readonly ICurrentUserService _currentUser;
    private readonly IAuthorizedUserResolver _users;
    private readonly IHotelResolver _resolver;
    private readonly ILogger<HotelContext> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly ConcurrentDictionary<Type, byte> _sharedWritePermits = new();
    private bool _resolved;
    private int? _hotelId;
    private Exception? _violation;
    private HotelResolveFailedException? _lastFailure;

    /// <summary>
    /// Hàm làm gì: tạo ngữ cảnh cho một request. Tham số: <paramref name="currentUser"/> — nguồn <c>UserId</c> / <c>RoleCode</c> / <c>DepartmentId</c> của lõi; <paramref name="users"/> — kiểm tài khoản giữ vai trò (hàm sẵn có của lõi);
    /// <paramref name="resolver"/> — đổi đơn vị sang khách sạn (mặc định <c>NotConfiguredHotelResolver</c> tới khi module Hotel cài bản thật); <paramref name="logger"/> — nhật ký (ghi LỖI HẠ TẦNG khi phân giải thất bại).
    /// Tác dụng phụ: không (chưa tra gì).
    /// </summary>
    /// <param name="currentUser">Người dùng / đơn vị hiện tại.</param>
    /// <param name="users">Bộ kiểm vai trò của tài khoản.</param>
    /// <param name="resolver">Bộ đổi đơn vị → khách sạn.</param>
    /// <param name="logger">Nhật ký ứng dụng.</param>
    public HotelContext(ICurrentUserService currentUser, IAuthorizedUserResolver users, IHotelResolver resolver, ILogger<HotelContext> logger)
    {
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _users = users ?? throw new ArgumentNullException(nameof(users));
        _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public Exception? Violation => Volatile.Read(ref _violation);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Rỗng (<c>null</c>, KHÔNG gọi resolver) khi: thiếu <c>DepartmentId</c> (0); thiếu <c>UserId</c> / <c>RoleCode</c>; tài khoản KHÔNG giữ vai trò ở đơn vị đó. Resolver trả <c>null</c> hoặc số ≤ 0 ⇒ rỗng (chưa ánh xạ).
    /// Kết quả (kể cả rỗng) được nhớ. Lỗi của bộ kiểm vai trò / resolver ⇒ <see cref="HotelResolveFailedException"/> bọc lỗi gốc (GHI NHẬT KÝ mức Error), ghi vào <see cref="Violation"/> (⇒ HTTP 400 mã <c>HOTEL_RESOLVE_FAILED</c>, không phải 200 + ServerError)
    /// và KHÔNG được nhớ (lần sau thử lại); huỷ (<see cref="OperationCanceledException"/>) thì không bọc.
    /// </remarks>
    public ValueTask<int?> GetHotelIdAsync(CancellationToken cancellationToken = default) => ResolveOnceAsync(recordFailure: true, cancellationToken);

    /// <inheritdoc />
    /// <remarks>[Rule] Lỗi hạ tầng được nuốt ở đây CÓ CHỦ ĐÍCH (không ghi <see cref="Violation"/>, không ném): bộ lọc gọi hàm này cho MỌI action, kể cả action không đụng dữ liệu có phạm vi — resolver hỏng không được làm hỏng chúng.
    /// Nhưng KHÔNG nuốt lặng lẽ: lỗi gốc được GHI NHẬT KÝ mức Error (ở <see cref="ResolveOnceAsync"/>) và nhớ lại để lần dùng thật (đồng bộ) báo đúng nguyên nhân <see cref="HotelResolveFailedException"/>.</remarks>
    public async Task PrefetchAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await ResolveOnceAsync(recordFailure: false, cancellationToken).ConfigureAwait(false);
        }
        catch (HotelResolveFailedException)
        {
            // đã ghi nhật ký + nhớ _lastFailure; không nhớ kết quả: lần dùng thật sẽ thử lại (GetHotelIdAsync) hoặc báo đúng lỗi (GetHotelId)
        }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] KHÔNG chặn luồng, KHÔNG gọi resolver: chưa phân giải ⇒ <see cref="HotelContextRequiredException"/> (ghi <see cref="Violation"/>); nếu lần phân giải trước thất bại vì lỗi hạ tầng thì ném <see cref="HotelResolveFailedException"/> (đúng nguyên nhân, không
    /// nhầm với «chưa gán khách sạn»). Lý do chọn ném thay vì chặn luồng như bản đầu: resolver thật có thể dùng chính <c>OperationalContext</c> của request — chạy nó bên trong bước lấy tham số của EF (giữa một lệnh) gây «second operation» hoặc treo (<see cref="SemaphoreSlim"/> không vào lại được).</remarks>
    public int? GetHotelId()
    {
        if (Volatile.Read(ref _resolved)) return _hotelId;
        Exception notResolved = Volatile.Read(ref _lastFailure) ?? (Exception)new HotelContextRequiredException(
            "Ngữ cảnh khách sạn chưa được phân giải — gọi IHotelContext.GetHotelIdAsync() / PrefetchAsync() (HotelScopeViolationFilter làm ở đầu mỗi action) trước khi dùng đường đồng bộ — chặn (fail-closed).");
        RecordViolation(notResolved);
        throw notResolved;
    }

    /// <inheritdoc />
    public void RecordViolation(Exception violation)
    {
        ArgumentNullException.ThrowIfNull(violation);
        Interlocked.CompareExchange(ref _violation, violation, null);
    }

    /// <inheritdoc />
    public void PermitSharedWrites(Type entityType)
    {
        ArgumentNullException.ThrowIfNull(entityType);
        _sharedWritePermits[entityType] = 0;
    }

    /// <inheritdoc />
    public bool IsSharedWritePermitted(Type entityType) => _sharedWritePermits.ContainsKey(entityType);

    /// <inheritdoc />
    /// <remarks>[Rule] Trạng thái của ĐÚNG request này (scoped) — request sau có <see cref="HotelContext"/> mới nên sổ rỗng, không thừa hưởng khách sạn / giấy phép nào (H1b).</remarks>
    public NewHotelWriteLedger NewHotelWrites { get; } = new();

    /// <summary>Giải phóng khoá nội bộ cuối scope.</summary>
    public void Dispose() => _gate.Dispose();

    /// <summary>
    /// Hàm làm gì: phân giải khách sạn đúng MỘT lần (khoá bằng semaphore, nhớ kết quả kể cả «rỗng»). Tham số: <paramref name="recordFailure"/> — <c>true</c> ghi lỗi hạ tầng vào <see cref="Violation"/> (đường dùng thật), <c>false</c> thì không (tải trước);
    /// <paramref name="cancellationToken"/> — token huỷ. Trả về: <c>Hotel.Id</c> hoặc <c>null</c>. Tác dụng phụ: lỗi hạ tầng ⇒ ghi nhật ký Error (một lần, mẫu tĩnh), nhớ <c>_lastFailure</c>, ném <see cref="HotelResolveFailedException"/>.
    /// </summary>
    /// <param name="recordFailure">Có ghi vi phạm khi lỗi hay không.</param>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Id khách sạn hoặc <c>null</c>.</returns>
    private async ValueTask<int?> ResolveOnceAsync(bool recordFailure, CancellationToken cancellationToken)
    {
        if (Volatile.Read(ref _resolved)) return _hotelId;
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!_resolved)
            {
                try
                {
                    _hotelId = await ResolveAsync(cancellationToken).ConfigureAwait(false);
                    Volatile.Write(ref _lastFailure, null);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Lỗi hạ tầng (mất kết nối CSDL, hết thời gian chờ…) — KHÔNG nuốt lặng lẽ: ghi nhật ký cùng lỗi gốc để vận hành thấy nguyên nhân thật.
                    _logger.LogError(ex, "Không xác định được khách sạn của đơn vị hiện tại: bộ kiểm vai trò hoặc bộ tra khách sạn ném lỗi (chặn fail-closed).");
                    var failed = new HotelResolveFailedException("Không xác định được khách sạn của đơn vị hiện tại (bộ kiểm vai trò / bộ tra khách sạn lỗi) — chặn (fail-closed).", ex);
                    Volatile.Write(ref _lastFailure, failed);
                    if (recordFailure) RecordViolation(failed);
                    throw failed;
                }
                Volatile.Write(ref _resolved, true);
            }
        }
        finally
        {
            _gate.Release();
        }
        return _hotelId;
    }

    /// <summary>
    /// Hàm làm gì: chạy chuỗi xác định khách sạn: <c>DepartmentId</c> &gt; 0 → có <c>UserId</c> + <c>RoleCode</c> → tài khoản giữ vai trò đó ở đơn vị đó → <see cref="IHotelResolver"/>. Tham số: <paramref name="cancellationToken"/> — token huỷ.
    /// Trả về: <c>Hotel.Id</c> (&gt; 0) hoặc <c>null</c> khi bất kỳ bước nào cho kết quả rỗng. Tác dụng phụ: gọi bộ kiểm vai trò (bộ nhớ đệm của lõi) và resolver (có thể đọc CSDL); lỗi của chúng lan ra cho <see cref="ResolveOnceAsync"/> xử lý.
    /// </summary>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Id khách sạn hoặc <c>null</c>.</returns>
    private async Task<int?> ResolveAsync(CancellationToken cancellationToken)
    {
        var departmentId = _currentUser.DepartmentId;
        if (departmentId <= 0) return null;

        var userId = _currentUser.UserId;
        var roleCode = _currentUser.RoleCode;
        if (userId <= 0 || string.IsNullOrEmpty(roleCode)) return null;

        // Cùng hàm PermissionFilter dùng (AuthorizePermissionAttribute): null = tài khoản KHÔNG giữ vai trò đó ở đơn vị đó (header chỉ được thu hẹp quyền, không được mở rộng).
        if (_users.GetRoleActionHashes(userId, roleCode, departmentId) is null) return null;

        var hotelId = await _resolver.ResolveHotelIdAsync(departmentId, cancellationToken).ConfigureAwait(false);
        return hotelId > 0 ? hotelId : null;
    }
}
