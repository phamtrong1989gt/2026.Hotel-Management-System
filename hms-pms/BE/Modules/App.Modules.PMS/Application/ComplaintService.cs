using System.Data;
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
using PTCore.Modules.Identity.Persistence;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ KHIẾU NẠI VÀ ĐỀN BÙ (<see cref="Complaint"/>; MOD-13 · F-13-01…04, module #41) — THEO KHÁCH SẠN (H1, A-83 / A-84). Chia tệp: <c>.Read</c> (đọc) · <c>.Write</c> (K51 · sửa · phân công · K52 · K53 · K54) ·
/// <c>.Money</c> (K55 qua Folio · gắn / gỡ gắn đền bù và hoàn tiền) · tệp này (khung lệnh ghi + tiện ích).
/// Khung lệnh ghi cùng cách làm ĐÃ REVIEW của <c>ShiftCashMovementService</c> (#27): <see cref="CommandRequestGuard"/> (DC-08), khoá hàng <see cref="IComplaintRowLock"/> rồi so-sánh-rồi-ghi.
/// Dịch vụ KHÔNG tiêm <c>IPmsDbContext</c> / <c>Database()</c> (A-84 mục 5); KHÔNG đọc / ghi thẳng bảng <c>Transaction</c> (DEV CHỐT 2 / 3).
/// </summary>
public partial class ComplaintService : IComplaintService
{
    private readonly ILogger _logger;
    private readonly IComplaintRepository _complaints;
    private readonly IComplaintRowLock _rowLock;
    private readonly IComplaintCategoryRepository _categories;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IRoomRepository _rooms;
    private readonly IRoomTypeRepository? _roomTypes;
    private readonly IHotelServiceBindingRepository _bindings;
    private readonly IServiceRepository _services;
    private readonly IHotelRepository _hotels;
    private readonly IHotelContext _hotelContext;
    private readonly ITimeSystemView _timeSystem;
    private readonly IFolioCompensationPoster _poster;
    private readonly IFolioTransactionView _transactionView;
    private readonly IFolioBalanceView _balanceView;
    private readonly IUserRepository _users;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly CommandRequestGuard _guard;

    /// <summary>Khởi tạo dịch vụ; <c>CommandRequestGuard</c> dựng từ repository <c>CommandRequest</c> + bộ thực thi giao dịch (lớp dùng chung, không đăng ký DI).</summary>
    /// <param name="logger">Log.</param>
    /// <param name="complaints">Repository khiếu nại (có phạm vi).</param>
    /// <param name="rowLock">Khoá hàng khiếu nại.</param>
    /// <param name="categories">Loại khiếu nại (VW-10).</param>
    /// <param name="reservations">Đơn (VW-04, chỉ đọc).</param>
    /// <param name="reservationRooms">Phòng-đơn (VW-03, chỉ đọc).</param>
    /// <param name="rooms">Phòng (VW-07, chỉ đọc).</param>
    /// <param name="bindings">Gán dịch vụ (CF-01).</param>
    /// <param name="services">Dịch vụ.</param>
    /// <param name="hotels">Khách sạn (CF-31).</param>
    /// <param name="commandRequests">Repository chống gửi trùng.</param>
    /// <param name="hotelContext">Khách sạn của request.</param>
    /// <param name="timeSystem">Ngày hệ thống (VW-01).</param>
    /// <param name="poster">Lệnh ghi đền bù của Folio (CMD-02 trong tiến trình).</param>
    /// <param name="transactionView">Giao dịch (VW-05).</param>
    /// <param name="balanceView">Bill của đơn (VW-22).</param>
    /// <param name="users">Người dùng của lõi.</param>
    /// <param name="logService">Nhật ký lõi.</param>
    /// <param name="currentUser">Người đang đăng nhập.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    public ComplaintService(
        ILogger<ComplaintService> logger,
        IComplaintRepository complaints,
        IComplaintRowLock rowLock,
        IComplaintCategoryRepository categories,
        IReservationRepository reservations,
        IReservationRoomRepository reservationRooms,
        IRoomRepository rooms,
        IHotelServiceBindingRepository bindings,
        IServiceRepository services,
        IHotelRepository hotels,
        ICommandRequestRepository commandRequests,
        IHotelContext hotelContext,
        ITimeSystemView timeSystem,
        IFolioCompensationPoster poster,
        IFolioTransactionView transactionView,
        IFolioBalanceView balanceView,
        IUserRepository users,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction,
        IRoomTypeRepository? roomTypes = null)
    {
        _roomTypes = roomTypes;
        _logger = logger;
        _complaints = complaints;
        _rowLock = rowLock;
        _categories = categories;
        _reservations = reservations;
        _reservationRooms = reservationRooms;
        _rooms = rooms;
        _bindings = bindings;
        _services = services;
        _hotels = hotels;
        _hotelContext = hotelContext;
        _timeSystem = timeSystem;
        _poster = poster;
        _transactionView = transactionView;
        _balanceView = balanceView;
        _users = users;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _guard = new CommandRequestGuard(commandRequests, transaction, logger);
    }

    /// <summary>
    /// Khung CHUNG của mọi lệnh ghi (R-13-01-20, R-13-02-17, R-13-03-17): kiểm hình dạng <c>RequestId</c> → tra <c>CommandRequest</c> (đã Thành công / ERR-STATE thì trả kết quả cũ, KHÔNG ghi lần hai, TRƯỚC mọi so sánh / ngày)
    /// → kiểm đầu vào độc lập giao diện (TRƯỚC giao dịch) → giao dịch <c>ReadCommitted</c> chạy <paramref name="body"/>. <see cref="ComplaintAbortException"/> trong body ⇒ giao dịch hoàn lại; ERR-STATE lưu ở giao dịch RIÊNG.
    /// ERR-BUSY (kể cả deadlock 1205) / ERR-DAY / ERR-INPUT, khách sạn khác và mọi từ chối khác KHÔNG lưu. Vỡ chỉ mục duy nhất: tra lại RequestId (lần gửi song song) rồi mới coi là «giao dịch đã gắn khiếu nại khác» (<paramref name="uniqueConflict"/>).
    /// </summary>
    private async Task<APIResponse<ComplaintSaveResultDTO>> ExecuteAsync(
        string? rawRequestId,
        Func<APIResponse<ComplaintSaveResultDTO>?> validate,
        Func<string, TimeSpan, Task<APIResponse<ComplaintSaveResultDTO>>> body,
        CancellationToken ct,
        (string Code, string Message)? uniqueConflict = null)
    {
        var requestId = CommandRequestGuard.Normalize(rawRequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<ComplaintSaveResultDTO>(requestId);
            if (shape is not null)
                return shape;

            var replay = await _guard.ReplayAsync<ComplaintSaveResultDTO>(requestId, ComplaintRules.MsgStateChanged, null, ct);
            if (replay is not null)
                return replay;

            var invalid = validate();
            if (invalid is not null)
                return invalid;

            var timeout = await LockTimeoutAsync(ct);
            return await _transaction.ExecuteInTransactionAsync(() => body(requestId, timeout), IsolationLevel.ReadCommitted, ct);
        }
        catch (ComplaintAbortException ex) when (ex.IsState)
        {
            return await _guard.RejectStateAsync<ComplaintSaveResultDTO>(requestId, ex.Code, ex.Message, ct);
        }
        catch (ComplaintAbortException ex)
        {
            return Reject(ex.Code, ex.Message, ex.Field);
        }
        catch (FolioLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Khiếu nại: chờ khoá TX-05 của Folio quá hạn");
            return Reject(FolioRules.CodeErrBusy, ComplaintRules.MsgErrSystemBusy);
        }
        catch (ComplaintLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Khiếu nại: chờ khoá hàng Complaint quá hạn");
            return Reject(ComplaintRules.CodeErrBusy, ComplaintRules.MsgErrBusy);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            // R-13-01-1, R-13-02-1, R-13-03-1: bản ghi khách sạn khác (vi phạm đã ghi vào ngữ cảnh ⇒ 403) hoặc không còn ⇒ từ chối, không ghi, không tiết lộ.
            return Reject(ex is HotelAccessDeniedException ? ComplaintRules.CodeHotelMismatch : ComplaintRules.CodeNotFound, ComplaintRules.MsgNotFound);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Bị chọn làm nạn nhân deadlock (SQL Server 1205) — giao dịch đã hoàn lại, không ghi gì ⇒ ERR-BUSY, KHÔNG lưu theo RequestId (bấm lại chạy lại được; điều phối chốt Q1 vòng sửa #41).
            _logger.LogWarning(ex, "Khiếu nại: bị chọn làm nạn nhân deadlock");
            return Reject(ComplaintRules.CodeErrBusy, ComplaintRules.MsgErrBusy);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            try
            {
                var replay = await _guard.ReplayAsync<ComplaintSaveResultDTO>(requestId, ComplaintRules.MsgStateChanged, null, ct);
                if (replay is not null)
                    return replay;
                if (uniqueConflict is { } conflict)
                    return Reject(conflict.Code, conflict.Message);   // UX_Complaint_TransactionId / RefundTransactionId: hai khiếu nại cùng gắn một giao dịch (R-13-02-24, R-13-03-25)
                return await _guard.RejectStateAsync<ComplaintSaveResultDTO>(requestId, ComplaintRules.ReasonStateChanged, ComplaintRules.MsgStateChanged, ct);
            }
            catch (Exception inner) { return _logger.LogErrorAndReturn<ComplaintSaveResultDTO>(inner); }
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ComplaintSaveResultDTO>(ex); }
    }

    /// <summary>Từ chối KHÔNG lưu theo <c>RequestId</c>: <c>Status = false</c> + <c>Data.ResultCode</c> = mã (+ ô khi có).</summary>
    private static APIResponse<ComplaintSaveResultDTO> Reject(string code, string message, string? field = null)
    {
        var response = field is null
            ? APIResponseWith<ComplaintSaveResultDTO>.WithMessage(false, message)
            : APIResponseWith<ComplaintSaveResultDTO>.WithMessage(false, message, field);
        response.Data = new ComplaintSaveResultDTO { ResultCode = code };
        return response;
    }

    /// <summary>Từ chối theo ô (thông điệp dưới ô nhập) — không lưu theo <c>RequestId</c>.</summary>
    private static APIResponse<ComplaintSaveResultDTO> RejectField(string field, string code, string message) => Reject(code, message, field);

    /// <summary>Thời hạn chờ khoá = CF-31 (<c>Hotel.GateRunTimeoutSeconds</c>) + 5 giây (R-13-02-16) — dùng cho khoá hàng Complaint.</summary>
    private async Task<TimeSpan> LockTimeoutAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
        return TimeSpan.FromSeconds((hotel?.GateRunTimeoutSeconds ?? HotelDefaults.GateRunTimeoutSeconds) + ComplaintRules.LockGraceSeconds);
    }

    /// <summary>
    /// Hàm làm gì: nạp khiếu nại để GHI theo so-sánh-rồi-ghi — <c>RequireSameHotelAsync</c> (khách sạn khác ⇒ 403) → khoá ĐỘC QUYỀN hàng → nạp lại CÓ theo dõi → so trạng thái + mốc giao diện đã thấy (lệch ⇒ ERR-STATE).
    /// Tham số: <paramref name="id"/>, <paramref name="expectedStatus"/>, <paramref name="expectedStamp"/>, <paramref name="timeout"/>, <paramref name="ct"/>. Trả về: bản ghi theo dõi. Tác dụng phụ: giữ khoá hàng tới hết giao dịch.
    /// </summary>
    private async Task<Complaint> LockForWriteAsync(int id, EComplaintStatus expectedStatus, DateTime expectedStamp, TimeSpan timeout, CancellationToken ct)
    {
        await _complaints.RequireSameHotelAsync(id, ct);
        if (!await _rowLock.LockComplaintAsync(id, timeout, ct))
            throw new ComplaintAbortException(ComplaintRules.CodeNotFound, ComplaintRules.MsgNotFound, isState: false);
        var complaint = await _complaints.GetByIdAsync(id, asNoTracking: false, cancellationToken: ct)
            ?? throw new ComplaintAbortException(ComplaintRules.CodeNotFound, ComplaintRules.MsgNotFound, isState: false);
        await _complaints.ReloadEntityAsync(complaint, ct);   // bản đã theo dõi từ trước trong cùng DbContext ⇒ đọc lại giá trị đã commit DƯỚI khoá
        if (complaint.Status != expectedStatus || ComplaintRules.Stamp(complaint) != expectedStamp)
            throw new ComplaintAbortException(ComplaintRules.ReasonStateChanged, ComplaintRules.MsgStateChanged, isState: true);
        return complaint;
    }

    /// <summary>
    /// Hàm làm gì: đọc lại loại khiếu nại <paramref name="categoryId"/> DƯỚI khoá chia sẻ giữ tới commit (<see cref="IComplaintRowLock.LockCategoryAsync"/>, HOLDLOCK = SERIALIZABLE trên đúng hàng loại; A-145, khuôn đọc lại cha trong giao dịch ghi của <c>FloorService.Create</c>).
    /// Xoá loại (Serializable: đếm khiếu nại rồi DELETE) và Sửa loại sang Ngừng chen vào giữa phải chờ giao dịch này commit, nên khiếu nại không trỏ tới loại đã xoá / vừa ngừng (R-13-01-7). Bế tắc 1205 ⇒ ERR-BUSY ở <see cref="ExecuteAsync"/> (decisions #25).
    /// Chỉ khoá hàng loại — KHÔNG đưa cả giao dịch lên Serializable để không khoá TimeSystem / đơn (R-13-01-14). Tham số: <paramref name="categoryId"/>, <paramref name="timeout"/>, <paramref name="ct"/>.
    /// Trả về: true khi loại còn, cùng khách sạn (bộ lọc trung tâm) và đang Sử dụng. Tác dụng phụ: giữ khoá chia sẻ hàng loại tới hết giao dịch; PHẢI gọi trong giao dịch đang mở.
    /// </summary>
    private async Task<bool> IsCategoryUsableLockedAsync(int categoryId, TimeSpan timeout, CancellationToken ct)
        => await _rowLock.LockCategoryAsync(categoryId, timeout, ct) is { Status: true };

    /// <summary>Hàm làm gì: điền <c>UpdatedDate</c> / <c>UpdatedUser</c>, lưu, dựng kết quả OK và lưu <c>CommandRequest</c> CÙNG giao dịch. Trả về: phản hồi OK. Tác dụng phụ: SaveChanges + một dòng CommandRequest.</summary>
    private async Task<APIResponse<ComplaintSaveResultDTO>> SaveOkAsync(string requestId, Complaint complaint, CancellationToken ct, decimal? billBalance = null)
    {
        await _complaints.SaveChangesAsync(ct);
        var result = new ComplaintSaveResultDTO
        {
            ResultCode = CommandRequestGuard.CodeOk, ComplaintId = complaint.Id, Status = complaint.Status, UpdatedDate = ComplaintRules.Stamp(complaint),
            TransactionId = complaint.TransactionId, RefundTransactionId = complaint.RefundTransactionId, BillBalance = billBalance,
        };
        await _guard.StoreOkAsync(requestId, CommandRequestGuard.Serialize(result), ct);
        return APIResponseWith<ComplaintSaveResultDTO>.StatusOk(result);
    }

    /// <summary>Hàm làm gì: đóng dấu lần ghi (R-13-01-23, R-13-03-18). Tham số: <paramref name="complaint"/>. Tác dụng phụ: đổi hai cột kiểm toán.</summary>
    private void Touch(Complaint complaint)
    {
        complaint.UpdatedDate = AppClock.Now;
        complaint.UpdatedUser = _currentUser.UserId;
    }

    /// <summary>Nhật ký của lõi (A-67, R-13-01-26, R-13-02-33, R-13-03-19): MỘT dòng thao tác + MỘT dòng mỗi trường đổi, <c>ObjectType</c> = chức năng, <c>ObjectId</c> = mã khiếu nại. KHÔNG chép nội dung mô tả / cách xử lý (R-13-01-27, R-13-03-20).</summary>
    /// <summary>Số phòng của dòng phòng cho nhật ký; chưa chọn ⇒ «trống».</summary>
    private async Task<string> LogRoomAsync(int? reservationRoomId, CancellationToken ct)
    {
        if (reservationRoomId is not { } id)
            return "trống";
        var names = await PmsRoomLabels.LoadAsync(await _reservationRooms.GetAllAsync(x => x.Id == id, ct), _rooms, _roomTypes, ct);
        return names.Label(id);
    }

    private async Task WriteLogAsync(int complaintId, string action, IEnumerable<string> fieldLines)
    {
        var id = complaintId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var lines = new List<LogLine> { new(ComplaintRules.LogObject, id, action) };
        lines.AddRange(fieldLines.Select(x => new LogLine(ComplaintRules.LogObject, id, x)));
        await _logService.AddLogsAsync(lines);
    }

    /// <summary>Tên hiển thị theo lõi của các người dùng (0 = «Hệ thống», A-59); thiếu tên ⇒ tên đăng nhập.</summary>
    private async Task<Dictionary<int, string>> UserNamesAsync(IEnumerable<int> userIds, CancellationToken ct)
    {
        var wanted = userIds.Where(x => x > 0).Distinct().ToList();
        var names = new Dictionary<int, string> { [0] = "Hệ thống" };
        if (wanted.Count == 0)
            return names;
        var users = await _users.GetAllAsync(x => wanted.Contains(x.Id), ct);
        foreach (var user in users)
            names[user.Id] = string.IsNullOrWhiteSpace(user.DisplayName) ? user.UserName ?? user.Id.ToString(System.Globalization.CultureInfo.InvariantCulture) : user.DisplayName;
        return names;
    }

    /// <summary>Số phòng theo Id phòng (VW-07, một lần đọc).</summary>
    private async Task<Dictionary<int, string>> RoomCodesAsync(IEnumerable<int> roomIds, CancellationToken ct)
    {
        var ids = roomIds.Distinct().ToList();
        if (ids.Count == 0)
            return [];
        return (await _rooms.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);
    }

    /// <summary>Hàm làm gì: giao dịch VW-05 → DTO khối Đền bù / Hoàn tiền (số tiền = |Total|). Tham số: giao dịch, số phòng theo phòng-đơn, tên người dùng. Trả về: DTO. Tác dụng phụ: không.</summary>
    private static ComplaintTransactionDTO ToTransactionDto(FolioTransactionRef t, IReadOnlyDictionary<int, string?> roomCodeByReservationRoom, IReadOnlyDictionary<int, string> names) => new()
    {
        Id = t.Id, ServiceName = t.ServiceName, Amount = Math.Abs(t.Total), FolioReservationRoomId = t.FolioReservationRoomId, Page = t.Page, UseReservationRoomId = t.UseReservationRoomId,
        UseRoomCode = t.UseReservationRoomId is { } rr && roomCodeByReservationRoom.TryGetValue(rr, out var code) ? code : null,
        DateSystem = t.DateSystem, Note = t.Note, CreatedUser = t.CreatedUser, CreatedUserName = names.GetValueOrDefault(t.CreatedUser), IsCancelled = t.IsCancelled,
    };

    /// <summary>Hàm làm gì: phòng-đơn của một đơn → DTO kèm số phòng (VW-03 + VW-07). Tham số: <paramref name="reservationId"/>, <paramref name="ct"/>. Trả về: (phòng-đơn thô, DTO). Tác dụng phụ: hai lần đọc.</summary>
    private async Task<(List<ReservationRoom> Raw, List<ComplaintRoomDTO> Rooms)> RoomsOfAsync(int reservationId, CancellationToken ct)
    {
        var raw = await _reservationRooms.GetAllAsync(x => x.ReservationId == reservationId, ct);
        var codes = await RoomCodesAsync(raw.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value), ct);
        var rooms = raw
            .Select(x => new ComplaintRoomDTO { ReservationRoomId = x.Id, RoomId = x.RoomId, RoomCode = x.RoomId is { } r ? codes.GetValueOrDefault(r) : null, Status = x.Status })
            .OrderBy(x => x.RoomCode ?? "￿", StringComparer.Ordinal).ThenBy(x => x.ReservationRoomId)
            .ToList();
        return (raw, rooms);
    }

    /// <summary>Giao dịch có hiệu lực (đã gắn và chưa huỷ) theo mã — đọc VW-05.</summary>
    private async Task<bool> IsEffectiveAsync(int? transactionId, CancellationToken ct)
    {
        if (transactionId is not { } id)
            return false;
        var rows = await _transactionView.GetByIdsAsync([id], ct);
        return rows.Count == 1 && !rows[0].IsCancelled;
    }
}
