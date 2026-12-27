using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

public partial class TicketPriceForDayService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] KHÔNG ghi (R-04-01-35). Mã băm và tổng theo trạng thái tính trên TOÀN bảng; chỉ các ô của trang được trả (mặc định 50, tối đa 100).
    /// </remarks>
    public async Task<APIResponse<DayPriceCopyPreviewDTO>> PreviewCopyAsync(CopyDayPricePreviewCommand command, CancellationToken ct = default)
    {
        try
        {
            var error = CheckCopyParameters(command);
            if (error != null)
                return Reject<DayPriceCopyPreviewDTO>(error.Value.Message, error.Value.Field);

            var (sheet, refused) = await BuildCopySheetAsync(command, tracked: false, ct);
            if (sheet is null)
                return Reject<DayPriceCopyPreviewDTO>(refused!.Value.Message, refused.Value.Field);

            var pageSize = ListStandard.ClampPageSize(command.PageSize, DayPriceRules.DefaultPreviewPageSize, DayPriceRules.MaxPreviewPageSize);
            var pageIndex = Math.Max(1, command.PageIndex);
            var skip = (int)Math.Min((long)(pageIndex - 1) * pageSize, sheet.Cells.Count);
            int CountOf(string status) => sheet.Cells.Count(x => x.Status == status);

            return APIResponseWith<DayPriceCopyPreviewDTO>.StatusOk(new DayPriceCopyPreviewDTO
            {
                Items = sheet.Cells.Skip(skip).Take(pageSize).Select((cell, index) => ToDto(cell, skip + index + 1, sheet.RoomTypes)).ToList(),
                TotalRows = sheet.Cells.Count,
                PageIndex = pageIndex,
                PageSize = pageSize,
                TargetFromDate = DayPriceRules.IsoDate(sheet.TargetFrom),
                TargetToDate = DayPriceRules.IsoDate(sheet.TargetTo),
                CreateCount = CountOf(DayPriceCopyStatus.Create),
                UpdateCount = CountOf(DayPriceCopyStatus.Update),
                SkipSourceEmptyCount = CountOf(DayPriceCopyStatus.SkipSourceEmpty),
                SkipTargetHasPriceCount = CountOf(DayPriceCopyStatus.SkipTargetHasPrice),
                SkipUnchangedCount = CountOf(DayPriceCopyStatus.SkipUnchanged),
                NegativeCount = CountOf(DayPriceCopyStatus.ErrorNegative),
                OverMaxCount = CountOf(DayPriceCopyStatus.ErrorOverMax),
                PreviewDigest = sheet.Digest,
            });
        }
        catch (HotelReferenceNotFoundException)
        {
            return Reject<DayPriceCopyPreviewDTO>(DayPriceMessages.ReferenceInvalid);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DayPriceCopyPreviewDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Máy chủ tính lại bảng từ tham số TRONG giao dịch (mức RepeatableRead mặc định — giữ khoá các ô nguồn / đích đã đọc tới khi xong), không tin bảng của giao diện: mã băm khác ⇒ PREVIEW_STALE; còn ô lỗi hoặc không có ô cần ghi ⇒ từ chối (R-04-01-36, 37).
    /// [Side-effect] Ghi mọi ô TAO_MOI / CAP_NHAT (NET — R-04-01-38), nhật ký từng trường, MỘT dòng nhật ký thao tác tổng (R-04-01-47), MỘT EV-22 mang loại phòng đã chọn, nhóm đích, khoảng ngày đích (R-04-01-45).
    /// </remarks>
    public async Task<APIResponse<DayPriceWriteResultDTO>> ApplyCopyAsync(ApplyCopyDayPriceCommand command, CancellationToken ct = default)
    {
        try
        {
            var error = CheckCopyParameters(command);
            if (error != null)
                return Reject<DayPriceWriteResultDTO>(error.Value.Message, error.Value.Field);

            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var (sheet, refused) = await BuildCopySheetAsync(command, tracked: true, ct);
                // [Guard] Nhóm hoặc loại phòng đã Ngừng sử dụng giữa Xem trước và xác nhận ⇒ từ chối cả lệnh TRƯỚC khi so mã băm (R-04-01-30, 51).
                if (sheet is null)
                    return Reject<DayPriceWriteResultDTO>(refused!.Value.Message, refused.Value.Field);
                // [Guard] Bảng tính lại khác bảng đã xem trước (một ô đổi trạng thái / giá) ⇒ không ghi (R-04-01-37).
                if (!string.Equals(sheet.Digest, command.PreviewDigest, StringComparison.OrdinalIgnoreCase))
                    return Reject<DayPriceWriteResultDTO>(DayPriceMessages.PreviewStale);

                var errorCount = sheet.Cells.Count(x => x.Status is DayPriceCopyStatus.ErrorNegative or DayPriceCopyStatus.ErrorOverMax);
                // [Guard] Còn ô lỗi ⇒ không ghi ô nào (R-04-01-32).
                if (errorCount > 0)
                    return Reject<DayPriceWriteResultDTO>(string.Format(DayPriceMessages.CopyHasErrorsFormat, errorCount));

                var writes = sheet.Cells.Where(x => x.Status is DayPriceCopyStatus.Create or DayPriceCopyStatus.Update).ToList();
                if (writes.Count == 0)
                    return Reject<DayPriceWriteResultDTO>(DayPriceMessages.NoChange);

                var changes = new List<DayPriceChange>(writes.Count);
                var added = new List<TicketPriceForDay>();
                foreach (var item in writes)
                {
                    if (sheet.Targets.TryGetValue((item.RoomTypeId, item.TargetDate), out var cell))
                    {
                        changes.Add(Overwrite(cell, item.NewPrice!.Value));
                    }
                    else
                    {
                        var created = NewCell(sheet.TargetGroup.Id, item.RoomTypeId, item.TargetDate, item.NewPrice!.Value);
                        created.RatePlanId = sheet.Sources[(item.RoomTypeId, item.SourceDate)].RatePlanId;
                        added.Add(created);
                        changes.Add(new DayPriceChange(created, null, null, created.Price, true));
                    }
                }

                if (added.Count > 0)
                    await _repository.AddRangeAsync(added, ct);
                await _repository.SaveChangesAsync(ct);
                await WriteChangeLogsAsync(changes, sheet.RoomTypes, sheet.TargetGroup.Name, ct);
                await _logService.AddLogAsync(0, DayPriceChangeLog.CopySummary(added.Count, writes.Count - added.Count, sheet.Cells.Count - writes.Count,
                    sheet.SourceGroup.Name, sheet.TargetGroup.Name, sheet.TargetFrom, sheet.TargetTo));
                await PublishPriceChangedAsync(sheet.RoomTypes.Keys, sheet.TargetGroup.Id, sheet.TargetFrom, sheet.TargetTo, ct);

                return APIResponseWith<DayPriceWriteResultDTO>.StatusOk(new DayPriceWriteResultDTO
                {
                    CreatedCount = added.Count,
                    UpdatedCount = writes.Count - added.Count,
                    SkippedCount = sheet.Cells.Count - writes.Count,
                });
            }, cancellationToken: ct);
        }
        catch (HotelReferenceNotFoundException)
        {
            return Reject<DayPriceWriteResultDTO>(DayPriceMessages.ReferenceInvalid);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Reject<DayPriceWriteResultDTO>(DayPriceMessages.PreviewStale);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return Reject<DayPriceWriteResultDTO>(DayPriceMessages.PreviewStale);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (áp bản sao chép giá ngày tranh khoá với lượt ghi giá ngày khác): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03).
            _logger.LogInformation("Deadlock khi áp bản sao chép giá ngày — giao dịch đã huỷ, báo người dùng thử lại.");
            return Reject<DayPriceWriteResultDTO>(ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DayPriceWriteResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: kiểm tham số sao chép (R-04-01-30, 32) — không đọc CSDL. Tham số: <paramref name="command"/> — tham số. Trả về: <c>null</c> khi đạt, hoặc (thông điệp, khoá trường của ô lỗi). Tác dụng phụ: không.
    /// </summary>
    private static (string Message, string Field)? CheckCopyParameters(CopyDayPriceCommand command)
    {
        if (command.SourcePartnerGroupId is not > 0)
            return (DayPriceMessages.CopyNoSourceGroup, nameof(command.SourcePartnerGroupId));
        if (command.TargetPartnerGroupId is not > 0)
            return (DayPriceMessages.CopyNoTargetGroup, nameof(command.TargetPartnerGroupId));
        if (command.SourceFromDate is not { } from)
            return (DayPriceMessages.CopyNoSourceRange, nameof(command.SourceFromDate));
        if (command.SourceToDate is not { } to)
            return (DayPriceMessages.CopyNoSourceRange, nameof(command.SourceToDate));
        if (command.TargetFromDate is not { } target)
            return (DayPriceMessages.CopyNoTargetFrom, nameof(command.TargetFromDate));
        if (command.RoomTypeIds is not { Count: > 0 })
            return (DayPriceMessages.NoRoomType, nameof(command.RoomTypeIds));
        if (command.AdjustMode is not { } mode || !Enum.IsDefined(mode))
            return (DayPriceMessages.AdjustChoiceInvalid, nameof(command.AdjustMode));
        if (command.OverwriteMode is not { } overwrite || !Enum.IsDefined(overwrite))
            return (DayPriceMessages.AdjustChoiceInvalid, nameof(command.OverwriteMode));
        if (mode != EDayPriceAdjustMode.Keep)
        {
            if (command.AdjustDirection is not { } direction || !Enum.IsDefined(direction))
                return (DayPriceMessages.AdjustChoiceInvalid, nameof(command.AdjustDirection));
            if (command.AdjustValue is not { } value)
                return (DayPriceMessages.CopyNoAdjustValue, nameof(command.AdjustValue));
            if (mode == EDayPriceAdjustMode.Percent && (value < 0m || value > DayPriceRules.MaxAdjustPercent || value != Math.Round(value, 2)))
                return (DayPriceMessages.AdjustPercentInvalid, nameof(command.AdjustValue));
            if (mode == EDayPriceAdjustMode.Amount && !DayPriceRules.IsValidPrice(value))
                return (DayPriceMessages.AdjustAmountInvalid, nameof(command.AdjustValue));
        }

        if (from.Date > to.Date)
            return (DayPriceMessages.DateRangeInvalid, nameof(command.SourceToDate));
        var days = DayPriceRules.InclusiveDays(from, to);
        if (days > DayPriceRules.MaxGridDays)
            return (DayPriceMessages.RangeTooLarge, nameof(command.SourceToDate));
        // [Guard] Chép giữa hai nhóm trên CÙNG khoảng ngày (R-04-01-30): ngày đích phải trùng ngày nguồn.
        if (target.Date != from.Date)
            return (DayPriceMessages.CopyDatesMustMatch, nameof(command.TargetFromDate));
        // [Guard] Cùng nhóm ⇒ chép đè lên chính nó.
        if (command.SourcePartnerGroupId == command.TargetPartnerGroupId)
            return (DayPriceMessages.CopySameTarget, nameof(command.TargetPartnerGroupId));

        return null;
    }

    /// <summary>
    /// Hàm làm gì: đọc nhóm, loại phòng, ô nguồn (không theo dõi — đọc TRỌN trước khi ghi, R-04-01-31) và ô đích, rồi dựng bảng + mã băm. Gọi sau <see cref="CheckCopyParameters"/>.
    /// Tham số: <paramref name="tracked"/> — ô đích được theo dõi để ghi. Trả về: bảng, hoặc (thông điệp, khoá trường) từ chối khi nhóm (R-04-01-30) hoặc một loại phòng được gửi (R-04-01-51) đã Ngừng sử dụng. Tác dụng phụ: chỉ đọc; khoá ngoại khách sạn khác ⇒ 403.
    /// </summary>
    private async Task<(DayPriceCopySheet? Sheet, (string Message, string? Field)? Refused)> BuildCopySheetAsync(CopyDayPriceCommand command, bool tracked, CancellationToken ct)
    {
        var sourceGroup = await RequirePartnerGroupAsync(command.SourcePartnerGroupId!.Value, ct);
        var targetGroup = await RequirePartnerGroupAsync(command.TargetPartnerGroupId!.Value, ct);
        // [Guard] Cả hai nhóm phải đang Sử dụng (R-04-01-30).
        if (!sourceGroup.Status || !targetGroup.Status)
            return (null, (DayPriceMessages.CopyGroupInactive, null));

        var roomTypeIds = command.RoomTypeIds.Distinct().ToList();
        var roomTypes = await RequireRoomTypesAsync(roomTypeIds, ct);
        // [Guard] Một loại phòng được gửi đã Ngừng sử dụng ⇒ không dựng bảng, không ghi (R-04-01-51).
        var stopped = StoppedRoomTypeMessage(roomTypes, DayPriceMessages.RoomTypeStoppedCopyFormat);
        if (stopped != null)
            return (null, (stopped, nameof(CopyDayPriceCommand.RoomTypeIds)));

        var sourceFrom = command.SourceFromDate!.Value.Date;
        var days = DayPriceRules.InclusiveDays(sourceFrom, command.SourceToDate!.Value);
        var targetFrom = command.TargetFromDate!.Value.Date;
        var targetTo = targetFrom.AddDays(days - 1);

        var source = await LoadCellsAsync(sourceGroup.Id, roomTypeIds, sourceFrom, command.SourceToDate.Value.Date, tracked: false, ct);
        var target = await LoadCellsAsync(targetGroup.Id, roomTypeIds, targetFrom, targetTo, tracked, ct);
        var cells = DayPriceCopyPlanner.Build(
            roomTypeIds, sourceFrom, days, targetFrom,
            command.AdjustMode!.Value, command.AdjustDirection ?? EDayPriceAdjustDirection.Add, command.AdjustValue ?? 0m, command.OverwriteMode!.Value,
            source, target);
        var digest = DayPriceCopyPlanner.Digest(sourceGroup.Id, targetGroup.Id, cells);

        return (new DayPriceCopySheet(cells, digest, source, target, roomTypes, sourceGroup, targetGroup, targetFrom, targetTo), null);
    }

    /// <summary>Hàm làm gì: một ô của bảng thành dòng trả giao diện, kèm mã / tên loại phòng.</summary>
    private static DayPriceCopyCellDTO ToDto(DayPriceCopyPlanCell cell, int no, IReadOnlyDictionary<int, RoomType> roomTypes)
    {
        var roomType = roomTypes[cell.RoomTypeId];
        return new DayPriceCopyCellDTO
        {
            No = no,
            RoomTypeId = cell.RoomTypeId,
            RoomTypeCode = roomType.Code,
            RoomTypeName = roomType.Name,
            SourceDate = DayPriceRules.IsoDate(cell.SourceDate),
            TargetDate = DayPriceRules.IsoDate(cell.TargetDate),
            SourcePrice = cell.SourcePrice,
            TargetPrice = cell.TargetPrice,
            NewPrice = cell.NewPrice,
            Status = cell.Status,
        };
    }
}
