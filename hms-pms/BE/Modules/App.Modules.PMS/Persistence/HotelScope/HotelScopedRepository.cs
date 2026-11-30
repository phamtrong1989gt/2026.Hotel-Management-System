using System.Linq.Expressions;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Domain.Core;
using PTCore.Domain.SeedWork;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence.HotelScope;

/// <summary>
/// Lớp nền repository CÓ PHẠM VI KHÁCH SẠN (H1 — A-10, A-82, A-83, A-84; SRS §5.2 / D13, test M15 số 4). Kế thừa <see cref="RoutedEntityRepository{T, TRepo}"/> (đúng lớp nền mà repository PMS vẫn dùng, đăng ký bằng <c>AddRoutedRepository</c>)
/// và GHI ĐÈ MỌI hàm đọc / ghi của <see cref="EntityBaseRepository{T}"/> để tự lọc theo khách sạn của <see cref="IHotelContext"/>. Đây là lớp phòng thủ THỨ HAI: lớp THỨ NHẤT là <see cref="HotelScopedDbContext"/> (bộ lọc truy vấn + concurrency token + kiểm lúc lưu
/// ở <c>OperationalContext</c>) chặn cả những đường không qua repository (<c>BatchActionExecutor</c>, <c>AddLogAsync</c> tự lưu…); repository thêm việc PHÂN BIỆT «không tồn tại» với «thuộc khách sạn khác» (403) và thông điệp rõ ràng.
/// <list type="bullet">
/// <item><b>Đọc</b> — chỉ thấy bản ghi của khách sạn đang chọn (dạng <see cref="ISharedOrHotelScoped"/> thấy thêm mẫu chung <c>HotelId = null</c>).
/// <b>QUY TẮC NHẤT QUÁN (A-84 mục 5):</b> hàm THEO ID (<c>GetByIdAsync</c> · <c>FindAsync</c> · <c>ExistsAsync</c> · <c>GetByIdsAsync</c>) mà bản ghi TỒN TẠI nhưng thuộc khách sạn KHÁC ⇒ <see cref="HotelAccessDeniedException"/> (⇒ HTTP 403); không tồn tại ⇒ <c>null</c> / <c>false</c> / rỗng như thường.
/// Hàm THEO ĐIỀU KIỆN (<c>GetSingleAsync(x =&gt; …)</c> · <c>FirstOrDefaultAsync</c> · <c>Search*</c> · <c>GetAll*</c> · <c>Count</c> · <c>Any</c> · <c>Sum</c>…) chỉ LỌC: bản ghi khách sạn khác đơn giản KHÔNG THẤY (không 403, không lộ sự tồn tại). Khoá ngoại tới entity theo khách sạn
/// kiểm bằng <see cref="HotelScopeReferenceExtensions.EnsureSameHotelAsync{T}(IEntityBaseRepository{T}, int, CancellationToken)"/> (bắt buộc).</item>
/// <item><b>Ghi</b> — <c>HotelId</c> LUÔN lấy từ ngữ cảnh (giá trị client gửi bị bỏ), bất biến sau khi tạo; sửa / xoá bản ghi khách sạn khác ⇒ từ chối. Trước khi lưu, <see cref="SaveChangesAsync"/> kiểm LẠI từng bản ghi sắp sửa / xoá với CSDL
/// (chặn thực thể rời dựng với Id của khách sạn khác). Mẫu chung (<c>HotelId = null</c>) KHÔNG ghi được từ ngữ cảnh khách sạn trừ khi lớp con bật <see cref="AllowSharedWrites"/>.</item>
/// <item><b>Thiếu ngữ cảnh</b> (đơn vị chưa gán khách sạn) mà đụng repository này ⇒ <see cref="HotelContextRequiredException"/> (fail-closed).</item>
/// <item><b>Đường ghi HẸP cho khách sạn MỚI</b> (H1b, K77): <see cref="AddForNewHotelAsync"/> — CHỈ INSERT, CHỈ cho khách sạn vừa INSERT trong chính giao dịch đang mở của request (xem <see cref="ICrossHotelWriteRepository{T}"/> / <see cref="NewHotelWriteLedger"/>); mọi đường khác vẫn chỉ ghi khách sạn của request.</item>
/// <item><b>Đường <c>isReadOnly: true</c></b> chuyển sang một thể hiện CÙNG lớp (do <c>RoutedEntityRepository</c> tạo qua <c>ActivatorUtilities</c> với <see cref="IHotelContext"/> lấy từ CÙNG scope) nên bản chỉ đọc cũng lọc theo ngữ cảnh của request;
/// <see cref="ReadOnlyRepositoryAsync"/> kiểm lại điều đó (cùng lớp có phạm vi, cùng <see cref="IHotelContext"/>) và ném lỗi nếu không.</item>
/// </list>
/// <para>Giới hạn (GAP, xem README): truy vấn riêng của lớp con viết bằng <c>_context</c> / <c>FromSql</c>, <c>Database()</c> và <c>UnitOfWork</c> KHÔNG đi qua lớp này — lớp con dùng <c>_context.Set&lt;T&gt;()</c> bị gate
/// <c>HotelScopeArchitectureTests</c> chặn. <c>GetSingleAsync</c> ×2 và <c>Add</c> của lớp nền KHÔNG virtual nên được che bằng <c>new</c> + cài lại <see cref="IEntityBaseRepository{T}"/>
/// (gọi qua giao diện hoặc lớp con đều vào bản có phạm vi; gọi qua biến kiểu <see cref="EntityBaseRepository{T}"/> thì KHÔNG).</para>
/// </summary>
/// <typeparam name="T">Entity cài ĐÚNG MỘT trong <see cref="IHotelScoped"/> / <see cref="ISharedOrHotelScoped"/>.</typeparam>
/// <typeparam name="TRepo">Giao diện repository cụ thể (như <see cref="RoutedEntityRepository{T, TRepo}"/>).</typeparam>
public abstract class HotelScopedRepository<T, TRepo> : RoutedEntityRepository<T, TRepo>, IEntityBaseRepository<T>, ICrossHotelReadRepository<T>, ICrossHotelWriteRepository<T>, IHotelScopedRepository
    where T : class, IAggregateRoot, new()
    where TRepo : class
{
    private const string HotelIdProperty = "HotelId";
    private const string IdProperty = "Id";

    /// <summary>Hai dạng entity (A-82 mục 5).</summary>
    private enum Shape
    {
        /// <summary><see cref="IHotelScoped"/> — <c>HotelId</c> bắt buộc.</summary>
        Hotel,

        /// <summary><see cref="ISharedOrHotelScoped"/> — <c>HotelId</c> trống = mẫu chung.</summary>
        SharedOrHotel,
    }

    private static readonly Shape? EntityShape = DetectShape();

    private readonly IHotelContext _hotelContext;

    /// <summary>
    /// Hàm làm gì: khởi tạo repository có phạm vi trên context của vai trò. Tham số: <paramref name="context"/> — DbContext của vai trò; <paramref name="memoryCache"/> — bộ nhớ đệm của lớp nền;
    /// <paramref name="hotelContext"/> — ngữ cảnh khách sạn của request (scoped; <c>ActivatorUtilities</c> lấy từ DI nên lớp con chỉ cần khai tham số này). Tác dụng phụ: ném <see cref="InvalidOperationException"/> nếu <typeparamref name="T"/> sai dạng.
    /// </summary>
    /// <param name="context">DbContext của vai trò.</param>
    /// <param name="memoryCache">Bộ nhớ đệm dùng chung.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    protected HotelScopedRepository(DbContext context, IMemoryCache memoryCache, IHotelContext hotelContext) : base(context, memoryCache)
    {
        _hotelContext = hotelContext ?? throw new ArgumentNullException(nameof(hotelContext));
        if (EntityShape is null)
            throw new InvalidOperationException(
                $"{typeof(T).Name} phải cài ĐÚNG MỘT trong IHotelScoped / ISharedOrHotelScoped và có thuộc tính công khai '{HotelIdProperty}' — {GetType().Name} không dùng được HotelScopedRepository.");
    }

    /// <summary>
    /// Cho phép ghi (thêm / sửa / xoá) mẫu CHUNG (<c>HotelId = null</c>) của entity dạng <see cref="ISharedOrHotelScoped"/> từ ngữ cảnh khách sạn. Mặc định <c>false</c> = CHẶN (A-82 mục 5);
    /// lớp con của MOD-14 chỉ bật khi dev chốt ai được sửa mẫu chung. Không có tác dụng với dạng <see cref="IHotelScoped"/>.
    /// </summary>
    protected virtual bool AllowSharedWrites => false;

    /// <summary>
    /// Cho phép đường ghi HẸP khách sạn mới (<see cref="AddForNewHotelAsync"/>, H1b — K77) trên repository này. Mặc định <c>false</c> = <see cref="NotSupportedException"/> TRƯỚC khi cấp giấy phép: dù <see cref="HotelScopedRepository{T, TRepo}"/> cài
    /// <see cref="ICrossHotelWriteRepository{T}"/> cho MỌI repository có phạm vi, chỉ repository nào <c>override</c> trả <c>true</c> mới ghi được. CHỈ repository của <c>TaxAndServiceCharge</c> / <c>Warehouse</c> (K77), <c>TimeSystem</c> (bên nhận EV-18 chạy trong chính giao dịch K77 — F-11-01 R-11-01-3) và 17 đích của bộ danh mục chuẩn (A-107, bên nhận <c>HotelDefaultsHotelCreatedHandler</c>)
    /// được bật — gate <c>HotelScopeArchitectureTests</c> canh bằng phản chiếu lẫn quét nguồn; bật cho repository khác là quyết định bảo mật phải qua review.
    /// </summary>
    protected virtual bool AllowNewHotelWrites => false;

    /// <summary>
    /// Hàm làm gì: ĐIỂM XUẤT PHÁT cho truy vấn RIÊNG của lớp con (đếm gom nhóm, join… mà hàm chuẩn không có) — trả <c>DbSet</c> đã gắn điều kiện khách sạn của request. Lớp con KHÔNG được tự dùng <c>_context</c> /
    /// <c>FromSql</c> / <c>Database()</c> (gate <c>HotelScopeArchitectureTests</c> chặn; dòng đã rà tay thì ghi chú <c>// hotel-scope-ok: lý do</c>). Tham số: <paramref name="cancellationToken"/> — token huỷ.
    /// Trả về: truy vấn gốc đã lọc (chưa thực thi); ném <see cref="HotelContextRequiredException"/> nếu ngữ cảnh rỗng. Chỉ chạy trên context VIP của repository này (không có <c>isReadOnly</c>).
    /// </summary>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Truy vấn đã lọc theo khách sạn.</returns>
    protected async ValueTask<IQueryable<T>> ScopedQueryAsync(CancellationToken cancellationToken = default)
        => _context.Set<T>().Where(ReadScope(await RequireHotelIdAsync(cancellationToken)));

    // ═══ ĐỌC ═════════════════════════════════════════════════════════════════

    /// <inheritdoc />
    /// <remarks>[Rule] Bản chỉ đọc PHẢI là thể hiện có phạm vi cùng <see cref="IHotelContext"/>; không thì chặn (A-82 điểm dễ thủng a).</remarks>
    protected override async ValueTask<IEntityBaseRepository<T>> ReadOnlyRepositoryAsync(CancellationToken cancellationToken)
    {
        var sibling = await base.ReadOnlyRepositoryAsync(cancellationToken);
        if (sibling is HotelScopedRepository<T, TRepo> scoped && ReferenceEquals(scoped._hotelContext, _hotelContext)) return sibling;
        throw Fail(new InvalidOperationException(
            $"Bản chỉ đọc của {GetType().Name} không phải thể hiện có phạm vi khách sạn dùng chung IHotelContext của request — chặn để không đọc lọt khách sạn khác."));
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Bản ghi tồn tại nhưng thuộc khách sạn khác ⇒ <see cref="HotelAccessDeniedException"/>; không tồn tại ⇒ <c>null</c>.</remarks>
    public override async Task<T?> GetByIdAsync(int id, bool asNoTracking = true, CancellationToken cancellationToken = default, bool isReadOnly = false)
    {
        if (isReadOnly) return await (await ScopedReadOnlyAsync(cancellationToken)).GetByIdAsync(id, asNoTracking, cancellationToken, isReadOnly: false);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        var visible = await base.FirstOrDefaultAsync(And(ReadScope(hotelId), ById(id)), asNoTracking, cancellationToken);
        if (visible is not null) return visible;
        if (await AnyUnscopedAsync(ById(id), Not(ReadScope(hotelId)), false, cancellationToken))
            throw Fail(new HotelAccessDeniedException($"{typeof(T).Name} #{id} thuộc khách sạn khác khách sạn đang chọn (#{hotelId}) — từ chối đọc."));
        return null;
    }

    /// <inheritdoc />
    public override async Task<List<T>> GetAllAsync(CancellationToken cancellationToken = default, bool isReadOnly = false)
    {
        if (isReadOnly) return await (await ScopedReadOnlyAsync(cancellationToken)).GetAllAsync(cancellationToken, isReadOnly: false);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        return await base.GetAllAsync(ReadScope(hotelId), cancellationToken, isReadOnly: false);
    }

    /// <inheritdoc />
    public override async Task<List<T>> GetAllAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default, bool isReadOnly = false)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        if (isReadOnly) return await (await ScopedReadOnlyAsync(cancellationToken)).GetAllAsync(predicate, cancellationToken, isReadOnly: false);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        return await base.GetAllAsync(And(ReadScope(hotelId), predicate), cancellationToken, isReadOnly: false);
    }

    /// <inheritdoc />
    public override async Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, bool asNoTracking = true, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        return await base.FirstOrDefaultAsync(And(ReadScope(hotelId), predicate), asNoTracking, cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] <c>FindAsync</c> của EF nhìn bộ theo dõi trước và có thể nạp bản ghi khách sạn khác — nếu vậy thì GỠ khỏi bộ theo dõi rồi từ chối (<see cref="HotelAccessDeniedException"/>).</remarks>
    public override async Task<T?> FindAsync(int id, CancellationToken cancellationToken = default)
    {
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        var entity = await base.FindAsync(id, cancellationToken);
        if (entity is not null)
        {
            if (IsReadable(HotelIdOf(entity), hotelId)) return entity;
            _context.Entry(entity).State = EntityState.Detached;
        }
        // Không thấy (hoặc vừa gỡ) — phân biệt «không tồn tại» với «thuộc khách sạn khác» (bộ lọc của context có thể đã che bản ghi khách sạn khác).
        if (entity is not null || await AnyUnscopedAsync(ById(id), Not(ReadScope(hotelId)), false, cancellationToken))
            throw Fail(new HotelAccessDeniedException($"{typeof(T).Name} #{id} thuộc khách sạn khác khách sạn đang chọn (#{hotelId}) — từ chối đọc."));
        return null;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Tồn tại ở khách sạn khác ⇒ <see cref="HotelAccessDeniedException"/> (không trả <c>false</c> để không che việc dò Id).</remarks>
    public override async Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
    {
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        if (await base.AnyAsync(And(ReadScope(hotelId), ById(id)), cancellationToken)) return true;
        if (await AnyUnscopedAsync(ById(id), Not(ReadScope(hotelId)), false, cancellationToken))
            throw Fail(new HotelAccessDeniedException($"{typeof(T).Name} #{id} thuộc khách sạn khác khách sạn đang chọn (#{hotelId}) — từ chối."));
        return false;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Có ít nhất một Id thuộc khách sạn khác ⇒ <see cref="HotelAccessDeniedException"/> (không trả một phần); Id không tồn tại bị bỏ qua.</remarks>
    public override async Task<List<T>> GetByIdsAsync(List<int> ids, CancellationToken cancellationToken = default, bool isReadOnly = false)
    {
        if (isReadOnly) return await (await ScopedReadOnlyAsync(cancellationToken)).GetByIdsAsync(ids, cancellationToken, isReadOnly: false);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        if (ids == null || ids.Count == 0) return new List<T>();
        var distinctIds = ids.Distinct().ToList();
        Expression<Func<T, bool>> inIds = x => distinctIds.Contains(EF.Property<int>(x, IdProperty));
        var visible = await base.GetAllAsync(And(ReadScope(hotelId), inIds), cancellationToken, isReadOnly: false);
        if (visible.Count < distinctIds.Count && await AnyUnscopedAsync(inIds, Not(ReadScope(hotelId)), false, cancellationToken))
            throw Fail(new HotelAccessDeniedException($"Danh sách {typeof(T).Name} có bản ghi thuộc khách sạn khác khách sạn đang chọn (#{hotelId}) — từ chối đọc."));
        return visible;
    }

    /// <inheritdoc />
    public override async Task<APIResponse<List<T>>> SearchPagedAsync(
        int page, int limit,
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        Expression<Func<T, T>>? select = null,
        CancellationToken cancellationToken = default,
        bool isReadOnly = false)
    {
        if (isReadOnly) return await (await ScopedReadOnlyAsync(cancellationToken)).SearchPagedAsync(page, limit, predicate, orderBy, select, cancellationToken, isReadOnly: false);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        return await base.SearchPagedAsync(page, limit, And(ReadScope(hotelId), predicate), orderBy, select, cancellationToken, isReadOnly: false);
    }

    /// <inheritdoc />
    public override async Task<CursorPagedResult<T>> SearchPagedByCursorAsync(
        int pageSize,
        Expression<Func<T, bool>> predicate,
        Func<IQueryable<T>, IOrderedQueryable<T>> orderBy,
        Func<T, long> cursorSelector,
        CancellationToken cancellationToken = default,
        bool isReadOnly = false)
    {
        if (isReadOnly) return await (await ScopedReadOnlyAsync(cancellationToken)).SearchPagedByCursorAsync(pageSize, predicate, orderBy, cursorSelector, cancellationToken, isReadOnly: false);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        return await base.SearchPagedByCursorAsync(pageSize, And(ReadScope(hotelId), predicate), orderBy, cursorSelector, cancellationToken, isReadOnly: false);
    }

    /// <inheritdoc />
    public override async Task<List<T>> SearchAsync(
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        Expression<Func<T, T>>? select = null,
        CancellationToken cancellationToken = default,
        bool isReadOnly = false)
    {
        if (isReadOnly) return await (await ScopedReadOnlyAsync(cancellationToken)).SearchAsync(predicate, orderBy, select, cancellationToken, isReadOnly: false);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        return await base.SearchAsync(And(ReadScope(hotelId), predicate), orderBy, select, cancellationToken, isReadOnly: false);
    }

    /// <inheritdoc />
    public override async Task<List<T>> SearchAsync(
        bool asNoTracking,
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        Expression<Func<T, T>>? select = null,
        CancellationToken cancellationToken = default,
        bool isReadOnly = false)
    {
        if (isReadOnly) return await (await ScopedReadOnlyAsync(cancellationToken)).SearchAsync(asNoTracking, predicate, orderBy, select, cancellationToken, isReadOnly: false);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        return await base.SearchAsync(asNoTracking, And(ReadScope(hotelId), predicate), orderBy, select, cancellationToken, isReadOnly: false);
    }

    /// <inheritdoc />
    public override async Task<List<TResult>> SearchAsync<TResult>(
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        Expression<Func<T, TResult>>? select = null,
        CancellationToken cancellationToken = default,
        bool isReadOnly = false)
    {
        if (isReadOnly) return await (await ScopedReadOnlyAsync(cancellationToken)).SearchAsync<TResult>(predicate, orderBy, select, cancellationToken, isReadOnly: false);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        return await base.SearchAsync<TResult>(And(ReadScope(hotelId), predicate), orderBy, select, cancellationToken, isReadOnly: false);
    }

    /// <inheritdoc />
    public override async Task<List<T>> SearchTopAsync(
        int top,
        Expression<Func<T, bool>>? predicate = null,
        Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
        Expression<Func<T, T>>? select = null,
        CancellationToken cancellationToken = default,
        bool isReadOnly = false)
    {
        if (isReadOnly) return await (await ScopedReadOnlyAsync(cancellationToken)).SearchTopAsync(top, predicate, orderBy, select, cancellationToken, isReadOnly: false);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        return await base.SearchTopAsync(top, And(ReadScope(hotelId), predicate), orderBy, select, cancellationToken, isReadOnly: false);
    }

    /// <inheritdoc />
    public override async Task<int> CountAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default, bool isReadOnly = false)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        if (isReadOnly) return await (await ScopedReadOnlyAsync(cancellationToken)).CountAsync(predicate, cancellationToken, isReadOnly: false);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        return await base.CountAsync(And(ReadScope(hotelId), predicate), cancellationToken, isReadOnly: false);
    }

    /// <inheritdoc />
    public override async Task<decimal> SumAsync(Expression<Func<T, bool>> predicate, Expression<Func<T, decimal>> selector, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        return await base.SumAsync(And(ReadScope(hotelId), predicate), selector, cancellationToken);
    }

    /// <inheritdoc />
    public override async Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        return await base.AnyAsync(And(ReadScope(hotelId), predicate), cancellationToken);
    }

    /// <summary>
    /// Hàm làm gì: che <c>EntityBaseRepository.GetSingleAsync</c> (KHÔNG virtual) — lấy MỘT bản ghi theo điều kiện, chỉ trong khách sạn đang chọn. Điều kiện khách sạn nằm trong mệnh đề <c>Where</c> chứ KHÔNG phải bộ lọc toàn cục của EF
    /// nên <c>ignoreQueryFilter</c> ở bản dưới KHÔNG vượt qua được (A-82 điểm dễ thủng b). Tham số: <paramref name="asNoTracking"/> — không theo dõi thay đổi; <paramref name="predicate"/> — điều kiện (được AND với điều kiện khách sạn);
    /// <paramref name="cancellationToken"/> — token huỷ; <paramref name="isReadOnly"/> — đọc từ server chỉ đọc (bản chỉ đọc cũng lọc). Trả về: bản ghi hoặc <c>null</c> (không thấy / thuộc khách sạn khác). Tác dụng phụ: một lần đọc CSDL.
    /// </summary>
    /// <param name="asNoTracking">Không theo dõi thay đổi.</param>
    /// <param name="predicate">Điều kiện lọc.</param>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <param name="isReadOnly">Đọc từ server chỉ đọc.</param>
    /// <returns>Bản ghi hoặc <c>null</c>.</returns>
    public new async Task<T?> GetSingleAsync(bool asNoTracking, Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default, bool isReadOnly = false)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        if (isReadOnly) return await (await ScopedReadOnlyAsync(cancellationToken)).GetSingleAsync(asNoTracking, predicate, cancellationToken, isReadOnly: false);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        return await base.GetSingleAsync(asNoTracking, And(ReadScope(hotelId), predicate), cancellationToken, isReadOnly: false);
    }

    /// <summary>
    /// Hàm làm gì: như <see cref="GetSingleAsync(bool, Expression{Func{T, bool}}, CancellationToken, bool)"/> nhưng có <paramref name="ignoreQueryFilter"/> (bỏ bộ lọc toàn cục của EF, vd xoá mềm). Điều kiện khách sạn
    /// KHÔNG phải bộ lọc toàn cục nên vẫn áp dụng khi <paramref name="ignoreQueryFilter"/> = <c>true</c>. Tham số / tác dụng phụ: như bản trên, thêm <paramref name="ignoreQueryFilter"/>. Trả về: bản ghi hoặc <c>null</c>.
    /// </summary>
    /// <param name="asNoTracking">Không theo dõi thay đổi.</param>
    /// <param name="ignoreQueryFilter">Bỏ bộ lọc toàn cục của EF (xoá mềm…) — KHÔNG gỡ được điều kiện khách sạn.</param>
    /// <param name="predicate">Điều kiện lọc.</param>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <param name="isReadOnly">Đọc từ server chỉ đọc.</param>
    /// <returns>Bản ghi hoặc <c>null</c>.</returns>
    public new async Task<T?> GetSingleAsync(bool asNoTracking, bool ignoreQueryFilter, Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default, bool isReadOnly = false)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        if (isReadOnly) return await (await ScopedReadOnlyAsync(cancellationToken)).GetSingleAsync(asNoTracking, ignoreQueryFilter, predicate, cancellationToken, isReadOnly: false);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        return await base.GetSingleAsync(asNoTracking, ignoreQueryFilter, And(ReadScope(hotelId), predicate), cancellationToken, isReadOnly: false);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Chỉ đọc, không đổi ngữ cảnh khách sạn của request; chỉ bản ghi RIÊNG của khách sạn nguồn (mẫu chung không tính); cần ngữ cảnh khách sạn (người gọi đang làm trong một khách sạn).
    /// Chỉ gỡ ĐÚNG bộ lọc phạm vi khách sạn (<c>IgnoreQueryFilters([HotelScopeFilterKey])</c>) — bộ lọc có tên khác (xoá mềm…) vẫn áp; vì chính mục đích là đọc khách sạn khác; không theo dõi thay đổi nên không ghi ngược được.
    /// <para><b>Nợ bảo mật (A-84 vòng ba mục 6a):</b> đọc BẤT KỲ <paramref name="sourceHotelId"/> mà không kiểm quyền ở khách sạn nguồn — hợp lệ ở giai đoạn 1 (D12: luồng phẳng); từ giai đoạn có phân quyền theo khách sạn PHẢI kiểm vai trò ở đơn vị nguồn (dev chưa quyết cách làm).</para></remarks>
    public async Task<List<T>> GetAllFromHotelAsync(int sourceHotelId, Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default)
    {
        await RequireHotelIdAsync(cancellationToken);
        if (sourceHotelId <= 0) throw new ArgumentOutOfRangeException(nameof(sourceHotelId), sourceHotelId, "Khách sạn nguồn phải là số nguyên > 0.");
        Expression<Func<T, bool>> fromSource;
        if (EntityShape == Shape.Hotel) fromSource = x => EF.Property<int>(x, HotelIdProperty) == sourceHotelId;
        else fromSource = x => EF.Property<int?>(x, HotelIdProperty) == sourceHotelId;
        return await _context.Set<T>().IgnoreQueryFilters([HotelScopedDbContext.HotelScopeFilterKey]).AsNoTracking().Where(And(fromSource, predicate)).ToListAsync(cancellationToken);
    }

    // ═══ GHI ═════════════════════════════════════════════════════════════════

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] ĐƯỜNG GHI HẸP cho K77 (H1b) — thứ tự kiểm: repository này được bật (<see cref="AllowNewHotelWrites"/> = <c>true</c>; mặc định false ⇒ <see cref="NotSupportedException"/>, chưa cấp phép gì) → dạng <see cref="IHotelScoped"/> → CÓ giao dịch CSDL đang mở (<c>Database.CurrentTransaction</c>; thiếu ⇒ <see cref="InvalidOperationException"/>, K77 phải là MỘT giao dịch — R-02-01-30)
    /// → <paramref name="newHotel"/> đã có Id → khách sạn đó đã được <c>HotelScopedDbContext</c> ghi nhận là VỪA INSERT trong đúng giao dịch này của request này (<see cref="NewHotelWriteLedger.Authorize"/>; không thì <see cref="HotelAccessDeniedException"/> ⇒ 403) →
    /// đặt <c>HotelId</c> = Id khách sạn mới (giá trị client / mapper đặt bị bỏ) → đánh dấu Added. KHÔNG nhìn ngữ cảnh khách sạn của request (khách sạn ĐẦU TIÊN: ngữ cảnh rỗng vẫn dùng được), KHÔNG đọc header, KHÔNG đổi bộ lọc đọc.
    /// Không có hàm tương ứng cho Update / Delete / đọc.
    /// </remarks>
    public async Task AddForNewHotelAsync(IHotelRoot newHotel, T entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(newHotel);
        ArgumentNullException.ThrowIfNull(entity);
        cancellationToken.ThrowIfCancellationRequested();
        if (!AllowNewHotelWrites)
            throw new NotSupportedException(
                $"{GetType().Name}: repository này KHÔNG được bật đường ghi khách sạn mới — chỉ repository của 20 đích đã khai (TaxAndServiceCharge, Warehouse, TimeSystem + 17 đích của bộ chuẩn A-107; giao dịch thêm khách sạn) override AllowNewHotelWrites => true (H1b).");
        if (EntityShape != Shape.Hotel || entity is not IHotelScoped scoped)
            throw new NotSupportedException($"{typeof(T).Name}: đường ghi khách sạn mới chỉ dành cho entity IHotelScoped (HotelId bắt buộc) — dạng chung ISharedOrHotelScoped không dùng được.");

        var transaction = _context.Database.CurrentTransaction
            ?? throw new InvalidOperationException(
                $"{GetType().Name}.AddForNewHotelAsync cần một giao dịch CSDL đang mở: thêm khách sạn (K77) phải là MỘT giao dịch — bọc cả khách sạn lẫn bản ghi con trong ITransactionExecutor.ExecuteInTransactionAsync (R-02-01-30).");
        var hotelId = newHotel.Id;
        if (hotelId <= 0)
            throw new InvalidOperationException("Khách sạn mới chưa có Id — lưu khách sạn (SaveChangesAsync) TRƯỚC khi thêm bản ghi con để CSDL cấp Id.");

        try
        {
            _hotelContext.NewHotelWrites.Authorize(entity, hotelId, transaction.TransactionId);
        }
        catch (HotelAccessDeniedException denied)
        {
            Fail(denied);
            throw;
        }

        try
        {
            scoped.HotelId = hotelId;
            await base.AddAsync(entity, cancellationToken);
        }
        catch
        {
            // AddAsync ném (vd trùng khoá với thực thể đang theo dõi): KHÔNG để giấy phép treo tới hết request cho một thực thể chưa vào bộ theo dõi.
            _hotelContext.NewHotelWrites.Consume(entity);
            throw;
        }
    }

    /// <summary>
    /// Hàm làm gì: che <c>EntityBaseRepository.Add</c> (KHÔNG virtual) — đặt <c>HotelId</c> từ ngữ cảnh rồi thêm. Giá trị client gửi bị bỏ. Tham số: <paramref name="entity"/> — entity mới. Trả về: chính entity đã thêm.
    /// Tác dụng phụ: đánh dấu Added trong bộ theo dõi (chưa lưu); đường đồng bộ nên cần ngữ cảnh đã phân giải (xem <see cref="IHotelContext.GetHotelId"/>).
    /// </summary>
    /// <param name="entity">Entity mới.</param>
    /// <returns>Chính entity đã thêm.</returns>
    public new T Add(T entity)
    {
        Stamp(entity, RequireHotelId());
        return base.Add(entity);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] <c>HotelId</c> lấy từ ngữ cảnh, bỏ giá trị client gửi (dạng chung: <c>null</c> chỉ được giữ khi <see cref="AllowSharedWrites"/>).</remarks>
    public override async Task AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        Stamp(entity, await RequireHotelIdAsync(cancellationToken));
        await base.AddAsync(entity, cancellationToken);
    }

    /// <inheritdoc />
    public override async Task AddRangeAsync(List<T> entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var hotelId = await RequireHotelIdAsync(cancellationToken);
        foreach (var item in entity) Stamp(item, hotelId);
        await base.AddRangeAsync(entity, cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Từ chối khi bản ghi thuộc khách sạn khác (hoặc là mẫu chung mà chưa được phép) hoặc khi <c>HotelId</c> bị đổi so với giá trị đã nạp; cột <c>HotelId</c> không bao giờ vào câu UPDATE (bất biến).</remarks>
    public override void Update(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        EnsureWritable(entity, RequireHotelId());
        EnsureHotelIdUnchanged(_context.Entry(entity));
        base.Update(entity);
        var entry = _context.Entry(entity);
        if (entry.State == EntityState.Modified) entry.Property(HotelIdProperty).IsModified = false;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Từ chối xoá bản ghi khách sạn khác (hoặc mẫu chung chưa được phép).</remarks>
    public override void Delete(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        EnsureWritable(entity, RequireHotelId());
        EnsureHotelIdUnchanged(_context.Entry(entity));
        base.Delete(entity);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Chỉ nạp lại thực thể ĐANG được theo dõi ở trạng thái <c>Unchanged</c> / <c>Modified</c> (Detached / Added / Deleted ⇒ <see cref="InvalidOperationException"/> — không dùng làm đường nạp hàng tuỳ ý);
    /// thực thể kiểu <typeparamref name="T"/> thuộc ngoài phạm vi khách sạn đang chọn ⇒ <see cref="HotelAccessDeniedException"/>. Thực thể kiểu khác cùng context không thuộc phạm vi của repository này.</remarks>
    public override async Task ReloadEntityAsync(object entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var entry = _context.Entry(entity);
        if (entry.State is not (EntityState.Unchanged or EntityState.Modified))
            throw new InvalidOperationException($"{GetType().Name}.ReloadEntityAsync chỉ nạp lại thực thể đang được theo dõi (Unchanged / Modified); trạng thái hiện tại: {entry.State}.");
        if (entity is T typed)
        {
            var hotelId = await RequireHotelIdAsync(cancellationToken);
            if (!IsReadable(HotelIdOf(typed), hotelId))
                throw Fail(new HotelAccessDeniedException($"Nạp lại {typeof(T).Name} thuộc khách sạn khác khách sạn đang chọn (#{hotelId}) — từ chối."));
        }
        await base.ReloadEntityAsync(entity, cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Chỉ xoá trong phạm vi GHI của khách sạn đang chọn; bản ghi ngoài phạm vi đơn giản không bị đụng tới.</remarks>
    public override async Task<int> DeleteWhereAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var hotelId = await RequireHotelIdAsync(cancellationToken);   // bất đồng bộ: có thể là lời gọi đầu tiên của request
        return await base.DeleteWhereAsync(And(WriteScope(hotelId), predicate), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Chặn hẳn: <c>UpdateSettersBuilder</c> không cho đọc danh sách cột bị đặt nên không bảo đảm được <c>HotelId</c> bất biến (A-82 mục 4) — dùng <see cref="Update"/> hoặc <c>DeleteWhere*</c>; ghi <c>GAPS</c> H1.</remarks>
    public override Task<int> UpdateWhereAsync(
        Expression<Func<T, bool>> predicate,
        Action<Microsoft.EntityFrameworkCore.Query.UpdateSettersBuilder<T>> setProperties,
        CancellationToken cancellationToken = default)
        => throw new NotSupportedException(
            $"{GetType().Name}: UpdateWhereAsync không dùng được trên repository có phạm vi khách sạn (không kiểm soát được việc đặt lại HotelId). Tải bản ghi qua repository rồi gọi Update.");

    /// <inheritdoc />
    public override void DeleteWhere(Expression<Func<T, bool>> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        base.DeleteWhere(And(WriteScope(RequireHotelId()), predicate));
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Trước khi lưu, kiểm LẠI mọi bản ghi kiểu <typeparamref name="T"/> đang chờ ghi trong context: thêm → <c>HotelId</c> đúng ngữ cảnh; sửa / xoá → hàng thật trong CSDL phải thuộc phạm vi GHI của khách sạn đang chọn
    /// (chặn thực thể rời dựng với Id của khách sạn khác). Lưu qua một repository khác dùng chung context thì bước này không chạy (GAP).</remarks>
    public override async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await VerifyPendingWritesAsync(cancellationToken);
        await base.SaveChangesAsync(cancellationToken);
    }

    // ═══ NỘI BỘ ══════════════════════════════════════════════════════════════

    /// <summary>Dạng entity (A-82 mục 5); <c>null</c> nếu <typeparamref name="T"/> sai dạng.</summary>
    private static Shape? DetectShape()
    {
        var plain = typeof(IHotelScoped).IsAssignableFrom(typeof(T));
        var shared = typeof(ISharedOrHotelScoped).IsAssignableFrom(typeof(T));
        if (plain == shared) return null;
        var property = typeof(T).GetProperty(HotelIdProperty, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (property is null) return null;
        return plain ? Shape.Hotel : Shape.SharedOrHotel;
    }

    /// <summary>
    /// Hàm làm gì: lấy khách sạn của ngữ cảnh (ĐỒNG BỘ — cho Add / Update / Delete / DeleteWhere). Tham số: không. Trả về: Id khách sạn; ném <see cref="HotelContextRequiredException"/> khi ngữ cảnh rỗng,
    /// hoặc ngoại lệ của <see cref="IHotelContext.GetHotelId"/> khi chưa phân giải. Tác dụng phụ: ghi vi phạm vào ngữ cảnh khi ném.
    /// </summary>
    /// <returns>Id khách sạn đang chọn.</returns>
    private int RequireHotelId()
        => _hotelContext.GetHotelId() ?? throw Fail(new HotelContextRequiredException(NotAssignedMessage()));

    /// <summary>
    /// Hàm làm gì: như <see cref="RequireHotelId"/> nhưng KHÔNG chặn luồng — tự phân giải bất đồng bộ nếu chưa. Tham số: <paramref name="cancellationToken"/> — token huỷ. Trả về: Id khách sạn đang chọn.
    /// Tác dụng phụ: có thể đọc CSDL qua <see cref="IHotelResolver"/> lần đầu; ghi vi phạm vào ngữ cảnh khi ném.
    /// </summary>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Id khách sạn đang chọn.</returns>
    private async ValueTask<int> RequireHotelIdAsync(CancellationToken cancellationToken)
        => await _hotelContext.GetHotelIdAsync(cancellationToken) ?? throw Fail(new HotelContextRequiredException(NotAssignedMessage()));

    /// <summary>Hàm làm gì: dựng thông điệp (cho nhật ký) khi ngữ cảnh khách sạn rỗng. Tham số: không. Trả về: chuỗi thông điệp có tên repository. Tác dụng phụ: không.</summary>
    /// <returns>Thông điệp cho nhật ký.</returns>
    private string NotAssignedMessage()
        => $"{HotelContextRequiredException.UserMessage} (hoặc request không mang đơn vị) — {GetType().Name} có phạm vi khách sạn nên bị chặn (fail-closed).";

    /// <summary>
    /// Hàm làm gì: ghi vi phạm vào ngữ cảnh (để bộ lọc trả 403 / 400 kể cả khi dịch vụ đã bắt ngoại lệ) rồi trả chính ngoại lệ để <c>throw</c>. Tham số: <paramref name="violation"/> — ngoại lệ sắp ném.
    /// Trả về: chính <paramref name="violation"/>. Tác dụng phụ: đặt <see cref="IHotelContext.Violation"/> (chỉ vi phạm đầu tiên được nhớ).
    /// </summary>
    /// <param name="violation">Ngoại lệ vi phạm.</param>
    /// <returns>Chính ngoại lệ đã ghi.</returns>
    private Exception Fail(Exception violation)
    {
        _hotelContext.RecordViolation(violation);
        return violation;
    }

    /// <summary>
    /// Hàm làm gì: lấy bản chỉ đọc ĐÃ KIỂM (cùng lớp có phạm vi, cùng ngữ cảnh) — chặn trước nếu ngữ cảnh rỗng để khỏi mở kết nối chỉ đọc vô ích. Tham số: <paramref name="cancellationToken"/> — token huỷ.
    /// Trả về: repository chỉ đọc có phạm vi. Tác dụng phụ: lần đầu mở context chỉ đọc (cache theo scope).
    /// </summary>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Bản chỉ đọc có phạm vi.</returns>
    private async ValueTask<HotelScopedRepository<T, TRepo>> ScopedReadOnlyAsync(CancellationToken cancellationToken)
    {
        await RequireHotelIdAsync(cancellationToken);
        return (HotelScopedRepository<T, TRepo>)await ReadOnlyRepositoryAsync(cancellationToken);
    }

    /// <summary>
    /// Hàm làm gì: dựng điều kiện ĐỌC — dạng riêng <c>HotelId == khách sạn</c>; dạng chung = của khách sạn hoặc <c>HotelId</c> trống. Tham số: <paramref name="hotelId"/> — khách sạn đang chọn.
    /// Trả về: biểu thức lọc. Tác dụng phụ: không.
    /// </summary>
    /// <param name="hotelId">Khách sạn đang chọn.</param>
    /// <returns>Biểu thức lọc đọc.</returns>
    private static Expression<Func<T, bool>> ReadScope(int hotelId)
    {
        if (EntityShape == Shape.Hotel) return x => EF.Property<int>(x, HotelIdProperty) == hotelId;
        return x => EF.Property<int?>(x, HotelIdProperty) == hotelId || EF.Property<int?>(x, HotelIdProperty) == null;
    }

    /// <summary>
    /// Hàm làm gì: dựng điều kiện GHI — như đọc, riêng dạng chung chỉ gồm mẫu chung khi <see cref="AllowSharedWrites"/>. Tham số: <paramref name="hotelId"/> — khách sạn đang chọn. Trả về: biểu thức lọc ghi. Tác dụng phụ: không.
    /// </summary>
    /// <param name="hotelId">Khách sạn đang chọn.</param>
    /// <returns>Biểu thức lọc ghi.</returns>
    private Expression<Func<T, bool>> WriteScope(int hotelId)
    {
        if (EntityShape == Shape.Hotel) return x => EF.Property<int>(x, HotelIdProperty) == hotelId;
        if (AllowSharedWrites) return ReadScope(hotelId);
        return x => EF.Property<int?>(x, HotelIdProperty) == hotelId;
    }

    /// <summary>Hàm làm gì: dựng điều kiện «khoá chính bằng <paramref name="id"/>». Tham số: <paramref name="id"/> — Id cần tìm. Trả về: biểu thức lọc. Tác dụng phụ: không.</summary>
    /// <param name="id">Id cần tìm.</param>
    /// <returns>Biểu thức lọc theo Id.</returns>
    private static Expression<Func<T, bool>> ById(int id) => x => EF.Property<int>(x, IdProperty) == id;

    /// <summary>Hàm làm gì: phủ định một điều kiện (dùng để tìm bản ghi NGOÀI phạm vi). Tham số: <paramref name="expression"/> — điều kiện gốc. Trả về: điều kiện đảo. Tác dụng phụ: không.</summary>
    /// <param name="expression">Điều kiện gốc.</param>
    /// <returns>Điều kiện đảo.</returns>
    private static Expression<Func<T, bool>> Not(Expression<Func<T, bool>> expression)
        => Expression.Lambda<Func<T, bool>>(Expression.Not(expression.Body), expression.Parameters);

    /// <summary>
    /// Hàm làm gì: ghép <paramref name="left"/> VÀ <paramref name="right"/> trên cùng một tham số — <paramref name="left"/> thường là điều kiện PHẠM VI KHÁCH SẠN nên phải LUÔN còn trong kết quả (lớp phòng thủ thứ hai, kiểm bằng test chạy trên context không có bộ lọc trung tâm).
    /// Tham số: <paramref name="left"/> — điều kiện bắt buộc (phạm vi); <paramref name="right"/> — điều kiện của người gọi (null = chỉ <paramref name="left"/>). Trả về: điều kiện ghép. Tác dụng phụ: không.
    /// </summary>
    /// <param name="left">Điều kiện bắt buộc (phạm vi).</param>
    /// <param name="right">Điều kiện của người gọi.</param>
    /// <returns>Điều kiện ghép.</returns>
    private static Expression<Func<T, bool>> And(Expression<Func<T, bool>> left, Expression<Func<T, bool>>? right)
    {
        if (right is null) return left;
        var rebound = new ParameterRebinder(right.Parameters[0], left.Parameters[0]).Visit(right.Body);
        return Expression.Lambda<Func<T, bool>>(Expression.AndAlso(left.Body, rebound), left.Parameters);
    }

    /// <summary>
    /// Hàm làm gì: thăm dò KHÔNG lọc khách sạn, CHỈ trả có / không (để phân biệt «không tồn tại» với «thuộc khách sạn khác»); không nạp bản ghi nào vào bộ nhớ hay bộ theo dõi. Tham số: <paramref name="match"/> — điều kiện tìm;
    /// <paramref name="outOfScope"/> — điều kiện «ngoài phạm vi»; <paramref name="ignoreAllFilters"/> — <c>false</c> (đọc) chỉ gỡ bộ lọc phạm vi khách sạn nên bản ghi xoá mềm coi như không tồn tại; <c>true</c> (kiểm lúc lưu) gỡ MỌI bộ lọc để
    /// bản ghi xoá mềm của khách sạn khác cũng bị chặn; <paramref name="cancellationToken"/> — token huỷ. Trả về: có bản ghi khớp cả hai điều kiện hay không. Tác dụng phụ: một lần đọc CSDL.
    /// </summary>
    /// <param name="match">Điều kiện tìm.</param>
    /// <param name="outOfScope">Điều kiện ngoài phạm vi.</param>
    /// <param name="ignoreAllFilters">Gỡ mọi bộ lọc (kiểm lúc lưu) hay chỉ bộ lọc phạm vi khách sạn (đọc).</param>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Có bản ghi ngoài phạm vi khớp điều kiện hay không.</returns>
    private Task<bool> AnyUnscopedAsync(Expression<Func<T, bool>> match, Expression<Func<T, bool>> outOfScope, bool ignoreAllFilters, CancellationToken cancellationToken)
        => (ignoreAllFilters ? _context.Set<T>().IgnoreQueryFilters() : _context.Set<T>().IgnoreQueryFilters([HotelScopedDbContext.HotelScopeFilterKey]))
            .AsNoTracking().Where(match).Where(outOfScope).AnyAsync(cancellationToken);

    /// <summary>
    /// Hàm làm gì: báo cho <see cref="IHotelContext"/> rằng request này được ghi mẫu chung của <typeparamref name="T"/> (chỉ khi <see cref="AllowSharedWrites"/>) để <see cref="HotelScopedDbContext"/> cho qua lúc lưu. Tham số: không.
    /// Trả về: không. Tác dụng phụ: <see cref="IHotelContext.PermitSharedWrites"/>.
    /// </summary>
    private void PermitSharedWritesIfAllowed()
    {
        if (EntityShape == Shape.SharedOrHotel && AllowSharedWrites) _hotelContext.PermitSharedWrites(typeof(T));
    }

    /// <summary>Hàm làm gì: đọc <c>HotelId</c> của entity qua giao diện phạm vi. Tham số: <paramref name="entity"/> — entity. Trả về: <c>HotelId</c> (<c>null</c> = mẫu chung). Tác dụng phụ: không.</summary>
    /// <param name="entity">Entity cần đọc.</param>
    /// <returns><c>HotelId</c> hoặc <c>null</c>.</returns>
    private static int? HotelIdOf(T entity) => entity switch
    {
        IHotelScoped plain => plain.HotelId,
        ISharedOrHotelScoped shared => shared.HotelId,
        _ => null,
    };

    /// <summary>Hàm làm gì: bản ghi có ĐỌC được từ khách sạn đang chọn không (cùng khách sạn, hoặc mẫu chung ở dạng chung). Tham số: <paramref name="entityHotelId"/> — HotelId của bản ghi; <paramref name="hotelId"/> — khách sạn đang chọn. Trả về: đúng / sai. Tác dụng phụ: không.</summary>
    /// <param name="entityHotelId">HotelId của bản ghi.</param>
    /// <param name="hotelId">Khách sạn đang chọn.</param>
    /// <returns>Đọc được hay không.</returns>
    private static bool IsReadable(int? entityHotelId, int hotelId)
        => entityHotelId == hotelId || (EntityShape == Shape.SharedOrHotel && entityHotelId is null);

    /// <summary>Hàm làm gì: bản ghi có GHI được từ khách sạn đang chọn không (cùng khách sạn, hoặc mẫu chung khi <see cref="AllowSharedWrites"/>). Tham số / trả về / tác dụng phụ: như <see cref="IsReadable"/>.</summary>
    /// <param name="entityHotelId">HotelId của bản ghi.</param>
    /// <param name="hotelId">Khách sạn đang chọn.</param>
    /// <returns>Ghi được hay không.</returns>
    private bool IsWritable(int? entityHotelId, int hotelId)
        => entityHotelId == hotelId || (EntityShape == Shape.SharedOrHotel && AllowSharedWrites && entityHotelId is null);

    /// <summary>
    /// Hàm làm gì: đặt <c>HotelId</c> từ ngữ cảnh (giá trị client bỏ); dạng chung giữ <c>null</c> CHỈ khi <see cref="AllowSharedWrites"/>. Tham số: <paramref name="entity"/> — entity sắp thêm; <paramref name="hotelId"/> — khách sạn đang chọn.
    /// Trả về: không. Tác dụng phụ: ghi đè <c>HotelId</c> của entity; báo <see cref="IHotelContext.PermitSharedWrites"/> khi được phép.
    /// </summary>
    /// <param name="entity">Entity sắp thêm.</param>
    /// <param name="hotelId">Khách sạn đang chọn.</param>
    private void Stamp(T entity, int hotelId)
    {
        ArgumentNullException.ThrowIfNull(entity);
        PermitSharedWritesIfAllowed();
        switch (entity)
        {
            case IHotelScoped plain:
                plain.HotelId = hotelId;
                break;
            case ISharedOrHotelScoped shared:
                if (!(AllowSharedWrites && shared.HotelId is null)) shared.HotelId = hotelId;
                break;
        }
    }

    /// <summary>
    /// Hàm làm gì: bảo đảm entity ghi được từ khách sạn đang chọn; không thì ném <see cref="HotelAccessDeniedException"/>. Tham số: <paramref name="entity"/> — entity sắp sửa / xoá; <paramref name="hotelId"/> — khách sạn đang chọn.
    /// Trả về: không. Tác dụng phụ: báo <see cref="IHotelContext.PermitSharedWrites"/> khi được phép; ghi vi phạm vào ngữ cảnh khi ném. Thông điệp có GỢI Ý khi <c>HotelId</c> = 0 (entity dựng mới từ mapper / command thay vì nạp từ repository).
    /// </summary>
    /// <param name="entity">Entity sắp ghi.</param>
    /// <param name="hotelId">Khách sạn đang chọn.</param>
    private void EnsureWritable(T entity, int hotelId)
    {
        PermitSharedWritesIfAllowed();
        var current = HotelIdOf(entity);
        if (IsWritable(current, hotelId)) return;
        var hint = current is 0
            ? " Gợi ý: HotelId = 0 thường do entity được DỰNG MỚI từ mapper / command — hãy nạp bản ghi có phạm vi từ repository (GetByIdAsync) rồi Map lên chính nó, đừng Update entity dựng mới."
            : string.Empty;
        throw Fail(new HotelAccessDeniedException(
            $"Ghi {typeof(T).Name} thuộc khách sạn khác hoặc mẫu chung (khách sạn đang chọn #{hotelId}, mẫu chung cho phép ghi = {EntityShape == Shape.SharedOrHotel && AllowSharedWrites}) — từ chối.{hint}"));
    }

    /// <summary>
    /// Hàm làm gì: bản ghi ĐANG được theo dõi mà <c>HotelId</c> hiện tại khác giá trị đã nạp ⇒ có người đổi khách sạn của bản ghi — từ chối (bất biến, SRS §5.2). Tham số: <paramref name="entry"/> — mục theo dõi của entity.
    /// Trả về: không (ném <see cref="HotelAccessDeniedException"/> khi vi phạm). Tác dụng phụ: ghi vi phạm vào ngữ cảnh khi ném.
    /// </summary>
    /// <param name="entry">Mục theo dõi của entity.</param>
    private void EnsureHotelIdUnchanged(EntityEntry<T> entry)
    {
        if (entry.State is not (EntityState.Unchanged or EntityState.Modified or EntityState.Deleted)) return;
        var property = entry.Property(HotelIdProperty);
        if (Equals(property.OriginalValue, property.CurrentValue)) return;
        throw Fail(new HotelAccessDeniedException($"Đổi HotelId của {typeof(T).Name} sau khi tạo — từ chối (bất biến)."));
    }

    /// <summary>
    /// Hàm làm gì: trước khi lưu, kiểm mọi bản ghi kiểu <typeparamref name="T"/> đang chờ ghi: thêm → <c>HotelId</c> đúng ngữ cảnh; sửa / xoá → <c>HotelId</c> bất biến VÀ hàng thật trong CSDL (thăm dò bỏ MỌI bộ lọc) thuộc phạm vi GHI. Tham số: <paramref name="cancellationToken"/> — token huỷ.
    /// Trả về: tác vụ hoàn tất khi hợp lệ; ném <see cref="HotelAccessDeniedException"/> / <see cref="HotelContextRequiredException"/> nếu không (không lưu gì). Tác dụng phụ: một lần đọc CSDL khi có bản ghi sửa / xoá.
    /// Bản ghi con của khách sạn MỚI (đã có giấy phép của <see cref="AddForNewHotelAsync"/>) được kiểm bằng giấy phép (còn Added, <c>HotelId</c> không đổi, đúng giao dịch) thay vì so với khách sạn của request.
    /// </summary>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ kiểm tra.</returns>
    private async Task VerifyPendingWritesAsync(CancellationToken cancellationToken)
    {
        var pending = _context.ChangeTracker.Entries<T>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();
        if (pending.Count == 0) return;

        // H1b: bản ghi con của khách sạn MỚI (đã qua AddForNewHotelAsync) kiểm bằng giấy phép — KHÔNG cần ngữ cảnh khách sạn của request (khách sạn đầu tiên: ngữ cảnh rỗng). Còn hiệu lực = vẫn Added, HotelId không đổi, đúng giao dịch.
        var ledger = _hotelContext.NewHotelWrites;
        var transactionId = _context.Database.CurrentTransaction?.TransactionId;
        var ungranted = new List<EntityEntry<T>>();
        foreach (var entry in pending)
        {
            if (!ledger.TryGetGrant(entry.Entity, out var grant)) { ungranted.Add(entry); continue; }
            var problem = ledger.CheckGrant(grant, entry.State == EntityState.Added, HotelIdOf(entry.Entity), transactionId);
            if (problem is not null) throw Fail(new HotelAccessDeniedException($"Lưu {typeof(T).Name}: {problem}"));
        }
        if (ungranted.Count == 0) return;
        pending = ungranted;

        var hotelId = await RequireHotelIdAsync(cancellationToken);
        var existingIds = new List<int>();
        foreach (var entry in pending)
        {
            EnsureWritable(entry.Entity, hotelId);
            if (entry.State == EntityState.Added) continue;
            EnsureHotelIdUnchanged(entry);
            existingIds.Add((int)entry.Property(IdProperty).CurrentValue!);
        }
        if (existingIds.Count == 0) return;

        var ids = existingIds.Distinct().ToList();
        if (await AnyUnscopedAsync(x => ids.Contains(EF.Property<int>(x, IdProperty)), Not(WriteScope(hotelId)), true, cancellationToken))
            throw Fail(new HotelAccessDeniedException(
                $"Lưu {typeof(T).Name}: có bản ghi sửa / xoá thuộc khách sạn khác hoặc mẫu chung (khách sạn đang chọn #{hotelId}) — từ chối, không lưu gì."));
    }

    /// <summary>Thay tham số của biểu thức bên phải bằng tham số của biểu thức bên trái khi ghép điều kiện.</summary>
    private sealed class ParameterRebinder : ExpressionVisitor
    {
        private readonly ParameterExpression _from;
        private readonly ParameterExpression _to;

        public ParameterRebinder(ParameterExpression from, ParameterExpression to)
        {
            _from = from;
            _to = to;
        }

        protected override Expression VisitParameter(ParameterExpression node) => node == _from ? _to : base.VisitParameter(node);
    }
}
