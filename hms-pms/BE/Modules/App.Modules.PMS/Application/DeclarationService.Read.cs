using Microsoft.Extensions.Logging;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Truy vấn chỉ đọc của <see cref="DeclarationService"/>: lưới M1 / M4 / M7 / M12, chip, thẻ đếm, chi tiết, lịch sử, ba thẻ dữ liệu cá nhân (F-07-01, 02, 03, 04, 06). Chỉ xem CHI TIẾT ghi nhật ký (A-237); số giấy tờ ở lưới đã che (R-03-03-20).</summary>
public partial class DeclarationService
{
    /// <summary>Trạng thái của tập nhắc quá hạn (R-07-04-3).</summary>
    private static readonly EStayDeclarationStatus[] _undeclared = [EStayDeclarationStatus.Incomplete, EStayDeclarationStatus.Ready, EStayDeclarationStatus.Exported, EStayDeclarationStatus.Error];

    /// <inheritdoc />
    /// <remarks>[Rule] R-07-01-36…42: khách sạn đang mở, trừ hết hiệu lực (trừ khi bật công tắc) và có yêu cầu xoá; mặc định dòng thiếu khách trước rồi giờ đến tăng; 50 / tối đa 100.</remarks>
    public async Task<APIResponse<List<DeclarationItemDTO>>> SearchPagedAsync(DeclarationSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            var nationalities = await NationalitiesAsync(ct);
            var (filter, error, field) = BuildFilter(command, nationalities, withStatus: true);
            if (filter is null) return APIResponseWith<List<DeclarationItemDTO>>.WithMessage(false, error!, field);
            if (command.ExportableOnly == true) filter = ExportAllFilter(filter);
            filter = filter with { NewestFirst = true };
            if (command.OverdueOnly != true) return await PageAsync(command, filter, nationalities, ct);

            var overdue = OverdueScope(filter);
            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, DeclarationRules.DefaultPageSize, DeclarationRules.MaxPageSize);
            if (overdue.Statuses is { Count: 0 }) return APIResponse<List<DeclarationItemDTO>>.CreatePaged([], 0, pageSize, pageIndex);   // trạng thái đang lọc không thuộc tập quá hạn
            var now = await ActualNowAsync(ct);   // R-07-04-16 (ĐỔI 2026-12-23): hạn so với GIỜ NGHIỆP VỤ của ngày hệ thống (ĐỔI 2026-12-23)
            var (rows, total) = await _declarations.SearchByDeadlineAsync(overdue, await DeadlineQueryAsync(now, ct), 0, pageIndex, pageSize, ct);
            var items = await ToItemsAsync(rows.Select(x => x.Row).ToList(), nationalities, await SettingsAsync(ct), now, ct);
            return APIResponse<List<DeclarationItemDTO>>.CreatePaged(MaskNumbers(items), total, pageSize, pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<DeclarationItemDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Hàng chip theo MỌI bộ lọc TRỪ trạng thái (StatusCountBuilder của lõi, đủ năm giá trị theo thứ tự 0…4).</remarks>
    public async Task<APIResponse<List<StatusCountDTO<EStayDeclarationStatus>>>> CountAsync(DeclarationSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            var nationalities = await NationalitiesAsync(ct);
            var (filter, error, field) = BuildFilter(command, nationalities, withStatus: false);
            if (filter is null) return APIResponseWith<List<StatusCountDTO<EStayDeclarationStatus>>>.WithMessage(false, error!, field);
            if (command.ExportableOnly == true) filter = ExportAllFilter(filter);   // số Sẵn sàng = đúng số «Xuất tất cả» sẽ chọn
            var counts = command.OverdueOnly == true
                ? await _declarations.CountByStatusOverdueAsync(OverdueScope(filter), await DeadlineQueryAsync(await ActualNowAsync(ct), ct), ct)
                : await _declarations.CountByStatusAsync(filter, ct);
            return APIResponseWith<List<StatusCountDTO<EStayDeclarationStatus>>>.StatusOk(StatusCountBuilder.BuildAllValues(counts));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<StatusCountDTO<EStayDeclarationStatus>>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-07-04-15: thẻ toàn khách sạn, không theo bộ lọc, tính lại mỗi lần gọi — đếm TẠI CSDL theo hai danh sách quốc tịch (A-130 mục 5), không nạp hồ sơ, không đọc ngày sinh; R-07-04-18: phòng còn thiếu hồ sơ lấy cùng định nghĩa với kiểm Đóng ngày NA-31 (<see cref="DeclarationMissingRecords"/>).</remarks>
    public async Task<APIResponse<DeclarationOverdueCountsDTO>> GetOverdueCountsAsync(CancellationToken ct = default)
    {
        try
        {
            var clock = AppClock.Now;
            var date = (await _timeSystem.GetAsync(ct))?.Date ?? clock.Date;   // chưa có ngày hệ thống ⇒ giờ đồng hồ
            var now = ReservationActualTimeRules.ActualNow(clock, date);        // R-07-04-16 (ĐỔI 2026-12-23): hạn so với giờ nghiệp vụ của ngày hệ thống
            var counts = await _declarations.CountOverdueAsync(UndeclaredFilter, await DeadlineQueryAsync(now, ct), ct);
            var missing = await DeclarationMissingRecords.CountAsync(_declarations, clock, date, ct);
            return APIResponseWith<DeclarationOverdueCountsDTO>.StatusOk(new DeclarationOverdueCountsDTO
            {
                OverdueVietnam = counts.OverdueVietnam,
                OverdueForeign = counts.OverdueForeign,
                OverdueNoGuest = counts.OverdueNoGuest,
                Undetermined = counts.Undetermined,
                RoomsWithoutRecord = missing.RoomCount,
                EarliestMissingCheckIn = missing.EarliestArrival,
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DeclarationOverdueCountsDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<DeclarationFilterDefaultsDTO>> GetFilterDefaultsAsync(CancellationToken ct = default)
    {
        try
        {
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
            var settings = await SettingsAsync(ct);
            var day = await _timeSystem.GetAsync(ct);
            return APIResponseWith<DeclarationFilterDefaultsDTO>.StatusOk(new DeclarationFilterDefaultsDTO
            {
                SystemDate = day?.Date,
                NoIdAgeThreshold = settings.NoIdAgeThreshold,
                ExportFileRetentionHours = settings.ExportFileRetentionHours,
                HotelName = hotel?.Name,
                HotelAddress = hotel?.Address,
                HotelTaxCode = hotel?.TaxCode,
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DeclarationFilterDefaultsDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Hồ sơ không còn, có <c>ErasureRequestedAt</c> hoặc thuộc khách sạn khác (lọc theo điều kiện ⇒ không thấy) ⇒ «Dữ liệu không tồn tại» (R-07-01-36, ngoại lệ NOT_FOUND).</remarks>
    public async Task<APIResponse<DeclarationDetailDTO>> GetByIdAsync(int id, CancellationToken ct = default)
    {
        try
        {
            var row = await _declarations.FirstOrDefaultAsync(x => x.Id == id && x.ErasureRequestedAt == null, cancellationToken: ct);
            if (row is null) return APIResponseWith<DeclarationDetailDTO>.WithMessage(false, DeclarationRules.MsgNotFound);

            var now = await ActualNowAsync(ct);   // R-07-04-16
            var nationalities = await NationalitiesAsync(ct);
            var settings = await SettingsAsync(ct);
            var item = (await ToItemsAsync([row], nationalities, settings, now, ct))[0];
            var batch = row.LastExportId is { } exportId ? await _exports.FirstOrDefaultAsync(x => x.Id == exportId, cancellationToken: ct) : null;

            var dto = new DeclarationDetailDTO();
            foreach (var property in typeof(DeclarationItemDTO).GetProperties()) property.SetValue(dto, property.GetValue(item));
            dto.DeclaredBy = row.DeclaredBy;
            dto.DeclaredContentVersion = row.DeclaredContentVersion;
            dto.DeadlineBasisAt = row.DeadlineBasisAt;
            dto.CheckinRevertedAt = row.CheckinRevertedAt;
            dto.PersonalDataClearedAt = row.PersonalDataClearedAt;
            dto.CreatedDate = row.CreatedDate;
            dto.CreatedUser = row.CreatedUser;
            dto.UpdatedDate = row.UpdatedDate;
            dto.UpdatedUser = row.UpdatedUser;
            dto.LastExport = batch is null ? null : ToBatchDto(batch, AppClock.Now);   // [giờ-thật] CanDownload so với FileExpiresAt (hạn file = đồng hồ, R-07-02-22) — KHÔNG dùng giờ nghiệp vụ `now` của hồ sơ (ngày hệ thống trễ ⇒ nút Tải hiện mà bấm báo hết hạn)
            var names = await UserNamesAsync(new[] { row.DeclaredBy ?? 0, row.CreatedUser, row.UpdatedUser ?? 0, batch?.CreatedUser ?? 0 }, ct);
            dto.DeclaredByName = row.DeclaredBy is { } declarer ? names.GetValueOrDefault(declarer) : null;
            dto.CreatedUserName = names.GetValueOrDefault(row.CreatedUser);
            dto.UpdatedUserName = row.UpdatedUser is { } updater ? names.GetValueOrDefault(updater) : null;
            if (dto.LastExport is not null) dto.LastExport.CreatedUserName = names.GetValueOrDefault(dto.LastExport.CreatedUser);
            await LogViewAsync(row.Id);
            return APIResponseWith<DeclarationDetailDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DeclarationDetailDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Hồ sơ cha phải thấy được (cùng khách sạn, không có yêu cầu xoá); mới nhất trước (R-07-01-43).</remarks>
    public async Task<APIResponse<List<DeclarationHistoryDTO>>> SearchHistoryAsync(DeclarationHistorySearchCommand command, CancellationToken ct = default)
    {
        try
        {
            var parentId = command.StayDeclarationId;
            if (!await _declarations.AnyAsync(x => x.Id == parentId && x.ErasureRequestedAt == null, ct))
                return APIResponseWith<List<DeclarationHistoryDTO>>.WithMessage(false, DeclarationRules.MsgNotFound);

            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, DeclarationRules.DefaultPageSize, DeclarationRules.MaxPageSize);
            var page = await _history.SearchPagedAsync(pageIndex, pageSize, x => x.StayDeclarationId == parentId,
                q => q.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id), cancellationToken: ct);
            var names = await UserNamesAsync((page.Data ?? []).Select(x => x.CreatedUser), ct);
            var items = (page.Data ?? []).Select(x => new DeclarationHistoryDTO
            {
                Id = x.Id, FromStatus = x.FromStatus, ToStatus = x.ToStatus, Trigger = x.Trigger, TriggerName = StayDeclarationTriggers.DisplayName(x.Trigger),
                ExportId = x.ExportId, Detail = x.Detail, CreatedDate = x.CreatedDate, CreatedUser = x.CreatedUser, CreatedUserName = names.GetValueOrDefault(x.CreatedUser),
            }).ToList();
            return APIResponse<List<DeclarationHistoryDTO>>.CreatePaged(items, page.Total, pageSize, pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<DeclarationHistoryDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-07-02-3: Sẵn sàng / Đã xuất, đủ dữ liệu, còn hiệu lực, chưa dọn, không yêu cầu xoá, không Cần huỷ khai báo; giờ đến tăng dần rồi Id.</remarks>
    public async Task<APIResponse<List<DeclarationItemDTO>>> SearchExportableAsync(DeclarationSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            var nationalities = await NationalitiesAsync(ct);
            var (filter, error, field) = BuildFilter(command, nationalities, withStatus: false);
            if (filter is null) return APIResponseWith<List<DeclarationItemDTO>>.WithMessage(false, error!, field);
            return await PageAsync(command, ExportableFilter(filter), nationalities, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<DeclarationItemDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>[Rule] R-07-03-6: Đã xuất / Lỗi / Đã khai báo; trạng thái trống ⇒ «Chờ xử lý» (Đã xuất + Lỗi); trừ yêu cầu xoá (luôn).</remarks>
    public async Task<APIResponse<List<DeclarationItemDTO>>> SearchProcessingAsync(DeclarationSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            var nationalities = await NationalitiesAsync(ct);
            var (filter, error, field) = BuildFilter(command, nationalities, withStatus: false);
            if (filter is null) return APIResponseWith<List<DeclarationItemDTO>>.WithMessage(false, error!, field);
            EStayDeclarationStatus[] allowed = [EStayDeclarationStatus.Exported, EStayDeclarationStatus.Error, EStayDeclarationStatus.Declared];
            var statuses = command.Status.Count == 0 ? [EStayDeclarationStatus.Exported, EStayDeclarationStatus.Error] : command.Status.Where(allowed.Contains).Distinct().ToList();
            if (statuses.Count == 0) return APIResponse<List<DeclarationItemDTO>>.CreatePaged([], 0, DeclarationRules.DefaultPageSize, 1);
            return await PageAsync(command, filter with { Statuses = statuses }, nationalities, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<DeclarationItemDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-07-04-3, 9…14: tập chưa khai báo (trừ hết hiệu lực / đã dọn), tình trạng hạn mặc định Quá hạn; hạn tăng dần, chưa xác định ở cuối. Hạn, lọc tình trạng, sắp và phân trang TẠI CSDL theo hai danh sách
    /// quốc tịch (A-130 mục 5 — thay decisions #14); chỉ trang đang xem lên máy chủ; chỉ đọc (R-07-04-1).
    /// </remarks>
    public async Task<APIResponse<List<DeclarationItemDTO>>> SearchOverdueAsync(DeclarationOverdueSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            var keyword = command.Keyword?.Trim();
            if (keyword is { Length: > DeclarationRules.KeywordMaxLength })
                return APIResponseWith<List<DeclarationItemDTO>>.WithMessage(false, "Ô tìm tối đa 100 ký tự", nameof(command.Keyword));
            if (command.ArrivalDateFrom is { } from && command.ArrivalDateTo is { } to && from.Date > to.Date)
                return APIResponseWith<List<DeclarationItemDTO>>.WithMessage(false, DeclarationRules.MsgRangeInverted, nameof(command.ArrivalDateFrom));

            var nationalities = await NationalitiesAsync(ct);
            var filter = ApplyGuestKind(UndeclaredFilter with
            {
                ArrivalFrom = command.ArrivalDateFrom?.Date,
                ArrivalToExclusive = command.ArrivalDateTo?.Date.AddDays(1),
                Keyword = string.IsNullOrEmpty(keyword) ? null : keyword,
            }, command.GuestKind, nationalities);
            var now = await ActualNowAsync(ct);   // R-07-04-16
            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, DeclarationRules.DefaultPageSize, DeclarationRules.MaxPageSize);
            var (rows, total) = await _declarations.SearchByDeadlineAsync(filter, DeclarationRules.DeadlineQuery(await SettingsAsync(ct), nationalities.Values, now),
                command.DeadlineState ?? 0, pageIndex, pageSize, ct);
            var items = await ToItemsAsync(rows.Select(x => x.Row).ToList(), nationalities, await SettingsAsync(ct), now, ct);
            return APIResponse<List<DeclarationItemDTO>>.CreatePaged(MaskNumbers(items), total, pageSize, pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<DeclarationItemDTO>>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-07-06-27…30: View 0 Đã dọn (mới dọn trước) · 1 Chờ dọn khi hết thời hạn lưu (Đã khai báo + yêu cầu xoá, chưa dọn) · 2 Hết thời hạn lưu (chưa dọn, ngày đến cách ngày hệ thống ≥ số năm lưu).
    /// KHÔNG trả họ tên / số giấy tờ. Khách sạn chưa có ngày hệ thống ⇒ thẻ 2 rỗng.
    /// </remarks>
    public async Task<APIResponse<List<DeclarationPersonalDataItemDTO>>> SearchPersonalDataAsync(DeclarationPersonalDataSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, DeclarationRules.DefaultPageSize, DeclarationRules.MaxPageSize);
            var settings = await SettingsAsync(ct);
            var systemDate = (await _timeSystem.GetAsync(ct))?.Date.Date;
            var years = settings.RecordRetentionYears;
            APIResponse<List<StayDeclaration>> page;
            switch (command.View ?? 0)
            {
                case 1:
                    page = await _declarations.SearchPagedAsync(pageIndex, pageSize,
                        x => x.Status == EStayDeclarationStatus.Declared && x.ErasureRequestedAt != null && !x.IsPersonalDataCleared,
                        q => q.OrderBy(x => x.ArrivedAt).ThenBy(x => x.Id), cancellationToken: ct);
                    break;
                case 2:
                    if (systemDate is null) return APIResponse<List<DeclarationPersonalDataItemDTO>>.CreatePaged([], 0, pageSize, pageIndex);
                    var limit = systemDate.Value.AddYears(-years).AddDays(1);   // ngày đến + năm ≤ ngày hệ thống ⟺ ArrivedAt < ngày hệ thống − năm + 1 ngày
                    page = await _declarations.SearchPagedAsync(pageIndex, pageSize,
                        x => !x.IsPersonalDataCleared && x.ArrivedAt != null && x.ArrivedAt < limit,
                        q => q.OrderBy(x => x.ArrivedAt).ThenBy(x => x.Id), cancellationToken: ct);
                    break;
                default:
                    var customerId = command.CustomerId;
                    var from = command.DateFrom?.Date;
                    var to = command.DateTo?.Date.AddDays(1);
                    page = await _declarations.SearchPagedAsync(pageIndex, pageSize,
                        x => x.IsPersonalDataCleared && (customerId == null || x.CustomerId == customerId)
                             && (from == null || x.PersonalDataClearedAt >= from) && (to == null || x.PersonalDataClearedAt < to),
                        q => q.OrderByDescending(x => x.PersonalDataClearedAt).ThenByDescending(x => x.Id), cancellationToken: ct);
                    break;
            }

            var rows = page.Data ?? [];
            var reservationIds = rows.Select(x => x.ReservationId).Distinct().ToList();
            var bookings = reservationIds.Count == 0 ? [] : (await _reservations.SearchAsync(predicate: x => reservationIds.Contains(x.Id), select: x => new Reservation { Id = x.Id, BookingReference = x.BookingReference }, cancellationToken: ct))
                .ToDictionary(x => x.Id, x => x.BookingReference);
            var items = rows.Select(x =>
            {
                DateOnly? due = x.ArrivedAt is { } arrived ? DateOnly.FromDateTime(arrived).AddYears(years) : null;
                return new DeclarationPersonalDataItemDTO
                {
                    Id = x.Id, CustomerId = x.CustomerId, ReservationRoomId = x.ReservationRoomId, BookingReference = bookings.GetValueOrDefault(x.ReservationId), Status = x.Status,
                    ArrivedAt = x.ArrivedAt, PersonalDataClearedAt = x.PersonalDataClearedAt, ErasureRequestedAt = x.ErasureRequestedAt, RetentionDueDate = due,
                    YearsStored = systemDate is { } sys && x.ArrivedAt is { } a ? DeclarationRules.AgeOn(a.Date, sys) : null,
                };
            }).ToList();
            return APIResponse<List<DeclarationPersonalDataItemDTO>>.CreatePaged(items, page.Total, pageSize, pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<DeclarationPersonalDataItemDTO>>(ex); }
    }

    /// <summary>Che số giấy tờ của dòng lưới (R-03-03-20, A-237) — chỉ bản trả về màn; file xuất / in đọc đường riêng nên giữ đủ.</summary>
    private static List<DeclarationItemDTO> MaskNumbers(List<DeclarationItemDTO> items)
    {
        foreach (var item in items)
            item.IdentificationCard = IdentityNumberMask.Apply(item.IdentificationCard);
        return items;
    }

    /// <summary>Nhật ký «xem hồ sơ» (A-237): chỉ mã hồ sơ; ghi lỗi thì lệnh xem vẫn chạy.</summary>
    private async Task LogViewAsync(int id)
    {
        try
        {
            await _logService.AddLogAsync("Declaration", id, $"ViewDeclaration: xem hồ sơ khai báo #{id}");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Không ghi được nhật ký xem hồ sơ khai báo {DeclarationId}", id);
        }
    }

    /// <summary>Hàm làm gì: điều kiện của lưới xuất (R-07-02-3). Tham số: điều kiện của người dùng. Trả về: điều kiện thêm tập nền. Tác dụng phụ: không.</summary>
    /// <param name="filter">Điều kiện người dùng.</param>
    /// <returns>Điều kiện lưới xuất.</returns>
    private static StayDeclarationFilter ExportableFilter(StayDeclarationFilter filter) => filter with
    {
        Statuses = [EStayDeclarationStatus.Ready, EStayDeclarationStatus.Exported],
        RequireComplete = true,
        IncludeObsolete = false,
        ExcludeCleared = true,
        ExcludeCheckinReverted = true,
        OnlyCheckinReverted = false,
    };

    /// <summary>
    /// Hàm làm gì: đúng tập «Xuất tất cả theo bộ lọc» (decisions #23): mọi bộ lọc của lưới + CHỈ Sẵn sàng, đủ dữ liệu, còn hiệu lực, chưa dọn, không Cần huỷ.
    /// Giữ công tắc «Cần huỷ khai báo» của người dùng (bật ⇒ tập rỗng, đúng với lưới). Tham số: điều kiện lưới. Trả về: điều kiện. Tác dụng phụ: không.
    /// </summary>
    /// <param name="filter">Điều kiện lưới.</param>
    /// <returns>Điều kiện xuất tất cả.</returns>
    private static StayDeclarationFilter ExportAllFilter(StayDeclarationFilter filter) => filter with
    {
        Statuses = [EStayDeclarationStatus.Ready],
        RequireComplete = true,
        IncludeObsolete = false,
        ExcludeCleared = true,
        ExcludeCheckinReverted = true,
        SortBy = null,
    };

    /// <summary>
    /// Hàm làm gì: thu điều kiện lưới về tập quá hạn (R-07-04-3): chỉ trạng thái chưa khai báo (giao với trạng thái đang lọc — có thể rỗng), còn hiệu lực,
    /// chưa dọn, không Cần huỷ khai báo. Tham số: điều kiện lưới. Trả về: điều kiện (trạng thái rỗng ⇒ người gọi trả tập rỗng). Tác dụng phụ: không.
    /// </summary>
    /// <param name="filter">Điều kiện lưới.</param>
    /// <returns>Điều kiện tập quá hạn.</returns>
    private static StayDeclarationFilter OverdueScope(StayDeclarationFilter filter) => filter with
    {
        Statuses = filter.Statuses is { Count: > 0 } chosen ? chosen.Where(_undeclared.Contains).ToList() : _undeclared,
        IncludeObsolete = false,
        ExcludeCleared = true,
        ExcludeCheckinReverted = true,
    };

    /// <summary>Hàm làm gì: một trang hồ sơ đã lọc → dòng lưới. Tham số: lệnh (trang); điều kiện; quốc tịch; token huỷ. Trả về: phản hồi phân trang. Tác dụng phụ: đọc CSDL.</summary>
    /// <param name="command">Lệnh tìm.</param>
    /// <param name="filter">Điều kiện.</param>
    /// <param name="nationalities">Quốc tịch.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang dòng.</returns>
    private async Task<APIResponse<List<DeclarationItemDTO>>> PageAsync(BaseSearchPagedCommand command, StayDeclarationFilter filter, IReadOnlyDictionary<int, PTCore.Modules.Category.Domain.Nationality> nationalities, CancellationToken ct)
    {
        var pageIndex = Math.Max(command.PageIndex, 1);
        var pageSize = ListStandard.ClampPageSize(command.PageSize, DeclarationRules.DefaultPageSize, DeclarationRules.MaxPageSize);
        var (rows, total) = await _declarations.SearchFilteredAsync(filter, pageIndex, pageSize, ct);
        var items = await ToItemsAsync(rows, nationalities, await SettingsAsync(ct), await ActualNowAsync(ct), ct);   // R-07-04-16
        return APIResponse<List<DeclarationItemDTO>>.CreatePaged(MaskNumbers(items), total, pageSize, pageIndex);
    }

    /// <summary>Tập nhắc quá hạn (R-07-04-3): chưa khai báo, còn hiệu lực, chưa dọn, không Cần huỷ khai báo (R-07-01-32).</summary>
    private static StayDeclarationFilter UndeclaredFilter => new() { Statuses = _undeclared, ExcludeCleared = true, ExcludeCheckinReverted = true };

    /// <summary>Hàm làm gì: tham số hạn tính tại CSDL (cấu hình + hai danh sách quốc tịch + giờ). Tham số: giờ; token huỷ. Trả về: tham số. Tác dụng phụ: hai lần đọc (cấu hình, quốc tịch).</summary>
    /// <param name="now">Giờ hiện tại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tham số hạn.</returns>
    private async Task<DeclarationDeadlineQuery> DeadlineQueryAsync(DateTime now, CancellationToken ct)
        => DeclarationRules.DeadlineQuery(await SettingsAsync(ct), (await NationalitiesAsync(ct)).Values, now);

    /// <summary>
    /// Hàm làm gì: «bây giờ» để SO với hạn khai báo và với mốc Check-in (R-07-04-9, 16, 18, 21, 23, ĐỔI 2026-12-23 theo dev chốt mặc định): hạn tính từ <c>DeadlineBasisAt</c> = <c>ActualCheckInTime ?? CheckInTime</c> là MỐC THEO NGÀY HỆ THỐNG,
    /// nên «bây giờ» cũng theo ngày hệ thống — đi qua <see cref="ReservationActualTimeRules.ActualNow"/> (bọc <see cref="ReservationActualTimeRules.BusinessNow"/>, cùng hệ quy chiếu với mốc lưu; lessons #34): đồng hồ bằng ngày hệ thống ⇒ giờ đồng hồ;
    /// đồng hồ đã QUA ngày hệ thống (chưa Đóng ngày) ⇒ cuối ngày hệ thống; đồng hồ chưa TỚI ngày hệ thống (đóng ngày sớm) ⇒ giờ đồng hồ (mốc thực tế khi đó là giờ đồng hồ thật). Chưa có ngày hệ thống ⇒ giờ đồng hồ.
    /// CHỈ cho chỗ so với mốc ngày hệ thống; chỗ so với trường giờ thật (CreatedDate, hạn giữ file, lô xuất) vẫn <c>AppClock.Now</c>. Tham số: token huỷ. Trả về: giờ nghiệp vụ. Tác dụng phụ: một lần đọc ngày hệ thống (VW-01).
    /// </summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Giờ nghiệp vụ hiện tại.</returns>
    private async Task<DateTime> ActualNowAsync(CancellationToken ct)
        => await _timeSystem.GetAsync(ct) is { } day ? ReservationActualTimeRules.ActualNow(AppClock.Now, day.Date) : AppClock.Now;
}
