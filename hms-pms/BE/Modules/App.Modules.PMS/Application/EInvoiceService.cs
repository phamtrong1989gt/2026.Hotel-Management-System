using System.Data;
using System.Globalization;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Category.Persistence;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ hoá đơn điện tử (MOD-09 · F-09-01, 02, 03; K37…K42 — module #34, A-144). Khung lệnh ghi theo mẫu ĐÃ REVIEW của <c>ComplaintService</c> (#41) / <c>FolioService</c> (#31):
/// <see cref="CommandRequestGuard"/> (DC-08) → kiểm đầu vào → giao dịch (TX-15: khoá <c>TimeSystem</c> chia sẻ → <c>Reservation</c> độc quyền → <c>Transaction</c> chia sẻ → <c>EInvoice</c> độc quyền → <c>Customer</c> chia sẻ) → nhật ký TRƯỚC lần lưu cuối → <c>CommandRequest(OK)</c>.
/// Phát hành gọi bộ chuyển đổi NGOÀI giao dịch (R-09-02-13); mỗi cuộc gọi MỘT <c>EInvoiceProviderLog</c> ở giao dịch riêng (R-09-02-33).
/// Partial: <c>.Read</c> (đọc) · <c>.Content</c> (dựng nội dung, người mua) · <c>.Draft</c> (K37 / K38 + thao tác con) · <c>.Sign</c> (K39, K41) · <c>.Issue</c> (K40, thử lại, đối soát) · <c>.Relation</c> (điều chỉnh / thay thế, K42).
/// </summary>
public partial class EInvoiceService : IEInvoiceService, IExportRowsEnricher<EInvoiceListItemDTO>
{
    private readonly ILogger _logger;
    private readonly IEInvoiceRepository _invoices;
    private readonly IEInvoiceRowLock _rowLock;
    private readonly IEInvoiceItemRepository _items;
    private readonly IEInvoiceItemSourceRepository _itemSources;
    private readonly IEInvoiceReservationRepository _invoiceBills;
    private readonly IEInvoiceTaxSummaryRepository _taxSummaries;
    private readonly IEInvoiceProviderLogRepository _providerLogs;
    private readonly IEInvoiceProviderRefRepository _providerRefs;
    private readonly IEInvoiceSettingRepository _settings;
    private readonly IEInvoiceProviderConfigRepository _configs;
    private readonly IEInvoiceProviderConfigValueRepository _configValues;
    private readonly ITransactionRepository _transactions;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomCustomerRepository _roomCustomers;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly ICustomerRepository _customers;
    private readonly IPartnerRepository _partners;
    private readonly IPartnerGroupRepository _partnerGroups;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;
    private readonly EInvoiceBillReader _bills;
    private readonly INationalityRepository _nationalities;
    private readonly IEInvoiceAdapterRegistry _adapters;
    private readonly IEInvoiceIssuedPublisher _issuedPublisher;
    private readonly IUserMappingService _userMapping;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly CommandRequestGuard _guard;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ; <see cref="CommandRequestGuard"/> dựng từ repository <c>CommandRequest</c> + bộ thực thi giao dịch của chính dịch vụ. Tham số: phụ thuộc DI. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log ứng dụng.</param>
    /// <param name="invoices">Hoá đơn.</param>
    /// <param name="rowLock">Khoá hàng TX-15 (cùng thể hiện <see cref="EInvoiceRepository"/>).</param>
    /// <param name="items">Dòng.</param>
    /// <param name="itemSources">Nguồn dòng gộp.</param>
    /// <param name="invoiceBills">Bill của hoá đơn.</param>
    /// <param name="taxSummaries">Tổng hợp thuế.</param>
    /// <param name="providerLogs">Nhật ký nhà cung cấp.</param>
    /// <param name="providerRefs">Mã tham chiếu nhà cung cấp.</param>
    /// <param name="settings">Thiết lập (#33).</param>
    /// <param name="configs">Cấu hình nhà cung cấp (#33).</param>
    /// <param name="configValues">Khoá riêng (#33).</param>
    /// <param name="transactions">Giao dịch (đọc lại lúc ký).</param>
    /// <param name="reservations">Đơn.</param>
    /// <param name="roomCustomers">Khách của phòng-đơn (VW-21).</param>
    /// <param name="reservationRooms">Phòng-đơn.</param>
    /// <param name="customers">Khách (VW-09 / VW-18).</param>
    /// <param name="partners">Đối tác (VW-09).</param>
    /// <param name="partnerGroups">Nhóm nguồn khách.</param>
    /// <param name="hotels">Khách sạn (người bán, CF-31).</param>
    /// <param name="commandRequests">Chống gửi trùng.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="timeSystem">VW-01.</param>
    /// <param name="bills">Bộ đọc bill.</param>
    /// <param name="adapters">Bộ chuyển đổi đã cài.</param>
    /// <param name="issuedPublisher">Điểm móc EV-12.</param>
    /// <param name="userMapping">Gắn người tạo (MinApplicationUserDTO — lõi, coreFirstHelpers).</param>
    /// <param name="logService">Nhật ký lõi.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="transaction">Bộ thực thi giao dịch.</param>
    public EInvoiceService(
        ILogger<EInvoiceService> logger,
        IEInvoiceRepository invoices,
        IEInvoiceRowLock rowLock,
        IEInvoiceItemRepository items,
        IEInvoiceItemSourceRepository itemSources,
        IEInvoiceReservationRepository invoiceBills,
        IEInvoiceTaxSummaryRepository taxSummaries,
        IEInvoiceProviderLogRepository providerLogs,
        IEInvoiceProviderRefRepository providerRefs,
        IEInvoiceSettingRepository settings,
        IEInvoiceProviderConfigRepository configs,
        IEInvoiceProviderConfigValueRepository configValues,
        ITransactionRepository transactions,
        IReservationRepository reservations,
        IReservationRoomCustomerRepository roomCustomers,
        IReservationRoomRepository reservationRooms,
        ICustomerRepository customers,
        IPartnerRepository partners,
        IPartnerGroupRepository partnerGroups,
        IHotelRepository hotels,
        ICommandRequestRepository commandRequests,
        IHotelContext hotelContext,
        ITimeSystemView timeSystem,
        EInvoiceBillReader bills,
        INationalityRepository nationalities,
        IEInvoiceAdapterRegistry adapters,
        IEInvoiceIssuedPublisher issuedPublisher,
        IUserMappingService userMapping,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction)
    {
        _logger = logger;
        _invoices = invoices;
        _rowLock = rowLock;
        _items = items;
        _itemSources = itemSources;
        _invoiceBills = invoiceBills;
        _taxSummaries = taxSummaries;
        _providerLogs = providerLogs;
        _providerRefs = providerRefs;
        _settings = settings;
        _configs = configs;
        _configValues = configValues;
        _transactions = transactions;
        _reservations = reservations;
        _roomCustomers = roomCustomers;
        _reservationRooms = reservationRooms;
        _customers = customers;
        _partners = partners;
        _partnerGroups = partnerGroups;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
        _bills = bills;
        _nationalities = nationalities;
        _adapters = adapters;
        _issuedPublisher = issuedPublisher;
        _userMapping = userMapping;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
    }

    /// <summary>
    /// Khung CHUNG của lệnh ghi (R-09-01-51, R-09-02-37, R-09-03-21): hình dạng <c>RequestId</c> → tra <c>CommandRequest</c> (OK ⇒ ERR-DUP; ERR-STATE ⇒ câu cũ) → kiểm đầu vào (TRƯỚC khoá) → thân lệnh
    /// (<paramref name="inTransaction"/> true ⇒ MỘT giao dịch ReadCommitted; false ⇒ thân tự mở các giao dịch — phát hành / huỷ có gọi nhà cung cấp). ERR-STATE lưu ở giao dịch riêng; ERR-BUSY / vướng Chặn / từ chối khác KHÔNG lưu.
    /// </summary>
    private async Task<APIResponse<EInvoiceWriteResultDTO>> ExecuteAsync(
        string? rawRequestId,
        Func<APIResponse<EInvoiceWriteResultDTO>?> validate,
        Func<string, TimeSpan, Task<APIResponse<EInvoiceWriteResultDTO>>> body,
        CancellationToken ct,
        bool inTransaction = true)
    {
        var requestId = CommandRequestGuard.Normalize(rawRequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<EInvoiceWriteResultDTO>(requestId);
            if (shape is not null)
                return shape;

            var replay = await _guard.ReplayAsync<EInvoiceWriteResultDTO>(requestId, EInvoiceRules.MsgStateChanged, null, ct);
            if (replay is not null)
                return replay;

            var invalid = validate();
            if (invalid is not null)
                return invalid;

            var timeout = await LockTimeoutAsync(ct);
            return inTransaction
                ? await _transaction.ExecuteInTransactionAsync(() => body(requestId, timeout), IsolationLevel.ReadCommitted, ct)
                : await body(requestId, timeout);
        }
        catch (EInvoiceAbortException ex) when (ex.IsState)
        {
            return await _guard.RejectStateAsync<EInvoiceWriteResultDTO>(requestId, ex.Code, ex.Message, ct);
        }
        catch (EInvoiceAbortException ex)
        {
            return Reject(ex.Code, ex.Message, ex.Field);
        }
        catch (EInvoiceLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Hoá đơn: chờ khoá TX-15 quá hạn");
            return Reject(EInvoiceRules.CodeErrBusy, EInvoiceRules.MsgErrBusy);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            // R-09-01-2, R-09-02-2, R-09-03-2: bản ghi tham chiếu khách sạn khác / không còn ⇒ từ chối, không ghi, không tiết lộ.
            return Reject(ex is HotelAccessDeniedException ? EInvoiceRules.CodeHotelMismatch : EInvoiceRules.CodeNotFound, EInvoiceRules.MsgNotFound);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            _logger.LogWarning(ex, "Hoá đơn: bị chọn làm nạn nhân deadlock");
            return Reject(EInvoiceRules.CodeErrBusy, EInvoiceRules.MsgErrBusy);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            try
            {
                var replay = await _guard.ReplayAsync<EInvoiceWriteResultDTO>(requestId, EInvoiceRules.MsgStateChanged, null, ct);
                if (replay is not null)
                    return replay;
                // UX_EInvoiceReservation_…_Locked (bill đã bị hoá đơn khác khoá — R-09-02-6) / UX_EInvoice_RelatedInvoiceId_Open (R-09-03-13) / UX_EInvoice_…_InvoiceNumber: bên thua cuộc đua ⇒ ERR-STATE.
                return await _guard.RejectStateAsync<EInvoiceWriteResultDTO>(requestId, EInvoiceRules.ReasonStateChanged, EInvoiceRules.MsgStateChanged, ct);
            }
            catch (Exception inner) { return _logger.LogErrorAndReturn<EInvoiceWriteResultDTO>(inner); }
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<EInvoiceWriteResultDTO>(ex); }
    }

    /// <summary>Phản hồi từ chối (KHÔNG lưu theo <c>RequestId</c>) kèm mã ở <c>Data.ResultCode</c> và vướng.</summary>
    private static APIResponse<EInvoiceWriteResultDTO> Reject(string code, string message, string? field = null, List<EInvoiceIssueDTO>? issues = null, int? groupCount = null)
    {
        var response = field is null
            ? APIResponseWith<EInvoiceWriteResultDTO>.WithMessage(false, message)
            : APIResponseWith<EInvoiceWriteResultDTO>.WithMessage(false, message, field);
        response.Data = new EInvoiceWriteResultDTO { ResultCode = code, Issues = issues ?? [], GroupCount = groupCount };
        return response;
    }

    /// <summary>Từ chối vì vướng Chặn — thông điệp = vướng Chặn đầu tiên, đủ danh sách ở <c>Issues</c> (tối đa 200 — R-09-01-5).</summary>
    private static APIResponse<EInvoiceWriteResultDTO> RejectIssues(List<EInvoiceIssueDTO> issues)
    {
        var first = issues.First(x => x.Level == EInvoiceIssueLevel.Block);
        return Reject(first.Code, first.Message, issues: issues.Take(EInvoiceRules.MaxIssueLines).ToList());
    }

    /// <summary>Thời hạn chờ khoá = CF-31 (<c>Hotel.GateRunTimeoutSeconds</c>) + 5 giây (R-09-02-36).</summary>
    private async Task<TimeSpan> LockTimeoutAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        return TimeSpan.FromSeconds((hotel?.GateRunTimeoutSeconds ?? HotelDefaults.GateRunTimeoutSeconds) + 5);
    }

    /// <summary>
    /// Mở đầu thân TX-15 theo ĐÚNG thứ tự khoá (R-09-02-6, R-09-02-36): <c>TimeSystem</c> chia sẻ (đọc ngày dưới khoá; chưa có ⇒ dừng) → đơn độc quyền tăng dần → giao dịch chia sẻ tăng dần → hoá đơn độc quyền → khách chia sẻ.
    /// Trả về: ngày hệ thống. Tác dụng phụ: giữ khoá tới hết giao dịch.
    /// </summary>
    private async Task<DateTime> BeginTx15Async(IEnumerable<int> reservationIds, IEnumerable<int> transactionIds, IEnumerable<int> invoiceIds, int? customerId, TimeSpan timeout, CancellationToken ct)
    {
        var date = await _rowLock.LockSystemDateAsync(timeout, ct) ?? throw new EInvoiceAbortException("NO_SYSTEM_DATE", EInvoiceRules.MsgNoSystemDate);
        await _rowLock.LockReservationsAsync(reservationIds.Distinct().ToList(), timeout, ct);
        await _rowLock.LockTransactionsSharedAsync(transactionIds.Distinct().ToList(), timeout, ct);
        await _rowLock.LockInvoicesAsync(invoiceIds.Distinct().ToList(), timeout, ct);
        if (customerId is { } cid)
            await _rowLock.LockCustomerSharedAsync(cid, timeout, ct);
        return date.Date;
    }

    /// <summary>Nạp hoá đơn THEO DÕI và đọc lại giá trị đã commit (khách sạn khác ⇒ 403; không còn ⇒ NOT_FOUND).</summary>
    private async Task<EInvoice> LoadTrackedAsync(int id, CancellationToken ct)
    {
        await _invoices.RequireSameHotelAsync(id, ct);
        var invoice = await _invoices.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct)
            ?? throw new EInvoiceAbortException(EInvoiceRules.CodeNotFound, EInvoiceRules.MsgNotFound);
        await _invoices.ReloadEntityAsync(invoice, ct);
        return invoice;
    }

    /// <summary>Thiết lập của khách sạn (chưa có dòng ⇒ mặc định — R-09-01-9).</summary>
    private async Task<EInvoiceSettingValues> SettingsAsync(CancellationToken ct)
    {
        var row = await _settings.FirstOrDefaultAsync(x => true, cancellationToken: ct);
        return row is null ? EInvoiceSettingValues.Defaults : EInvoiceSettingValues.From(row);
    }

    /// <summary>Cấu hình nhà cung cấp ĐANG HIỆU LỰC của khách sạn (CF-02) — quy tắc hiệu lực dùng chung của #33.</summary>
    private async Task<EInvoiceProviderConfig?> ActiveConfigAsync(CancellationToken ct)
    {
        var now = AppClock.Now;
        var rows = await _configs.GetAllAsync(x => x.IsActive, ct);
        return rows.Where(x => EInvoiceProviderRules.IsEffective(x.IsActive, x.EffectiveFrom, x.EffectiveTo, now))
            .OrderByDescending(x => x.EffectiveFrom).ThenByDescending(x => x.Id).FirstOrDefault();
    }

    /// <summary>
    /// Bộ chuyển đổi của một cấu hình (R-09-02-14, DEV CHỐT 2): chưa có cấu hình ⇒ PROVIDER_NOT_CONFIGURED; chưa cài bộ chuyển đổi ⇒ PROVIDER_ADAPTER_MISSING (fail-closed); bộ giả lập trên cấu hình nhãn Thật ⇒ từ chối.
    /// </summary>
    private (IEInvoiceAdapter? Adapter, EInvoiceIssueDTO? Problem) ResolveAdapter(EInvoiceProviderConfig? config)
    {
        if (config is null)
            return (null, Issue(EInvoiceRules.CodeProviderNotConfigured, EInvoiceRules.MsgProviderNotConfigured, EInvoiceIssueLevel.Block));
        var adapter = _adapters.Find(config.ProviderCode);
        if (adapter is null)
            return (null, Issue(EInvoiceRules.CodeAdapterMissing, EInvoiceRules.MsgAdapterMissing(config.ProviderCode), EInvoiceIssueLevel.Block));
        if (adapter.Capabilities.TestEnvironmentOnly && config.EnvironmentLabel == EInvoiceEnvironment.That)
            return (null, Issue(EInvoiceRules.CodeSimulatorOnRealEnvironment, EInvoiceRules.MsgSimulatorRealEnvironment, EInvoiceIssueLevel.Block));
        return (adapter, null);
    }

    /// <summary>Ngữ cảnh bộ chuyển đổi: cấu hình + khoá riêng ĐÃ GIẢI MÃ ở máy chủ (A-100) — không ghi đâu cả.</summary>
    private async Task<EInvoiceAdapterContext> AdapterContextAsync(EInvoiceProviderConfig config, CancellationToken ct)
    {
        var values = await _configValues.GetAllAsync(x => x.ProviderConfigId == config.Id, ct);
        return new EInvoiceAdapterContext(config.Id, config.ProviderCode, config.TemplateNo, config.SeriesSymbol, config.ApiEndpoint, config.ApiUsername, config.ApiSecret, config.EnvironmentLabel,
            values.GroupBy(x => x.KeyName).ToDictionary(x => x.Key, x => x.First().Value));
    }

    /// <summary>Ghi nhật ký lõi (một dòng hành động + các dòng trường) — TRƯỚC lần lưu cuối (R68; A-67).</summary>
    private async Task WriteLogAsync(int invoiceId, string action, IEnumerable<string> fieldLines)
    {
        var id = invoiceId.ToString(CultureInfo.InvariantCulture);
        var lines = new List<LogLine> { new(EInvoiceRules.LogObject, id, action) };
        lines.AddRange(fieldLines.Select(x => new LogLine(EInvoiceRules.LogObject, id, x)));
        await _logService.AddLogsAsync(lines);
    }

    /// <summary>Lưu + ghi <c>CommandRequest(OK)</c> CÙNG giao dịch; ResultJson chỉ mã hoá đơn + trạng thái (không người mua).</summary>
    private async Task<APIResponse<EInvoiceWriteResultDTO>> SaveOkAsync(string requestId, IReadOnlyList<EInvoice> invoices, CancellationToken ct, List<EInvoiceIssueDTO>? warnings = null, string? phase2Message = null)
    {
        await _invoices.SaveChangesAsync(ct);
        var first = invoices[0];
        var result = new EInvoiceWriteResultDTO
        {
            ResultCode = CommandRequestGuard.CodeOk, InvoiceIds = invoices.Select(x => x.Id).ToList(), Status = first.Status, Stamp = Stamp(first), Phase2Message = phase2Message,
        };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        result.Issues = warnings ?? [];
        return APIResponseWith<EInvoiceWriteResultDTO>.StatusOk(result);
    }

    /// <summary>Đóng dấu sửa.</summary>
    private void Touch(EInvoice invoice)
    {
        invoice.UpdatedDate = AppClock.Now;
        invoice.UpdatedUser = _currentUser.UserId;
    }

    /// <summary>Dấu cập nhật của hoá đơn (so ExpectedStamp).</summary>
    private static DateTime Stamp(EInvoice invoice) => invoice.UpdatedDate ?? invoice.CreatedDate;

    /// <summary>Dựng một vướng không gắn bill.</summary>
    private static EInvoiceIssueDTO Issue(string code, string message, EInvoiceIssueLevel level) => new() { Code = code, Message = message, Level = level };

    /// <summary>Kiểm lý do 5…500 (R-09-02-26, R-09-03-3).</summary>
    private static APIResponse<EInvoiceWriteResultDTO>? ValidateReason(string? reason)
    {
        var text = reason?.Trim() ?? string.Empty;
        return text.Length < EInvoiceRules.ReasonMin || text.Length > EInvoiceRules.ReasonMax
            ? Reject(EInvoiceRules.CodeReasonRequired, EInvoiceRules.MsgReasonRequired, "Reason")
            : null;
    }
}
