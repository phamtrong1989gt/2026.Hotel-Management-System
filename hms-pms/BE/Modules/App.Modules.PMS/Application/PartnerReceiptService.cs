using System.Data;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ THU CÔNG NỢ ĐỐI TÁC (<see cref="Domain.PartnerReceipt"/>; MOD-08 · F-08-11, module #32) — THEO KHÁCH SẠN (H1, A-83 / A-84). Chia tệp: <c>.Read</c> (đọc) · <c>.Write</c> (K20 / K21) · tệp này (khung TX-19 + tiện ích).
/// Khung TX-19 cùng cách làm ĐÃ REVIEW của <c>FolioService.Execute</c> / <c>ShiftCashMovementService</c>: dùng lại <see cref="CommandRequestGuard"/>, <see cref="FolioAttempt{TResult}"/>, <see cref="FolioRules"/> (mã chung MOD-08).
/// Dịch vụ KHÔNG tiêm <c>IPmsDbContext</c> / <c>ITransactionRepository</c> (A-84 mục 5; DEV CHỐT 4): Receivable chỉ qua <see cref="IFolioReceivableView"/>.
/// </summary>
public partial class PartnerReceiptService : IPartnerReceiptService
{
    private readonly ILogger _logger;
    private readonly IPartnerReceiptRepository _receipts;
    private readonly IPartnerReceiptAllocationRepository _allocations;
    private readonly IPartnerReceiptRowLock _rowLock;
    private readonly IFolioReceivableView _receivables;
    private readonly IPartnerRepository _partners;
    private readonly IServiceRepository _services;
    private readonly IServiceTypeRepository _serviceTypes;
    private readonly ITimeSystemView _timeSystem;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly IUserMappingService _userMapping;
    private readonly IExportService _export;
    private readonly CommandRequestGuard _guard;
    private readonly PartnerDebtReader _debts;

    /// <summary>Khởi tạo dịch vụ; <see cref="CommandRequestGuard"/> và <see cref="PartnerDebtReader"/> dựng từ các repository của request (lớp dùng chung, không đăng ký DI).</summary>
    /// <param name="logger">Nhật ký kỹ thuật.</param>
    /// <param name="receipts">Repository phiếu (cài cả khoá TX-19).</param>
    /// <param name="allocations">Repository dòng phân bổ.</param>
    /// <param name="rowLock">Khoá TimeSystem / Partner (TX-19).</param>
    /// <param name="receivables">Điểm nối Receivable của Folio.</param>
    /// <param name="partners">Repository đối tác (chỉ đọc).</param>
    /// <param name="services">Repository dịch vụ (chỉ đọc).</param>
    /// <param name="serviceTypes">Repository loại dịch vụ (chỉ đọc).</param>
    /// <param name="timeSystem">VW-01 ngày hệ thống.</param>
    /// <param name="commandRequests">Repository chống gửi trùng.</param>
    /// <param name="hotels">Repository khách sạn (CF-31).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="logService">Nhật ký của lõi.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="transaction">Bộ thực thi giao dịch.</param>
    /// <param name="userMapping">Dịch vụ ánh xạ người dùng.</param>
    /// <param name="export">Xuất Excel của lõi (<c>Export/PartnerReceipt/…/export.json</c>).</param>
    public PartnerReceiptService(
        ILogger<PartnerReceiptService> logger,
        IPartnerReceiptRepository receipts,
        IPartnerReceiptAllocationRepository allocations,
        IPartnerReceiptRowLock rowLock,
        IFolioReceivableView receivables,
        IPartnerRepository partners,
        IServiceRepository services,
        IServiceTypeRepository serviceTypes,
        ITimeSystemView timeSystem,
        ICommandRequestRepository commandRequests,
        IHotelRepository hotels,
        IHotelContext hotelContext,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction,
        IUserMappingService userMapping,
        IExportService export)
    {
        _logger = logger;
        _receipts = receipts;
        _allocations = allocations;
        _rowLock = rowLock;
        _receivables = receivables;
        _partners = partners;
        _services = services;
        _serviceTypes = serviceTypes;
        _timeSystem = timeSystem;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _userMapping = userMapping;
        _export = export;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
        _debts = new PartnerDebtReader(receivables, receipts, allocations);
    }

    /// <summary>
    /// Khung CHUNG của hai lệnh ghi TX-19 (R-08-11-29…34): kiểm hình dạng <c>RequestId</c> → tra <c>CommandRequest</c> (đã OK / ERR-STATE ⇒ trả kết quả cũ) → kiểm đầu vào (TRƯỚC khoá)
    /// → giao dịch <c>ReadCommitted</c> chạy <paramref name="body"/> (các khoá nằm TRONG body). ERR-STATE lưu ở giao dịch RIÊNG; ERR-BUSY, khách sạn khác và mọi từ chối khác KHÔNG lưu.
    /// </summary>
    private async Task<APIResponse<TResult>> ExecuteAsync<TResult>(string? rawRequestId, Func<APIResponse<TResult>?> validate, Func<string, TimeSpan, Task<FolioAttempt<TResult>>> body, CancellationToken ct)
        where TResult : class, ICommandRequestResult, new()
    {
        var requestId = CommandRequestGuard.Normalize(rawRequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<TResult>(requestId);
            if (shape is not null)
                return shape;

            var replay = await _guard.ReplayAsync<TResult>(requestId, FolioRules.MsgStateFallback, null, ct);
            if (replay is not null)
                return replay;

            var invalid = validate();
            if (invalid is not null)
                return invalid;

            var timeout = await LockTimeoutAsync(ct);
            var attempt = await _transaction.ExecuteInTransactionAsync(() => body(requestId, timeout), IsolationLevel.ReadCommitted, ct);
            if (attempt.Response is not null)
                return attempt.Response;

            return await _guard.RejectStateAsync<TResult>(requestId, attempt.ReasonCode, attempt.StateMessage, ct);
        }
        catch (FolioLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Thu công nợ đối tác: chờ khoá TX-19 quá hạn");
            return Reject<TResult>(FolioRules.CodeErrBusy, PartnerReceiptRules.MsgErrSystemBusy);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            // R-08-11-3: đối tác / phiếu / dịch vụ thuộc khách sạn khác (vi phạm đã ghi vào ngữ cảnh ⇒ bộ lọc toàn cục trả 403) hoặc không còn ⇒ từ chối, không ghi gì, không tiết lộ.
            return Reject<TResult>(ex is HotelAccessDeniedException ? PartnerReceiptRules.CodeHotelMismatch : PartnerReceiptRules.CodeNotFound, FolioRules.MsgNotFound);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            try
            {
                // Gửi song song cùng RequestId (khoá chính CommandRequest) hoặc hai lệnh đảo cùng phiếu (UX_PartnerReceipt_ReversesReceiptId — chốt cuối R-08-11-2) ⇒ kết quả của bên thắng / ERR-STATE.
                var replay = await _guard.ReplayAsync<TResult>(requestId, FolioRules.MsgStateFallback, null, ct);
                return replay ?? await _guard.RejectStateAsync<TResult>(requestId, PartnerReceiptRules.ReasonStateChanged, FolioRules.MsgStateFallback, ct);
            }
            catch (Exception inner) { return _logger.LogErrorAndReturn<TResult>(inner); }
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TResult>(ex); }
    }

    /// <summary>Từ chối KHÔNG lưu theo <c>RequestId</c>: <c>Success = false</c> + <c>Data.ResultCode</c> = mã.</summary>
    private static APIResponse<TResult> Reject<TResult>(string code, string message) where TResult : class, ICommandRequestResult, new()
    {
        var response = APIResponseWith<TResult>.WithMessage(false, message);
        response.Data = new TResult { ResultCode = code };
        return response;
    }

    /// <summary>Từ chối theo ô (thông điệp dưới ô nhập) kèm mã — không lưu theo <c>RequestId</c>.</summary>
    private static APIResponse<TResult> RejectField<TResult>(string field, string message, string? code = null) where TResult : class, ICommandRequestResult, new()
    {
        var response = APIResponseWith<TResult>.WithMessage(false, message, field);
        if (code is not null)
            response.Data = new TResult { ResultCode = code };
        return response;
    }

    /// <summary>Bọc một phản hồi đã quyết (không lưu ERR-STATE).</summary>
    private static FolioAttempt<TResult> Done<TResult>(APIResponse<TResult> response) where TResult : class, ICommandRequestResult, new()
        => FolioAttempt<TResult>.Done(response);

    /// <summary>Thời hạn chờ khoá = CF-31 (<c>Hotel.GateRunTimeoutSeconds</c>) + 5 giây (R-08-11-34).</summary>
    private async Task<TimeSpan> LockTimeoutAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        return TimeSpan.FromSeconds((hotel?.GateRunTimeoutSeconds ?? HotelDefaults.GateRunTimeoutSeconds) + FolioRules.LockGraceSeconds);
    }

    /// <summary>Ngày hệ thống hiện tại (VW-01); null khi khách sạn chưa có dòng <c>TimeSystem</c>.</summary>
    private async Task<DateTime?> SystemDateAsync(CancellationToken ct) => (await _timeSystem.GetAsync(ct))?.Date.Date;

    /// <summary>Nhật ký của lõi (A-67, R-08-11-49 / 50): MỘT dòng thao tác mỗi phiếu, <c>ObjectType</c> = chức năng, <c>ObjectId</c> = phiếu; không dữ liệu cá nhân của đối tác (R-08-11-51).</summary>
    private Task WriteLogAsync(int receiptId, string action)
    {
        var id = receiptId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return _logService.AddLogsAsync([new LogLine(PartnerReceiptRules.LogObject, id, action)]);
    }

    /// <summary>Đổi một dòng phần còn nợ sang DTO.</summary>
    private static PartnerReceivableLineDTO ToLineDto(PartnerDebtLine x) => new()
    {
        TransactionId = x.TransactionId, ReservationId = x.ReservationId, BookingReference = x.BookingReference, DateSystem = x.DateSystem, AgeDays = x.AgeDays,
        Amount = x.Amount, ReversedAmount = x.ReversedAmount, AllocatedAmount = x.AllocatedAmount, Outstanding = x.Outstanding,
    };
}
