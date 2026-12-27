using PTCore.Application;
using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Phần dùng chung của <see cref="ReservationService"/>: chạy lệnh ghi (RequestId → giao dịch → ERR-STATE / ERR-BUSY / trùng khoá), dựng phản hồi từ chối, đọc khách qua VW-09, nhật ký.</summary>
public partial class ReservationService
{
    private static readonly string[] _guestColumns =
        ["Id", "FullName", "IdentificationCard", "IdentificationType", "Phone", "Email", "Address", "Birthday", "Sex", "NationalityId", "GuestClassId", "IsAnonymized", "MergedIntoId", "Consents"];

    /// <summary>Kết cục của thân giao dịch: có phản hồi (đã ghi hoặc từ chối), HOẶC xung đột trạng thái cần lưu <c>ERR-STATE</c> ở giao dịch riêng.</summary>
    private sealed record Attempt<TResult>(APIResponse<TResult>? Response, string StateMessage = "", string ReasonCode = ReservationRules.ReasonStateChanged) where TResult : class;

    /// <summary>
    /// Chạy MỘT lệnh ghi theo DC-08: hình dạng RequestId → tra RequestId (phát lại) → thân giao dịch ReadCommitted (khoá hàng bên trong) → ERR-STATE lưu ở giao dịch riêng. Chờ khoá quá hạn ⇒ ERR-BUSY (không lưu);
    /// vỡ khoá duy nhất do lần gửi song song cùng RequestId ⇒ phát lại kết quả đã lưu. Bế tắc 1205 / giao dịch bị CSDL huỷ ⇒ phát lại nếu đã có, chưa có ⇒ ERR-BUSY + <see cref="ResponseMessages.ConcurrentWrite"/> (không lưu);
    /// tham chiếu khách sạn khác ⇒ <c>HOTEL_MISMATCH</c>, tham chiếu không còn ⇒ <c>NOT_FOUND</c> (A-146 — không còn «lỗi hệ thống»).
    /// </summary>
    private async Task<APIResponse<TResult>> RunWriteAsync<TResult>(
        string? rawRequestId, Func<string, TimeSpan, Task<Attempt<TResult>>> body, Func<TResult, Task>? rebuild, CancellationToken ct)
        where TResult : class, ICommandRequestResult, new()
    {
        var requestId = CommandRequestGuard.Normalize(rawRequestId);
        try
        {
            var shape = CommandRequestGuard.ValidateRequestId<TResult>(requestId);
            if (shape is not null)
                return shape;
            var replay = await _guard.ReplayAsync(requestId, ReservationRules.MsgStateChanged, rebuild, ct);
            if (replay is not null)
                return replay;

            var timeout = await LockTimeoutAsync(ct);
            var attempt = await _transaction.ExecuteInTransactionAsync(() => body(requestId, timeout), IsolationLevel.ReadCommitted, ct);
            if (attempt.Response is not null)
                return attempt.Response;
            return await _guard.RejectStateAsync(requestId, attempt.ReasonCode, attempt.StateMessage, ct, rebuild);
        }
        catch (EventRejectedException ex)
        {
            // Bên nhận sự kiện ĐỒNG BỘ từ chối (vd MOD-05 nhận EV-27 khi hoàn tác Check-out — R-06-14-16): giao dịch đã rollback; trả mã + câu của bên nhận, KHÔNG lưu theo RequestId (decisions #43).
            _logger.LogWarning("Đơn đặt phòng: bên nhận sự kiện từ chối {RejectionCode}", ex.Code);
            return Reject<TResult>(ex.Code, ex.Message);
        }
        catch (ReservationAbortException ex)
        {
            // Dừng SAU khi đã ghi một phần (vd cọc lúc tạo đơn bị Folio chặn — R-06-02-38): giao dịch đã rollback, KHÔNG lưu theo RequestId; trả mã + câu + ô.
            var rejected = APIResponseWith<TResult>.WithMessage(false, ex.Message, ex.Field);
            rejected.Data = new TResult { ResultCode = ex.Code };
            return rejected;
        }
        catch (ReservationLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Đơn đặt phòng: chờ khoá hàng quá hạn");
            return Reject<TResult>(ReservationRules.CodeErrBusy, ReservationRules.MsgBusy);
        }
        catch (Exception ex) when (IsAbortedByDatabase(ex))
        {
            // A-146: nạn nhân bế tắc 1205 / giao dịch bị CSDL huỷ — SQL Server ĐÃ rollback. Lần gửi song song cùng RequestId có thể đã ghi xong ⇒ phát lại; chưa có ⇒ ERR-BUSY «ghi cùng lúc», KHÔNG lưu theo RequestId.
            try
            {
                var stored = await _guard.ReplayAsync(requestId, ReservationRules.MsgStateChanged, rebuild, ct);
                if (stored is not null)
                    return stored;
                _logger.LogWarning("Đơn đặt phòng: giao dịch bị CSDL huỷ ({Kind}) — chưa ghi gì, báo người dùng thử lại", ex.GetType().Name);
                return Reject<TResult>(ReservationRules.CodeErrBusy, ResponseMessages.ConcurrentWrite);
            }
            catch (Exception inner) { return _logger.LogErrorAndReturn<TResult>(inner); }
        }
        catch (HotelAccessDeniedException)
        {
            // Khoá ngoại tới bản ghi khách sạn KHÁC (H1): bộ lọc HotelScopeViolationFilter vẫn trả 403; dịch vụ trả mã + câu, KHÔNG log Error (A-146).
            _logger.LogWarning("Đơn đặt phòng: tham chiếu tới dữ liệu của khách sạn khác");
            return Reject<TResult>(ReservationEditRules.CodeHotelMismatch, ReservationRules.MsgReferenceOtherHotel);
        }
        catch (HotelReferenceNotFoundException)
        {
            return Reject<TResult>(ReservationRules.CodeNotFound, ReservationRules.MsgNotFound);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            try
            {
                var stored = await _guard.ReplayAsync(requestId, ReservationRules.MsgStateChanged, rebuild, ct);
                if (stored is not null)
                    return stored;
                if (UniqueIndex(ex, "UX_ReservationRoom_RoomId_Checkin"))
                    return Reject<TResult>(ReservationRules.CodeErrRoom, "Phòng đang có khách");
                if (UniqueIndex(ex, "UX_Reservation_HotelId_OnlineCode"))
                    return Reject<TResult>("ONLINE_CODE_DUPLICATE", "Mã đặt phòng trực tuyến đã gắn với đơn khác. Nhập mã khác hoặc để trống.");
                if (UniqueIndex(ex, "UX_Reservation_BookingReference"))
                    return Reject<TResult>(ReservationRules.CodeErrBusy, ReservationRules.MsgBusy);
                return _logger.LogErrorAndReturn<TResult>(ex);
            }
            catch (Exception inner) { return _logger.LogErrorAndReturn<TResult>(inner); }
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TResult>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: lỗi có phải do CSDL đã huỷ giao dịch không — nạn nhân bế tắc 1205 ở bất kỳ tầng nào (helper lõi <see cref="SqlConcurrencyErrors.IsDeadlock"/>) hoặc <see cref="ReservationTransactionAbortedException"/>
    /// (khoá hàng gặp giao dịch đã chết). Huỷ yêu cầu KHÔNG tính. Trả về: true khi phải trả «ghi cùng lúc».
    /// </summary>
    /// <param name="ex">Ngoại lệ bắt được.</param>
    internal static bool IsAbortedByDatabase(Exception ex)
        => ex is not OperationCanceledException && (ex is ReservationTransactionAbortedException || SqlConcurrencyErrors.IsDeadlock(ex));

    private static bool UniqueIndex(DbUpdateException error, string name)
    {
        for (Exception? current = error; current is not null; current = current.InnerException)
            if (current.Message.Contains(name, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    /// <summary>Thời hạn chờ khoá: CF-31 <c>Hotel.GateRunTimeoutSeconds</c> (trống = 60) cộng 5 giây.</summary>
    private async Task<TimeSpan> LockTimeoutAsync(CancellationToken ct)
        => ReservationRules.LockTimeout((await CurrentHotelAsync(ct))?.GateRunTimeoutSeconds);

    /// <summary>
    /// Hàm làm gì: giờ nhận / trả CHUẨN của khách sạn đang mở (CF-07, đọc LÚC LƯU) cho phòng-đơn thuê ngày (decisions #98). Tham số: token huỷ.
    /// Trả về: (giờ nhận, giờ trả) — cấu hình trống / sai ⇒ 14:00 / 12:00. Tác dụng phụ: một lần đọc Hotel.
    /// </summary>
    private async Task<(TimeOnly In, TimeOnly Out)> StandardTimesAsync(CancellationToken ct)
    {
        var hotel = await CurrentHotelAsync(ct);
        return ReservationRules.StandardTimes(hotel?.SettingCheckInTime, hotel?.SettingCheckOutTime);
    }

    private async Task<Hotel?> CurrentHotelAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
    }

    /// <summary>
    /// GIỜ NGHIỆP VỤ của khách sạn đang mở (ĐỔI 2026-12-04 theo dev, decisions #102 mục 5, lessons #34 — «NHẬT KÝ theo giờ thật, XỬ LÝ GIAO DỊCH theo NGÀY HỆ THỐNG»):
    /// <c>Stamp</c> = ngày hệ thống + giờ hiện tại (mốc mặc định gán vào trường nghiệp vụ), <c>Now</c> = «bây giờ» để SO (<see cref="ReservationActualTimeRules.BusinessNow"/>).
    /// Chưa có ngày hệ thống ⇒ cả hai = giờ thật (lệnh ghi đã tự chặn NO_SYSTEM_DATE). Tác dụng phụ: không ghi.
    /// </summary>
    private async Task<(DateTime Stamp, DateTime Now)> BusinessClockAsync(CancellationToken ct)
    {
        var now = AppClock.Now;
        return await _timeSystem.GetAsync(ct) is { } system
            ? (ReservationActualTimeRules.DefaultStamp(now, system.Date), ReservationActualTimeRules.BusinessNow(now, system.Date))
            : (now, now);
    }

    /// <summary>Như <see cref="BusinessClockAsync"/> nhưng cho giờ THỰC TẾ của khách (vào / rời): đồng hồ chưa tới ngày hệ thống ⇒ giờ đồng hồ thật (dev 2026-12-11).</summary>
    private async Task<(DateTime Stamp, DateTime Now)> ActualClockAsync(CancellationToken ct)
    {
        var now = AppClock.Now;
        return await _timeSystem.GetAsync(ct) is { } system
            ? (ReservationActualTimeRules.ActualStamp(now, system.Date), ReservationActualTimeRules.ActualNow(now, system.Date))
            : (now, now);
    }

    private static APIResponse<TResult> Reject<TResult>(string code, string message) where TResult : class, ICommandRequestResult, new()
    {
        var response = APIResponseWith<TResult>.WithMessage(false, message);
        response.Data = new TResult { ResultCode = code };
        return response;
    }

    private static Attempt<TResult> Stop<TResult>(string code, string message) where TResult : class, ICommandRequestResult, new()
        => new(Reject<TResult>(code, message));

    private static Attempt<TResult> StopAt<TResult>(string field, string message) where TResult : class, ICommandRequestResult, new()
        => new(APIResponseWith<TResult>.WithMessage(false, message, field));

    /// <summary>Từ chối gắn Ô KÈM mã nghiệp vụ (vd <c>GIA_TAY_TRUNG_DEM</c> — decisions #106 mục 7): như <see cref="StopAt{TResult}"/> + <c>Data.ResultCode</c>; không lưu theo RequestId.</summary>
    private static Attempt<TResult> StopAtCode<TResult>(string field, string code, string message) where TResult : class, ICommandRequestResult, new()
    {
        var response = APIResponseWith<TResult>.WithMessage(false, message, field);
        response.Data = new TResult { ResultCode = code };
        return new(response);
    }

    private static Attempt<TResult> State<TResult>(string message = ReservationRules.MsgStateChanged, string reason = ReservationRules.ReasonStateChanged) where TResult : class
        => new(null, message, reason);

    private static Attempt<TResult> Done<TResult>(TResult data) where TResult : class => new(APIResponseWith<TResult>.StatusOk(data));

    private static string RoomLabel(Room? room) => room?.Code ?? string.Empty;

    /// <summary>Ghi nhật ký dưới đối tượng CHA <c>Reservation</c> (A-67): một dòng thao tác.</summary>
    /// <summary>«phòng 101 [#id]» cho dòng nhật ký: tên đọc được + dấu lọc theo phòng.</summary>
    private async Task<string> RoomNameAsync(ReservationRoom room, CancellationToken ct)
        => (await PmsRoomLabels.LoadAsync([room], _rooms, _roomTypes, ct)).Room(room.Id) + " " + PmsText.RoomMark(room.Id);

    private Task LogAsync(int reservationId, string text) => _logService.AddLogAsync("Reservation", reservationId, text);

    /// <summary>Đọc hồ sơ khách qua VW-09 (Reader Mod06, chia lô 100 mã mỗi lệnh — R-06-09-27); khách khác khách sạn / không còn không có trong kết quả.</summary>
    private async Task<Dictionary<int, CustomerDirectoryRowDTO>> LoadCustomersAsync(int hotelId, IEnumerable<int> ids, CancellationToken ct)
    {
        var result = new Dictionary<int, CustomerDirectoryRowDTO>();
        var query = new CustomerDirectoryQuery { HotelId = hotelId, Reader = ECustomerReader.Mod06, Columns = [.. _guestColumns] };
        foreach (var chunk in ids.Distinct().Chunk(100))
        {
            var response = await _customers.GetByIdsAsync(query, chunk, ct);
            foreach (var row in response.Data ?? [])
                result[row.Id] = row;
        }

        return result;
    }

    private static T? Cell<T>(CustomerDirectoryRowDTO? row, string column)
        => row is not null && row.Columns.TryGetValue(column, out var value) && value is T typed ? typed : default;

    /// <summary>Dựng dòng khách: hồ sơ VW-09 + giờ vào / rời riêng; trạng thái giấy tờ TÍNH RA (R-06-09-20); số giấy tờ đầy đủ (D90).</summary>
    private async Task<List<ReservationGuestDTO>> BuildGuestsAsync(int hotelId, IReadOnlyCollection<ReservationRoomCustomer> lines, CancellationToken ct)
    {
        var customers = await LoadCustomersAsync(hotelId, lines.Select(x => x.CustomerId), ct);
        var classIds = customers.Values.Select(x => Cell<int?>(x, "GuestClassId")).Where(x => x is not null).Select(x => x!.Value).Distinct().ToList();
        var classes = classIds.Count == 0 ? [] : (await _guestClasses.GetAllAsync(x => classIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
        var rows = new List<ReservationGuestDTO>();
        foreach (var line in lines.OrderBy(x => x.CheckOutTime != null).ThenBy(x => x.Id))
        {
            customers.TryGetValue(line.CustomerId, out var customer);
            var card = Cell<string>(customer, "IdentificationCard");
            var type = Cell<EIdentificationType?>(customer, "IdentificationType");
            var (state, reason) = ReservationRules.DocumentOf(card, type, line.NoIdDocument);
            var consents = Cell<List<CustomerDirectoryConsentDTO>>(customer, "Consents") ?? [];
            var classId = Cell<int?>(customer, "GuestClassId");
            rows.Add(new ReservationGuestDTO
            {
                Id = line.Id, ReservationRoomId = line.ReservationRoomId, CustomerId = line.CustomerId, FullName = Cell<string>(customer, "FullName"),
                IdentificationCard = card, IdentificationType = type, DocumentState = state, DocumentReason = reason,
                Phone = Cell<string>(customer, "Phone"), Email = Cell<string>(customer, "Email"), Address = Cell<string>(customer, "Address"),
                Birthday = Cell<DateTime?>(customer, "Birthday"), Sex = Cell<ESex?>(customer, "Sex"), NationalityId = Cell<int?>(customer, "NationalityId"),
                GuestClassId = classId, GuestClassName = classId is { } id && classes.TryGetValue(id, out var name) ? name : null,
                ConsentEmail = consents.Any(c => c.Channel == ENotificationChannel.Email && c.IsAllowed),
                ConsentSms = consents.Any(c => c.Channel == ENotificationChannel.Sms && c.IsAllowed),
                CheckInTime = line.CheckInTime, CheckOutTime = line.CheckOutTime, NoIdDocument = line.NoIdDocument && state != ReservationRules.DocEnough,
                IsAnonymized = Cell<bool>(customer, "IsAnonymized"),
            });
        }

        return rows;
    }

    /// <summary>Phòng-đơn của khách sạn đang mở theo Id (truy vấn theo điều kiện ⇒ khách sạn khác không thấy); không có ⇒ null.</summary>
    private Task<ReservationRoom?> FindRoomAsync(int id, bool asNoTracking, CancellationToken ct)
        => _reservationRooms.FirstOrDefaultAsync(x => x.Id == id, asNoTracking, ct);

    /// <summary>Tính lại <c>Reservation.Status</c> từ các phòng-đơn (R-06-01-4): có Checkin ⇒ Checkin; có Booked và có Checkout ⇒ Checkin; chỉ Booked ⇒ Booked; hết Booked / Checkin ⇒ Checkout / Cancel / NoShow.</summary>
    public static EReservationRoomStatus DeriveStatus(IReadOnlyCollection<EReservationRoomStatus> rooms)
    {
        if (rooms.Count == 0) return EReservationRoomStatus.Booked;
        var has = rooms.ToHashSet();
        if (has.Contains(EReservationRoomStatus.Checkin)) return EReservationRoomStatus.Checkin;
        if (has.Contains(EReservationRoomStatus.Booked)) return has.Contains(EReservationRoomStatus.Checkout) ? EReservationRoomStatus.Checkin : EReservationRoomStatus.Booked;
        if (has.Contains(EReservationRoomStatus.Checkout)) return EReservationRoomStatus.Checkout;
        return has.Contains(EReservationRoomStatus.Cancel) ? EReservationRoomStatus.Cancel : EReservationRoomStatus.NoShow;
    }
}
