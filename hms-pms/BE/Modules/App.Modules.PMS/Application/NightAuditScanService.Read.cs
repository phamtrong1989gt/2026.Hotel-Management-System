using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Phần ĐỌC / XUẤT của <see cref="NightAuditScanService"/>: mọi số đọc từ bản tạm của lượt (R-11-06-25) — đổi trang / lọc / xuất cho cùng một kết quả dù dữ liệu nguồn đổi.</summary>
public sealed partial class NightAuditScanService
{
    /// <inheritdoc />
    public async Task<APIResponse<NightAuditScanResultDTO>> ScanResult(NightAuditScanQuery query, CancellationToken ct = default)
    {
        try
        {
            var hotel = await RequireHotelAsync(ct);
            var snapshot = await RequireSnapshotAsync(query.ScanRunId, hotel.Id, ct);
            return APIResponseWith<NightAuditScanResultDTO>.StatusOk(Result(snapshot, query));
        }
        catch (NightAuditScanException ex) { return Fail<NightAuditScanResultDTO>(ex); }
        catch (Exception ex) when (ex is not OperationCanceledException) { return _logger.LogErrorAndReturn<NightAuditScanResultDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<NightAuditScanIssuePageDTO>> ScanIssues(NightAuditScanQuery query, CancellationToken ct = default)
    {
        try
        {
            var hotel = await RequireHotelAsync(ct);
            var snapshot = await RequireSnapshotAsync(query.ScanRunId, hotel.Id, ct);
            var (items, total) = Page(snapshot, query);
            return APIResponseWith<NightAuditScanIssuePageDTO>.StatusOk(new NightAuditScanIssuePageDTO { ScanRunId = snapshot.ScanRunId, Items = items, Total = total });
        }
        catch (NightAuditScanException ex) { return Fail<NightAuditScanIssuePageDTO>(ex); }
        catch (Exception ex) when (ex is not OperationCanceledException) { return _logger.LogErrorAndReturn<NightAuditScanIssuePageDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-11-06-30 / OQ-M11-020 (A-135): ĐÚNG phần đang hiển thị — mọi dòng chi tiết đã giữ (≤ 200 mỗi kiểm mỗi ngày) theo bộ lọc, kèm cột tổng thật; nhật ký lõi TRƯỚC khi dựng tệp.</remarks>
    public async Task<APIResponse<ExportFileDto>> ScanExport(NightAuditScanQuery query, CancellationToken ct = default)
    {
        try
        {
            var hotel = await RequireHotelAsync(ct);
            var snapshot = await RequireSnapshotAsync(query.ScanRunId, hotel.Id, ct);
            var rows = Filter(snapshot, query).Select(x => new NightAuditScanExportRowDTO
            {
                CheckCode = x.CheckCode, Module = x.Module, IssueCode = x.IssueCode, Level = LevelText(x.Level), Date = x.Date, Message = x.Message, GroupKey = x.GroupKey,
                ActorName = x.ActorName ?? (x.ActorUser is { } user ? user.ToString(CultureInfo.InvariantCulture) : "Không xác định"), ActedAt = x.ActedAt, CheckTotal = x.CheckTotal,
            }).ToList();
            await RequireLogAsync(snapshot.ScanRunId,
                $"ScanExport (M11-F06-EXPORT): xuất kết quả rà soát {NightAuditRules.Day(snapshot.FromDate)} – {NightAuditRules.Day(snapshot.ToDate)} (người chạy {snapshot.UserId.ToString(CultureInfo.InvariantCulture)}); {rows.Count} dòng");
            return await _export.ExportRowsAsync(rows, NightAuditScanRules.ExportModule, "export", ct);
        }
        catch (NightAuditScanException ex) { return Fail<ExportFileDto>(ex); }
        catch (Exception ex) when (ex is not OperationCanceledException) { return _logger.LogErrorAndReturn<ExportFileDto>(ex); }
    }

    /// <summary>[Rule] R-11-06-24, 29: thiếu mã ⇒ SCAN_RUN_ID_REQUIRED; hết hạn / người khác / khách sạn khác (khoá gồm người dùng + khách sạn) ⇒ SCAN_RUN_EXPIRED.</summary>
    private async Task<NightAuditScanSnapshot> RequireSnapshotAsync(string? runId, int hotelId, CancellationToken ct)
    {
        var id = NightAuditRules.Clean(runId) ?? throw new NightAuditScanException(NightAuditScanRules.CodeRunIdRequired, NightAuditScanRules.MsgRunIdRequired);
        return await _store.GetAsync(_currentUser.UserId, hotelId, id, ct)
               ?? throw new NightAuditScanException(NightAuditScanRules.CodeRunExpired, NightAuditScanRules.MsgRunExpired);
    }

    /// <summary>[Rule] R-11-06-17, 18: dòng kết quả nhóm module → ngày → mã kiểm; tổng theo mã kiểm và theo người (tổng thật); trang đầu vướng theo bộ lọc.</summary>
    private static NightAuditScanResultDTO Result(NightAuditScanSnapshot s, NightAuditScanQuery query)
    {
        var (items, total) = Page(s, query);
        var issueCount = s.Actors.Sum(x => x.Count);
        return new NightAuditScanResultDTO
        {
            ScanRunId = s.ScanRunId, Status = s.Status, FromDate = s.FromDate, ToDate = s.ToDate, Module = s.Module, CheckCode = s.CheckCode, StartedAt = s.StartedAt, FinishedAt = s.FinishedAt,
            DurationMs = s.DurationMs, DayCount = s.Days.Count, DoneDayCount = s.Days.Count(x => x.Done), TotalIssueCount = issueCount,
            Message = NightAuditScanRules.Summary(s.Days.Count(x => x.Done), s.Days.Count, issueCount, s.Status),
            Days = s.Days,
            Rows = s.Rows.OrderBy(x => x.Module, StringComparer.Ordinal).ThenBy(x => x.Date ?? DateTime.MaxValue).ThenBy(x => x.CheckCode, StringComparer.Ordinal).ToList(),
            ByCheck = s.Actors.GroupBy(x => (x.CheckCode, x.Module))
                .Select(g => new NightAuditScanCountDTO { Key = $"{g.Key.CheckCode} · {g.Key.Module}", CheckCode = g.Key.CheckCode, Module = g.Key.Module, Count = g.Sum(x => x.Count) })
                .Where(x => x.Count > 0).OrderByDescending(x => x.Count).ThenBy(x => x.Key, StringComparer.Ordinal).ToList(),
            ByUser = s.Actors.GroupBy(x => x.UserId)
                .Select(g => new NightAuditScanCountDTO
                {
                    Key = g.Key?.ToString(CultureInfo.InvariantCulture) ?? "-", UserId = g.Key, UserName = g.Key is null ? "Không xác định" : g.First().UserName, Count = g.Sum(x => x.Count),
                })
                .Where(x => x.Count > 0).OrderByDescending(x => x.Count).ThenBy(x => x.Key, StringComparer.Ordinal).ToList(),
            Issues = items,
            IssueTotal = total,
        };
    }

    /// <summary>[Rule] R-11-06-29: <c>PageIndex</c> &lt; 1 hoặc <c>PageSize</c> ngoài 1…100 ⇒ PAGE_INVALID; trang vượt ⇒ rỗng + tổng.</summary>
    private static (List<NightAuditScanIssueDTO> Items, int Total) Page(NightAuditScanSnapshot s, NightAuditScanQuery query)
    {
        var index = query.PageIndex ?? 1;
        var size = query.PageSize ?? NightAuditRules.DefaultPageSize;
        if (index < 1 || size < 1 || size > NightAuditRules.MaxPageSize)
            throw new NightAuditScanException(NightAuditScanRules.CodePageInvalid, NightAuditScanRules.MsgPageInvalid);
        var filtered = Filter(s, query);
        return (filtered.Skip((index - 1) * size).Take(size).ToList(), filtered.Count);
    }

    private static List<NightAuditScanIssueDTO> Filter(NightAuditScanSnapshot s, NightAuditScanQuery query)
    {
        var module = NightAuditRules.Clean(query.Module)?.ToUpperInvariant();
        var check = NightAuditRules.Clean(query.CheckCode)?.ToUpperInvariant();
        var level = NightAuditRules.Clean(query.Level)?.ToUpperInvariant();
        var date = query.Date?.Date;
        return s.Issues
            .Where(x => (module is null || x.Module == module) && (check is null || x.CheckCode == check) && (level is null || x.Level == level) && (date is null || x.Date == date))
            .OrderBy(x => x.Module, StringComparer.Ordinal).ThenBy(x => x.Date ?? DateTime.MaxValue).ThenBy(x => x.CheckCode, StringComparer.Ordinal)
            .ToList();
    }

    private static string LevelText(string level) => level switch
    {
        "BLOCK" => "Chặn",
        "HIGH" => "Cảnh báo cao",
        "REASON" => "Cảnh báo cần lý do",
        _ => "Cảnh báo",
    };
}
