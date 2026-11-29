using PTCore.Application;
using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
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
    /// vỡ khoá duy nhất do lần gửi song song cùng RequestId ⇒ phát lại kết quả đã lưu.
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
        catch (ReservationLockTimeoutException ex)
        {
            _logger.LogWarning(ex, "Đơn đặt phòng: chờ khoá hàng quá hạn");
            return Reject<TResult>(ReservationRules.CodeErrBusy, ReservationRules.MsgBusy);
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

    private async Task<Hotel?> CurrentHotelAsync(CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        return await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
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

    private static Attempt<TResult> State<TResult>(string message = ReservationRules.MsgStateChanged, string reason = ReservationRules.ReasonStateChanged) where TResult : class
        => new(null, message, reason);

    private static Attempt<TResult> Done<TResult>(TResult data) where TResult : class => new(APIResponseWith<TResult>.StatusOk(data));

    private static string RoomLabel(Room? room) => room?.Code ?? string.Empty;

    /// <summary>Ghi nhật ký dưới đối tượng CHA <c>Reservation</c> (A-67): một dòng thao tác.</summary>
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
