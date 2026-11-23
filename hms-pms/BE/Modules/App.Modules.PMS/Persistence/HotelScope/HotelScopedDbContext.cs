using System.Reflection;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using System.Linq.Expressions;

namespace App.Modules.PMS.Persistence.HotelScope;

/// <summary>
/// Lớp nền DbContext có ĐIỂM CHẶN TRUNG TÂM theo khách sạn (H1 — A-84 mục 1; <c>OperationalContext</c> của host kế thừa). Là lớp phòng thủ THỨ NHẤT, nằm dưới mọi đường đi vào dữ liệu — kể cả những đường KHÔNG qua
/// <see cref="HotelScopedRepository{T, TRepo}"/>: <c>BatchActionExecutor</c> (nạp <c>_db.Set&lt;T&gt;().Where(Id in ids)</c>), <c>ICategoryCacheService</c>, <c>ILogService.AddLogAsync</c> (tự <c>SaveChanges</c> trên CÙNG context), <c>IPmsDbContext.XxxDbSet</c>.
/// Repository vẫn lọc / kiểm lại (phòng thủ thứ hai). Gồm:
/// <list type="number">
/// <item><b>Bộ lọc truy vấn</b> cho mọi entity cài <see cref="IHotelScoped"/> / <see cref="ISharedOrHotelScoped"/> (áp ở <see cref="ApplyHotelScope"/>): dạng riêng <c>HotelId == CurrentHotelId</c>; dạng chung <c>HotelId == null || HotelId == CurrentHotelId</c>;
/// ngữ cảnh RỖNG ⇒ bộ lọc trả RỖNG (fail-closed, không ném lỗi trong bộ lọc). <see cref="CurrentHotelId"/> là THUỘC TÍNH của context nên EF tham số hoá theo từng lần chạy truy vấn (không bị cache sai giữa hai request / hai khách sạn, kể cả context dùng pool).</item>
/// <item><b><c>HotelId</c> là concurrency token</b>: UPDATE / DELETE mang <c>HotelId</c> gốc trong WHERE ⇒ thực thể rời giả mạo {Id của khách sạn B, HotelId = khách sạn A} cập nhật 0 hàng ⇒ <see cref="DbUpdateConcurrencyException"/>;
/// nếu hàng thật nằm ở khách sạn khác thì đổi thành <see cref="HotelAccessDeniedException"/> (⇒ 403) và KHÔNG ghi gì.</item>
/// <item><b>Kiểm lúc lưu</b> (<see cref="SaveChanges(bool)"/> / <see cref="SaveChangesAsync(bool, CancellationToken)"/>, nên cả <c>SaveEntitiesAsync</c>, <c>IDbContext.SaveChangesAsync</c>, <c>LogRepository</c>…): mọi entry Added / Modified / Deleted của entity có phạm vi phải mang <c>HotelId</c>
/// khớp ngữ cảnh, <c>HotelId</c> bất biến (giá trị gốc ≠ hiện tại ⇒ từ chối), ngữ cảnh rỗng ⇒ chặn; ghi mẫu chung (dạng chung, <c>HotelId = null</c>) chỉ khi repository đã <see cref="IHotelContext.PermitSharedWrites"/> (<c>AllowSharedWrites</c>).</item>
/// <item><b>Ngoại lệ HẸP duy nhất — khách sạn MỚI (H1b, K77):</b> ghi nhận mỗi entity <see cref="IHotelRoot"/> vừa INSERT (sau <c>SaveChanges</c> thành công, kèm giao dịch hiện tại) vào <see cref="NewHotelWriteLedger"/> của request; entity có giấy phép của
/// <c>ICrossHotelWriteRepository.AddForNewHotelAsync</c> được kiểm theo giấy phép (chỉ <c>Added</c>, <c>HotelId</c> không đổi, đúng giao dịch, khách sạn vừa INSERT) thay vì so với khách sạn của request; mọi entry khác giữ NGUYÊN các luật trên (bộ lọc đọc không đổi).</item>
/// </list>
/// <para>Khách sạn của request lấy qua <see cref="ResolveHotelContext"/>: <c>IHttpContextAccessor</c> (singleton, lấy từ application service provider của options — context dùng POOL nên KHÔNG thêm tham số constructor ngoài options)
/// → <c>HttpContext.RequestServices</c> → <see cref="IHotelContext"/> của request. Ngoài request (job nền) không có ngữ cảnh ⇒ rỗng ⇒ bị chặn (GAP: cần cách đặt khách sạn tường minh cho <c>App.Worker</c>).</para>
/// <para>Lớp con PHẢI gọi <see cref="ApplyHotelScope"/> CUỐI <c>OnModelCreating</c> (sau khi nạp cấu hình entity) — test <c>HotelScopedDbContextTests</c> kiểm trên mô hình thật của <c>OperationalContext</c>.
/// <c>IgnoreQueryFilters()</c> gỡ được bộ lọc này nên bị gate cấm ngoài lớp nền (xem <c>HotelScopeArchitectureTests</c>).</para>
/// </summary>
public abstract class HotelScopedDbContext : DbContext
{
    private const string HotelIdProperty = "HotelId";
    private const string IdProperty = "Id";

    private IHttpContextAccessor? _accessor;

    /// <summary>Tạo context từ tuỳ chọn EF (KHÔNG thêm tham số khác — context chạy trong pool).</summary>
    /// <param name="options">Tuỳ chọn EF.</param>
    protected HotelScopedDbContext(DbContextOptions options) : base(options)
    {
    }

    /// <summary>
    /// Khách sạn của request đang chạy (<c>null</c> = ngữ cảnh rỗng). THUỘC TÍNH của context có chủ đích: bộ lọc truy vấn tham chiếu <c>this.CurrentHotelId</c> nên EF đọc lại giá trị ở MỖI lần chạy truy vấn
    /// (không dùng biến static — sẽ bị cache sai giữa các request). CHỈ ĐỌC giá trị đã phân giải (<see cref="IHotelContext.GetHotelId"/> không chặn luồng, không chạy bộ tra khách sạn): <c>HotelScopeViolationFilter</c> phân giải bất đồng bộ ở đầu action;
    /// chưa phân giải ⇒ <see cref="HotelContextRequiredException"/> (fail-closed) thay vì chạy bộ tra giữa lúc EF lấy tham số (second operation / treo).
    /// </summary>
    public int? CurrentHotelId => ResolveHotelContext()?.GetHotelId();

    /// <summary>Khoá của bộ lọc truy vấn CÓ TÊN (EF 10) do <see cref="ApplyHotelScope"/> đặt — bộ lọc khác của entity (xoá mềm…) có khoá riêng nên cùng hiệu lực, không bị ghi đè; <c>IgnoreQueryFilters(["SoftDelete"])</c> chỉ gỡ bộ lọc đó.</summary>
    public const string HotelScopeFilterKey = "HotelScope";

    /// <summary>
    /// Hàm làm gì: lấy <see cref="IHotelContext"/> của request hiện tại. Mặc định: <c>IHttpContextAccessor</c> (singleton của application service provider) → <c>HttpContext.RequestServices</c>. Trả về: ngữ cảnh, hoặc <c>null</c> khi không ở trong request
    /// (job nền, context dựng tay không có application service provider). Lớp con (test) có thể ghi đè.
    /// </summary>
    /// <returns>Ngữ cảnh khách sạn của request hoặc <c>null</c>.</returns>
    protected virtual IHotelContext? ResolveHotelContext()
    {
        _accessor ??= this.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>()?.ApplicationServiceProvider?.GetService<IHttpContextAccessor>();
        return _accessor?.HttpContext?.RequestServices.GetService<IHotelContext>();
    }

    /// <summary>
    /// Hàm làm gì: áp bộ lọc truy vấn + concurrency token <c>HotelId</c> lên MỌI entity cài <see cref="IHotelScoped"/> / <see cref="ISharedOrHotelScoped"/> của mô hình. Phải gọi CUỐI <c>OnModelCreating</c>.
    /// Tham số: <paramref name="modelBuilder"/> — bộ dựng mô hình (đã nạp cấu hình entity). Tác dụng phụ: đặt <c>HasQueryFilter</c> + <c>IsConcurrencyToken</c> cho cột <c>HotelId</c>.
    /// </summary>
    /// <param name="modelBuilder">Bộ dựng mô hình EF.</param>
    protected void ApplyHotelScope(ModelBuilder modelBuilder)
    {
        var entityTypes = modelBuilder.Model.GetEntityTypes().Where(t => !t.IsOwned()).ToList();

        // Kế thừa (TPH / TPT / TPC): EF chỉ đặt bộ lọc ở kiểu GỐC. Kiểu dẫn xuất tự cài giao diện mà gốc không cài ⇒ hàng của nó sẽ KHÔNG được lọc — ném lỗi rõ ràng lúc dựng mô hình (A-84 vòng ba mục 3).
        foreach (var derived in entityTypes.Where(t => t.BaseType is not null))
        {
            var rootClr = derived.GetRootType().ClrType;
            var derivedStrict = typeof(IHotelScoped).IsAssignableFrom(derived.ClrType);
            var derivedShared = typeof(ISharedOrHotelScoped).IsAssignableFrom(derived.ClrType);
            if (!derivedStrict && !derivedShared) continue;
            var rootStrict = typeof(IHotelScoped).IsAssignableFrom(rootClr);
            var rootShared = typeof(ISharedOrHotelScoped).IsAssignableFrom(rootClr);
            if (!rootStrict && !rootShared)
                throw new InvalidOperationException(
                    $"{derived.ClrType.Name} (dẫn xuất của {rootClr.Name}) cài IHotelScoped / ISharedOrHotelScoped nhưng kiểu gốc {rootClr.Name} thì không — bộ lọc truy vấn của EF chỉ đặt được ở kiểu GỐC nên hàng của kiểu dẫn xuất sẽ KHÔNG được lọc theo khách sạn. " +
                    "Cài giao diện (và cột HotelId) ở kiểu gốc, hoặc không dùng kế thừa cho entity theo khách sạn.");
            if (derivedStrict != rootStrict || derivedShared != rootShared)
                throw new InvalidOperationException($"{derived.ClrType.Name} và kiểu gốc {rootClr.Name} cài KHÁC dạng giao diện phạm vi (IHotelScoped vs ISharedOrHotelScoped) — phải cùng một dạng.");
        }

        foreach (var entityType in entityTypes.Where(t => t.BaseType is null))
        {
            var clr = entityType.ClrType;
            var strict = typeof(IHotelScoped).IsAssignableFrom(clr);
            var shared = typeof(ISharedOrHotelScoped).IsAssignableFrom(clr);
            if (!strict && !shared) continue;
            if (strict && shared) throw new InvalidOperationException($"{clr.Name} cài CẢ IHotelScoped lẫn ISharedOrHotelScoped — chỉ được một.");

            // Bộ lọc CÓ TÊN: không ghi đè bộ lọc sẵn có của entity (xoá mềm…). Bộ lọc KHÔNG TÊN sẵn có thì EF 10 không cho chung với bộ lọc có tên ⇒ yêu cầu đặt tên cho nó (thay vì mất lặng lẽ).
            if (entityType.GetDeclaredQueryFilters().Any(f => f.Key is null))
                throw new InvalidOperationException(
                    $"{clr.Name} đã có bộ lọc truy vấn KHÔNG TÊN — H1 đặt bộ lọc có tên '{HotelScopeFilterKey}' và bộ lọc không tên sẽ bị mất. Đặt tên cho bộ lọc sẵn có: HasQueryFilter(\"SoftDelete\", e => !e.IsDeleted).");

            var filter = (LambdaExpression)typeof(HotelScopedDbContext)
                .GetMethod(strict ? nameof(StrictFilter) : nameof(SharedFilter), BindingFlags.NonPublic | BindingFlags.Instance)!
                .MakeGenericMethod(clr).Invoke(this, null)!;
            var entity = modelBuilder.Entity(clr);
            entity.HasQueryFilter(HotelScopeFilterKey, filter);
            entity.Property(HotelIdProperty).IsConcurrencyToken();
        }
    }

    // Bộ lọc viết bằng lambda C# thường (bắt `this`) — đúng dạng EF nhận ra để tham số hoá thành phần truy cập instance của context ở mỗi lần chạy truy vấn.
    /// <summary>Hàm làm gì: dựng bộ lọc truy vấn dạng RIÊNG (<c>HotelId == CurrentHotelId</c>, ngữ cảnh rỗng ⇒ rỗng). Tham số: không. Trả về: biểu thức bộ lọc cho <typeparamref name="TEntity"/>. Tác dụng phụ: không (đọc <see cref="CurrentHotelId"/> lúc chạy truy vấn).</summary>
    /// <typeparam name="TEntity">Entity cài <see cref="IHotelScoped"/>.</typeparam>
    /// <returns>Biểu thức bộ lọc.</returns>
    private Expression<Func<TEntity, bool>> StrictFilter<TEntity>() where TEntity : class
        => e => CurrentHotelId != null && EF.Property<int>(e, HotelIdProperty) == CurrentHotelId;

    /// <summary>Hàm làm gì: dựng bộ lọc truy vấn dạng CHUNG / RIÊNG (<c>HotelId == null || HotelId == CurrentHotelId</c>, ngữ cảnh rỗng ⇒ rỗng). Tham số: không. Trả về: biểu thức bộ lọc cho <typeparamref name="TEntity"/>. Tác dụng phụ: không.</summary>
    /// <typeparam name="TEntity">Entity cài <see cref="ISharedOrHotelScoped"/>.</typeparam>
    /// <returns>Biểu thức bộ lọc.</returns>
    private Expression<Func<TEntity, bool>> SharedFilter<TEntity>() where TEntity : class
        => e => CurrentHotelId != null && (EF.Property<int?>(e, HotelIdProperty) == null || EF.Property<int?>(e, HotelIdProperty) == CurrentHotelId);

    // ═══ LƯU ═════════════════════════════════════════════════════════════════

    /// <inheritdoc />
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        var (pending, newRoots) = CollectPending();
        var granted = new List<object>();
        if (pending.Count > 0)
        {
            var rest = SplitGranted(pending, granted);
            if (rest.Count > 0) GuardPending(rest, ResolveHotelContext()?.GetHotelId());
        }
        int saved;
        try
        {
            saved = base.SaveChanges(acceptAllChangesOnSuccess);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            var denied = TranslateAsync(ex, CancellationToken.None).GetAwaiter().GetResult();
            if (denied is null) throw;
            throw denied;
        }
        AfterSaved(newRoots, granted);
        return saved;
    }

    /// <inheritdoc />
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var (pending, newRoots) = CollectPending();
        var granted = new List<object>();
        if (pending.Count > 0)
        {
            var rest = SplitGranted(pending, granted);
            if (rest.Count > 0)
            {
                // Chỉ phân giải khách sạn của request khi CÒN bản ghi cần so với nó — bản ghi con của khách sạn MỚI (K77, H1b) không cần (khách sạn đầu tiên: ngữ cảnh rỗng, hoặc lỗi hạ tầng của resolver không được làm hỏng nó).
                var hotelContext = ResolveHotelContext();
                GuardPending(rest, hotelContext is null ? null : await hotelContext.GetHotelIdAsync(cancellationToken));
            }
        }
        int saved;
        try
        {
            saved = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            var denied = await TranslateAsync(ex, cancellationToken);
            if (denied is null) throw;
            throw denied;
        }
        AfterSaved(newRoots, granted);
        return saved;
    }

    /// <summary>
    /// Hàm làm gì: liệt kê mục theo dõi Added / Modified / Deleted của entity có phạm vi, và các gốc khách sạn (<see cref="IHotelRoot"/>) đang Added (sẽ được INSERT lần lưu này) mà khoá chính còn là giá trị TẠM
    /// (<c>IsTemporary</c> — Id do CSDL cấp khi lưu): gốc mang Id GÁN SẴN (client / mapper đưa vào) KHÔNG vào danh sách ⇒ không bao giờ được ghi nhận vào sổ ⇒ không cấp phép được (A-84 H1b vòng hai, minor 1). Tham số: không.
    /// Trả về: (mục có phạm vi chờ ghi, gốc khách sạn sắp INSERT với Id do CSDL cấp). Tác dụng phụ: <c>ChangeTracker.Entries()</c> chạy DetectChanges.
    /// </summary>
    /// <returns>Các mục có phạm vi đang chờ ghi và các gốc khách sạn đang Added với Id tạm.</returns>
    private (List<EntityEntry> Scoped, List<IHotelRoot> NewRoots) CollectPending()
    {
        var changed = ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList();
        return (
            changed.Where(e => e.Entity is IHotelScoped or ISharedOrHotelScoped).ToList(),
            changed.Where(e => e.State == EntityState.Added && e.Entity is IHotelRoot && e.Property(IdProperty).IsTemporary).Select(e => (IHotelRoot)e.Entity).ToList());
    }

    /// <summary>
    /// Hàm làm gì: tách khỏi <paramref name="pending"/> các mục có giấy phép «khách sạn MỚI» (H1b — <see cref="NewHotelWriteLedger"/>) sau khi KIỂM LẠI từng giấy phép (chỉ INSERT, <c>HotelId</c> không đổi, đúng giao dịch, khách sạn vẫn ghi nhận là vừa INSERT)
    /// — giấy phép sai ⇒ <see cref="HotelAccessDeniedException"/>, không lưu gì. Tham số: <paramref name="pending"/> — mục có phạm vi chờ ghi; <paramref name="granted"/> — nhận thực thể có giấy phép hợp lệ (để huỷ giấy phép sau khi lưu).
    /// Trả về: các mục CÒN LẠI (phải so với khách sạn của request như thường). Tác dụng phụ: ghi vi phạm vào ngữ cảnh khi ném.
    /// </summary>
    /// <param name="pending">Các mục có phạm vi đang chờ ghi.</param>
    /// <param name="granted">Danh sách nhận các thực thể có giấy phép hợp lệ.</param>
    /// <returns>Các mục không có giấy phép.</returns>
    private List<EntityEntry> SplitGranted(List<EntityEntry> pending, List<object> granted)
    {
        var hotelContext = ResolveHotelContext();
        var ledger = hotelContext?.NewHotelWrites;
        if (ledger is null) return pending;
        var transactionId = Database.CurrentTransaction?.TransactionId;
        var rest = new List<EntityEntry>(pending.Count);
        foreach (var entry in pending)
        {
            if (!ledger.TryGetGrant(entry.Entity, out var grant)) { rest.Add(entry); continue; }
            var problem = ledger.CheckGrant(grant, entry.State == EntityState.Added, HotelIdOf(entry.Entity), transactionId);
            if (problem is not null) throw Fail(hotelContext, new HotelAccessDeniedException($"Lưu {entry.Metadata.ClrType.Name}: {problem}"));
            granted.Add(entry.Entity);
        }
        return rest;
    }

    /// <summary>
    /// Hàm làm gì: sau khi lưu THÀNH CÔNG — ghi nhận các gốc khách sạn (<see cref="IHotelRoot"/>) vừa INSERT cùng giao dịch hiện tại (nguồn DUY NHẤT để <c>AddForNewHotelAsync</c> cấp phép) và huỷ giấy phép đã dùng (một lần).
    /// Tham số: <paramref name="newRoots"/> — gốc khách sạn đã INSERT (Id do CSDL cấp); <paramref name="granted"/> — thực thể có giấy phép vừa lưu. Tác dụng phụ: cập nhật <see cref="NewHotelWriteLedger"/> của request (không có ngữ cảnh request ⇒ không ghi gì).
    /// </summary>
    /// <param name="newRoots">Gốc khách sạn vừa INSERT.</param>
    /// <param name="granted">Thực thể có giấy phép vừa lưu.</param>
    private void AfterSaved(List<IHotelRoot> newRoots, List<object> granted)
    {
        if (newRoots.Count == 0 && granted.Count == 0) return;
        var ledger = ResolveHotelContext()?.NewHotelWrites;
        if (ledger is null) return;
        var transactionId = Database.CurrentTransaction?.TransactionId;
        foreach (var root in newRoots) ledger.RecordInserted(root.Id, transactionId);
        foreach (var entity in granted) ledger.Consume(entity);
    }

    /// <summary>Hàm làm gì: đọc <c>HotelId</c> của entity qua giao diện phạm vi. Tham số: <paramref name="entity"/> — entity. Trả về: <c>HotelId</c> (<c>null</c> = mẫu chung hoặc không phải entity có phạm vi). Tác dụng phụ: không.</summary>
    /// <param name="entity">Entity cần đọc.</param>
    /// <returns><c>HotelId</c> hoặc <c>null</c>.</returns>
    private static int? HotelIdOf(object entity) => entity switch
    {
        IHotelScoped plain => plain.HotelId,
        ISharedOrHotelScoped shared => shared.HotelId,
        _ => null,
    };

    /// <summary>Kiểm trong bộ nhớ mọi entry có phạm vi đang chờ lưu (A-84 mục 1d); ném trước khi chạm CSDL.</summary>
    private void GuardPending(List<EntityEntry> pending, int? hotelId)
    {
        var hotelContext = ResolveHotelContext();
        if (hotelId is null)
            throw Fail(hotelContext, new HotelContextRequiredException("Lưu entity có phạm vi khách sạn khi ngữ cảnh khách sạn rỗng — chặn (fail-closed)."));

        foreach (var entry in pending)
        {
            var clr = entry.Metadata.ClrType;
            var shared = entry.Entity is ISharedOrHotelScoped;
            var current = HotelIdOf(entry.Entity);

            if (entry.State != EntityState.Added)
            {
                var original = entry.Property(HotelIdProperty).OriginalValue is int o ? o : (int?)null;
                if (original != current)
                    throw Fail(hotelContext, new HotelAccessDeniedException($"Đổi HotelId của {clr.Name} sau khi tạo — từ chối (bất biến)."));
            }

            var ok = current == hotelId || (shared && current is null && hotelContext!.IsSharedWritePermitted(clr));
            if (!ok)
                throw Fail(hotelContext, new HotelAccessDeniedException($"Lưu {clr.Name} thuộc khách sạn khác hoặc mẫu chung chưa được phép ghi (khách sạn đang chọn #{hotelId}) — từ chối, không lưu gì."));
        }
    }

    /// <summary>
    /// UPDATE / DELETE cập nhật 0 hàng vì <c>HotelId</c> gốc (concurrency token) không khớp hàng thật: nếu hàng thật tồn tại ở khách sạn KHÁC (đọc bằng <c>IgnoreQueryFilters</c>) thì đây là truy cập chéo khách sạn
    /// ⇒ <see cref="HotelAccessDeniedException"/>; hàng không còn / cùng khách sạn thì là xung đột đồng thời thật ⇒ trả <c>null</c> để ném lại lỗi gốc.
    /// </summary>
    private async Task<HotelAccessDeniedException?> TranslateAsync(DbUpdateConcurrencyException exception, CancellationToken cancellationToken)
    {
        var hotelContext = ResolveHotelContext();
        var hotelId = hotelContext is null ? null : await hotelContext.GetHotelIdAsync(cancellationToken);
        foreach (var entry in exception.Entries)
        {
            if (entry.Entity is not (IHotelScoped or ISharedOrHotelScoped)) continue;
            // Khoá chính TỔ HỢP (vd HotelServiceBinding: (HotelId, BindingCode), KHÔNG cột Id): không có Id để tra hàng thật ⇒ không dịch được sang «khách sạn khác» — bỏ qua mục này để DbUpdateConcurrencyException GỐC được ném lại (module xử lý như «hàng không còn»).
            // Trước đây dòng dưới ném InvalidOperationException «property Id could not be found» che mất lỗi gốc (module Dịch vụ #15 gặp đầu tiên).
            if (entry.Metadata.FindProperty(IdProperty) is null) continue;
            var clr = entry.Metadata.ClrType;
            var strict = entry.Entity is IHotelScoped;
            var id = (int)entry.Property(IdProperty).OriginalValue!;
            var task = (Task<(bool Exists, int? HotelId)>)typeof(HotelScopedDbContext)
                .GetMethod(nameof(ReadRowHotelAsync), BindingFlags.NonPublic | BindingFlags.Instance)!
                .MakeGenericMethod(clr).Invoke(this, [id, strict, cancellationToken])!;
            var row = await task;
            if (!row.Exists) continue;
            var owned = hotelId is not null && (row.HotelId == hotelId || (!strict && row.HotelId is null && hotelContext!.IsSharedWritePermitted(clr)));
            if (owned) continue;

            var denied = new HotelAccessDeniedException($"Ghi {clr.Name} #{id}: hàng thật thuộc khách sạn khác khách sạn đang chọn (#{hotelId}) hoặc là mẫu chung — từ chối, không ghi gì.");
            hotelContext?.RecordViolation(denied);
            return denied;
        }
        return null;
    }

    /// <summary>
    /// Hàm làm gì: đọc <c>HotelId</c> của hàng THẬT trong CSDL (bỏ MỌI bộ lọc, không theo dõi) để phân biệt «hàng khách sạn khác» với «hàng đã mất». Tham số: <paramref name="id"/> — khoá chính; <paramref name="strict"/> — dạng riêng (cột int) hay chung (int?);
    /// <paramref name="cancellationToken"/> — token huỷ. Trả về: (có hàng không, HotelId của hàng). Tác dụng phụ: một lần đọc CSDL. Gọi bằng phản chiếu từ <see cref="TranslateAsync"/>.
    /// </summary>
    /// <typeparam name="TEntity">Entity có phạm vi.</typeparam>
    /// <param name="id">Khoá chính.</param>
    /// <param name="strict">Dạng riêng (true) hay chung (false).</param>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>(Exists, HotelId).</returns>
    private async Task<(bool Exists, int? HotelId)> ReadRowHotelAsync<TEntity>(int id, bool strict, CancellationToken cancellationToken) where TEntity : class
    {
        var query = Set<TEntity>().IgnoreQueryFilters().AsNoTracking().Where(e => EF.Property<int>(e, IdProperty) == id);
        var rows = strict
            ? await query.Select(e => (int?)EF.Property<int>(e, HotelIdProperty)).ToListAsync(cancellationToken)
            : await query.Select(e => EF.Property<int?>(e, HotelIdProperty)).ToListAsync(cancellationToken);
        return rows.Count == 0 ? (false, null) : (true, rows[0]);
    }

    /// <summary>Hàm làm gì: ghi vi phạm vào ngữ cảnh (nếu có) rồi trả chính ngoại lệ để <c>throw</c>. Tham số: <paramref name="hotelContext"/> — ngữ cảnh (có thể null); <paramref name="violation"/> — ngoại lệ sắp ném. Trả về: <paramref name="violation"/>. Tác dụng phụ: <see cref="IHotelContext.RecordViolation"/>.</summary>
    /// <param name="hotelContext">Ngữ cảnh khách sạn (có thể null).</param>
    /// <param name="violation">Ngoại lệ vi phạm.</param>
    /// <returns>Chính ngoại lệ.</returns>
    private static Exception Fail(IHotelContext? hotelContext, Exception violation)
    {
        hotelContext?.RecordViolation(violation);
        return violation;
    }
}
