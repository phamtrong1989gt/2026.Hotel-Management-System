using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Modules.Category.Domain;
using PTCore.Modules.Category.Persistence;
using PTCore.Modules.Identity.Persistence;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Cài đặt <see cref="IDeclarationService"/> (module #37, F-07-01, 02, 03, 04, 06, 07) — tệp này giữ hàm dựng và các hàm dùng chung; mỗi nhóm chức năng ở một tệp partial
/// (<c>.Read</c>, <c>.Refresh</c>, <c>.Export</c>, <c>.Process</c>, <c>.GuestList</c>). Mọi đọc / ghi qua repository CÓ PHẠM VI khách sạn (H1); KHÔNG tiêm <c>IPmsDbContext</c>.
/// </summary>
public partial class DeclarationService : IDeclarationService
{
    /// <summary>Tên đối tượng nhật ký (= controller).</summary>
    public const string LogObject = "Declaration";

    private static readonly string[] _sortableFields = ["ArrivedAt", "FullName", "Status", "Id"];

    private readonly ILogger _logger;
    private readonly IStayDeclarationRepository _declarations;
    private readonly IStayDeclarationHistoryRepository _history;
    private readonly IStayDeclarationExportRepository _exports;
    private readonly IStayDeclarationSettingRepository _settings;
    private readonly IReservationRoomRepository _reservationRooms;
    private readonly IReservationRoomCustomerRepository _roomGuests;
    private readonly IReservationRepository _reservations;
    private readonly ICustomerRepository _customers;
    private readonly IRoomRepository _rooms;
    private readonly IHotelRepository _hotels;
    private readonly INationalityRepository _nationalities;
    private readonly ITimeSystemView _timeSystem;
    private readonly IHotelContext _hotelContext;
    private readonly ILogService _logService;
    private readonly ICurrentUserService _currentUser;
    private readonly ITransactionExecutor _transaction;
    private readonly IExportService _export;
    private readonly IDeclarationFileStore _files;
    private readonly IDeclarationRowLock _rowLock;
    private readonly IUserRepository _users;
    private readonly ICommandRequestRepository _requests;
    private readonly CommandRequestGuard _guard;

    /// <summary>
    /// Hàm làm gì: khởi tạo dịch vụ. Tham số: repository của module (hồ sơ, lịch sử, lô, cấu hình) và CHỈ ĐỌC của module khác (phòng-đơn, khách trong phòng, đơn, khách, phòng, khách sạn, quốc tịch của lõi),
    /// sổ lệnh, ngày hệ thống (VW-01), ngữ cảnh khách sạn, nhật ký, người dùng, giao dịch, xuất Excel, kho tệp tạm. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="logger">Log.</param>
    /// <param name="declarations">Hồ sơ khai báo.</param>
    /// <param name="history">Lịch sử trạng thái.</param>
    /// <param name="exports">Lô xuất.</param>
    /// <param name="settings">Cấu hình khai báo (#36).</param>
    /// <param name="reservationRooms">Phòng-đơn (chỉ đọc).</param>
    /// <param name="roomGuests">Khách trong phòng (chỉ đọc).</param>
    /// <param name="reservations">Đơn (chỉ đọc).</param>
    /// <param name="customers">Khách (chỉ đọc).</param>
    /// <param name="rooms">Phòng (chỉ đọc).</param>
    /// <param name="hotels">Khách sạn (chỉ đọc).</param>
    /// <param name="nationalities">Quốc tịch của lõi (chỉ đọc).</param>
    /// <param name="requests">Sổ lệnh chống gửi trùng.</param>
    /// <param name="timeSystem">Ngày hệ thống (VW-01).</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="logService">Nhật ký.</param>
    /// <param name="currentUser">Người dùng hiện tại.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="export">Xuất Excel của lõi.</param>
    /// <param name="files">Kho tệp tạm.</param>
    /// <param name="rowLock">Khoá hàng hồ sơ / khách (A-130).</param>
    public DeclarationService(
        ILogger<DeclarationService> logger,
        IStayDeclarationRepository declarations,
        IStayDeclarationHistoryRepository history,
        IStayDeclarationExportRepository exports,
        IStayDeclarationSettingRepository settings,
        IReservationRoomRepository reservationRooms,
        IReservationRoomCustomerRepository roomGuests,
        IReservationRepository reservations,
        ICustomerRepository customers,
        IRoomRepository rooms,
        IHotelRepository hotels,
        INationalityRepository nationalities,
        ICommandRequestRepository requests,
        ITimeSystemView timeSystem,
        IHotelContext hotelContext,
        ILogService logService,
        ICurrentUserService currentUser,
        ITransactionExecutor transaction,
        IExportService export,
        IDeclarationFileStore files,
        IDeclarationRowLock rowLock,
        IUserRepository users)
    {
        _logger = logger;
        _declarations = declarations;
        _history = history;
        _exports = exports;
        _settings = settings;
        _reservationRooms = reservationRooms;
        _roomGuests = roomGuests;
        _reservations = reservations;
        _customers = customers;
        _rooms = rooms;
        _hotels = hotels;
        _nationalities = nationalities;
        _timeSystem = timeSystem;
        _hotelContext = hotelContext;
        _logService = logService;
        _currentUser = currentUser;
        _transaction = transaction;
        _export = export;
        _files = files;
        _rowLock = rowLock;
        _users = users;
        _requests = requests;
        _guard = new CommandRequestGuard(requests, transaction, logger);
    }

    /// <summary>Hàm làm gì: dựng bộ làm mới chung trên CÙNG repository / giao dịch của dịch vụ. Trả về: bộ làm mới. Tác dụng phụ: không.</summary>
    /// <returns>Bộ làm mới.</returns>
    private DeclarationRefresher Refresher() => new(_declarations, _history, _reservationRooms, _roomGuests, _customers, _nationalities, _settings, _transaction, _rowLock, _currentUser.UserId);

    /// <summary>Hàm làm gì: cấu hình khai báo của khách sạn, chưa có hàng ⇒ mặc định (R-07-04-7). Tham số: token huỷ. Trả về: bảy giá trị. Tác dụng phụ: một lần đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Cấu hình.</returns>
    private async Task<DeclarationSettingValues> SettingsAsync(CancellationToken ct)
    {
        var row = await _settings.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);
        return row is null ? DeclarationSettingDefaults.Values : DeclarationSettingValues.From(row);
    }

    /// <summary>Hàm làm gì: toàn bộ quốc tịch của lõi theo Id (kể cả ngừng dùng — R-07-01-13). Tham số: token huỷ. Trả về: từ điển. Tác dụng phụ: một lần đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Quốc tịch theo Id.</returns>
    private async Task<Dictionary<int, Nationality>> NationalitiesAsync(CancellationToken ct)
        => (await _nationalities.GetAllAsync(x => x.Id > 0, ct)).GroupBy(x => x.Id).ToDictionary(g => g.Key, g => g.First());

    /// <summary>
    /// Hàm làm gì: dựng điều kiện lọc từ lệnh tìm (khoảng ngày, loại khách, chuỗi tìm, sắp xếp). Tham số: lệnh; quốc tịch; có lấy điều kiện trạng thái không.
    /// Trả về: điều kiện, hoặc (null, thông điệp, ô lỗi). Tác dụng phụ: không.
    /// </summary>
    /// <param name="command">Lệnh tìm.</param>
    /// <param name="nationalities">Quốc tịch theo Id.</param>
    /// <param name="withStatus">Lấy điều kiện trạng thái của lệnh.</param>
    /// <returns>Điều kiện hoặc lỗi.</returns>
    private static (StayDeclarationFilter? Filter, string? Error, string? Field) BuildFilter(DeclarationSearchCommand command, IReadOnlyDictionary<int, Nationality> nationalities, bool withStatus)
    {
        var keyword = command.Keyword?.Trim();
        if (keyword is { Length: > DeclarationRules.KeywordMaxLength })
            return (null, "Ô tìm tối đa 100 ký tự", nameof(command.Keyword));
        if (command.ArrivalDateFrom is { } from && command.ArrivalDateTo is { } to && from.Date > to.Date)
            return (null, DeclarationRules.MsgRangeInverted, nameof(command.ArrivalDateFrom));

        var filter = new StayDeclarationFilter
        {
            Statuses = withStatus && command.Status.Count > 0 ? command.Status : null,
            ArrivalFrom = command.ArrivalDateFrom?.Date,
            ArrivalToExclusive = command.ArrivalDateTo?.Date.AddDays(1),
            IncludeObsolete = command.ShowObsolete == true,
            OnlyCheckinReverted = command.OnlyCheckinReverted == true,
            ExportId = command.ExportId,
            Keyword = string.IsNullOrEmpty(keyword) ? null : keyword,
            SortBy = NullIfEmpty(ListStandard.ValidateSortBy(command.SortBy, _sortableFields)),
            Ascending = ListStandard.IsAscending(command.SortType),
        };
        return (ApplyGuestKind(filter, command.GuestKind, nationalities), null, null);
    }

    /// <summary>Hàm làm gì: thêm điều kiện loại khách (0 Việt Nam · 1 Nước ngoài · 2 Chưa có khách — R-07-01-15, tính từ cờ nội tệ, KHÔNG so mã). Tham số: điều kiện; loại; quốc tịch. Trả về: điều kiện mới. Tác dụng phụ: không.</summary>
    /// <param name="filter">Điều kiện.</param>
    /// <param name="guestKind">Loại khách.</param>
    /// <param name="nationalities">Quốc tịch theo Id.</param>
    /// <returns>Điều kiện có loại khách.</returns>
    private static StayDeclarationFilter ApplyGuestKind(StayDeclarationFilter filter, byte? guestKind, IReadOnlyDictionary<int, Nationality> nationalities) => guestKind switch
    {
        0 => filter with { NationalityIds = nationalities.Values.Where(x => x.IsMainCurrency).Select(x => x.Id).ToList() },
        1 => filter with { NationalityIds = nationalities.Values.Where(x => !x.IsMainCurrency).Select(x => x.Id).ToList() },
        2 => filter with { NoGuestOnly = true },
        _ => filter,
    };

    /// <summary>Hàm làm gì: chuỗi rỗng ⇒ null. Tham số: chuỗi. Trả về: chuỗi hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="value">Chuỗi.</param>
    /// <returns>Chuỗi hoặc null.</returns>
    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    /// <summary>
    /// Hàm làm gì: dựng dòng lưới từ hồ sơ — số phòng, mã đặt phòng, lô gần nhất, loại khách, hạn / quá hạn (F-07-04), lời nhắc ngày sinh (R-07-01-42); hồ sơ đã dọn hiện «ĐÃ ẨN DANH».
    /// Tham số: hồ sơ; quốc tịch; cấu hình; giờ hiện tại; token huỷ. Trả về: dòng lưới theo thứ tự vào. Tác dụng phụ: đọc theo lô (phòng, đơn, lô, phòng-đơn, khách).
    /// </summary>
    /// <param name="rows">Hồ sơ.</param>
    /// <param name="nationalities">Quốc tịch theo Id.</param>
    /// <param name="settings">Cấu hình.</param>
    /// <param name="now">Giờ hiện tại (UTC+7).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng lưới.</returns>
    private async Task<List<DeclarationItemDTO>> ToItemsAsync(IReadOnlyList<StayDeclaration> rows, IReadOnlyDictionary<int, Nationality> nationalities, DeclarationSettingValues settings, DateTime now, CancellationToken ct)
    {
        if (rows.Count == 0) return [];
        var roomIds = rows.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value).Distinct().ToList();
        var reservationIds = rows.Select(x => x.ReservationId).Distinct().ToList();
        var exportIds = rows.Where(x => x.LastExportId != null).Select(x => x.LastExportId!.Value).Distinct().ToList();
        var stayIds = rows.Select(x => x.ReservationRoomId).Distinct().ToList();

        var codes = roomIds.Count == 0 ? [] : (await _rooms.GetAllAsync(x => roomIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Code);
        var bookings = (await _reservations.SearchAsync(predicate: x => reservationIds.Contains(x.Id), select: x => new Reservation { Id = x.Id, BookingReference = x.BookingReference }, cancellationToken: ct))
            .ToDictionary(x => x.Id, x => x.BookingReference);
        var exports = exportIds.Count == 0 ? [] : (await _exports.GetAllAsync(x => exportIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.CreatedDate);
        var stayStatus = (await _reservationRooms.SearchAsync(predicate: x => stayIds.Contains(x.Id), select: x => new ReservationRoom { Id = x.Id, Status = x.Status }, cancellationToken: ct))
            .ToDictionary(x => x.Id, x => x.Status);
        var birthdays = await BirthdaysForHintAsync(rows, ct);

        return rows.Select(row => ToItem(row, codes, bookings, exports, stayStatus, birthdays, nationalities, settings, now)).ToList();
    }

    /// <summary>
    /// Hàm làm gì: ngày sinh của các khách thuộc diện nhắc (R-07-01-42: tick «Không có giấy tờ», thiếu số giấy tờ) — đọc ba cột (Id, HotelId, Birthday); lỗi đọc ⇒ không nhắc, các cột khác giữ nguyên.
    /// Tham số: hồ sơ của trang; token huỷ. Trả về: «mã khách → ngày sinh». Tác dụng phụ: một lần đọc.
    /// </summary>
    /// <param name="rows">Hồ sơ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngày sinh theo khách; null khi đọc lỗi.</returns>
    private async Task<Dictionary<int, DateTime?>?> BirthdaysForHintAsync(IReadOnlyList<StayDeclaration> rows, CancellationToken ct)
    {
        var ids = rows.Where(x => x.CustomerId != null && !x.IsPersonalDataCleared && x.NoIdDocument
                                  && StayDeclarationMissingCodes.Split(x.MissingCodes).Contains(StayDeclarationMissingCodes.NoIdNumber))
            .Select(x => x.CustomerId!.Value).Distinct().ToList();
        if (ids.Count == 0) return [];
        try
        {
            var found = await _customers.SearchAsync(predicate: x => ids.Contains(x.Id), select: x => new Customer { Id = x.Id, HotelId = x.HotelId, Birthday = x.Birthday }, cancellationToken: ct);
            return found.ToDictionary(x => x.Id, x => x.Birthday);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Không đọc được ngày sinh để nhắc ở danh sách khai báo — bỏ lời nhắc");
            return null;
        }
    }

    /// <summary>Hàm làm gì: dựng MỘT dòng lưới. Tham số: hồ sơ và các bảng tra đã nạp. Trả về: dòng. Tác dụng phụ: không.</summary>
    /// <param name="row">Hồ sơ.</param>
    /// <param name="codes">Số phòng.</param>
    /// <param name="bookings">Mã đặt phòng.</param>
    /// <param name="exports">Ngày tạo lô.</param>
    /// <param name="stayStatus">Trạng thái phòng-đơn.</param>
    /// <param name="birthdays">Ngày sinh để nhắc (null = đọc lỗi).</param>
    /// <param name="nationalities">Quốc tịch.</param>
    /// <param name="settings">Cấu hình.</param>
    /// <param name="now">Giờ hiện tại.</param>
    /// <returns>Dòng lưới.</returns>
    private static DeclarationItemDTO ToItem(
        StayDeclaration row, IReadOnlyDictionary<int, string> codes, IReadOnlyDictionary<int, string> bookings, IReadOnlyDictionary<int, DateTime> exports,
        IReadOnlyDictionary<int, EReservationRoomStatus> stayStatus, IReadOnlyDictionary<int, DateTime?>? birthdays, IReadOnlyDictionary<int, Nationality> nationalities,
        DeclarationSettingValues settings, DateTime now)
    {
        var item = new DeclarationItemDTO();
        Fill(item, row, codes, bookings, exports, stayStatus, birthdays, nationalities, settings, now);
        return item;
    }

    /// <summary>Hàm làm gì: chép cột của hồ sơ + cột tính vào <paramref name="item"/> (dùng chung cho dòng lưới và chi tiết). Tham số: đích; hồ sơ; các bảng tra. Trả về: không. Tác dụng phụ: sửa đích.</summary>
    /// <param name="item">Đích.</param>
    /// <param name="row">Hồ sơ.</param>
    /// <param name="codes">Số phòng.</param>
    /// <param name="bookings">Mã đặt phòng.</param>
    /// <param name="exports">Ngày tạo lô.</param>
    /// <param name="stayStatus">Trạng thái phòng-đơn.</param>
    /// <param name="birthdays">Ngày sinh để nhắc.</param>
    /// <param name="nationalities">Quốc tịch.</param>
    /// <param name="settings">Cấu hình.</param>
    /// <param name="now">Giờ hiện tại.</param>
    private static void Fill(
        DeclarationItemDTO item, StayDeclaration row, IReadOnlyDictionary<int, string> codes, IReadOnlyDictionary<int, string> bookings, IReadOnlyDictionary<int, DateTime> exports,
        IReadOnlyDictionary<int, EReservationRoomStatus> stayStatus, IReadOnlyDictionary<int, DateTime?>? birthdays, IReadOnlyDictionary<int, Nationality> nationalities,
        DeclarationSettingValues settings, DateTime now)
    {
        Nationality? nationality = row.NationalityId is { } nid && nationalities.TryGetValue(nid, out var found) ? found : null;
        var missing = StayDeclarationMissingCodes.Split(row.MissingCodes);
        var exempt = row.CustomerId != null && row.NoIdDocument && string.IsNullOrWhiteSpace(row.IdentificationCard) && !missing.Contains(StayDeclarationMissingCodes.NoIdNumber);
        var kind = DeclarationRules.GuestKind(row.CustomerId, nationality?.IsMainCurrency);
        var deadline = DeclarationRules.Deadline(row.DeadlineBasisAt, kind, row.CustomerId is null, settings);
        var overdueExempt = DeclarationRules.IsOverdueExempt(row.NoIdDocument, row.MissingCodes, stayStatus.TryGetValue(row.ReservationRoomId, out var st) ? st : null);
        var state = DeclarationRules.DeadlineState(row.Status, deadline, overdueExempt, now);

        item.Id = row.Id;
        item.ReservationId = row.ReservationId;
        item.ReservationRoomId = row.ReservationRoomId;
        item.CustomerId = row.CustomerId;
        item.BookingReference = bookings.GetValueOrDefault(row.ReservationId);
        item.RoomId = row.RoomId;
        item.RoomCode = row.RoomId is { } roomId ? codes.GetValueOrDefault(roomId) : null;
        item.FullName = DisplayName(row);
        item.NationalityId = row.NationalityId;
        item.NationalityCode = row.NationalityCode;
        item.NationalityName = nationality?.Name;
        item.GuestKind = kind;
        item.IdentificationType = row.IdentificationType;
        item.IdentificationTypeName = row.CustomerId is null ? null : DeclarationRules.IdentificationTypeName(row.IdentificationType, row.NoIdDocument, row.IdentificationCard, exempt, settings.NoIdAgeThreshold);
        item.IdentificationCard = row.IsPersonalDataCleared ? null : row.IdentificationCard;
        item.NoIdDocument = row.NoIdDocument;
        item.ArrivedAt = row.ArrivedAt;
        item.DepartedOn = row.DepartedOn;
        item.Status = row.Status;
        item.MissingCodes = row.MissingCodes;
        item.MissingLabels = missing.Select(StayDeclarationMissingCodes.Label).ToList();
        item.Deadline = row.Status == EStayDeclarationStatus.Declared ? null : deadline;
        item.DeadlineState = state;
        item.MinutesOverdue = deadline is { } due && row.Status != EStayDeclarationStatus.Declared && !overdueExempt ? (int)Math.Floor((now - due).TotalMinutes) : null;
        item.IsOverdue = state == 0 && !row.IsObsolete && !row.IsPersonalDataCleared && row.CheckinRevertedAt is null;
        item.CanExport = DeclarationRules.CanExport(row);
        item.CanConfirm = DeclarationRules.CanConfirm(row);
        item.CanReportError = DeclarationRules.CanReportError(row);
        item.CanRetry = DeclarationRules.CanRetry(row);
        item.CanRedeclare = DeclarationRules.CanRedeclare(row);
        item.LastExportId = row.LastExportId;
        item.LastExportedAt = row.LastExportId is { } exportId && exports.TryGetValue(exportId, out var exportedAt) ? exportedAt : null;
        item.Note = row.Note;
        item.IsCheckinReverted = row.CheckinRevertedAt is not null;
        item.IsObsolete = row.IsObsolete;
        item.IsPersonalDataCleared = row.IsPersonalDataCleared;
        item.ErrorCode = row.ErrorCode;
        item.ErrorMessage = row.ErrorMessage;
        item.DeclaredAt = row.DeclaredAt;
        item.ContentVersion = row.ContentVersion;
        item.ExportedContentVersion = row.ExportedContentVersion;
        item.BirthdayHint = birthdays is not null && row.CustomerId is { } cid && birthdays.TryGetValue(cid, out var birthday) && birthday is null
            ? $"Nhập ngày sinh để được miễn giấy tờ (nếu dưới {settings.NoIdAgeThreshold} tuổi)"
            : null;
    }

    /// <summary>Hàm làm gì: tên hiển thị của hồ sơ (đã dọn ⇒ tên ẩn danh; dòng thiếu khách ⇒ nhãn). Tham số: hồ sơ. Trả về: tên. Tác dụng phụ: không.</summary>
    private static string? DisplayName(StayDeclaration row)
        => row.IsPersonalDataCleared ? DeclarationRules.AnonymizedName
            : row.CustomerId is null ? StayDeclarationMissingCodes.Label(StayDeclarationMissingCodes.NoGuest)
            : row.FullName;

    /// <summary>Hàm làm gì: tên người dùng theo mã (0 = Hệ thống). Tham số: các mã; token huỷ. Trả về: từ điển mã → tên. Tác dụng phụ: một lần đọc.</summary>
    private async Task<Dictionary<int, string>> UserNamesAsync(IEnumerable<int> userIds, CancellationToken ct)
    {
        var wanted = userIds.Where(x => x > 0).Distinct().ToList();
        var names = new Dictionary<int, string> { [0] = "Hệ thống" };
        if (wanted.Count == 0) return names;
        var users = await _users.GetAllAsync(x => wanted.Contains(x.Id), ct);
        foreach (var user in users)
            names[user.Id] = string.IsNullOrWhiteSpace(user.DisplayName) ? user.UserName ?? user.Id.ToString(CultureInfo.InvariantCulture) : user.DisplayName;
        return names;
    }

    /// <summary>Hàm làm gì: dựng DTO của lô (R-07-02-22: <c>CanDownload</c>). Tham số: lô; giờ hiện tại. Trả về: DTO. Tác dụng phụ: không.</summary>
    /// <param name="batch">Lô.</param>
    /// <param name="now">Giờ hiện tại THẬT của đồng hồ (hạn file so theo giờ thật, KHÔNG phải giờ nghiệp vụ của hồ sơ).</param>
    /// <returns>DTO lô.</returns>
    private static DeclarationExportBatchDTO ToBatchDto(StayDeclarationExport batch, DateTime now) => new()
    {
        Id = batch.Id,
        ArrivalDateFrom = batch.ArrivalDateFrom,
        ArrivalDateTo = batch.ArrivalDateTo,
        RowCount = batch.RowCount,
        FailedCount = batch.FailedCount,
        FormatCode = batch.FormatCode,
        FileName = batch.FileName,
        FileExpiresAt = batch.FileExpiresAt,
        FileDeletedAt = batch.FileDeletedAt,
        Result = batch.Result,
        ErrorMessage = batch.ErrorMessage,
        CreatedDate = batch.CreatedDate,
        CreatedUser = batch.CreatedUser,
        CanDownload = CanDownload(batch, now),
    };

    /// <summary>Hàm làm gì: lô còn tải được file (R-07-02-22). Tham số: lô; giờ. Trả về: true khi Thành công / Thành công một phần, chưa xoá, còn hạn. Tác dụng phụ: không.</summary>
    /// <param name="batch">Lô.</param>
    /// <param name="now">Giờ hiện tại THẬT của đồng hồ (so với <c>FileExpiresAt</c>, R-07-02-22).</param>
    /// <returns>Tải được.</returns>
    private static bool CanDownload(StayDeclarationExport batch, DateTime now)
        => batch.Result is EStayDeclarationExportResult.Succeeded or EStayDeclarationExportResult.PartiallySucceeded
           && batch.FileName is not null && batch.FileDeletedAt is null && batch.FileExpiresAt is { } expires && now < expires;

    /// <summary>Hàm làm gì: thêm MỘT dòng lịch sử (chỉ mã — R-07-01-23). Tham số: hồ sơ; từ; đến; nguyên nhân; lô; chi tiết; giờ; token huỷ. Trả về: tác vụ. Tác dụng phụ: thêm dòng (chưa lưu).</summary>
    /// <param name="row">Hồ sơ.</param>
    /// <param name="from">Trạng thái trước.</param>
    /// <param name="to">Trạng thái sau.</param>
    /// <param name="trigger">Mã nguyên nhân.</param>
    /// <param name="exportId">Lô liên quan.</param>
    /// <param name="detail">Chi tiết (mã).</param>
    /// <param name="now">Giờ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ.</returns>
    private Task AddHistoryAsync(StayDeclaration row, EStayDeclarationStatus? from, EStayDeclarationStatus to, string trigger, int? exportId, string? detail, DateTime now, CancellationToken ct)
        => _history.AddAsync(new StayDeclarationHistory
        {
            StayDeclarationId = row.Id, FromStatus = from, ToStatus = to, Trigger = trigger, ExportId = exportId, Detail = detail, CreatedDate = now, CreatedUser = _currentUser.UserId,
        }, ct);

    /// <summary>Hàm làm gì: chuỗi «Trạng thái: cũ → mới» của nhật ký (R-07-03-21; cột không phải dữ liệu cá nhân). Tham số: từ; đến. Trả về: chuỗi. Tác dụng phụ: không.</summary>
    /// <param name="from">Trạng thái trước.</param>
    /// <param name="to">Trạng thái sau.</param>
    /// <returns>Chuỗi nhật ký.</returns>
    private static string StatusChange(EStayDeclarationStatus from, EStayDeclarationStatus to) => $"Trạng thái: {from.ToDisplayName()} → {to.ToDisplayName()}";
}
