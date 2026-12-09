using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Category.Persistence;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IDeclarationSettingService"/> (F-07-05). Mọi đọc / ghi đi qua repository CÓ PHẠM VI khách sạn (H1); chức năng KHÔNG đổi hồ sơ khai báo và KHÔNG phát sự kiện (R-07-05-1).
/// Lệnh Lưu: chống gửi trùng qua lớp dùng chung <see cref="CommandRequestGuard"/> (R-07-05-20); hàng cấu hình + nhật ký + <c>CommandRequest</c> trong MỘT giao dịch (R-07-05-21).
/// </summary>
public class DeclarationSettingService : IDeclarationSettingService
{
    private const string MsgNotFound = "Dữ liệu không tồn tại";
    private const string MsgConflict = "Cấu hình vừa được người khác lưu, vui lòng tải lại rồi lưu lại.";

    private readonly ILogger _logger;
    private readonly IStayDeclarationSettingRepository _repository;
    private readonly IStayDeclarationRepository _declarations;
    private readonly IHotelRepository _hotels;
    private readonly INationalityRepository _nationalities;
    private readonly IHotelContext _hotelContext;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly CommandRequestGuard _guard;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ. Tham số: repository cấu hình / hồ sơ / khách sạn / quốc tịch (lõi) / <c>CommandRequest</c>, ngữ cảnh khách sạn, nhật ký, người dùng, giao dịch. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log.</param>
    /// <param name="repository">Cấu hình khai báo (theo khách sạn).</param>
    /// <param name="declarations">Hồ sơ khai báo (chỉ đọc).</param>
    /// <param name="hotels">Khách sạn (chỉ đọc).</param>
    /// <param name="nationalities">Quốc tịch của lõi (chỉ đọc).</param>
    /// <param name="requests">Khoá chống gửi trùng.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    /// <param name="logService">Nhật ký.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    public DeclarationSettingService(
        ILogger<DeclarationSettingService> logger,
        IStayDeclarationSettingRepository repository,
        IStayDeclarationRepository declarations,
        IHotelRepository hotels,
        INationalityRepository nationalities,
        ICommandRequestRepository requests,
        IHotelContext hotelContext,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction)
    {
        _logger = logger;
        _repository = repository;
        _declarations = declarations;
        _hotels = hotels;
        _nationalities = nationalities;
        _hotelContext = hotelContext;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _guard = new CommandRequestGuard(requests, transaction, logger);
    }

    /// <inheritdoc />
    public async Task<APIResponse<DeclarationSettingDTO>> GetSettingAsync(CancellationToken ct = default)
    {
        try
        {
            var hotel = await LoadHotelAsync(ct);
            if (hotel is null)
                return APIResponseWith<DeclarationSettingDTO>.WithMessage(false, MsgNotFound);

            var row = await _repository.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);
            return APIResponseWith<DeclarationSettingDTO>.StatusOk(ToDto(row, hotel));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DeclarationSettingDTO>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<DeclarationSettingGuestKindCountsDTO>> GetGuestKindCountsAsync(CancellationToken ct = default)
    {
        try
        {
            var counts = await _declarations.CountCurrentGuestsByNationalityAsync(ct);
            var ids = counts.Where(x => x.NationalityId.HasValue).Select(x => x.NationalityId!.Value).ToList();
            // Tra theo Id, KỂ CẢ quốc tịch đã ngừng dùng (R-07-05-16) — không lọc theo Status.
            var found = ids.Count == 0 ? [] : await _nationalities.GetAllAsync(x => ids.Contains(x.Id), ct);
            var (vietnam, foreign, unknown) = DeclarationSettingRules.ClassifyGuests(counts, found.ToDictionary(x => x.Id, x => x.IsMainCurrency));
            var domestic = (await _nationalities.GetAllAsync(x => x.IsMainCurrency, ct)).OrderBy(x => x.Id).FirstOrDefault();

            return APIResponseWith<DeclarationSettingGuestKindCountsDTO>.StatusOk(new DeclarationSettingGuestKindCountsDTO
            {
                VietnamCount = vietnam,
                ForeignCount = foreign,
                UnknownCount = unknown,
                DomesticNationalityCode = domestic?.Code,
                DomesticNationalityName = domestic?.Name,
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DeclarationSettingGuestKindCountsDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Thứ tự: hình dạng <c>RequestId</c> → tra <c>RequestId</c> → khách sạn còn → miền giá trị / cặp giờ / mã bộ chuyển đổi → giao dịch. Từ chối KHÔNG lưu theo <c>RequestId</c> (gửi lại sau khi sửa vẫn chạy).
    /// Chưa có hàng ⇒ tạo (kể cả khi bằng mặc định — R-07-05-3); có hàng ⇒ cập nhật và đóng <c>UpdatedDate</c> / <c>UpdatedUser</c> ở MỖI lần Lưu (R-07-05-18), nhật ký chỉ cho tham số đổi.
    /// Hàng đọc TRONG giao dịch; hai lệnh đồng thời (vỡ chỉ mục duy nhất / deadlock) ⇒ tra lại <c>RequestId</c>, không có thì báo người dùng tải lại.
    /// </remarks>
    public async Task<APIResponse<DeclarationSettingSaveResultDTO>> Edit(EditDeclarationSettingCommand model, CancellationToken ct = default)
    {
        var requestId = CommandRequestGuard.Normalize(model.RequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<DeclarationSettingSaveResultDTO>(requestId);
            if (shape is not null)
                return shape;

            var replay = await _guard.ReplayAsync<DeclarationSettingSaveResultDTO>(requestId, MsgConflict, rebuild: null, ct);
            if (replay is not null)
                return replay;

            var hotel = await LoadHotelAsync(ct);
            if (hotel is null)
                return APIResponseWith<DeclarationSettingSaveResultDTO>.WithMessage(false, MsgNotFound);

            var invalid = DeclarationSettingRules.Validate(model, out var values);
            if (invalid is not null)
                return APIResponseWith<DeclarationSettingSaveResultDTO>.WithMessage(false, invalid.Message, invalid.Field);

            var result = await _transaction.ExecuteInTransactionAsync(async () =>
            {
                var saved = await SaveRowAsync(values, hotel, ct);
                await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(saved), ct);
                return saved;
            }, cancellationToken: ct);

            return APIResponseWith<DeclarationSettingSaveResultDTO>.StatusOk(result);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ((ex is DbUpdateException unique && unique.IsUniqueViolation()) || SqlConcurrencyErrors.IsDeadlock(ex)))   // helper lõi thay ConcurrentWriteConflict tự viết (A-145)
        {
            _logger.LogInformation("Xung đột khi lưu cấu hình khai báo lưu trú — huỷ giao dịch, tra lại RequestId {RequestId}", requestId);
            return await _guard.ReplayAsync<DeclarationSettingSaveResultDTO>(requestId, MsgConflict, rebuild: null, ct)
                ?? APIResponseWith<DeclarationSettingSaveResultDTO>.WithMessage(false, MsgConflict);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DeclarationSettingSaveResultDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: tạo hoặc cập nhật hàng cấu hình của khách sạn và ghi nhật ký — chạy TRONG giao dịch của <see cref="Edit"/>. Tham số: <paramref name="values"/> — bảy giá trị hợp lệ; <paramref name="hotel"/> — khách sạn của vai trò; <paramref name="ct"/> — token huỷ.
    /// Trả về: kết quả Thành công. Tác dụng phụ: thêm / sửa MỘT hàng <c>StayDeclarationSetting</c> + các dòng <c>adm.Log</c>.
    /// </summary>
    /// <param name="values">Bảy giá trị hợp lệ.</param>
    /// <param name="hotel">Khách sạn của vai trò.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả Thành công.</returns>
    private async Task<DeclarationSettingSaveResultDTO> SaveRowAsync(DeclarationSettingValues values, Hotel hotel, CancellationToken ct)
    {
        var row = await _repository.FirstOrDefaultAsync(x => x.Id > 0, asNoTracking: false, cancellationToken: ct);
        List<string> lines;
        if (row is null)
        {
            // HotelId do repository có phạm vi đóng dấu (A-83). Id chỉ có sau lần lưu đầu — nhật ký ghi sau, cùng giao dịch.
            row = new StayDeclarationSetting { CreatedDate = AppClock.Now, CreatedUser = _currentUser.UserId };
            values.ApplyTo(row);
            await _repository.AddAsync(row, ct);
            await _repository.SaveChangesAsync(ct);
            lines = DeclarationSettingChangeLog.Created(values);
        }
        else
        {
            lines = DeclarationSettingChangeLog.Changed(DeclarationSettingValues.From(row), values);
            values.ApplyTo(row);
            row.UpdatedDate = AppClock.Now;
            row.UpdatedUser = _currentUser.UserId;
            _repository.Update(row);
        }

        foreach (var line in lines)
            await _logService.AddLogAsync(row.Id, line);
        await _repository.SaveChangesAsync(ct);

        return new DeclarationSettingSaveResultDTO { Item = ToDto(row, hotel), ResultCode = CommandRequestGuard.CodeOk };
    }

    /// <summary>Hàm làm gì: khách sạn của vai trò (R-07-05-2). Tham số: <paramref name="ct"/> — token huỷ. Trả về: khách sạn hoặc <c>null</c> khi không còn. Tác dụng phụ: một lần đọc; đơn vị chưa gán khách sạn ⇒ ném (fail-closed).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách sạn hoặc null.</returns>
    private async Task<Hotel?> LoadHotelAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
    }

    /// <summary>Hàm làm gì: dựng DTO từ hàng đã lưu, hoặc từ mặc định khi chưa có hàng (R-07-05-3). Tham số: <paramref name="row"/> — hàng (null = chưa có); <paramref name="hotel"/> — khách sạn của vai trò (Id + tên). Trả về: DTO. Tác dụng phụ: không.</summary>
    /// <param name="row">Hàng cấu hình hoặc null.</param>
    /// <param name="hotel">Khách sạn của vai trò.</param>
    /// <returns>DTO cấu hình.</returns>
    private static DeclarationSettingDTO ToDto(StayDeclarationSetting? row, Hotel hotel)
    {
        var values = row is null ? DeclarationSettingDefaults.Values : DeclarationSettingValues.From(row);
        var dto = new DeclarationSettingDTO
        {
            HotelId = hotel.Id,
            HotelName = hotel.Name,
            IsDefault = row is null,
            UpdatedDate = row?.UpdatedDate,
            UpdatedUser = row?.UpdatedUser,
            FormatOptions = DeclarationSettingFormats.Options(),
        };
        Fill(dto, values);
        Fill(dto.Defaults, DeclarationSettingDefaults.Values);
        return dto;
    }

    /// <summary>Hàm làm gì: chép bảy giá trị sang dạng hiển thị (giờ «HH:mm»). Tham số: <paramref name="target"/> — đích; <paramref name="values"/> — nguồn. Trả về: không. Tác dụng phụ: sửa <paramref name="target"/>.</summary>
    /// <param name="target">DTO đích.</param>
    /// <param name="values">Bộ giá trị.</param>
    private static void Fill(DeclarationSettingValuesDTO target, DeclarationSettingValues values)
    {
        target.DomesticCutoffTime = ShiftDefinitionRules.FormatTime(values.DomesticCutoffTime);
        target.DomesticNextDayDeadlineTime = ShiftDefinitionRules.FormatTime(values.DomesticNextDayDeadlineTime);
        target.ForeignDeadlineHours = values.ForeignDeadlineHours;
        target.ExportFileRetentionHours = values.ExportFileRetentionHours;
        target.RecordRetentionYears = values.RecordRetentionYears;
        target.NoIdAgeThreshold = values.NoIdAgeThreshold;
        target.FormatCode = values.FormatCode;
    }
}
