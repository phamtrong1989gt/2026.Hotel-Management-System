using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;
using PTCore.Modules.Category.Persistence;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// BƯỚC LÀM MỚI CHUNG của hồ sơ khai báo (K43 + K44 — F-07-01 R-07-01-4…23, 25…29, 51, 53), module #37: đọc phòng-đơn → khách trong phòng → khách → quốc tịch rồi lập / cập nhật hồ sơ của MỘT nhóm phòng-đơn
/// trong MỘT giao dịch (TX-17). Dữ liệu lấy từ bảng nguồn, KHÔNG tin payload sự kiện (R-07-01-10); chỉ đọc bảng của module khác (R-07-01-34).
/// Lớp thường (không đăng ký DI): <see cref="DeclarationService"/> dựng trên CÙNG repository / giao dịch của nó.
/// </summary>
/// <remarks>
/// [Rule] Giao dịch RepeatableRead của lõi giữ khoá chia sẻ các hàng <c>Customer</c> đã đọc (đọc theo Id tăng dần) tới commit — ẩn danh hoá / gộp khách của khách đó chờ làm mới xong (R-07-01-25, R-07-06-11).
/// Hồ sơ đóng băng (<c>IsPersonalDataCleared</c> hoặc <c>ErasureRequestedAt</c>) bị bỏ qua (R-07-01-36).
/// </remarks>
public sealed class DeclarationRefresher
{
    /// <summary>Số mã khách tối đa mỗi lệnh đọc khách (R-07-01-35).</summary>
    public const int CustomerChunk = 100;

    /// <summary>Thời hạn chờ khoá chia sẻ khách (quá hạn ⇒ nhóm lỗi, sự kiện / lệnh làm lại sau).</summary>
    public static readonly TimeSpan CustomerLockTimeout = TimeSpan.FromSeconds(5);

    private readonly IStayDeclarationRepository _declarations;
    private readonly IStayDeclarationHistoryRepository _history;
    private readonly IReservationRoomRepository _rooms;
    private readonly IReservationRoomCustomerRepository _roomGuests;
    private readonly ICustomerRepository _customers;
    private readonly INationalityRepository _nationalities;
    private readonly IStayDeclarationSettingRepository _settings;
    private readonly ITransactionExecutor _transaction;
    private readonly IDeclarationRowLock _rowLock;
    private readonly int _actor;

    /// <summary>
    /// Hàm làm gì: dựng bộ làm mới trên repository / giao dịch của dịch vụ gọi. Tham số: các repository (hồ sơ, lịch sử, phòng-đơn, khách trong phòng, khách, quốc tịch của lõi, cấu hình), bộ chạy giao dịch, người thực hiện (0 = Hệ thống, A-59).
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="declarations">Hồ sơ khai báo.</param>
    /// <param name="history">Lịch sử trạng thái.</param>
    /// <param name="rooms">Phòng-đơn (chỉ đọc).</param>
    /// <param name="roomGuests">Khách trong phòng (chỉ đọc).</param>
    /// <param name="customers">Khách (chỉ đọc).</param>
    /// <param name="nationalities">Quốc tịch của lõi (chỉ đọc).</param>
    /// <param name="settings">Cấu hình khai báo (chỉ đọc).</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="rowLock">Khoá hàng (khoá chia sẻ khách — TX-17).</param>
    /// <param name="actor">Người thực hiện.</param>
    public DeclarationRefresher(
        IStayDeclarationRepository declarations,
        IStayDeclarationHistoryRepository history,
        IReservationRoomRepository rooms,
        IReservationRoomCustomerRepository roomGuests,
        ICustomerRepository customers,
        INationalityRepository nationalities,
        IStayDeclarationSettingRepository settings,
        ITransactionExecutor transaction,
        IDeclarationRowLock rowLock,
        int actor)
    {
        _declarations = declarations;
        _history = history;
        _rooms = rooms;
        _roomGuests = roomGuests;
        _customers = customers;
        _nationalities = nationalities;
        _settings = settings;
        _transaction = transaction;
        _rowLock = rowLock;
        _actor = actor;
    }

    /// <summary>
    /// Hàm làm gì: làm mới MỘT nhóm phòng-đơn trong MỘT giao dịch (R-07-01-25). Tham số: <paramref name="reservationRoomIds"/> — phòng-đơn của nhóm; <paramref name="trigger"/> — mã nguyên nhân ghi lịch sử; <paramref name="ct"/> — token huỷ.
    /// Trả về: số hồ sơ mới / cập nhật / hết hiệu lực. Tác dụng phụ: INSERT / UPDATE <c>StayDeclaration</c>, INSERT <c>StayDeclarationHistory</c>; lỗi đọc / ghi ⇒ ném, KHÔNG ghi gì (R-07-01-14).
    /// </summary>
    /// <param name="reservationRoomIds">Phòng-đơn của nhóm.</param>
    /// <param name="trigger">Mã nguyên nhân.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả làm mới.</returns>
    public async Task<DeclarationRefreshOutcome> RefreshAsync(IReadOnlyCollection<int> reservationRoomIds, string trigger, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(reservationRoomIds);
        var ids = reservationRoomIds.Distinct().ToList();
        if (ids.Count == 0) return DeclarationRefreshOutcome.None;
        return await _transaction.ExecuteInTransactionAsync(() => RefreshInTransactionAsync(ids, trigger, ct), cancellationToken: ct);
    }

    /// <summary>Hàm làm gì: thân của <see cref="RefreshAsync"/> chạy TRONG giao dịch. Tham số: phòng-đơn; mã nguyên nhân; token huỷ. Trả về: kết quả. Tác dụng phụ: ghi hồ sơ + lịch sử.</summary>
    /// <param name="ids">Phòng-đơn.</param>
    /// <param name="trigger">Mã nguyên nhân.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả làm mới.</returns>
    private async Task<DeclarationRefreshOutcome> RefreshInTransactionAsync(List<int> ids, string trigger, CancellationToken ct)
    {
        var rooms = await _rooms.GetAllAsync(x => ids.Contains(x.Id), ct);
        var guests = await _roomGuests.GetAllAsync(x => ids.Contains(x.ReservationRoomId), ct);
        // R-07-01-53: dòng khách đã gỡ TRƯỚC khi phòng nhận phòng = người chưa từng lưu trú ⇒ không đọc, không khoá khách đó (khách đang được ẩn danh hoá / gộp không làm cả nhóm phòng ERR-BUSY vì một người không hề ở).
        var arrivals = rooms.ToDictionary(x => x.Id, x => x.ActualCheckInTime);
        bool NeverStayed(ReservationRoomCustomer x) => DeclarationRules.LeftBeforeArrival(x.CheckInTime, x.CheckOutTime, x.CreatedDate, arrivals.GetValueOrDefault(x.ReservationRoomId));
        var customerIds = guests.Where(x => !NeverStayed(x)).Select(x => x.CustomerId).Distinct().OrderBy(x => x).ToList();
        // TX-17 (R-07-01-6, 25): khoá CHIA SẺ khách theo mã tăng dần TRƯỚC khi đọc IsAnonymized — ẩn danh hoá / gộp khách chờ tới commit; bận ⇒ cả nhóm lỗi, không ghi gì.
        if (customerIds.Count > 0 && !await _rowLock.LockCustomersSharedAsync(customerIds, CustomerLockTimeout, ct))
            throw new InvalidOperationException("ERR-BUSY: khách đang được ẩn danh hoá / gộp — làm mới lại sau");
        var customers = await LoadCustomersAsync(customerIds, ct);
        var nationalityIds = customers.Values.Select(x => x.NationalityId).Distinct().ToList();
        var nationalities = nationalityIds.Count == 0 ? [] : (await _nationalities.GetAllAsync(x => nationalityIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var setting = await _settings.FirstOrDefaultAsync(x => x.Id > 0, cancellationToken: ct);
        var threshold = (setting is null ? DeclarationSettingDefaults.Values : DeclarationSettingValues.From(setting)).NoIdAgeThreshold;
        var existing = await _declarations.SearchAsync(asNoTracking: false, predicate: x => ids.Contains(x.ReservationRoomId), cancellationToken: ct);

        var now = AppClock.Now;
        var pending = new List<(StayDeclaration Row, EStayDeclarationStatus? From, EStayDeclarationStatus To, string Trigger, string? Detail)>();
        int created = 0, updated = 0, obsoleted = 0;
        var nonLodging = await _declarations.FindNonLodgingRoomIdsAsync(ids, ct);

        foreach (var room in rooms.OrderBy(x => x.Id))
        {
            var rows = existing.Where(x => x.ReservationRoomId == room.Id).ToList();
            var inSet = room.Status is EReservationRoomStatus.Checkin or EReservationRoomStatus.Checkout;
            if (!inSet)
            {
                // R-07-01-4: rời tập ⇒ hồ sơ chưa Đã khai báo hết hiệu lực, giữ Status; Đã khai báo giữ nguyên (R-07-01-49).
                foreach (var row in rows.Where(x => !IsFrozen(x) && !x.IsObsolete && x.Status != EStayDeclarationStatus.Declared))
                {
                    SetObsolete(row, true, now, pending);
                    obsoleted++;
                }

                continue;
            }

            // R-07-01-52: loại phòng «Không lưu trú» — không lập / cập nhật hồ sơ (kể cả dòng thiếu khách); hồ sơ cũ (nếu có từ trước khi bật ô) giữ nguyên làm lịch sử.
            if (nonLodging.Contains(room.Id))
                continue;

            var arrivedAt = room.ActualCheckInTime ?? (DateTime?)room.CheckInTime;   // R-07-01-11
            // R-07-01-53: dòng khách đã gỡ TRƯỚC khi phòng nhận phòng (DeclarationRules.LeftBeforeArrival) ⇒ không lập / cập nhật hồ sơ; lọc TRƯỚC khi gom theo khách để «gỡ rồi gán lại» vẫn được tính.
            var lines = guests.Where(x => x.ReservationRoomId == room.Id).ToList();
            var roomGuests = lines.Where(x => !NeverStayed(x))
                .GroupBy(x => x.CustomerId).Select(g => g.OrderByDescending(x => x.CheckInTime).ThenByDescending(x => x.Id).First()).ToList();
            var placeholder = rows.FirstOrDefault(x => x.CustomerId == null);
            // R-07-01-53: hồ sơ đã lỡ lập cho khách chưa từng lưu trú (mọi dòng của khách đều đã gỡ trước khi nhận phòng) ⇒ hết hiệu lực, giữ Status; Đã khai báo giữ nguyên (R-07-01-49) — như rời tập (R-07-01-4).
            var stayed = roomGuests.Select(x => x.CustomerId).ToHashSet();
            var neverStayed = lines.Select(x => x.CustomerId).Where(x => !stayed.Contains(x)).ToHashSet();
            foreach (var row in rows.Where(x => x.CustomerId is { } id && neverStayed.Contains(id) && !IsFrozen(x) && !x.IsObsolete && x.Status != EStayDeclarationStatus.Declared))
            {
                SetObsolete(row, true, now, pending);
                obsoleted++;
            }

            if (roomGuests.Count == 0)
            {
                // R-07-01-8: một dòng thiếu khách.
                var facts = new DeclarationGuestFacts(false, null, null, false, null, arrivedAt, true);
                var missing = DeclarationRules.MissingCodes(facts, threshold);
                if (placeholder is null)
                {
                    var row = NewRow(room, null, arrivedAt, now);
                    row.MissingCodes = missing;
                    row.Status = EStayDeclarationStatus.Incomplete;
                    await _declarations.AddAsync(row, ct);
                    pending.Add((row, null, row.Status, trigger, missing));
                    created++;
                }
                else if (!IsFrozen(placeholder))
                {
                    var changed = ApplyRoomFields(placeholder, room, arrivedAt, null);
                    if (placeholder.IsObsolete) { SetObsolete(placeholder, false, now, pending); changed = true; }
                    if (!string.Equals(placeholder.MissingCodes, missing, StringComparison.Ordinal)) { placeholder.MissingCodes = missing; changed = true; }
                    if (changed) { Touch(placeholder, now); updated++; }
                }

                continue;
            }

            // R-07-01-9: phòng-đơn đã có khách ⇒ dòng thiếu khách hết hiệu lực.
            if (placeholder is not null && !IsFrozen(placeholder) && !placeholder.IsObsolete && placeholder.Status != EStayDeclarationStatus.Declared)
            {
                SetObsolete(placeholder, true, now, pending);
                obsoleted++;
            }

            foreach (var guest in roomGuests)
            {
                if (!customers.TryGetValue(guest.CustomerId, out var customer)) continue;   // R-07-01-7: khách không thấy trong khách sạn ⇒ bỏ qua
                var row = rows.FirstOrDefault(x => x.CustomerId == guest.CustomerId);
                if (row is not null && IsFrozen(row)) continue;                              // R-07-01-36
                if (customer.IsAnonymized) continue;                                           // R-07-01-6

                nationalities.TryGetValue(customer.NationalityId, out var nationality);
                var departedOn = guest.CheckOutTime is { } leftAt ? DateOnly.FromDateTime(leftAt)
                    : room.Status == EReservationRoomStatus.Checkout ? room.StatusDateSystem : null;   // R-07-01-12
                var facts = new DeclarationGuestFacts(true, customer.IdentificationCard, customer.IdentificationType, guest.NoIdDocument, customer.Birthday, arrivedAt, nationality is not null);
                var missing = DeclarationRules.MissingCodes(facts, threshold);

                if (row is null)
                {
                    row = NewRow(room, customer.Id, arrivedAt, now);
                    ApplyGuestContent(row, customer, nationality?.Code);
                    row.NoIdDocument = guest.NoIdDocument;
                    row.DepartedOn = departedOn;
                    row.MissingCodes = missing;
                    row.Status = missing is null ? EStayDeclarationStatus.Ready : EStayDeclarationStatus.Incomplete;   // R-07-01-18
                    await _declarations.AddAsync(row, ct);
                    pending.Add((row, null, row.Status, trigger, missing));
                    created++;
                    continue;
                }

                if (UpdateGuestRow(row, room, customer, nationality?.Code, guest.NoIdDocument, departedOn, arrivedAt, missing, trigger, now, pending))
                    updated++;
            }
        }

        await _declarations.SaveChangesAsync(ct);   // Id của hồ sơ mới có sau lần lưu này — lịch sử ghi sau, CÙNG giao dịch
        foreach (var (row, from, to, why, detail) in pending)
        {
            await _history.AddAsync(new StayDeclarationHistory
            {
                StayDeclarationId = row.Id, FromStatus = from, ToStatus = to, Trigger = why, Detail = detail, CreatedDate = now, CreatedUser = _actor,
            }, ct);
        }

        if (pending.Count > 0) await _history.SaveChangesAsync(ct);
        return new DeclarationRefreshOutcome(created, updated, obsoleted);
    }

    /// <summary>
    /// Hàm làm gì: cập nhật hồ sơ của MỘT khách đã có: cột hiển thị, nội dung (tăng <c>ContentVersion</c> khi đổi — R-07-01-16), mã thiếu, cờ hết hiệu lực, Cần huỷ khai báo, rồi máy trạng thái K44.
    /// Tham số: hồ sơ (đang theo dõi); phòng-đơn; khách; mã quốc tịch; cờ không giấy tờ; ngày đi; giờ đến; mã thiếu; mã nguyên nhân; giờ hiện tại; danh sách lịch sử chờ ghi.
    /// Trả về: true khi hồ sơ có đổi. Tác dụng phụ: sửa <paramref name="row"/>, thêm vào <paramref name="pending"/>.
    /// </summary>
    /// <param name="row">Hồ sơ.</param>
    /// <param name="room">Phòng-đơn.</param>
    /// <param name="customer">Khách (đã chiếu cột).</param>
    /// <param name="nationalityCode">Mã quốc tịch.</param>
    /// <param name="noIdDocument">Cờ không giấy tờ.</param>
    /// <param name="departedOn">Ngày đi.</param>
    /// <param name="arrivedAt">Giờ đến.</param>
    /// <param name="missing">Mã thiếu.</param>
    /// <param name="trigger">Mã nguyên nhân.</param>
    /// <param name="now">Giờ hiện tại.</param>
    /// <param name="pending">Lịch sử chờ ghi.</param>
    /// <returns>Có đổi.</returns>
    private bool UpdateGuestRow(
        StayDeclaration row, ReservationRoom room, Customer customer, string? nationalityCode, bool noIdDocument, DateOnly? departedOn, DateTime? arrivedAt, string? missing, string trigger, DateTime now,
        List<(StayDeclaration Row, EStayDeclarationStatus? From, EStayDeclarationStatus To, string Trigger, string? Detail)> pending)
    {
        var changed = false;
        if (row.IsObsolete) { SetObsolete(row, false, now, pending); changed = true; }                       // R-07-01-4, 9
        if (row.CheckinRevertedAt is not null)
        {
            row.CheckinRevertedAt = null;                                                                     // R-07-01-9
            row.Note = DeclarationRules.RemoveCancelPrefix(row.Note);
            changed = true;
        }

        // R-07-01-16: hồ sơ cũ chưa có IdDocRevision ⇒ lần đầu chỉ ghi IdDocRevision, không tăng phiên bản nội dung.
        var firstRevision = row.IdDocRevision is null;
        if (DeclarationRules.ContentDiffers(row, customer.FullName, customer.NationalityId, customer.IdentificationCard, customer.IdentificationType, arrivedAt))
        {
            if (!firstRevision) row.ContentVersion++;
            ApplyGuestContent(row, customer, nationalityCode);
            row.ArrivedAt = arrivedAt;
            changed = true;
        }
        else if (firstRevision || row.IdDocRevision != customer.IdDocRevision || !string.Equals(row.NationalityCode, nationalityCode, StringComparison.Ordinal))
        {
            row.IdDocRevision = customer.IdDocRevision;
            row.NationalityCode = nationalityCode;
            changed = true;
        }

        changed |= ApplyRoomFields(row, room, arrivedAt, departedOn);
        if (row.NoIdDocument != noIdDocument) { row.NoIdDocument = noIdDocument; changed = true; }           // R-07-01-17, 28
        if (!string.Equals(row.MissingCodes, missing, StringComparison.Ordinal)) { row.MissingCodes = missing; changed = true; }

        foreach (var step in DeclarationRules.Evaluate(row.Status, missing is null, row.ContentVersion, row.ExportedContentVersion, row.DeclaredContentVersion))
        {
            string? detail = null;
            if (step.From == EStayDeclarationStatus.Declared && step.To == EStayDeclarationStatus.Incomplete)
                row.DeadlineBasisAt = now;                                                                    // R-07-01-21
            if (step.From == EStayDeclarationStatus.Error)
            {
                detail = row.ErrorCode;                                                                       // R-07-01-22: mã lỗi giữ ở Detail
                row.ErrorCode = null;
                row.ErrorMessage = null;
            }

            row.Status = step.To;
            pending.Add((row, step.From, step.To, trigger, detail ?? (step.To == EStayDeclarationStatus.Incomplete ? missing : null)));
            changed = true;
        }

        if (changed) Touch(row, now);
        return changed;
    }

    /// <summary>Hàm làm gì: chép nội dung khai báo + bản sao của khách (R-07-01-10). Tham số: hồ sơ; khách; mã quốc tịch. Trả về: không. Tác dụng phụ: sửa hồ sơ.</summary>
    /// <param name="row">Hồ sơ.</param>
    /// <param name="customer">Khách.</param>
    /// <param name="nationalityCode">Mã quốc tịch.</param>
    private static void ApplyGuestContent(StayDeclaration row, Customer customer, string? nationalityCode)
    {
        row.FullName = customer.FullName;
        row.NationalityId = customer.NationalityId;
        row.NationalityCode = nationalityCode;
        row.IdentificationCard = customer.IdentificationCard;
        row.IdentificationType = customer.IdentificationType;
        row.IdDocRevision = customer.IdDocRevision;
    }

    /// <summary>Hàm làm gì: cột theo phòng-đơn (đơn, phòng, giờ đến, ngày đi — R-07-01-11, 12, 17). Tham số: hồ sơ; phòng-đơn; giờ đến; ngày đi. Trả về: true khi có đổi. Tác dụng phụ: sửa hồ sơ.</summary>
    /// <param name="row">Hồ sơ.</param>
    /// <param name="room">Phòng-đơn.</param>
    /// <param name="arrivedAt">Giờ đến.</param>
    /// <param name="departedOn">Ngày đi.</param>
    /// <returns>Có đổi.</returns>
    private static bool ApplyRoomFields(StayDeclaration row, ReservationRoom room, DateTime? arrivedAt, DateOnly? departedOn)
    {
        var changed = false;
        if (row.RoomId != room.RoomId) { row.RoomId = room.RoomId; changed = true; }
        if (row.ReservationId != room.ReservationId) { row.ReservationId = room.ReservationId; changed = true; }
        if (row.DepartedOn != departedOn) { row.DepartedOn = departedOn; changed = true; }
        if (row.CustomerId is null && row.ArrivedAt != arrivedAt) { row.ArrivedAt = arrivedAt; changed = true; }
        return changed;
    }

    /// <summary>Hàm làm gì: dựng hồ sơ mới của phòng-đơn (R-07-01-18: <c>ContentVersion</c> 1, mốc hạn = giờ đến). Tham số: phòng-đơn; khách (trống = dòng thiếu khách); giờ đến; giờ hiện tại. Trả về: hồ sơ chưa lưu. Tác dụng phụ: không.</summary>
    /// <param name="room">Phòng-đơn.</param>
    /// <param name="customerId">Khách.</param>
    /// <param name="arrivedAt">Giờ đến.</param>
    /// <param name="now">Giờ hiện tại.</param>
    /// <returns>Hồ sơ mới.</returns>
    private StayDeclaration NewRow(ReservationRoom room, int? customerId, DateTime? arrivedAt, DateTime now) => new()
    {
        ReservationId = room.ReservationId,
        ReservationRoomId = room.Id,
        CustomerId = customerId,
        RoomId = room.RoomId,
        ArrivedAt = arrivedAt,
        DeadlineBasisAt = arrivedAt,
        ContentVersion = 1,
        CreatedDate = now,
        CreatedUser = _actor,
    };

    /// <summary>Hàm làm gì: đổi cờ hết hiệu lực và ghi dòng lịch sử <c>OBSOLETE</c> (FromStatus trống — R-07-01-51). Tham số: hồ sơ; giá trị mới; giờ hiện tại; lịch sử chờ ghi. Trả về: không. Tác dụng phụ: sửa hồ sơ.</summary>
    /// <param name="row">Hồ sơ.</param>
    /// <param name="obsolete">Giá trị mới của cờ.</param>
    /// <param name="now">Giờ hiện tại.</param>
    /// <param name="pending">Lịch sử chờ ghi.</param>
    private void SetObsolete(StayDeclaration row, bool obsolete, DateTime now,
        List<(StayDeclaration Row, EStayDeclarationStatus? From, EStayDeclarationStatus To, string Trigger, string? Detail)> pending)
    {
        row.IsObsolete = obsolete;
        Touch(row, now);
        pending.Add((row, null, row.Status, StayDeclarationTriggers.Obsolete, null));
    }

    /// <summary>Hàm làm gì: đóng dấu sửa bằng người thực hiện của lượt làm mới (0 = Hệ thống, A-59). Tham số: hồ sơ; giờ. Trả về: không. Tác dụng phụ: sửa hồ sơ.</summary>
    /// <param name="row">Hồ sơ.</param>
    /// <param name="now">Giờ hiện tại.</param>
    private void Touch(StayDeclaration row, DateTime now)
    {
        row.UpdatedDate = now;
        row.UpdatedUser = _actor;
    }

    /// <summary>Hàm làm gì: hồ sơ đóng băng với làm mới (R-07-01-36). Tham số: hồ sơ. Trả về: true khi đã dọn hoặc có yêu cầu xoá. Tác dụng phụ: không.</summary>
    /// <param name="row">Hồ sơ.</param>
    /// <returns>Đóng băng.</returns>
    private static bool IsFrozen(StayDeclaration row) => row.IsPersonalDataCleared || row.ErasureRequestedAt is not null;

    /// <summary>
    /// Hàm làm gì: đọc khách theo lô ≤ 100 mã, CHỈ chín cột của R-07-01-35, trong khách sạn của request (khách sạn khác không thấy — R-07-01-7). Tham số: mã khách tăng dần; token huỷ.
    /// Trả về: từ điển «mã → khách». Tác dụng phụ: đọc CSDL (giữ khoá chia sẻ tới commit — RepeatableRead).
    /// </summary>
    /// <param name="ids">Mã khách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách theo mã.</returns>
    private async Task<Dictionary<int, Customer>> LoadCustomersAsync(List<int> ids, CancellationToken ct)
    {
        var found = new Dictionary<int, Customer>();
        foreach (var chunk in ids.Chunk(CustomerChunk))
        {
            var part = chunk.ToList();
            var rows = await _customers.SearchAsync(
                predicate: x => part.Contains(x.Id),
                orderBy: q => q.OrderBy(x => x.Id),
                select: x => new Customer
                {
                    Id = x.Id, HotelId = x.HotelId, FullName = x.FullName, NationalityId = x.NationalityId, IdentificationType = x.IdentificationType,
                    IdentificationCard = x.IdentificationCard, IdDocRevision = x.IdDocRevision, IsAnonymized = x.IsAnonymized, Birthday = x.Birthday,
                },
                cancellationToken: ct);
            foreach (var row in rows) found[row.Id] = row;
        }

        return found;
    }
}
