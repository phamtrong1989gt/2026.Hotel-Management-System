using System.Diagnostics;
using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Rà soát dữ liệu (MOD-11 · F-11-06; đợt 3 A-135): chạy lại các kiểm GATE-05 đã đăng ký và khai <see cref="INightAuditCheck.SupportsScan"/> ở chế độ <see cref="NightAuditCheckMode.Scan"/> cho từng ngày
/// đã qua (≤ 31 ngày), kết quả nhóm theo module rồi ngày, ≤ 200 dòng chi tiết mỗi kiểm mỗi ngày + tổng thật, lưu tạm 60 phút theo (người dùng, khách sạn, <c>ScanRunId</c>) ở bộ nhớ đệm của lõi, xuất Excel
/// đúng phần hiển thị (OQ-M11-020). Chạy ĐỒNG BỘ trong request với token huỷ + trần cứng (A-131 — decisions #31): huỷ ⇒ dừng, không lưu; quá tuổi tối đa ⇒ INTERRUPTED. Kiểm chưa đăng ký / chưa hỗ trợ
/// ⇒ dòng UNSUPPORTED (không giả đạt). CHỈ ĐỌC dữ liệu nghiệp vụ, không khoá, không sự kiện (R-11-06-2); nhật ký lõi khi chạy và khi xuất (R-11-06-3).
/// Phần đọc / dựng kết quả ở <c>NightAuditScanService.Read.cs</c>.
/// </summary>
public sealed partial class NightAuditScanService : INightAuditScanService
{
    private readonly ILogger<NightAuditScanService> _logger;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemRepository _timeSystems;
    private readonly INightAuditLogRepository _logs;
    private readonly INightAuditGateRunner _runner;
    private readonly NightAuditScanStore _store;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserMappingService _userMapping;
    private readonly IExportService _export;

    /// <summary>Tên đối tượng nhật ký lõi (= controller NightAudit — <see cref="NightAuditScanRules.LogObject"/>; tên kết thúc «Name» để gate LOG01 nhận là tên tường minh).</summary>
    private const string LogObjectName = NightAuditScanRules.LogObject;

    /// <summary>
    /// Hàm làm gì: dựng dịch vụ. Tham số: log, khách sạn (chỉ đọc) + ngữ cảnh khách sạn, ngày hệ thống (chỉ đọc), nhật ký đóng ngày (chỉ đọc), chủ cổng, bản tạm, nhật ký lõi, người dùng, ánh xạ tên, xuất Excel.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="hotels">Repository khách sạn.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="timeSystems">Repository ngày hệ thống.</param>
    /// <param name="logs">Repository nhật ký đóng ngày.</param>
    /// <param name="runner">Chủ cổng (danh sách kiểm + ép hạn).</param>
    /// <param name="store">Bản tạm rà soát.</param>
    /// <param name="logService">Nhật ký lõi.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="userMapping">Ánh xạ tên người dùng.</param>
    /// <param name="export">Xuất Excel của lõi.</param>
    public NightAuditScanService(
        ILogger<NightAuditScanService> logger,
        IHotelRepository hotels,
        IHotelContext hotelContext,
        ITimeSystemRepository timeSystems,
        INightAuditLogRepository logs,
        INightAuditGateRunner runner,
        NightAuditScanStore store,
        ILogService logService,
        ICurrentUserService currentUser,
        IUserMappingService userMapping,
        IExportService export)
    {
        _logger = logger;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _timeSystems = timeSystems;
        _logs = logs;
        _runner = runner;
        _store = store;
        _logService = logService;
        _currentUser = currentUser;
        _userMapping = userMapping;
        _export = export;
    }

    /// <summary>Đồng hồ UTC+7; test đặt được (InternalsVisibleTo).</summary>
    internal Func<DateTime> Clock { get; set; } = () => DateTime.SpecifyKind(AppClock.UtcNow.AddHours(7), DateTimeKind.Unspecified);

    /// <inheritdoc />
    public async Task<APIResponse<NightAuditScanInfoDTO>> ScanInfo(CancellationToken ct = default)
    {
        try
        {
            var hotel = await RequireHotelAsync(ct);
            var max = NightAuditScanRules.MaxDays(hotel.DataScanMaxDays);
            var supported = SupportedPairs();
            var entries = NightAuditScanCatalog.Entries.Where(x => x.Kind != NightAuditScanKind.None).ToList();
            var dto = new NightAuditScanInfoDTO
            {
                HotelId = hotel.Id, HotelCode = hotel.Code, HotelName = hotel.Name, MaxDays = max,
                Modules = entries.Select(x => x.Module).Distinct().ToList(),
                Checks = entries.Select(x => new NightAuditScanCheckOptionDTO { CheckCode = x.CheckCode, Module = x.Module, Kind = KindText(x.Kind), Supported = supported.Contains((x.CheckCode, x.Module)) }).ToList(),
            };
            var date = await _timeSystems.GetBusinessDateAsync(ct);
            if (date is null)
            {
                dto.Message = NightAuditRules.MsgNoSystemDate;   // R-11-06-7: khoá Chạy rà soát
                return APIResponseWith<NightAuditScanInfoDTO>.StatusOk(dto);
            }

            var (from, to) = NightAuditScanRules.DefaultRange(date.Value, max);
            dto.HasBusinessDate = true;
            dto.BusinessDate = date.Value.Date;
            dto.DefaultFromDate = from;
            dto.DefaultToDate = to;
            if (await _store.LatestAsync(_currentUser.UserId, hotel.Id, ct) is { } latest && await _store.GetAsync(_currentUser.UserId, hotel.Id, latest, ct) is not null)
                dto.LatestScanRunId = latest;   // M11-F06-VIEW bước 2: lượt gần nhất còn hạn
            return APIResponseWith<NightAuditScanInfoDTO>.StatusOk(dto);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { return _logger.LogErrorAndReturn<NightAuditScanInfoDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<NightAuditScanResultDTO>> Scan(NightAuditScanCommand command, CancellationToken ct = default)
    {
        try
        {
            var hotel = await RequireHotelAsync(ct);
            var systemDate = await _timeSystems.GetBusinessDateAsync(ct) ?? throw new NightAuditScanException(NightAuditRules.CodeNoSystemDate, NightAuditRules.MsgNoSystemDate);
            var max = NightAuditScanRules.MaxDays(hotel.DataScanMaxDays);
            if (NightAuditScanRules.CheckRange(command.FromDate, command.ToDate, systemDate, max) is { } range)
                throw new NightAuditScanException(range.Code, range.Message);
            var module = NightAuditRules.Clean(command.Module)?.ToUpperInvariant();
            var checkCode = NightAuditRules.Clean(command.CheckCode)?.ToUpperInvariant();
            if (NightAuditScanRules.CheckFilter(module, checkCode) is { } filter)
                throw new NightAuditScanException(filter.Code, filter.Message);

            var from = command.FromDate!.Value.Date;
            var to = command.ToDate!.Value.Date;
            var days = Enumerable.Range(0, (int)(to - from).TotalDays + 1).Select(i => from.AddDays(i)).ToList();
            var limits = NightAuditGateLimits.From(hotel.GateCheckTimeoutSeconds, hotel.GateRunTimeoutSeconds);
            var maxAge = NightAuditScanRules.MaxAge(days.Count, limits.Total);
            var me = _currentUser.UserId;
            // R-11-06-28: một người dùng một khách sạn tối đa MỘT lượt đang chạy — máy chủ từ chối, không chỉ khoá nút.
            if (!await _store.TryMarkRunningAsync(me, hotel.Id, maxAge, ct))
                throw new NightAuditScanException(NightAuditScanRules.CodeAlreadyRunning, NightAuditScanRules.MsgAlreadyRunning);
            try
            {
                var snapshot = new NightAuditScanSnapshot
                {
                    ScanRunId = Guid.NewGuid().ToString("N"), HotelId = hotel.Id, UserId = me, FromDate = from, ToDate = to, Module = module, CheckCode = checkCode, StartedAt = Clock(),
                };
                // R-11-06-3: nhật ký lõi (người chạy, khoảng ngày, bộ lọc) TRƯỚC khi chạy; không ghi được ⇒ không chạy.
                await RequireLogAsync(snapshot.ScanRunId, $"Scan (M11-F06-RUN_SCAN): rà soát {NightAuditRules.Day(from)} – {NightAuditRules.Day(to)}, module {module ?? "tất cả"}, mã kiểm {checkCode ?? "tất cả"}");
                await RunAsync(snapshot, days, hotel, systemDate.Date, limits, maxAge, ct);
                await _store.SaveAsync(snapshot, ct);
                return APIResponseWith<NightAuditScanResultDTO>.StatusOk(Result(snapshot, new NightAuditScanQuery()));
            }
            finally
            {
                await _store.ClearRunningAsync(me, hotel.Id);
            }
        }
        catch (NightAuditScanException ex) { return Fail<NightAuditScanResultDTO>(ex); }
        catch (Exception ex) when (ex is not OperationCanceledException) { return _logger.LogErrorAndReturn<NightAuditScanResultDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-11-06-26: chạy lại ĐÚNG ngày đó với cùng bộ lọc của lượt; thay dòng / vướng / đếm của ngày trong bản tạm; lượt INTERRUPTED đủ ngày xong ⇒ DONE.</remarks>
    public async Task<APIResponse<NightAuditScanResultDTO>> ScanDay(NightAuditScanDayCommand command, CancellationToken ct = default)
    {
        try
        {
            var hotel = await RequireHotelAsync(ct);
            var snapshot = await RequireSnapshotAsync(command.ScanRunId, hotel.Id, ct);
            if (command.Date is not { } picked || picked.Date < snapshot.FromDate || picked.Date > snapshot.ToDate)
                throw new NightAuditScanException(NightAuditScanRules.CodeDateInvalid, NightAuditScanRules.MsgDateInvalid);
            // Review đợt 3 (7): chỉ chạy lại ngày «Chưa rà soát xong» (R-11-06-26) — ngày đã xong ⇒ mã rõ, không chạy.
            if (snapshot.Days.FirstOrDefault(x => x.Date == picked.Date) is { Done: true })
                throw new NightAuditScanException(NightAuditScanRules.CodeDayDone, NightAuditScanRules.DayDoneMessage(picked.Date));
            var systemDate = await _timeSystems.GetBusinessDateAsync(ct) ?? throw new NightAuditScanException(NightAuditRules.CodeNoSystemDate, NightAuditRules.MsgNoSystemDate);
            var day = picked.Date;
            var limits = NightAuditGateLimits.From(hotel.GateCheckTimeoutSeconds, hotel.GateRunTimeoutSeconds);
            var maxAge = NightAuditScanRules.MaxAge(1, limits.Total);
            var me = _currentUser.UserId;
            if (!await _store.TryMarkRunningAsync(me, hotel.Id, maxAge, ct))
                throw new NightAuditScanException(NightAuditScanRules.CodeAlreadyRunning, NightAuditScanRules.MsgAlreadyRunning);
            try
            {
                await RequireLogAsync(snapshot.ScanRunId, $"ScanDay (M11-F06-RUN_SCAN): chạy lại ngày {NightAuditRules.Day(day)} của lượt {NightAuditRules.Day(snapshot.FromDate)} – {NightAuditRules.Day(snapshot.ToDate)}");
                snapshot.Rows.RemoveAll(x => x.Date == day);
                snapshot.Issues.RemoveAll(x => x.Date == day);
                snapshot.Actors.RemoveAll(x => x.Date == day);
                var plan = BuildPlan(snapshot.Module, snapshot.CheckCode);
                var window = await LoadWindowAsync(day, day, ct);
                var dayDto = await RunDayAsync(snapshot, plan.Daily, day, systemDate.Date, window, hotel, limits, ct);
                await FillNamesAsync(snapshot.Issues.Where(x => x.Date == day), snapshot.Actors.Where(x => x.Date == day), ct);
                var index = snapshot.Days.FindIndex(x => x.Date == day);
                if (index >= 0) snapshot.Days[index] = dayDto; else snapshot.Days.Add(dayDto);
                snapshot.Days = snapshot.Days.OrderBy(x => x.Date).ToList();
                // A-138 (3): đủ ngày xong ⇒ chạy các kiểm «Hiện tại» còn NOT_SCANNED rồi mới DONE.
                if (snapshot.Days.All(x => x.Done) && snapshot.Rows.Any(x => x.Status == NightAuditScanRules.StatusNotScanned))
                    await RunCurrentAsync(snapshot, plan.Current, systemDate.Date, await LoadWindowAsync(systemDate.Date, systemDate.Date, ct), hotel, limits, ct);
                if (snapshot.Status == NightAuditScanRules.StatusInterrupted && snapshot.Days.All(x => x.Done))   // RunCurrentAsync ở trên đã thay mọi dòng NOT_SCANNED
                    snapshot.Status = NightAuditScanRules.StatusDone;
                snapshot.FinishedAt = Clock();
                EnsureWithinCap(snapshot);
                await _store.SaveAsync(snapshot, ct);
                return APIResponseWith<NightAuditScanResultDTO>.StatusOk(Result(snapshot, new NightAuditScanQuery()));
            }
            finally
            {
                await _store.ClearRunningAsync(me, hotel.Id);
            }
        }
        catch (NightAuditScanException ex) { return Fail<NightAuditScanResultDTO>(ex); }
        catch (Exception ex) when (ex is not OperationCanceledException) { return _logger.LogErrorAndReturn<NightAuditScanResultDTO>(ex); }
    }

    /// <summary>
    /// [Rule] R-11-06-9…16, 27: ngày tăng dần, tuần tự; kiểm «Hiện tại» MỘT lần; quá tuổi tối đa (đo bằng <see cref="Clock"/> từ lúc bấm chạy) ⇒ INTERRUPTED: ngày chưa chạy Done = false và mỗi kiểm
    /// «Hiện tại» một dòng NOT_SCANNED (A-138 (3) — không mất dòng, không giả xong); kiểm tra ct giữa các ngày.
    /// </summary>
    private async Task RunAsync(NightAuditScanSnapshot snapshot, IReadOnlyList<DateTime> days, Hotel hotel, DateTime systemDate, NightAuditGateLimits limits, TimeSpan maxAge, CancellationToken ct)
    {
        var watch = Stopwatch.StartNew();
        var started = Clock();
        var plan = BuildPlan(snapshot.Module, snapshot.CheckCode);
        snapshot.Rows.AddRange(plan.Unsupported);
        var window = await LoadWindowAsync(days[0], days[^1], ct);
        foreach (var day in days)
        {
            ct.ThrowIfCancellationRequested();
            if (Clock() - started > maxAge)
            {
                snapshot.Status = NightAuditScanRules.StatusInterrupted;
                snapshot.Days.Add(new NightAuditScanDayDTO { Date = day, Done = false });
                continue;
            }

            snapshot.Days.Add(await RunDayAsync(snapshot, plan.Daily, day, systemDate, window, hotel, limits, ct));
            EnsureWithinCap(snapshot);
        }

        if (snapshot.Status == NightAuditScanRules.StatusInterrupted)
            snapshot.Rows.AddRange(plan.Current.Select(x => new NightAuditScanRowDTO
            {
                CheckCode = x.Descriptor.CheckCode, Module = x.Descriptor.Module, Kind = NightAuditScanRules.KindCurrent, Status = NightAuditScanRules.StatusNotScanned, Note = NightAuditScanRules.NoteNotScanned,
            }));
        else
            await RunCurrentAsync(snapshot, plan.Current, systemDate, window, hotel, limits, ct);

        await FillNamesAsync(snapshot.Issues, snapshot.Actors, ct);
        watch.Stop();
        snapshot.DurationMs = watch.ElapsedMilliseconds;
        snapshot.FinishedAt = Clock();
    }

    /// <summary>[Rule] R-11-06-11: kiểm «Hiện tại» chạy MỘT lần cho cả khoảng theo trạng thái hiện tại (ngày hệ thống), dòng không gắn ngày; thay các dòng NOT_SCANNED nếu có.</summary>
    private async Task RunCurrentAsync(NightAuditScanSnapshot snapshot, IReadOnlyList<INightAuditCheck> current, DateTime systemDate, ScanWindow window, Hotel hotel, NightAuditGateLimits limits, CancellationToken ct)
    {
        snapshot.Rows.RemoveAll(x => x.Status == NightAuditScanRules.StatusNotScanned);
        if (current.Count == 0)
            return;
        var context = Context(systemDate, systemDate, snapshot.ToDate, window, hotel);
        var run = await _runner.RunChecksAsync(current, context, limits, ct);
        Append(snapshot, run, null, NightAuditScanRules.KindCurrent);
        await FillNamesAsync(snapshot.Issues.Where(x => x.Date is null && x.ActorName is null), snapshot.Actors.Where(x => x.Date is null && x.UserName is null), ct);
        EnsureWithinCap(snapshot);
    }

    private async Task<NightAuditScanDayDTO> RunDayAsync(NightAuditScanSnapshot snapshot, IReadOnlyList<INightAuditCheck> daily, DateTime day, DateTime systemDate, ScanWindow window, Hotel hotel,
        NightAuditGateLimits limits, CancellationToken ct)
    {
        var context = Context(day, systemDate, snapshot.ToDate, window, hotel);
        var run = await _runner.RunChecksAsync(daily, context, limits, ct);
        Append(snapshot, run, day, NightAuditScanRules.KindDaily);
        // R-11-06-16: kiểm quá hạn (CF-12) hoặc lượt một ngày vượt CF-31 ⇒ ngày «Chưa rà soát xong», chạy lại riêng ngày.
        var done = run.Outcomes.All(x => x.Failure != NightAuditCheckOutcome.StatusTimeout);
        return new NightAuditScanDayDTO { Date = day, Done = done, IssueCount = run.TotalIssues, DurationMs = run.DurationMs };
    }

    /// <summary>[Rule] R-11-06-14: <c>ScanDate</c> = D; <c>LastCloseAt</c> = Close mới nhất chưa bị Mở lại; <c>DayStartAt</c> = Close của D − 1 (hoặc 00:00 của D); <c>DayEndAt</c> = Close của D (hoặc giờ chạy); <c>LatestOpenClose</c> = Close của D (NA-34).</summary>
    private NightAuditCheckContext Context(DateTime day, DateTime systemDate, DateTime toDate, ScanWindow window, Hotel hotel)
    {
        var now = Clock();
        window.OpenCloses.TryGetValue(day.AddDays(-1), out var previous);
        window.OpenCloses.TryGetValue(day, out var close);
        return new NightAuditCheckContext
        {
            HotelId = hotel.Id,
            Gate = NightAuditGate.Close,
            Mode = NightAuditCheckMode.Scan,
            Operation = ENightAuditAction.Close,
            BusinessDate = day,
            Now = now,
            LastCloseAt = window.LastOpenClose?.CreatedDate,
            DayStartAt = previous?.CreatedDate ?? day,
            DayEndAt = close?.CreatedDate ?? now,
            LatestLog = window.Latest,
            LatestOpenClose = close,
            SystemDate = systemDate,
            ScanToDate = toDate,
            ActingUserId = _currentUser.UserId,
            ReopenDayWithinHours = hotel.ReopenDayWithinHours,
        };
    }

    private async Task<ScanWindow> LoadWindowAsync(DateTime from, DateTime to, CancellationToken ct)
    {
        var start = from.AddDays(-1);
        var end = to.AddDays(1);
        var rows = await _logs.SearchAsync(predicate: x => (x.Action == ENightAuditAction.Close || x.Action == ENightAuditAction.Reopen) && x.Date >= start && x.Date < end, cancellationToken: ct);
        return new ScanWindow(NightAuditScanRules.OpenClosesByDay(rows), await _logs.GetLatestOpenCloseAsync(ct), await _logs.GetLatestAsync(ct));
    }

    /// <summary>
    /// [Rule] Kế hoạch chạy (decisions #32): mỗi cặp của danh mục NA theo bộ lọc, cột Rà soát khác «Không»: chưa có kiểm GATE-05 đăng ký ⇒ dòng UNSUPPORTED «chưa đăng ký»; có kiểm nhưng
    /// <see cref="INightAuditCheck.SupportsScan"/> = false ⇒ dòng UNSUPPORTED «chưa hỗ trợ»; còn lại vào danh sách «Theo ngày» / «Hiện tại». KHÔNG giả đạt (A-135 mục 3).
    /// </summary>
    private ScanPlan BuildPlan(string? module, string? checkCode)
    {
        var registered = _runner.Registered.Where(x => x.Descriptor.Gate == NightAuditGate.Close).ToList();
        var plan = new ScanPlan([], [], []);
        foreach (var entry in NightAuditScanCatalog.Filter(module, checkCode).Where(x => x.Kind != NightAuditScanKind.None))
        {
            var matches = registered.Where(x => x.Descriptor.CheckCode == entry.CheckCode && x.Descriptor.Module == entry.Module).ToList();
            if (matches.Count == 0)
            {
                plan.Unsupported.Add(Unsupported(entry.CheckCode, entry.Module, entry.Kind, NightAuditScanRules.NoteNotRegistered));
                continue;
            }

            foreach (var check in matches)
            {
                if (!check.SupportsScan)
                    plan.Unsupported.Add(Unsupported(entry.CheckCode, entry.Module, entry.Kind, NightAuditScanRules.NoteNotSupported));
                else if (entry.Kind == NightAuditScanKind.Daily)
                    plan.Daily.Add(check);
                else
                    plan.Current.Add(check);
            }
        }

        return plan;
    }

    private HashSet<(string CheckCode, string Module)> SupportedPairs()
        => _runner.Registered.Where(x => x.Descriptor.Gate == NightAuditGate.Close && x.SupportsScan).Select(x => (x.Descriptor.CheckCode, x.Descriptor.Module)).ToHashSet();

    private static NightAuditScanRowDTO Unsupported(string checkCode, string module, NightAuditScanKind kind, string note)
        => new() { CheckCode = checkCode, Module = module, Kind = KindText(kind), Status = NightAuditScanRules.StatusUnsupported, Note = note };

    private static string KindText(NightAuditScanKind kind) => kind == NightAuditScanKind.Current ? NightAuditScanRules.KindCurrent : NightAuditScanRules.KindDaily;

    /// <summary>[Rule] R-11-06-12, 17, 18: mỗi kiểm MỘT dòng (kể cả đạt); vướng ≤ 200 dòng chi tiết; đếm theo người là tổng thật.</summary>
    private static void Append(NightAuditScanSnapshot snapshot, NightAuditGateRun run, DateTime? date, string kind)
    {
        foreach (var o in run.Outcomes)
        {
            var d = o.Descriptor;
            snapshot.Rows.Add(new NightAuditScanRowDTO
            {
                Date = date, CheckCode = d.CheckCode, Module = d.Module, Kind = kind, Status = o.Status, IssueCount = o.Result.Total, DetailCount = o.Result.Issues.Count, DurationMs = o.DurationMs,
            });
            snapshot.Issues.AddRange(o.Result.Issues.Select(i => new NightAuditScanIssueDTO
            {
                Date = date, CheckCode = d.CheckCode, Module = d.Module, IssueCode = i.IssueCode, Level = NightAuditRules.LevelCode(i.Level), Message = i.Message, GroupKey = i.GroupKey,
                ActorUser = i.ActorUser, ActedAt = i.ActedAt, FixLink = i.FixLink, NeedsSupport = string.IsNullOrEmpty(i.FixLink) && i.GroupKey is not null,
                CheckTotal = o.Result.Total, CheckDetailCount = o.Result.Issues.Count,
            }));
            snapshot.Actors.AddRange(o.Result.ActorCounts.GroupBy(x => x.UserId)
                .Select(g => new NightAuditScanActorRow { Date = date, CheckCode = d.CheckCode, Module = d.Module, UserId = g.Key, Count = g.Sum(x => x.Count) }));
        }
    }

    /// <summary>[Rule] A-131(2): trần cứng tổng dòng chi tiết lưu tạm — vượt ⇒ lỗi rõ, không trả nửa vời.</summary>
    private static void EnsureWithinCap(NightAuditScanSnapshot snapshot)
    {
        if (snapshot.Issues.Count > NightAuditScanRules.MaxStoredIssues)
            throw new NightAuditScanException(NightAuditScanRules.CodeTooLarge, NightAuditScanRules.TooLargeMessage());
    }

    private async Task FillNamesAsync(IEnumerable<NightAuditScanIssueDTO> issues, IEnumerable<NightAuditScanActorRow> actors, CancellationToken ct)
    {
        var issueList = issues.ToList();
        var actorList = actors.ToList();
        var refs = issueList.Where(x => x.ActorUser is > 0).Select(x => x.ActorUser!.Value).Concat(actorList.Where(x => x.UserId is > 0).Select(x => x.UserId!.Value))
            .Distinct().Select(id => new NightAuditUserRef { UserId = id }).ToList();
        if (refs.Count == 0)
            return;
        await _userMapping.MapUserObjectsAsync<NightAuditUserRef, MinApplicationUserDTO>(refs);
        ct.ThrowIfCancellationRequested();
        var names = refs.ToDictionary(x => x.UserId, x => x.UserObject?.DisplayName is { Length: > 0 } name ? name : x.UserId.ToString(CultureInfo.InvariantCulture));
        foreach (var issue in issueList.Where(x => x.ActorUser is { } u && names.ContainsKey(u)))
            issue.ActorName = names[issue.ActorUser!.Value];
        foreach (var actor in actorList.Where(x => x.UserId is { } u && names.ContainsKey(u)))
            actor.UserName = names[actor.UserId!.Value];
    }

    /// <summary>Ghi MỘT dòng nhật ký lõi TRƯỚC khi chạy / xuất (R-11-06-3, 30); lỗi ⇒ LOG_FAILED, không chạy / không tệp.</summary>
    private async Task RequireLogAsync(string runId, string text)
    {
        try
        {
            await _logService.AddLogAsync(LogObjectName, runId, text);   // Id = mã lượt rà soát (không có bản ghi riêng — Allow của LOG01)
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Rà soát: không ghi được nhật ký lõi");
            throw new NightAuditScanException(NightAuditScanRules.CodeLogFailed, NightAuditScanRules.MsgLogFailed);
        }
    }

    private async Task<Hotel> RequireHotelAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return await _hotels.GetByIdAsync(hotelId, cancellationToken: ct)
               ?? throw new InvalidOperationException("Khách sạn của vai trò không còn đọc được.");
    }

    /// <summary>
    /// Từ chối có MÃ (review đợt 3 (5)): câu ở <c>Message</c>; mã ở <c>Data.ResultCode</c> khi kiểu dữ liệu mang mã (<see cref="INightAuditScanResultCode"/>), và ở <c>Field</c> cho mọi endpoint
    /// (tệp xuất không có <c>Data</c>) — FE phân biệt SCAN_RUN_EXPIRED / PAGE_INVALID / SCAN_TOO_LARGE… mà không so chữ.
    /// </summary>
    private static APIResponse<T> Fail<T>(NightAuditScanException ex)
    {
        var response = APIResponseWith<T>.WithMessage(false, ex.Message, ex.Code);
        if (typeof(INightAuditScanResultCode).IsAssignableFrom(typeof(T)) && Activator.CreateInstance(typeof(T)) is INightAuditScanResultCode coded)
        {
            coded.ResultCode = ex.Code;
            response.Data = (T)coded;
        }

        return response;
    }

    /// <summary>Mốc ngày của khoảng: Close chưa bị Mở lại theo ngày, Close mới nhất chưa bị Mở lại, dòng mới nhất.</summary>
    private sealed record ScanWindow(Dictionary<DateTime, NightAuditLog> OpenCloses, NightAuditLog? LastOpenClose, NightAuditLog? Latest);

    /// <summary>Kế hoạch chạy của một lượt.</summary>
    private sealed record ScanPlan(List<INightAuditCheck> Daily, List<INightAuditCheck> Current, List<NightAuditScanRowDTO> Unsupported);
}
