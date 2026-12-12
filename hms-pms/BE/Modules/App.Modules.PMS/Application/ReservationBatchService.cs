using System.Data;
using System.Text.Json;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Category.Persistence;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Khung lô của MOD-06 ĐỢT 4 (A-137 — F-06-11, F-06-12, F-06-13). THEO KHÁCH SẠN (H1): mọi đọc qua repository có phạm vi; <c>BatchOperationItem</c> chỉ đọc sau khi đã nạp lô có phạm vi.
/// Mỗi dòng = MỘT giao dịch ReadCommitted: «nhận» lô (TryClaim không chờ — khuôn #20, A-129 mục 6) → đọc lại dòng dưới khoá → GỌI lệnh đơn lẻ (giao dịch lồng nhập vào giao dịch của dòng)
/// → ghi kết quả dòng CÙNG giao dịch. Lệnh đơn lẻ từ chối ⇒ ném để LÙI cả giao dịch dòng (kể cả dòng <c>CommandRequest</c> ERR-STATE của lệnh con) rồi ghi Lỗi ở giao dịch riêng.
/// Đóng lô + nhật ký lô + EV-26 MỘT lần (dưới khoá lô, chỉ khi lô còn Đang chạy). Lô của #20 / #30 KHÔNG bị đụng: mọi truy vấn lọc theo tiền tố <see cref="ReservationBatchRules.TypePrefix"/>.
/// </summary>
public partial class ReservationBatchService : IReservationBatchService
{
    private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

    private readonly ILogger _logger;
    private readonly IReservationService _single;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IRoomRepository _rooms;
    private readonly IFloorRepository _floors;
    private readonly IRoomConnectionRepository _connections;
    private readonly IRoomTypeRepository _roomTypes;
    private readonly IBatchOperationRepository _batches;
    private readonly IBatchOperationItemRepository _items;
    private readonly IReservationBatchClaim _claim;
    private readonly IReservationBatchItemCounts _counts;
    private readonly IReservationRowLock _rowLock;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;
    private readonly ICustomerCommands _customerCommands;
    private readonly INationalityRepository _nationalities;
    private readonly IReservationGuestImportFileStore _files;
    private readonly ReservationGuestImportReader _reader;
    private readonly IEventPublisher _events;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly CommandRequestGuard _guard;
    private readonly IMemoryCache _cache;
    private readonly IFolioBalanceView _folioBalance;   // decisions #106 mục 2: cờ tiền giờ / phụ phí của dòng Check-out (VW-06, chỉ đọc)
    private readonly IFolioCheckoutGate _folioGate;   // Xem trước Check-out: số dư Folio khác khi trả phòng cuối (chỉ đọc)
    private readonly ICustomerDirectory? _customers;   // dev 2026-12-03 (review vệ tinh A — G7): họ tên khách đã gán ở bảng kết quả lô nhập (VW-09, chỉ đọc); null ⇒ chỉ mã

    /// <summary>Hàm làm gì: khởi tạo dịch vụ lô. Tham số: phụ thuộc DI (lệnh đơn lẻ, repository có phạm vi, nhận lô, VW-01, CMD-04, kho tệp tạm, bộ đọc xlsx của lõi, sự kiện, nhật ký, giao dịch, bộ nhớ đệm bảng xem trước nhập khách, VW-06 cờ tiền giờ / phụ phí).</summary>
    public ReservationBatchService(
        ILogger<ReservationBatchService> logger,
        IReservationService single,
        IReservationRepository reservations,
        IReservationRoomRepository reservationRooms,
        IRoomRepository rooms,
        IFloorRepository floors,
        IRoomConnectionRepository connections,
        IRoomTypeRepository roomTypes,
        IBatchOperationRepository batches,
        IBatchOperationItemRepository items,
        IReservationBatchClaim claim,
        IReservationBatchItemCounts counts,
        IReservationRowLock rowLock,
        IHotelRepository hotels,
        IHotelContext hotelContext,
        ITimeSystemView timeSystem,
        ICustomerCommands customerCommands,
        INationalityRepository nationalities,
        IReservationGuestImportFileStore files,
        IExcelImportService excel,
        IEventPublisher events,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction,
        ICommandRequestRepository commandRequests,
        IMemoryCache cache,
        IFolioBalanceView folioBalance,
        IFolioCheckoutGate folioGate,
        ICustomerDirectory? customers = null)
    {
        _logger = logger;
        _single = single;
        _reservations = reservations;
        _reservationRooms = reservationRooms;
        _rooms = rooms;
        _floors = floors;
        _connections = connections;
        _roomTypes = roomTypes;
        _batches = batches;
        _items = items;
        _claim = claim;
        _counts = counts;
        _rowLock = rowLock;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
        _customerCommands = customerCommands;
        _nationalities = nationalities;
        _files = files;
        _reader = new ReservationGuestImportReader(excel);
        _events = events;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
        _cache = cache;
        _folioBalance = folioBalance;
        _folioGate = folioGate;
        _customers = customers;
    }

    /// <summary>Kết quả gọi MỘT lệnh đơn lẻ cho một dòng.</summary>
    private sealed record RowCall(bool Ok, string? Code = null, string? Message = null, long? TargetId = null, int? CustomerId = null, bool Skip = false);

    /// <summary>Lệnh đơn lẻ từ chối ⇒ ném để lùi giao dịch của dòng.</summary>
    private sealed class RowRefusedException(RowCall call) : Exception(call.Message)
    {
        public RowCall Call { get; } = call;
    }

    /// <summary>Kết cục chạy một dòng.</summary>
    private enum RowOutcome
    {
        Done,
        Elsewhere,
        DayStop,
    }

    // ───────────────────────── dùng chung ─────────────────────────

    private async Task<Hotel?> CurrentHotelAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
    }

    /// <summary>Đơn của khách sạn đang mở (repository có phạm vi — khách sạn khác ⇒ null, IDOR R-06-11-2).</summary>
    private Task<Reservation?> FindReservationAsync(int reservationId, CancellationToken ct)
        => _reservations.FirstOrDefaultAsync(x => x.Id == reservationId, asNoTracking: true, cancellationToken: ct);

    private static bool Open(Reservation reservation) => reservation.Status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin;

    private static APIResponse<T> Refuse<T>(string code, string message, string? field = null) where T : class, ICommandRequestResult, new()
    {
        var response = APIResponseWith<T>.WithMessage(false, message, field);
        response.Data = new T { ResultCode = code };
        return response;
    }

    private static ReservationBatchParams ReadParams(BatchOperation batch)
        => string.IsNullOrWhiteSpace(batch.ParamsJson) ? new ReservationBatchParams() : JsonSerializer.Deserialize<ReservationBatchParams>(batch.ParamsJson, _json) ?? new ReservationBatchParams();

    private static string WriteParams(ReservationBatchParams parameters) => JsonSerializer.Serialize(parameters, _json);

    /// <summary>Nạp lô MOD-06 theo Id trong khách sạn đang mở (lô của #20 / #30 hoặc khách sạn khác ⇒ null).</summary>
    private async Task<BatchOperation?> FindBatchAsync(int batchId, CancellationToken ct)
    {
        var batch = await _batches.FirstOrDefaultAsync(x => x.Id == batchId, asNoTracking: false, cancellationToken: ct);
        return batch is not null && batch.ReservationId is not null && ReservationBatchRules.ParseType(batch.OperationType) is not null ? batch : null;
    }

    /// <summary>Mọi lô con của CÙNG lần nhập (mã gốc / «gốc#k»); lô khác ⇒ chính nó.</summary>
    private async Task<List<BatchOperation>> SiblingsAsync(BatchOperation batch, CancellationToken ct)
    {
        if (ReservationBatchRules.ParseType(batch.OperationType) != EReservationBatchOperation.ImportGuests || batch.RequestId is null)
            return [batch];
        var root = batch.RequestId.Split('#')[0];
        var all = await _batches.GetByRootRequestIdAsync(root, tracking: true, ct);
        return all.Where(x => x.OperationType == batch.OperationType && x.ReservationId == batch.ReservationId).OrderBy(x => x.Id).ToList();
    }

    /// <summary>
    /// Ghi kết quả KHÔNG thành công của MỘT dòng ở giao dịch riêng (sau khi giao dịch của dòng đã lùi): «nhận» lô, đọc lại dòng; dòng đã có kết quả (lần chạy khác) ⇒ giữ nguyên.
    /// <c>ERR-DAY</c> KHÔNG ghi ở đây — lô dừng, bước đóng lô gắn mã cho mọi dòng chưa chạy (R-06-11-29).
    /// </summary>
    private async Task<RowOutcome> RecordAsync(BatchOperation batch, BatchOperationItem item, RowCall call, Dictionary<(int, int), string> messages, CancellationToken ct)
    {
        if (call.Message is { Length: > 0 } message)
            messages[(item.BatchId, item.ItemNo)] = message;
        if (call.Code == ReservationRules.CodeErrDay)
            return RowOutcome.DayStop;
        return await _transaction.ExecuteInTransactionAsync(async () =>
        {
            if (!await _claim.TryClaimBatchAsync(batch.Id, ct))
                return RowOutcome.Elsewhere;
            await _items.ReloadEntityAsync(item, ct);
            if (!ReservationBatchRules.IsPending(item))
                return RowOutcome.Done;
            item.Result = call.Skip ? EBatchItemResult.Skipped : EBatchItemResult.Error;
            item.ResultCode = ReservationBatchRules.Code(call.Code ?? ReservationBatchRules.CodeRowError);
            if (call.TargetId is { } target)
                item.TargetId = target;
            if (call.CustomerId is { } customer)
                item.CustomerId = customer;
            _items.Update(item);
            await _items.SaveChangesAsync(ct);
            return RowOutcome.Done;
        }, IsolationLevel.ReadCommitted, ct);
    }

    /// <summary>
    /// Đóng lô MỘT lần (A-129 mục 6): giao dịch «nhận» lô, đọc lại lô + dòng; lô không còn Đang chạy (đã đóng ở lần chạy khác) hoặc còn dòng chưa chạy (mà không dừng do ngày) ⇒ không làm gì.
    /// Dừng do ngày ⇒ mọi dòng chưa chạy mang <c>ERR-DAY</c> (Chưa xử lý). Trạng thái cuối theo R-06-11-28; MỘT dòng nhật ký lô (R-06-11-35); EV-26 SAU CÙNG (R-06-11-34).
    /// Trả về: <c>false</c> khi lô đang bị lần chạy khác giữ.
    /// </summary>
    private async Task<bool> CloseBatchAsync(BatchOperation batch, List<BatchOperationItem> items, bool dayStopped, string bookingReference, CancellationToken ct)
        => await _transaction.ExecuteInTransactionAsync(async () =>
        {
            if (!await _claim.TryClaimBatchAsync(batch.Id, ct))
                return false;
            await _batches.ReloadEntityAsync(batch, ct);
            foreach (var item in items)
                await _items.ReloadEntityAsync(item, ct);
            if (batch.Status != EBatchStatus.Running || (!dayStopped && items.Any(ReservationBatchRules.IsPending)))
                return true;

            if (dayStopped)
            {
                foreach (var item in items.Where(ReservationBatchRules.IsPending))
                {
                    item.ResultCode = ReservationRules.CodeErrDay;
                    _items.Update(item);
                }
            }
            var now = AppClock.Now;
            batch.Status = ReservationBatchRules.FinalStatus(items, dayStopped);
            batch.UpdatedDate = now;
            batch.UpdatedUser = _currentUser.UserId;
            var reason = ReadParams(batch).Reason;
            await _logService.AddLogAsync("Reservation", batch.ReservationId ?? 0, ReservationBatchRules.LogLine("kết thúc " + batch.Status.ToDisplayName(), batch.OperationType, bookingReference, items, reason));
            _batches.Update(batch);
            await _batches.SaveChangesAsync(ct);
            await _events.PublishAsync(new ReservationBatchFinishedEvent(batch.HotelId, batch.Id, batch.OperationType, batch.ReservationId ?? 0, batch.Status,
                items.Count(x => x.Result == EBatchItemResult.Processed), items.Count(x => x.Result == EBatchItemResult.Skipped),
                items.Count(x => x.Result == EBatchItemResult.Error), items.Count(x => x.Result == EBatchItemResult.NotProcessed), now), ct);
            return true;
        }, IsolationLevel.ReadCommitted, ct);

    /// <summary>Dựng bảng kết quả (gộp các lô) + mã phòng hiện tại của phòng-đơn; thông điệp của lần chạy này gắn theo (lô, dòng).</summary>
    private async Task<ReservationBatchResultDTO> BuildResultAsync(List<BatchOperation> batches, List<BatchOperationItem> items, Dictionary<(int, int), string>? messages, bool elsewhere, CancellationToken ct)
    {
        var first = batches[0];
        var type = ReservationBatchRules.ParseType(first.OperationType) ?? EReservationBatchOperation.CheckIn;
        var targetIds = items.Where(x => x.TargetId > 0).Select(x => (int)x.TargetId).Distinct().ToList();
        var rrs = targetIds.Count == 0 ? [] : (await _reservationRooms.GetAllAsync(x => targetIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var roomIds = rrs.Values.Where(x => x.RoomId is not null).Select(x => x.RoomId!.Value).Distinct().ToList();
        var codes = roomIds.Count == 0 ? [] : (await _rooms.GetAllAsync(x => roomIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);
        var status = batches.Any(x => x.Status == EBatchStatus.StoppedByDayError) ? EBatchStatus.StoppedByDayError
            : batches.Any(x => x.Status == EBatchStatus.Running) ? EBatchStatus.Running
            : batches.Any(x => x.Status == EBatchStatus.CompletedWithErrors) ? EBatchStatus.CompletedWithErrors : batches[^1].Status;
        var held = items.Count(x => x.Result == EBatchItemResult.Skipped && x.ResultCode == ReservationBatchRules.CodeHold);
        var names = type == EReservationBatchOperation.ImportGuests ? await CustomerNamesAsync(first.HotelId, items, ct) : [];
        return new ReservationBatchResultDTO
        {
            BatchIds = batches.Select(x => x.Id).ToList(),
            OperationType = type,
            ReservationId = first.ReservationId ?? 0,
            Status = status,
            ExpectedDate = first.ExpectedDate,
            CurrentSystemDate = status is EBatchStatus.StoppedByDayError or EBatchStatus.Running ? (await _timeSystem.GetAsync(ct))?.Date : null,
            Processed = items.Count(x => x.Result == EBatchItemResult.Processed),
            Skipped = items.Count(x => x.Result == EBatchItemResult.Skipped) - held,
            Held = held,
            Errors = items.Count(x => x.Result == EBatchItemResult.Error),
            NotProcessed = items.Count(x => x.Result == EBatchItemResult.NotProcessed),
            RunningElsewhere = elsewhere,
            Items = items.OrderBy(x => x.BatchId).ThenBy(x => x.ItemNo).Select(x =>
            {
                var rr = x.TargetId > 0 ? rrs.GetValueOrDefault((int)x.TargetId) : null;
                return new ReservationBatchItemDTO
                {
                    BatchId = x.BatchId, ItemNo = x.ItemNo, ReservationRoomId = x.TargetId > 0 ? (int)x.TargetId : null,
                    RoomCode = rr?.RoomId is { } roomId ? codes.GetValueOrDefault(roomId) : null,
                    Result = x.Result, ResultCode = x.ResultCode, FeeAmount = x.FeeAmount, CustomerId = x.CustomerId,
                    CustomerName = x.CustomerId is { } customerId ? names.GetValueOrDefault(customerId) : null,
                    Message = messages?.GetValueOrDefault((x.BatchId, x.ItemNo)),
                };
            }).ToList(),
        };
    }

    /// <summary>Họ tên khách đã gán của các dòng lô nhập (VW-09 Reader Mod06, chia lô 100 mã, CHỈ cột Id + FullName — không giấy tờ); thiếu thư mục / lỗi đọc ⇒ rỗng (bảng hiện «—»). Chỉ đọc.</summary>
    private async Task<Dictionary<int, string>> CustomerNamesAsync(int hotelId, List<BatchOperationItem> items, CancellationToken ct)
    {
        var result = new Dictionary<int, string>();
        var ids = items.Where(x => x.CustomerId is not null).Select(x => x.CustomerId!.Value).Distinct().ToList();
        if (_customers is null || ids.Count == 0)
            return result;
        var query = new CustomerDirectoryQuery { HotelId = hotelId, Reader = ECustomerReader.Mod06, Columns = ["Id", "FullName"] };
        foreach (var chunk in ids.Chunk(100))
        {
            var response = await _customers.GetByIdsAsync(query, chunk, ct);
            foreach (var row in response.Data ?? [])
                if (row.Columns.TryGetValue("FullName", out var name) && name is string text && text.Length > 0)
                    result[row.Id] = text;
        }

        return result;
    }

    /// <summary>Mã đặt phòng của đơn (cho dòng nhật ký lô).</summary>
    private async Task<string> BookingReferenceAsync(int? reservationId, CancellationToken ct)
        => reservationId is { } id ? (await FindReservationAsync(id, ct))?.BookingReference ?? string.Empty : string.Empty;
}
