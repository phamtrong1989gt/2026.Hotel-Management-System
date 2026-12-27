using System.Globalization;
using System.Text.RegularExpressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Modules.Category.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Danh sách khách lưu trú giao cơ quan công an của <see cref="DeclarationService"/> (F-07-07, M16): Xem / Xuất Excel / In — chỉ đọc (R-07-07-2), dựng ngay trong yêu cầu, KHÔNG lưu / đệm (R-07-07-3);
/// số giấy tờ chỉ ở phản hồi (R-07-07-27); nhật ký ghi XONG mới trả dữ liệu (R-07-07-34) và chỉ chứa khoảng ngày, bộ lọc, số dòng (R-07-07-33).
/// </summary>
public partial class DeclarationService
{
    private static readonly CultureInfo _vi = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly Regex _digits = new(@"\d+", RegexOptions.Compiled | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));

    /// <inheritdoc />
    /// <remarks>[Rule] Nhật ký xem dữ liệu cá nhân do máy chủ ghi khi <c>PageIndex</c> ≤ 1, TRƯỚC khi trả dữ liệu (R-07-07-32, 34; A-130 mục 3).</remarks>
    public async Task<APIResponse<List<DeclarationGuestListRowDTO>>> SearchGuestListAsync(DeclarationGuestListCommand command, CancellationToken ct = default)
    {
        try
        {
            var (rows, error) = await GuestRowsAsync(command, maskNumbers: true, ct);
            if (rows is null) return APIResponseWith<List<DeclarationGuestListRowDTO>>.WithMessage(false, error!);
            // A-130 mục 3 (thay decisions #16): MÁY CHỦ quyết — ghi MỘT dòng khi đọc trang đầu (bấm Xem / đổi bộ lọc); đổi sang trang sau không ghi thêm (R-07-07-32). Cờ LogView giữ để tương thích, KHÔNG dùng.
            if (command.PageIndex <= 1 && !await TryLogGuestListAsync("ViewGuestList (M07-F07-VIEW)", command, rows.Count, ct))
                return APIResponseWith<List<DeclarationGuestListRowDTO>>.WithMessage(false, DeclarationRules.MsgLogFailed);

            var pageIndex = Math.Max(command.PageIndex, 1);
            var pageSize = ListStandard.ClampPageSize(command.PageSize, DeclarationRules.DefaultPageSize, DeclarationRules.MaxPageSize);
            return APIResponse<List<DeclarationGuestListRowDTO>>.CreatePaged(rows.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList(), rows.Count, pageSize, pageIndex);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<DeclarationGuestListRowDTO>>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<ExportFileDto>> ExportGuestListAsync(DeclarationGuestListCommand command, CancellationToken ct = default)
    {
        try
        {
            var (rows, error) = await GuestRowsForOutputAsync(command, ct);
            if (rows is null) return APIResponseWith<ExportFileDto>.WithMessage(false, error!);

            var file = await _export.ExportRowsAsync(rows, LogObject, "export", ct);
            if (!file.Status || file.Data is null) return file;
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            file.Data.FileName = string.Create(CultureInfo.InvariantCulture, $"DanhSachKhachLuuTru_{hotelId}_{AppClock.Now:yyyyMMdd_HHmmss}.xlsx");   // R-07-07-28
            if (!await TryLogGuestListAsync("ExportGuestList (M07-F07-EXPORT)", command, rows.Count, ct))
                return APIResponseWith<ExportFileDto>.WithMessage(false, DeclarationRules.MsgLogFailed);
            return file;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ExportFileDto>(ex); }
    }

    /// <inheritdoc />
    public async Task<APIResponse<DeclarationGuestListPrintDTO>> PrintGuestListAsync(DeclarationGuestListCommand command, CancellationToken ct = default)
    {
        try
        {
            var (rows, error) = await GuestRowsForOutputAsync(command, ct);
            if (rows is null) return APIResponseWith<DeclarationGuestListPrintDTO>.WithMessage(false, error!);
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == hotelId, cancellationToken: ct);
            if (!await TryLogGuestListAsync("PrintGuestList (M07-F07-PRINT)", command, rows.Count, ct))
                return APIResponseWith<DeclarationGuestListPrintDTO>.WithMessage(false, DeclarationRules.MsgLogFailed);

            var (from, to) = GuestRange(command);
            var names = await UserNamesAsync([_currentUser.UserId], ct);
            return APIResponseWith<DeclarationGuestListPrintDTO>.StatusOk(new DeclarationGuestListPrintDTO
            {
                HotelName = hotel?.Name, HotelAddress = hotel?.Address, HotelTaxCode = hotel?.TaxCode,
                FromDate = DateOnly.FromDateTime(from!.Value), ToDate = DateOnly.FromDateTime(to!.Value), PrintedAt = AppClock.Now, Rows = rows,
                PreparedBy = names.GetValueOrDefault(_currentUser.UserId),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DeclarationGuestListPrintDTO>(ex); }
    }

    /// <summary>Hàm làm gì: dòng cho Xuất Excel / In: 1…5.000 dòng (R-07-07-31). Tham số: lệnh; token huỷ. Trả về: dòng hoặc (null, thông điệp). Tác dụng phụ: đọc CSDL.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng hoặc lỗi.</returns>
    private async Task<(List<DeclarationGuestListRowDTO>? Rows, string? Error)> GuestRowsForOutputAsync(DeclarationGuestListCommand command, CancellationToken ct)
    {
        var (rows, error) = await GuestRowsAsync(command, maskNumbers: false, ct);   // file xuất / bản in (quyền Export) giữ đủ số
        if (rows is null) return (null, error);
        if (rows.Count == 0) return (null, DeclarationRules.MsgGuestListEmpty);
        if (rows.Count > DeclarationRules.GuestListMaxRows) return (null, DeclarationRules.MsgGuestListTooMany);
        return (rows, null);
    }

    /// <summary>Hàm làm gì: khoảng ngày của lệnh (Một ngày: ô trống lấy theo ô còn lại). Tham số: lệnh. Trả về: (từ, đến). Tác dụng phụ: không.</summary>
    /// <param name="command">Lệnh.</param>
    /// <returns>Khoảng ngày.</returns>
    private static (DateTime? From, DateTime? To) GuestRange(DeclarationGuestListCommand command)
        => ((command.FromDate ?? command.ToDate)?.Date, (command.ToDate ?? command.FromDate)?.Date);

    /// <summary>
    /// Hàm làm gì: MỌI dòng của danh sách khách lưu trú theo bộ lọc (R-07-07-5…22), đã sắp (R-07-07-9) và đánh STT. Tham số: lệnh; token huỷ. Trả về: dòng hoặc (null, thông điệp lỗi).
    /// Tác dụng phụ: đọc phòng-đơn, khách trong phòng, khách (theo lô 100), phòng, hồ sơ khai báo, quốc tịch — không ghi.
    /// </summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng hoặc lỗi.</returns>
    private async Task<(List<DeclarationGuestListRowDTO>? Rows, string? Error)> GuestRowsAsync(DeclarationGuestListCommand command, bool maskNumbers, CancellationToken ct)
    {
        var (from, to) = GuestRange(command);
        var rangeError = DeclarationRules.CheckRange(from, to, DeclarationRules.MsgGuestRangeTooLarge);
        if (rangeError is not null) return (null, rangeError);
        var first = from!.Value;
        var last = to!.Value;
        var afterLast = last.AddDays(1);

        // R-07-07-5: phòng-đơn Checkin / Checkout có [ngày nhận, ngày trả) giao [first, last]; nhận = trả ⇒ giao khi ngày nhận trong khoảng.
        var candidates = await _reservationRooms.GetAllAsync(x => (x.Status == EReservationRoomStatus.Checkin || x.Status == EReservationRoomStatus.Checkout)
                                                                  && (x.ActualCheckInTime ?? x.CheckInTime) < afterLast && (x.ActualCheckOutTime ?? x.CheckOutTime) >= first, ct);
        var stays = candidates.Where(x =>
        {
            var inDay = (x.ActualCheckInTime ?? x.CheckInTime).Date;
            var outDay = (x.ActualCheckOutTime ?? x.CheckOutTime).Date;
            return inDay == outDay ? inDay >= first && inDay <= last : inDay <= last && outDay > first;
        }).ToList();
        var nonLodging = await _declarations.FindNonLodgingRoomIdsAsync(stays.Select(x => x.Id).ToList(), ct);
        stays.RemoveAll(x => nonLodging.Contains(x.Id));                                                   // R-07-01-52: loại «Không lưu trú» không vào danh sách giao công an
        var roomCodes = await RoomCodesAsync(stays.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value), ct);
        var roomFilter = command.RoomCode?.Trim();
        if (!string.IsNullOrEmpty(roomFilter))
            stays = stays.Where(x => x.RoomId is { } r && string.Equals(roomCodes.GetValueOrDefault(r)?.Trim(), roomFilter, StringComparison.OrdinalIgnoreCase)).ToList();
        if (stays.Count == 0) return ([], null);

        var stayIds = stays.Select(x => x.Id).ToList();
        var arrivedAt = stays.ToDictionary(x => x.Id, x => x.ActualCheckInTime);
        var guests = (await _roomGuests.GetAllAsync(x => stayIds.Contains(x.ReservationRoomId), ct))
            .Where(x => x.CheckOutTime is not { } left || left.Date >= first)                                // R-07-07-6
            .Where(x => !DeclarationRules.LeftBeforeArrival(x.CheckInTime, x.CheckOutTime, x.CreatedDate, arrivedAt[x.ReservationRoomId]))   // R-07-07-36: đã gỡ trước khi nhận phòng = chưa từng lưu trú
            .GroupBy(x => (x.ReservationRoomId, x.CustomerId)).Select(g => g.OrderByDescending(x => x.CheckInTime).ThenByDescending(x => x.Id).First()).ToList();   // nhiều dòng còn lại ⇒ lần gán MỚI NHẤT, cùng thứ tự với bước làm mới hồ sơ
        Dictionary<int, Customer> customers;
        try
        {
            customers = new Dictionary<int, Customer>();
            foreach (var chunk in guests.Select(x => x.CustomerId).Distinct().OrderBy(x => x).Chunk(DeclarationRefresher.CustomerChunk))
            {
                var part = chunk.ToList();
                var found = await _customers.SearchAsync(predicate: x => part.Contains(x.Id), select: x => new Customer
                {
                    Id = x.Id, HotelId = x.HotelId, FullName = x.FullName, NationalityId = x.NationalityId, Sex = x.Sex, Birthday = x.Birthday, Address = x.Address,
                    IdentificationType = x.IdentificationType, IdentificationCard = x.IdentificationCard, IsAnonymized = x.IsAnonymized,
                }, cancellationToken: ct);
                foreach (var c in found) customers[c.Id] = c;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Không đọc được hồ sơ khách cho danh sách khách lưu trú");
            return (null, "Không đọc được hồ sơ khách. Hãy bấm Xem để thử lại.");                         // R-07-07-26
        }

        var nationalities = await NationalitiesAsync(ct);
        var settings = await SettingsAsync(ct);
        var now = await ActualNowAsync(ct);   // R-07-04-16: chữ «(quá hạn)» so hạn theo giờ nghiệp vụ; tên file / PrintedAt vẫn giờ thật
        var declarations = (await _declarations.GetAllAsync(x => stayIds.Contains(x.ReservationRoomId) && !x.IsObsolete && x.CustomerId != null, ct))
            .GroupBy(x => (x.ReservationRoomId, x.CustomerId!.Value)).ToDictionary(g => g.Key, g => g.First());
        var stayById = stays.ToDictionary(x => x.Id);

        var rows = new List<(string RoomCode, string Name, int CustomerId, DeclarationGuestListRowDTO Row)>();
        foreach (var guest in guests)
        {
            var stay = stayById[guest.ReservationRoomId];
            customers.TryGetValue(guest.CustomerId, out var customer);
            Nationality? nationality = customer is not null && nationalities.TryGetValue(customer.NationalityId, out var n) ? n : null;
            if (!MatchesNationality(command.NationalityKind, nationality)) continue;                          // R-07-07-12

            declarations.TryGetValue((guest.ReservationRoomId, guest.CustomerId), out var declaration);
            var (state, statusText) = DeclarationStatusOf(declaration, nationalities, settings, stay.Status, now);
            if (command.DeclarationState is { } wanted && wanted != state) continue;                         // R-07-07-14, 15

            var code = stay.RoomId is { } roomId ? roomCodes.GetValueOrDefault(roomId) ?? string.Empty : string.Empty;
            var departure = guest.CheckOutTime ?? (stay.Status == EReservationRoomStatus.Checkout ? stay.ActualCheckOutTime ?? stay.StatusDateSystem?.ToDateTime(TimeOnly.MinValue) : stay.CheckOutTime);
            var row = new DeclarationGuestListRowDTO
            {
                RoomCode = code,
                CustomerId = guest.CustomerId,
                FullName = customer is null ? "Không đọc được hồ sơ khách" : customer.IsAnonymized ? DeclarationRules.AnonymizedName : customer.FullName,   // R-07-07-20, 21
                Sex = customer?.Sex.ToDisplayName(),
                Birthday = customer is { IsAnonymized: false, Birthday: { } born } ? DateOnly.FromDateTime(born) : null,
                Address = customer is { IsAnonymized: false } ? customer.Address : null,
                NationalityName = nationality?.Name,
                IdentificationText = IdentificationTextOf(customer, guest.NoIdDocument, maskNumbers),                       // R-07-07-22
                ArrivalDate = DateOnly.FromDateTime(stay.ActualCheckInTime ?? stay.CheckInTime),               // R-07-07-17
                DepartureDate = departure is { } d ? DateOnly.FromDateTime(d) : null,                          // R-07-07-18
                DepartureIsPlanned = guest.CheckOutTime is null && stay.Status == EReservationRoomStatus.Checkin,
                DeclarationStatusText = statusText,
            };
            rows.Add((code, row.FullName, guest.CustomerId, row));
        }

        var ordered = rows.OrderBy(x => NaturalKey(x.RoomCode), StringComparer.Ordinal)
            .ThenBy(x => x.Name, StringComparer.Create(_vi, ignoreCase: true))
            .ThenBy(x => x.CustomerId)
            .Select(x => x.Row).ToList();
        for (var i = 0; i < ordered.Count; i++) ordered[i].Sequence = i + 1;                                 // R-07-07-9: STT liên tục
        return (ordered, null);
    }

    /// <summary>Hàm làm gì: số phòng theo Id. Tham số: Id phòng; token huỷ. Trả về: từ điển. Tác dụng phụ: một lần đọc.</summary>
    /// <param name="roomIds">Id phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số phòng theo Id.</returns>
    private async Task<Dictionary<int, string>> RoomCodesAsync(IEnumerable<int> roomIds, CancellationToken ct)
    {
        var ids = roomIds.Distinct().ToList();
        return ids.Count == 0 ? [] : (await _rooms.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);
    }

    /// <summary>Hàm làm gì: lọc quốc tịch (0 Tất cả · 1 Trong nước · 2 Nước ngoài — R-07-07-12; không tra được chỉ hiện ở Tất cả). Tham số: loại; quốc tịch. Trả về: có khớp. Tác dụng phụ: không.</summary>
    /// <param name="kind">Loại lọc.</param>
    /// <param name="nationality">Quốc tịch của khách.</param>
    /// <returns>Khớp.</returns>
    private static bool MatchesNationality(byte? kind, Nationality? nationality) => kind switch
    {
        1 => nationality is { IsMainCurrency: true },
        2 => nationality is { IsMainCurrency: false },
        _ => true,
    };

    /// <summary>
    /// Hàm làm gì: trạng thái khai báo hiển thị của một khách (R-07-07-14, 15): 0 Chưa đủ · 1 Chờ khai báo (Sẵn sàng / Đã xuất) · 2 Đã khai báo · 3 Lỗi · 4 Chưa có hồ sơ; quá hạn thêm « (quá hạn)».
    /// Tham số: hồ sơ (có thể trống); quốc tịch; cấu hình; trạng thái phòng-đơn; giờ. Trả về: (mã nhóm, chữ). Tác dụng phụ: không.
    /// </summary>
    /// <param name="row">Hồ sơ còn hiệu lực.</param>
    /// <param name="nationalities">Quốc tịch.</param>
    /// <param name="settings">Cấu hình.</param>
    /// <param name="stayStatus">Trạng thái phòng-đơn.</param>
    /// <param name="now">Giờ hiện tại.</param>
    /// <returns>Mã nhóm và chữ hiển thị.</returns>
    private static (byte State, string Text) DeclarationStatusOf(StayDeclaration? row, IReadOnlyDictionary<int, Nationality> nationalities, DeclarationSettingValues settings, EReservationRoomStatus stayStatus, DateTime now)
    {
        if (row is null) return (4, "Chưa có hồ sơ");
        var (state, text) = row.Status switch
        {
            EStayDeclarationStatus.Incomplete => ((byte)0, "Chưa đủ"),
            EStayDeclarationStatus.Ready or EStayDeclarationStatus.Exported => ((byte)1, "Chờ khai báo"),
            EStayDeclarationStatus.Declared => ((byte)2, "Đã khai báo"),
            _ => ((byte)3, "Lỗi"),
        };
        if (row.Status == EStayDeclarationStatus.Declared || row.IsPersonalDataCleared || row.CheckinRevertedAt is not null) return (state, text);
        bool? main = row.NationalityId is { } nid && nationalities.TryGetValue(nid, out var n) ? n.IsMainCurrency : null;
        var deadline = DeclarationRules.Deadline(row.DeadlineBasisAt, DeclarationRules.GuestKind(row.CustomerId, main), false, settings);
        var overdue = DeclarationRules.DeadlineState(row.Status, deadline, DeclarationRules.IsOverdueExempt(row.NoIdDocument, row.MissingCodes, stayStatus), now) == 0;
        return (state, overdue ? text + " (quá hạn)" : text);
    }

    /// <summary>Hàm làm gì: ô «Loại và số giấy tờ» (R-07-07-22). Tham số: khách (trống = không đọc được); cờ không giấy tờ. Trả về: chữ. Tác dụng phụ: không.</summary>
    /// <param name="customer">Khách.</param>
    /// <param name="noIdDocument">Cờ không giấy tờ.</param>
    /// <returns>Chữ hiển thị.</returns>
    private static string IdentificationTextOf(Customer? customer, bool noIdDocument, bool mask)
    {
        if (customer is null || customer.IsAnonymized) return string.Empty;
        if (!string.IsNullOrWhiteSpace(customer.IdentificationCard))
        {
            var number = mask ? IdentityNumberMask.Apply(customer.IdentificationCard) : customer.IdentificationCard;
            return customer.IdentificationType is { } type ? $"{type.ToDisplayName()}: {number}" : number!;
        }
        return noIdDocument ? "Không có giấy tờ" : string.Empty;
    }

    /// <summary>Hàm làm gì: khoá sắp theo thứ tự tự nhiên (phòng 2 trước 10 và 201): đệm mỗi dãy chữ số tới 10 ký tự. Tham số: số phòng. Trả về: khoá. Tác dụng phụ: không.</summary>
    /// <param name="code">Số phòng.</param>
    /// <returns>Khoá sắp.</returns>
    private static string NaturalKey(string code) => _digits.Replace(code.Trim().ToUpperInvariant(), m => m.Value.PadLeft(10, '0'));

    /// <summary>
    /// Hàm làm gì: ghi MỘT dòng nhật ký thao tác (R-07-07-32, 33: khoảng ngày, bộ lọc, số dòng — KHÔNG dữ liệu cá nhân) và LƯU ngay; lỗi ⇒ false (R-07-07-34).
    /// Tham số: tên thao tác kèm mã truy vết; lệnh; số dòng; token huỷ. Trả về: ghi được. Tác dụng phụ: một dòng <c>adm.Log</c>.
    /// </summary>
    /// <param name="operation">Tên thao tác.</param>
    /// <param name="command">Lệnh.</param>
    /// <param name="count">Số dòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ghi được.</returns>
    private async Task<bool> TryLogGuestListAsync(string operation, DeclarationGuestListCommand command, int count, CancellationToken ct)
    {
        try
        {
            var (from, to) = GuestRange(command);
            var nationality = command.NationalityKind switch { 1 => "Trong nước", 2 => "Nước ngoài", _ => "Tất cả" };
            var state = command.DeclarationState switch { 0 => "Chưa đủ", 1 => "Chờ khai báo", 2 => "Đã khai báo", 3 => "Lỗi", 4 => "Chưa có hồ sơ", _ => "Tất cả" };
            var room = string.IsNullOrWhiteSpace(command.RoomCode) ? "Tất cả" : command.RoomCode.Trim();
            await _logService.AddLogAsync("Declaration", 0,
                $"{operation}: ngày {from:dd/MM/yyyy} – {to:dd/MM/yyyy}; quốc tịch {nationality}; trạng thái khai báo {state}; số phòng {room}; {count} khách");
            await _declarations.SaveChangesAsync(ct);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Không ghi được nhật ký thao tác danh sách khách lưu trú");
            return false;
        }
    }
}
