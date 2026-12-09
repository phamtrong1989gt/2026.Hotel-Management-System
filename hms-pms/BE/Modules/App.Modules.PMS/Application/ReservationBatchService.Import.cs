using System.Data;
using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// F-06-13 Nhập danh sách khách từ tệp (A-137 mục 5): Nhập (kiểm mẫu cả tệp, lưu tệp TẠM CF-15 giờ) › Xem trước (Hợp lệ / Cảnh báo trùng / Lỗi — CMD-04 <c>Check</c>, không ghi) ›
/// Áp dụng bằng lô (mỗi dòng: CMD-04 <c>Apply</c> theo chính sách trùng NGOÀI giao dịch, rồi lệnh đơn lẻ <c>AddGuest</c> TX-10 trong giao dịch của dòng; tệp &gt; CF-10 dòng tự chia lô).
/// Số giấy tờ CHỈ đi qua CMD-04 và bảng xem trước — KHÔNG lưu ở bảng nào của MOD-06 (kể cả <c>BatchOperationItem</c>), không vào nhật ký (R-06-13-19 / 26).
/// Dòng <c>Hold</c> = Result 2 (Bỏ qua) + <c>HOLD</c>; tệp tạm xoá sớm khi mọi dòng đã ở kết quả cuối (R-06-13-18).
/// </summary>
public partial class ReservationBatchService
{
    /// <summary>Dữ liệu dùng chung của một lượt chạy lô nhập: các dòng tệp (null = tệp đã xoá / hết hạn), quốc tịch, phòng-đơn của đơn.</summary>
    private sealed class ImportContext
    {
        public Dictionary<int, ReservationGuestImportLine>? Lines { get; init; }
        public required Dictionary<string, int> Nationalities { get; init; }
        public required List<ReservationRoom> Rooms { get; init; }
        public required Dictionary<int, string> RoomCodes { get; init; }

        /// <summary>«Bây giờ» theo NGÀY HỆ THỐNG để so giờ vào của khách (ĐỔI 2026-12-04 theo dev, Reservation decisions #102 mục 5 — <see cref="ReservationActualTimeRules.BusinessNow"/>).</summary>
        public DateTime BusinessNow { get; init; }
    }

    /// <summary>Kết quả kiểm ô của một dòng tệp (R-06-13-5…12).</summary>
    private sealed record LineCheck(ReservationRoom? Room, string? Code, string? Message, FindOrCreateCustomerCommand? Customer, DateTime? CheckInTime);

    /// <summary>Hàm làm gì: nội dung tệp mẫu CSV UTF-8 (nút «Tải tệp mẫu»).</summary>
    /// <returns>Byte của tệp.</returns>
    public static byte[] GuestImportTemplate() => ReservationGuestImportReader.CsvTemplate();

    /// <inheritdoc />
    public async Task<APIResponse<ReservationGuestImportPreviewDTO>> UploadGuestImport(int reservationId, string? fileName, byte[] content, CancellationToken ct = default)
    {
        try
        {
            var reservation = await FindReservationAsync(reservationId, ct);
            if (reservation is null)
                return APIResponseWith<ReservationGuestImportPreviewDTO>.WithMessage(false, ReservationBatchRules.MsgNotFound, nameof(reservationId));
            if (!Open(reservation))
                return APIResponseWith<ReservationGuestImportPreviewDTO>.WithMessage(false, ReservationBatchRules.MsgReadOnlyOrder);
            var extension = (Path.GetExtension(fileName ?? string.Empty) ?? string.Empty).ToLowerInvariant();
            var (lines, error) = await _reader.ReadAsync(content, extension, ct);
            if (lines is null)
                return APIResponseWith<ReservationGuestImportPreviewDTO>.WithMessage(false, string.Format(CultureInfo.InvariantCulture, ReservationBatchRules.MsgFileInvalid, error), ReservationBatchRules.CodeFileInvalid);

            var hotel = await CurrentHotelAsync(ct);
            var key = ReservationBatchRules.NewFileKey(reservation.Id, extension);
            var owner = FileOwner();
            // Hộp nhập chỉ giữ MỘT tệp: tệp cũ của CÙNG người + CÙNG đơn chưa vào lô nào ⇒ xoá (tệp lô đã dùng giữ cho HOLD / Thử lại) — review R3 minor, A-146.
            _files.DeleteSuperseded(reservation.HotelId, ReservationBatchRules.FileKeyPrefix(reservation.Id), owner, await UsedFileKeysAsync(reservation.Id, ct));
            var now = AppClock.Now;
            if (!await _files.SaveAsync(reservation.HotelId, key, content, now.AddHours(Math.Clamp(hotel?.GuestImportFileRetentionHours ?? 24, 1, 72)), owner, now, ct))
                return APIResponseWith<ReservationGuestImportPreviewDTO>.WithMessage(false, ReservationBatchRules.MsgStoreFull, ReservationBatchRules.CodeStoreFull);
            var rows = await ClassifyImportAsync(reservation, lines, ct);
            _cache.Set(PreviewCacheKey(reservation.HotelId, key), rows, PreviewCacheLifetime);
            return APIResponseWith<ReservationGuestImportPreviewDTO>.StatusOk(ImportPage(key, rows, 1, null));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationGuestImportPreviewDTO>(ex); }
    }

    /// <summary>Bảng xem trước đã phân loại giữ trong bộ nhớ đệm (đổi trang / lọc mức KHÔNG gọi lại ≤ 500 lượt CMD-04 — review R3 minor) [AI-PROPOSED 5 phút; Áp dụng luôn kiểm lại từng dòng].</summary>
    private static readonly TimeSpan PreviewCacheLifetime = TimeSpan.FromMinutes(5);

    private static string PreviewCacheKey(int hotelId, string fileKey) => string.Create(CultureInfo.InvariantCulture, $"pms:reservation:guest-import-preview:{hotelId}:{fileKey}");

    /// <summary>Người tải lên của tệp tạm (mã người dùng — không dữ liệu cá nhân).</summary>
    private string FileOwner() => "u" + _currentUser.UserId.ToString(CultureInfo.InvariantCulture);

    /// <summary>Khoá tệp tạm mà các lô nhập của đơn đang dùng (giữ lại khi tải tệp mới).</summary>
    private async Task<List<string>> UsedFileKeysAsync(int reservationId, CancellationToken ct)
    {
        var typeCode = ReservationBatchRules.TypeCode(EReservationBatchOperation.ImportGuests);
        var batches = await _batches.GetAllAsync(x => x.ReservationId == reservationId && x.OperationType == typeCode, ct);
        return batches.Select(x => ReadParams(x).FileKey).Where(x => !string.IsNullOrEmpty(x)).Select(x => x!).Distinct().ToList();
    }

    /// <inheritdoc />
    public async Task<APIResponse<ReservationGuestImportPreviewDTO>> PreviewGuestImport(ReservationGuestImportPreviewCommand command, CancellationToken ct = default)
    {
        try
        {
            var reservation = await FindReservationAsync(command.ReservationId, ct);
            if (reservation is null)
                return APIResponseWith<ReservationGuestImportPreviewDTO>.WithMessage(false, ReservationBatchRules.MsgNotFound, nameof(command.ReservationId));
            if (!Open(reservation))
                return APIResponseWith<ReservationGuestImportPreviewDTO>.WithMessage(false, ReservationBatchRules.MsgReadOnlyOrder);   // như Tải lên (review R3 minor)
            if (!ReservationBatchRules.FileKeyBelongsTo(command.FileKey, reservation.Id))
                return APIResponseWith<ReservationGuestImportPreviewDTO>.WithMessage(false, ReservationBatchRules.MsgFileGone, nameof(command.FileKey));   // tệp của đơn khác KHÔNG đọc được
            var content = await _files.ReadAsync(reservation.HotelId, command.FileKey, AppClock.Now, ct);
            if (content is null)
                return APIResponseWith<ReservationGuestImportPreviewDTO>.WithMessage(false, ReservationBatchRules.MsgFileGone, ReservationBatchRules.CodeFileGone);
            var cacheKey = PreviewCacheKey(reservation.HotelId, command.FileKey);
            if (!_cache.TryGetValue(cacheKey, out List<ReservationGuestImportRowDTO>? rows) || rows is null)
            {
                var (lines, error) = await _reader.ReadAsync(content, Path.GetExtension(command.FileKey), ct);
                if (lines is null)
                    return APIResponseWith<ReservationGuestImportPreviewDTO>.WithMessage(false, string.Format(CultureInfo.InvariantCulture, ReservationBatchRules.MsgFileInvalid, error), ReservationBatchRules.CodeFileInvalid);
                rows = await ClassifyImportAsync(reservation, lines, ct);
                _cache.Set(cacheKey, rows, PreviewCacheLifetime);
            }
            return APIResponseWith<ReservationGuestImportPreviewDTO>.StatusOk(ImportPage(command.FileKey, rows, command.PageIndex, command.Level));
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationGuestImportPreviewDTO>(ex); }
    }

    /// <summary>Cắt MỘT trang 100 dòng (lọc theo mức) từ bảng đã phân loại.</summary>
    private static ReservationGuestImportPreviewDTO ImportPage(string fileKey, List<ReservationGuestImportRowDTO> rows, int pageIndex, EReservationBatchRowLevel? level)
    {
        var filtered = level is { } wanted ? rows.Where(x => x.Level == wanted).ToList() : rows;
        var page = Math.Max(pageIndex, 1);
        return new ReservationGuestImportPreviewDTO
        {
            FileKey = fileKey, TotalRows = rows.Count,
            ValidCount = rows.Count(x => x.Level == EReservationBatchRowLevel.Valid),
            WarningCount = rows.Count(x => x.Level == EReservationBatchRowLevel.Warning),
            ErrorCount = rows.Count(x => x.Level == EReservationBatchRowLevel.Block),
            PageIndex = page, PageSize = ReservationBatchRules.ImportPageSize, FilteredRows = filtered.Count,
            Rows = filtered.Skip((page - 1) * ReservationBatchRules.ImportPageSize).Take(ReservationBatchRules.ImportPageSize).ToList(),
        };
    }

    /// <summary>Phân loại mọi dòng (≤ 500 — trần cứng R-06-13-4); KHÔNG ghi gì (CMD-04 chế độ <c>Check</c>).</summary>
    private async Task<List<ReservationGuestImportRowDTO>> ClassifyImportAsync(Reservation reservation, List<ReservationGuestImportLine> lines, CancellationToken ct)
    {
        var context = await ImportContextAsync(reservation, lines, ct);
        var rows = new List<ReservationGuestImportRowDTO>();
        var seen = new Dictionary<(string, int), int>();
        foreach (var line in lines)
        {
            ct.ThrowIfCancellationRequested();
            var row = new ReservationGuestImportRowDTO { RowNo = line.RowNo, RoomCode = line.RoomCode, RoomOrder = line.RoomOrder, FullName = line.FullName, IdentificationCard = line.IdentificationCard };
            var check = CheckLine(line, context, reservation.HotelId);
            row.ReservationRoomId = check.Room?.Id;
            if (check.Code is not null)
            {
                row.Level = EReservationBatchRowLevel.Block;
                row.Code = check.Code;
                row.Message = check.Message;
            }
            else
            {
                var probe = check.Customer!;
                probe.Mode = ECustomerCommandMode.Check;
                var outcome = await _customerCommands.FindOrCreateAsync(probe, ct);
                if (!outcome.Status || outcome.Data is null)
                {
                    row.Level = EReservationBatchRowLevel.Block;
                    row.Code = ReservationBatchRules.CodeCustomerInput;
                    row.Message = outcome.Message;
                }
                else if (outcome.Data.Outcome is ECustomerCommandOutcome.Existing or ECustomerCommandOutcome.Duplicate)
                {
                    row.Level = EReservationBatchRowLevel.Warning;
                    row.Code = ReservationBatchRules.CodeDuplicateProfile;
                    row.Message = ReservationBatchRules.MsgDuplicateProfile;
                }
                if (row.Level != EReservationBatchRowLevel.Block && !string.IsNullOrWhiteSpace(probe.IdentificationCard))
                {
                    var key = (probe.IdentificationCard.Trim().ToUpperInvariant(), probe.NationalityId);
                    if (seen.TryGetValue(key, out var firstRow))
                    {
                        row.Level = EReservationBatchRowLevel.Warning;
                        row.Code = ReservationBatchRules.CodeDuplicateInFile;
                        row.Message = string.Format(CultureInfo.InvariantCulture, ReservationBatchRules.MsgDuplicateInFile, firstRow);
                    }
                    else
                    {
                        seen[key] = line.RowNo;
                    }
                }
            }
            rows.Add(row);
        }
        return rows;
    }

    /// <inheritdoc />
    public async Task<APIResponse<ReservationBatchResultDTO>> ApplyGuestImport(ReservationGuestImportApplyCommand command, ReservationBatchPermissions permissions, CancellationToken ct = default)
    {
        try
        {
            var root = CommandRequestGuard.Normalize(command.RequestId);
            if (root.Length == 0 || root.Length > 60 || root.Contains('#'))
                return Refuse<ReservationBatchResultDTO>("REQUEST_ID_INVALID", "Mã yêu cầu không hợp lệ", nameof(command.RequestId));
            if (!permissions.Has("ManageGuest"))
                return Refuse<ReservationBatchResultDTO>(ReservationBatchRules.CodeForbidden, string.Format(CultureInfo.InvariantCulture, ReservationBatchRules.MsgForbidden, "ManageGuest"));
            if (command.DuplicatePolicy is not { } policy || !Enum.IsDefined(policy))
                return Refuse<ReservationBatchResultDTO>(ReservationBatchRules.CodePolicyRequired, ReservationBatchRules.MsgPolicyRequired, nameof(command.DuplicatePolicy));
            var reservation = await FindReservationAsync(command.ReservationId, ct);
            if (reservation is null)
                return Refuse<ReservationBatchResultDTO>("NOT_FOUND", ReservationBatchRules.MsgNotFound, nameof(command.ReservationId));

            // [Guard] Tra RequestId TRƯỚC kiểm Open (như BatchRun): gửi lại sau khi đơn vừa đóng vẫn nhận bảng kết quả, không «đơn chỉ đọc» (review R3 minor).
            var typeCode = ReservationBatchRules.TypeCode(EReservationBatchOperation.ImportGuests);
            var all = await _batches.GetByRootRequestIdAsync(root, tracking: true, ct);
            if (all.Any(x => x.RequestId == root && x.OperationType != typeCode))
                return Refuse<ReservationBatchResultDTO>(CommandRequestGuard.CodeErrState, ReservationBatchRules.MsgRequestReused);   // mã gốc đã dùng cho lô loại khác
            var existing = all.Where(x => x.RequestId is not null && x.OperationType == typeCode).ToList();
            if (existing.Count > 0)
            {
                // [Guard] Gửi lại cùng RequestId của lần xác nhận: tra từng lô con, chỉ xử lý dòng chưa có kết quả (R-06-13-21). Lô con tạo trong MỘT giao dịch nên không có bộ thiếu.
                if (existing.Any(x => x.ReservationId != reservation.Id))
                    return Refuse<ReservationBatchResultDTO>(CommandRequestGuard.CodeErrState, ReservationBatchRules.MsgRequestReused);
                return await RunImportBatchesAsync(existing.OrderBy(x => x.Id).ToList(), reservation, permissions, duplicate: true, ct);
            }
            if (!Open(reservation))
                return Refuse<ReservationBatchResultDTO>(CommandRequestGuard.CodeErrState, ReservationBatchRules.MsgReadOnlyOrder);

            if (!ReservationBatchRules.FileKeyBelongsTo(command.FileKey, reservation.Id))
                return Refuse<ReservationBatchResultDTO>(ReservationBatchRules.CodeFileGone, ReservationBatchRules.MsgFileGone, nameof(command.FileKey));   // tệp của đơn khác KHÔNG áp được
            var content = await _files.ReadAsync(reservation.HotelId, command.FileKey, AppClock.Now, ct);
            if (content is null)
                return Refuse<ReservationBatchResultDTO>(ReservationBatchRules.CodeFileGone, ReservationBatchRules.MsgFileGone, nameof(command.FileKey));
            var (lines, error) = await _reader.ReadAsync(content, Path.GetExtension(command.FileKey), ct);
            if (lines is null)
                return Refuse<ReservationBatchResultDTO>(ReservationBatchRules.CodeFileInvalid, string.Format(CultureInfo.InvariantCulture, ReservationBatchRules.MsgFileInvalid, error));
            var systemDate = (await _timeSystem.GetAsync(ct))?.Date;
            if (systemDate is null)
                return Refuse<ReservationBatchResultDTO>(ReservationRules.CodeNoSystemDate, ReservationRules.MsgNoSystemDate);

            var context = await ImportContextAsync(reservation, lines, ct);
            var limit = Math.Max(1, (await CurrentHotelAsync(ct))?.MaxRoomsPerReservation ?? 100);
            var parameters = new ReservationBatchParams
            {
                DuplicatePolicy = policy, FileKey = command.FileKey,
                ExpectedStatuses = context.Rooms.Where(x => x.Status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin).ToDictionary(x => x.Id, x => x.Status),
            };
            var parts = lines.Chunk(limit).Select((part, index) => (ReservationBatchRules.SubRequestId(root, index + 1), part.Select(line => new BatchOperationItem
            {
                ItemNo = line.RowNo, TargetId = CheckLine(line, context, reservation.HotelId).Room?.Id ?? 0, Result = EBatchItemResult.NotProcessed,
            }).ToList())).ToList();
            var batches = await CreateBatchesAsync(parts, EReservationBatchOperation.ImportGuests, reservation, systemDate.Value, parameters, [], ct);   // MỌI lô con trong MỘT giao dịch
            if (batches is null)
            {
                var raced = (await _batches.GetByRootRequestIdAsync(root, tracking: true, ct)).Where(x => x.OperationType == typeCode).OrderBy(x => x.Id).ToList();
                return raced.Count == 0
                    ? Refuse<ReservationBatchResultDTO>(ReservationRules.CodeErrBusy, ReservationRules.MsgBusy)
                    : await RunImportBatchesAsync(raced, reservation, permissions, duplicate: true, ct);
            }
            return await RunImportBatchesAsync(batches, reservation, permissions, duplicate: false, ct);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationBatchResultDTO>(ex); }
    }

    /// <summary>Chạy các lô con Đang chạy theo thứ tự, gộp MỘT bảng kết quả; xoá sớm tệp tạm khi mọi dòng đã ở kết quả cuối.</summary>
    private async Task<APIResponse<ReservationBatchResultDTO>> RunImportBatchesAsync(List<BatchOperation> batches, Reservation reservation, ReservationBatchPermissions permissions, bool duplicate, CancellationToken ct)
    {
        var items = await _items.GetByBatchIdsAsync(batches.Select(x => x.Id).ToList(), tracking: true, ct);
        var parameters = ReadParams(batches[0]);
        var messages = new Dictionary<(int, int), string>();
        var elsewhere = false;
        if (batches.Any(x => x.Status == EBatchStatus.Running))
        {
            var import = await LoadImportAsync(reservation.HotelId, parameters.FileKey, reservation, ct);
            foreach (var batch in batches.Where(x => x.Status == EBatchStatus.Running))
                elsewhere |= await RunPendingAsync(batch, items.Where(x => x.BatchId == batch.Id).ToList(), EReservationBatchOperation.ImportGuests, ReadParams(batch), permissions,
                    reservation.BookingReference, messages, import, CancellationToken.None);
        }
        await AfterImportAsync(EReservationBatchOperation.ImportGuests, batches, items, parameters.FileKey, ct);
        var result = await BuildResultAsync(batches, items, messages, elsewhere, ct);
        if (duplicate)
        {
            result.IsDuplicate = true;
            result.ResultCode = CommandRequestGuard.CodeDuplicate;
        }
        return APIResponseWith<ReservationBatchResultDTO>.StatusOk(result);
    }

    /// <summary>Nạp lại tệp tạm của lô nhập (Thử lại / Tiếp tục / gửi lại): tệp đã xoá ⇒ <see cref="ImportContext.Lines"/> null (dòng chạy nhận TEP_DA_XOA).</summary>
    private async Task<ImportContext> LoadImportAsync(int hotelId, string? fileKey, Reservation reservation, CancellationToken ct)
    {
        List<ReservationGuestImportLine>? lines = null;
        if (ReservationBatchRules.IsValidFileKey(fileKey) && await _files.ReadAsync(hotelId, fileKey!, AppClock.Now, ct) is { } content)
            lines = (await _reader.ReadAsync(content, Path.GetExtension(fileKey!), ct)).Lines;
        return await ImportContextAsync(reservation, lines, ct);
    }

    private async Task<ImportContext> ImportContextAsync(Reservation reservation, List<ReservationGuestImportLine>? lines, CancellationToken ct)
    {
        var rooms = (await _reservationRooms.GetAllAsync(x => x.ReservationId == reservation.Id, ct)).OrderBy(x => x.Id).ToList();
        var codes = await RoomCodesAsync(rooms.Select(x => x.RoomId), ct);
        var nationalities = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var n in (await _nationalities.GetAllAsync(x => x.Status, ct)).OrderBy(x => x.Id))
        {
            nationalities.TryAdd(n.Code.Trim(), n.Id);
            nationalities.TryAdd(n.Name.Trim(), n.Id);
        }
        var now = AppClock.Now;
        var businessNow = (await _timeSystem.GetAsync(ct))?.Date is { } systemDate ? ReservationActualTimeRules.BusinessNow(now, systemDate) : now;   // [giờ-thật] chỉ khi chưa có ngày hệ thống
        return new ImportContext { Lines = lines?.ToDictionary(x => x.RowNo), Nationalities = nationalities, Rooms = rooms, RoomCodes = codes, BusinessNow = businessNow };
    }

    /// <summary>
    /// Kiểm ô của MỘT dòng tệp theo đúng thứ tự mã lỗi của R-06-13-7 (dừng ở lỗi đầu): phòng-đơn (R-06-13-5) → nhóm Cuối (R-06-13-3) → họ tên → giới tính → quốc tịch → ngày sinh →
    /// giờ vào (định dạng + cận R-06-13-12) → loại giấy tờ (R-06-13-11). Đạt ⇒ dựng lệnh CMD-04 (số giấy tờ chỉ đi vào lệnh này).
    /// </summary>
    private static LineCheck CheckLine(ReservationGuestImportLine line, ImportContext context, int hotelId)
    {
        var hasCode = !string.IsNullOrWhiteSpace(line.RoomCode);
        var hasOrder = !string.IsNullOrWhiteSpace(line.RoomOrder);
        ReservationRoom? room = null;
        if (hasCode && !hasOrder)
        {
            var code = line.RoomCode!.Trim();
            var matches = context.Rooms.Where(x => x.RoomId is { } id && string.Equals(context.RoomCodes.GetValueOrDefault(id), code, StringComparison.OrdinalIgnoreCase)).ToList();
            room = matches.FirstOrDefault(x => x.Status is EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin) ?? matches.FirstOrDefault();
        }
        else if (hasOrder && !hasCode && int.TryParse(line.RoomOrder!.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var order) && order >= 1 && order <= context.Rooms.Count)
        {
            room = context.Rooms[order - 1];
            if (room.RoomId is not null)
                room = null;   // thứ tự chỉ cho phòng-đơn chưa xếp phòng
        }
        if (room is null)
            return new LineCheck(null, ReservationBatchRules.CodeRoomUnresolved, ReservationBatchRules.MsgRoomUnresolved, null, null);
        if (room.Status is not (EReservationRoomStatus.Booked or EReservationRoomStatus.Checkin))
            return new LineCheck(room, ReservationBatchRules.CodeRoomClosed, ReservationBatchRules.MsgRoomClosed, null, null);
        if (string.IsNullOrWhiteSpace(line.FullName))
            return new LineCheck(room, ReservationBatchRules.CodeNameMissing, ReservationBatchRules.MsgNameMissing, null, null);
        if (ReservationBatchRules.ParseSex(line.Sex) is not { } sex)
            return new LineCheck(room, ReservationBatchRules.CodeSexInvalid, ReservationBatchRules.MsgSexInvalid, null, null);
        if (string.IsNullOrWhiteSpace(line.Nationality) || !context.Nationalities.TryGetValue(line.Nationality.Trim(), out var nationalityId))
            return new LineCheck(room, ReservationBatchRules.CodeNationalityInvalid, ReservationBatchRules.MsgNationalityInvalid, null, null);
        DateTime? birthday = null;
        if (!string.IsNullOrWhiteSpace(line.Birthday))
        {
            birthday = ReservationBatchRules.ParseDay(line.Birthday);
            if (birthday is null)
                return new LineCheck(room, ReservationBatchRules.CodeBirthdayInvalid, ReservationBatchRules.MsgBirthdayInvalid, null, null);
        }
        DateTime? checkIn = null;
        if (!string.IsNullOrWhiteSpace(line.CheckInTime))
        {
            checkIn = ReservationBatchRules.ParseTime(line.CheckInTime);
            if (checkIn is null)
                return new LineCheck(room, ReservationBatchRules.CodeTimeInvalid, ReservationBatchRules.MsgTimeFormat, null, null);
            var timeError = room.Status == EReservationRoomStatus.Checkin
                ? checkIn > context.BusinessNow ? ReservationBatchRules.MsgTimeAfterNow : room.ActualCheckInTime is { } inAt && checkIn < inAt.Date ? ReservationBatchRules.MsgTimeBeforeArrival : null
                : checkIn < room.CheckInTime.Date ? ReservationBatchRules.MsgTimeBeforeArrival : checkIn > room.CheckOutTime ? ReservationBatchRules.MsgTimeAfterPlanned : null;
            if (timeError is not null)
                return new LineCheck(room, ReservationBatchRules.CodeTimeInvalid, timeError, null, null);
        }
        EIdentificationType? idType = null;
        if (!string.IsNullOrWhiteSpace(line.IdentificationCard))
        {
            if (ReservationBatchRules.IsExponentNumber(line.IdentificationCard))
                return new LineCheck(room, ReservationBatchRules.CodeIdNumberInvalid, ReservationBatchRules.MsgIdNumberExponent, null, null);   // CSV lưu từ Excel «1.09E+11» — đã mất chữ số (A-146)
            idType = ReservationBatchRules.ParseIdType(line.IdentificationType);
            if (idType is null)
                return new LineCheck(room, ReservationBatchRules.CodeIdTypeMissing, ReservationBatchRules.MsgIdTypeMissing, null, null);
        }
        return new LineCheck(room, null, null, new FindOrCreateCustomerCommand
        {
            HotelId = hotelId, FullName = line.FullName.Trim(), Sex = sex, NationalityId = nationalityId,
            IdentificationCard = string.IsNullOrWhiteSpace(line.IdentificationCard) ? null : line.IdentificationCard.Trim(), IdentificationType = idType, Birthday = birthday,
        }, checkIn);
    }

    /// <summary>
    /// Bước trước giao dịch của dòng nhập: đọc lại dòng từ tệp tạm theo số dòng (tệp đã xoá ⇒ Lỗi TEP_DA_XOA — R-06-13-25), kiểm ô, rồi CMD-04 <c>Apply</c> kèm chính sách trùng và
    /// RequestId con xác định (Thử lại không tạo hồ sơ lần hai). <c>Duplicate</c> (chính sách Hold) ⇒ Bỏ qua + HOLD. KHÔNG gửi ForceCreate cho nhánh Existing (CMD-04 tự giữ — R-06-13-14).
    /// </summary>
    private async Task<RowPrep> PrepareImportRowAsync(BatchOperation batch, BatchOperationItem item, ReservationBatchParams parameters, ImportContext? import, CancellationToken ct)
    {
        if (import?.Lines is null || !import.Lines.TryGetValue(item.ItemNo, out var line))
            return new RowPrep(new RowCall(false, ReservationBatchRules.CodeFileGone, ReservationBatchRules.MsgFileGone));
        var check = CheckLine(line, import, batch.HotelId);
        if (check.Code is not null)
            return new RowPrep(new RowCall(false, check.Code, check.Message, TargetId: check.Room?.Id));
        if (item.TargetId != check.Room!.Id)
            return new RowPrep(new RowCall(false, CommandRequestGuard.CodeErrState, ReservationRules.MsgStateChanged));
        var apply = check.Customer!;
        apply.Mode = ECustomerCommandMode.Apply;
        apply.DuplicatePolicy = parameters.DuplicatePolicy;
        apply.RequestId = ReservationBatchRules.CustomerRequestId(batch.Id, item.ItemNo);
        var outcome = await _customerCommands.FindOrCreateAsync(apply, ct);
        if (!outcome.Status || outcome.Data is null)
            return new RowPrep(new RowCall(false, ReservationBatchRules.CodeCustomerInput, outcome.Message));
        if (outcome.Data.Outcome == ECustomerCommandOutcome.Duplicate || outcome.Data.CustomerId is null)
            return new RowPrep(new RowCall(false, ReservationBatchRules.CodeHold, "Giữ chờ quyết định (trùng hồ sơ)", Skip: true));
        return new RowPrep(CustomerId: outcome.Data.CustomerId, Line: line);
    }

    /// <summary>Sau khi chạy lô nhập: mọi dòng đã ở kết quả cuối (không Lỗi / HOLD / Chưa xử lý) và mọi lô con đã kết thúc ⇒ xoá sớm tệp tạm (R-06-13-18).</summary>
    private Task AfterImportAsync(EReservationBatchOperation type, List<BatchOperation> batches, List<BatchOperationItem> items, string? fileKey, CancellationToken ct)
    {
        if (type != EReservationBatchOperation.ImportGuests || !ReservationBatchRules.IsValidFileKey(fileKey) || batches.Count == 0)
            return Task.CompletedTask;
        if (batches.All(x => x.Status is EBatchStatus.Completed or EBatchStatus.CompletedWithErrors) && items.Count > 0 && items.All(ReservationBatchRules.IsFinal))
        {
            try
            {
                _files.Delete(batches[0].HotelId, fileKey!);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "Không xoá sớm được tệp nhập khách — tác vụ dọn sẽ xoá khi hết hạn");
            }
        }
        return Task.CompletedTask;
    }

    /// <summary>Dòng HOLD: nội dung dòng đọc lại từ tệp tạm (cho người được vào màn — D90); tệp đã xoá ⇒ câu R-06-13-17.</summary>
    private async Task FillHoldContentAsync(BatchOperation batch, ReservationBatchResultDTO result, CancellationToken ct)
    {
        var fileKey = ReadParams(batch).FileKey;
        Dictionary<int, ReservationGuestImportLine>? lines = null;
        if (ReservationBatchRules.IsValidFileKey(fileKey) && await _files.ReadAsync(batch.HotelId, fileKey!, AppClock.Now, ct) is { } content)
            lines = (await _reader.ReadAsync(content, Path.GetExtension(fileKey!), ct)).Lines?.ToDictionary(x => x.RowNo);
        foreach (var row in result.Items.Where(x => x.Result == EBatchItemResult.Skipped && x.ResultCode == ReservationBatchRules.CodeHold))
            row.HoldContent = lines is not null && lines.TryGetValue(row.ItemNo, out var line)
                ? string.Join(" · ", new[] { line.FullName, line.Sex, line.Nationality, line.IdentificationCard, line.IdentificationType, line.Birthday }.Where(x => !string.IsNullOrWhiteSpace(x)))
                : string.Format(CultureInfo.InvariantCulture, ReservationBatchRules.MsgHoldGone, row.ItemNo);
    }
}
