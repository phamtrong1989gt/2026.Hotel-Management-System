using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Phần XEM TRƯỚC của <see cref="NightAuditService"/>: GATE-05 / GATE-06 chế độ xem trước (KHÔNG khoá, KHÔNG ghi, KHÔNG sự kiện — R-11-02-6, R-11-03-11) + bản lưu tạm 60 phút (R-11-02-7).</summary>
public sealed partial class NightAuditService
{
    /// <inheritdoc />
    public async Task<APIResponse<NightAuditClosePreviewDTO>> PreviewClose(NightAuditIssueQuery query, CancellationToken ct = default)
    {
        try
        {
            return APIResponseWith<NightAuditClosePreviewDTO>.StatusOk(await RunClosePreviewAsync(query, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NightAuditClosePreviewDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<NightAuditIssuePageDTO>> CloseIssues(NightAuditIssueQuery query, CancellationToken ct = default)
    {
        try
        {
            var hotel = await RequireHotelAsync(ct);
            var snapshot = await _previews.GetAsync(NightAuditGate.Close, _currentUser.UserId, hotel.Id, query.PreviewRunId, ct);
            if (snapshot is not null)
                return APIResponseWith<NightAuditIssuePageDTO>.StatusOk(Page(snapshot, query, restarted: false));

            // [Rule] R-11-02-7: bản tạm hết hạn / không có ⇒ chạy lại xem trước, KHÔNG báo lỗi (PREVIEW_EXPIRED).
            var preview = await RunClosePreviewAsync(query, ct);
            return APIResponseWith<NightAuditIssuePageDTO>.StatusOk(new NightAuditIssuePageDTO { PreviewRunId = preview.PreviewRunId, Restarted = true, Items = preview.Issues, Total = preview.IssueTotal });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NightAuditIssuePageDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<NightAuditReopenPreviewDTO>> PreviewReopen(NightAuditIssueQuery query, CancellationToken ct = default)
    {
        try
        {
            return APIResponseWith<NightAuditReopenPreviewDTO>.StatusOk(await RunReopenPreviewAsync(query, ct));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NightAuditReopenPreviewDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<NightAuditIssuePageDTO>> ReopenIssues(NightAuditIssueQuery query, CancellationToken ct = default)
    {
        try
        {
            var hotel = await RequireHotelAsync(ct);
            var snapshot = await _previews.GetAsync(NightAuditGate.Reopen, _currentUser.UserId, hotel.Id, query.PreviewRunId, ct);
            if (snapshot is not null)
                return APIResponseWith<NightAuditIssuePageDTO>.StatusOk(Page(snapshot, query, restarted: false));

            var preview = await RunReopenPreviewAsync(query, ct);
            return APIResponseWith<NightAuditIssuePageDTO>.StatusOk(new NightAuditIssuePageDTO { PreviewRunId = preview.PreviewRunId, Restarted = true, Items = preview.Issues, Total = preview.IssueTotal });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<NightAuditIssuePageDTO>(ex); }
    }

    /// <summary>[Rule] R-11-02-6…9, 15: chạy GATE-05 KHÔNG khoá (không dừng ở vướng đầu), lưu bản tạm, dựng màn.</summary>
    private async Task<NightAuditClosePreviewDTO> RunClosePreviewAsync(NightAuditIssueQuery? query, CancellationToken ct)
    {
        var hotel = await RequireHotelAsync(ct);
        var now = Clock();
        var dto = new NightAuditClosePreviewDTO { HotelId = hotel.Id, HotelCode = hotel.Code, HotelName = hotel.Name, ClockDate = now.Date, ReopenDayWithinHours = hotel.ReopenDayWithinHours };
        var date = await _timeSystems.GetBusinessDateAsync(ct);
        if (date is null)
        {
            dto.Message = NightAuditRules.MsgNoSystemDate;   // R-11-02-5: khoá Đóng ngày
            return dto;
        }

        var day = date.Value.Date;
        var context = await BuildContextAsync(NightAuditGate.Close, NightAuditCheckMode.Preview, day, now, hotel, ct);
        var run = await _runner.RunAsync(context, Limits(hotel), stopAtFirstBlock: false, ct);
        var snapshot = await SaveSnapshotAsync(NightAuditGate.Close, hotel.Id, run, ct);
        var page = Page(snapshot, query ?? new NightAuditIssueQuery(), restarted: false);

        var block = run.CountOf(NightAuditIssueLevel.Block);
        var warnings = run.CountOf(NightAuditIssueLevel.HighWarning) + run.CountOf(NightAuditIssueLevel.ReasonWarning) + run.CountOf(NightAuditIssueLevel.Warning);
        dto.PreviewRunId = snapshot.RunId;
        dto.HasBusinessDate = true;
        dto.BusinessDate = day;
        dto.NextDate = day.AddDays(1);
        dto.LatestLogId = context.LatestLog?.Id;
        dto.CheckCount = run.CheckCount;
        dto.BlockCount = block;
        dto.HighWarningCount = run.CountOf(NightAuditIssueLevel.HighWarning);
        dto.ReasonWarningCount = run.CountOf(NightAuditIssueLevel.ReasonWarning);
        dto.WarningCount = run.CountOf(NightAuditIssueLevel.Warning);
        dto.TotalIssueCount = run.TotalIssues;
        dto.DurationMs = run.DurationMs;
        dto.CanClose = block == 0;
        dto.ReasonCheckCodes = [.. run.ReasonCheckCodes];
        dto.Checks = Rows(run);
        dto.Issues = page.Items;
        dto.IssueTotal = page.Total;
        dto.Message = block > 0
            ? NightAuditRules.CloseBlockedMessage(day, block)
            : warnings > 0 ? $"Có {warnings} cảnh báo, đóng được sau khi xác nhận" : $"Sẵn sàng đóng ngày {NightAuditRules.Day(day)}";
        return dto;
    }

    /// <summary>[Rule] R-11-03-4…8, 11, 12: chạy GATE-06 KHÔNG khoá với <c>FromDate</c> = ngày hệ thống; hạn CF-30 đọc lúc xem.</summary>
    private async Task<NightAuditReopenPreviewDTO> RunReopenPreviewAsync(NightAuditIssueQuery? query, CancellationToken ct)
    {
        var hotel = await RequireHotelAsync(ct);
        var now = Clock();
        var dto = new NightAuditReopenPreviewDTO { HotelId = hotel.Id, HotelCode = hotel.Code, HotelName = hotel.Name, ReopenDayWithinHours = hotel.ReopenDayWithinHours };
        var date = await _timeSystems.GetBusinessDateAsync(ct);
        if (date is null)
        {
            dto.Message = NightAuditRules.MsgNoSystemDate;   // R-11-03-3
            return dto;
        }

        var day = date.Value.Date;
        var context = await BuildContextAsync(NightAuditGate.Reopen, NightAuditCheckMode.Preview, day, now, hotel, ct);
        var run = await _runner.RunAsync(context, Limits(hotel), stopAtFirstBlock: false, ct);
        var snapshot = await SaveSnapshotAsync(NightAuditGate.Reopen, hotel.Id, run, ct);
        var page = Page(snapshot, query ?? new NightAuditIssueQuery(), restarted: false);

        var latest = context.LatestLog;
        var isClose = latest is { Action: ENightAuditAction.Close };
        dto.PreviewRunId = snapshot.RunId;
        dto.HasBusinessDate = true;
        dto.BusinessDate = day;
        dto.ExpectedLogId = latest?.Id;
        dto.LatestIsClose = isClose;
        dto.ReopenDate = isClose ? latest!.Date.Date : null;
        dto.ClosedAt = isClose ? latest!.CreatedDate : null;
        dto.Deadline = isClose ? NightAuditReopenDeadlineCheck.Deadline(latest!.CreatedDate, hotel.ReopenDayWithinHours) : null;
        dto.DeadlineState = !isClose ? NightAuditReopenPreviewDTO.DeadlineNone
            : hotel.ReopenDayWithinHours is null ? NightAuditReopenPreviewDTO.DeadlineUnlimited
            : hotel.ReopenDayWithinHours <= 0 ? NightAuditReopenPreviewDTO.DeadlineNotAllowed
            : now <= dto.Deadline ? NightAuditReopenPreviewDTO.DeadlineOpen : NightAuditReopenPreviewDTO.DeadlineExpired;
        dto.TotalIssueCount = run.TotalIssues;
        dto.DurationMs = run.DurationMs;
        // A-134 / A-126: cùng luật lệnh thật (ReopenDay chặn khi run.HasBlock) — cảnh báo (vd CA_CHUA_NHAN_SU_KIEN) hiển thị nhưng KHÔNG khoá nút.
        var block = run.CountOf(NightAuditIssueLevel.Block);
        var warnings = run.TotalIssues - block;
        // R-11-03-5: cùng điều kiện với lệnh thật — dòng Close mới nhất phải là ngày hệ thống − 1 (lệch sau Sửa ngày) ⇒ khoá nút và nói rõ, không để bấm rồi mới bị từ chối.
        var mismatch = isClose && latest!.Date.Date != day.AddDays(-1);
        dto.CanReopen = !run.HasBlock && !mismatch;
        dto.BlockCount = block;
        dto.Checks = Rows(run);
        dto.Issues = page.Items;
        dto.IssueTotal = page.Total;
        dto.Message = !isClose ? NightAuditRules.MsgLatestNotClose
            : mismatch ? NightAuditRules.LogDateMismatchMessage(latest!.Date, day)
            : run.HasBlock
                ? run.Outcomes.FirstOrDefault(x => x.Descriptor.CheckCode == NightAuditRules.IssueReopenExpired && x.Result.Total > 0)?.Result.Issues[0].Message
                  ?? NightAuditRules.ReopenBlockedMessage(latest!.Date, block)
                : warnings > 0
                    ? $"Có {warnings} cảnh báo, vẫn mở lại được ngày {NightAuditRules.Day(latest!.Date)}. Ngày hệ thống sẽ lùi về {NightAuditRules.Day(latest.Date)}."
                    : $"Có thể mở lại ngày {NightAuditRules.Day(latest!.Date)}. Ngày hệ thống sẽ lùi về {NightAuditRules.Day(latest.Date)}.";
        return dto;
    }

    /// <summary>[Rule] R-11-02-27: dịch tên người thực hiện MỘT lần, sắp mức nặng trước → module → mã kiểm, rồi lưu bản tạm trượt 60 phút.</summary>
    private async Task<NightAuditPreviewSnapshot> SaveSnapshotAsync(NightAuditGate gate, int hotelId, NightAuditGateRun run, CancellationToken ct)
    {
        var names = await UserNamesAsync(run.Outcomes.SelectMany(x => x.Result.Issues).Where(x => x.ActorUser is not null).Select(x => x.ActorUser!.Value), ct);
        var issues = run.Outcomes
            .SelectMany(o => o.Result.Issues.Select(i => new NightAuditIssueDTO
            {
                CheckCode = o.Descriptor.CheckCode,
                Module = o.Descriptor.Module,
                IssueCode = i.IssueCode,
                Level = NightAuditRules.LevelCode(i.Level),
                Message = i.Message,
                GroupKey = i.GroupKey,
                ActorUser = i.ActorUser,
                ActorName = i.ActorUser is { } user ? names.GetValueOrDefault(user) : null,
                ActedAt = i.ActedAt,
                FixLink = i.FixLink,
                NeedsSupport = string.IsNullOrEmpty(i.FixLink) && i.GroupKey is not null,
                CheckTotal = o.Result.Total,
                CheckDetailCount = o.Result.Issues.Count,
            }))
            .OrderBy(x => LevelRank(x.Level)).ThenBy(x => x.Module, StringComparer.Ordinal).ThenBy(x => x.CheckCode, StringComparer.Ordinal)
            .ThenBy(x => x.IssueCode, StringComparer.Ordinal)   // một kiểm trả xen nhiều mã vướng ⇒ xếp liền để màn gom một đầu nhóm
            .ToList();
        var snapshot = new NightAuditPreviewSnapshot { RunId = Guid.NewGuid().ToString("N"), Gate = gate, Issues = issues };
        await _previews.SaveAsync(_currentUser.UserId, hotelId, snapshot, ct);
        return snapshot;
    }

    private static NightAuditIssuePageDTO Page(NightAuditPreviewSnapshot snapshot, NightAuditIssueQuery query, bool restarted)
    {
        var module = NightAuditRules.Clean(query.Module);
        var level = NightAuditRules.Clean(query.Level)?.ToUpperInvariant();
        var filtered = snapshot.Issues.Where(x => (module is null || x.Module == module) && (level is null || x.Level == level)).ToList();
        var size = ListStandard.ClampPageSize(query.PageSize, NightAuditRules.DefaultPageSize, NightAuditRules.MaxPageSize);
        var index = Math.Max(query.PageIndex, 1);
        return new NightAuditIssuePageDTO
        {
            PreviewRunId = snapshot.RunId, Restarted = restarted, Total = filtered.Count, Items = filtered.Skip((index - 1) * size).Take(size).ToList(),
        };
    }

    /// <summary>[Rule] R-11-02-9 / UI-11-02: nhóm theo module, module có Chặn (kể cả lỗi / quá hạn) xếp trước.</summary>
    private static List<NightAuditCheckRowDTO> Rows(NightAuditGateRun run)
    {
        var blockedModules = run.Outcomes.Where(x => x.Result.CountOf(NightAuditIssueLevel.Block) > 0).Select(x => x.Descriptor.Module).ToHashSet();
        return run.Outcomes
            .Select(x => new NightAuditCheckRowDTO { CheckCode = x.Descriptor.CheckCode, Module = x.Descriptor.Module, Status = x.Status, IssueCount = x.Result.Total, DurationMs = x.DurationMs })
            .OrderBy(x => blockedModules.Contains(x.Module) ? 0 : 1).ThenBy(x => x.Module, StringComparer.Ordinal).ThenBy(x => x.CheckCode, StringComparer.Ordinal)
            .ToList();
    }

    private static int LevelRank(string level) => level switch { "BLOCK" => 0, "HIGH" => 1, "REASON" => 2, _ => 3 };
}
