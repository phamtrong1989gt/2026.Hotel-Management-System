using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ ghi chú nâng cao gắn phòng (MOD-02 · F-02-08; module <c>RoomAdvancedNote</c>) — bảng nối thuần KHÔNG <c>Id</c> / <c>HotelId</c>: phạm vi khách sạn THỪA HƯỞNG từ <c>Room</c> (R-02-08-7) — phòng nạp bằng <c>IRoomRepository</c> CÓ PHẠM VI (khách sạn khác ⇒ 403; không còn ⇒ lỗi dưới ô).
/// Nhãn là danh mục THEO KHÁCH SẠN (<c>AdvancedNote</c>, chỉ đọc, repository CÓ PHẠM VI — A-97): phòng chỉ gắn được nhãn CÙNG khách sạn (nhãn khách sạn khác ⇒ 403 — R-02-08-7). Chỉ nhãn đang Sử dụng được gắn mới (R-02-08-1); nhãn đã gắn rồi mới Ngừng sử dụng vẫn hiện (R-02-08-3); mỗi cặp (phòng, nhãn) một dòng (R-02-08-2); chỉ gắn / gỡ, không sửa (R-02-08-8).
/// Mỗi thao tác sinh MỘT dòng nhật ký theo PHÒNG (đối tượng <c>Room</c>) cùng giao dịch (R-02-08-9); KHÔNG phát sự kiện. MOD-02 KHÔNG suy diễn hay ẩn nhãn theo <c>Type</c> (R-02-08-5).
/// </summary>
public class RoomAdvancedNoteService : IRoomAdvancedNoteService
{
    /// <summary>Số nhãn tối đa của ô chọn [AI-PROPOSED: danh mục ghi chú nhỏ — không phân trang].</summary>
    private const int MaxOptions = 50;

    private const string MSG_DUPLICATE = "Phòng đã có ghi chú này";
    private const string MSG_NOTE_INACTIVE = "Chỉ gắn được ghi chú đang sử dụng";

    private readonly ILogger _logger;
    private readonly IRoomAdvancedNoteRepository _repository;
    private readonly IRoomRepository _roomRepository;
    private readonly IAdvancedNoteRepository _noteRepository;
    private readonly ILogService _logService;
    private readonly ITransactionExecutor _transaction;

    /// <summary>Hàm làm gì: khởi tạo dịch vụ với repository bảng nối + phòng (có phạm vi) + nhãn (có phạm vi, chỉ đọc) + nhật ký + giao dịch. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="logger">Log kỹ thuật.</param>
    /// <param name="repository">Repository bảng nối phòng — ghi chú.</param>
    /// <param name="roomRepository">Repository phòng (có phạm vi).</param>
    /// <param name="noteRepository">Repository ghi chú nâng cao (danh mục theo khách sạn, có phạm vi).</param>
    /// <param name="logService">Nhật ký thao tác.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    public RoomAdvancedNoteService(
        ILogger<RoomAdvancedNoteService> logger,
        IRoomAdvancedNoteRepository repository,
        IRoomRepository roomRepository,
        IAdvancedNoteRepository noteRepository,
        ILogService logService,
        ITransactionExecutor transaction)
    {
        _logger = logger;
        _repository = repository;
        _roomRepository = roomRepository;
        _noteRepository = noteRepository;
        _logService = logService;
        _transaction = transaction;
    }

    /// <summary>
    /// Hàm làm gì: các nhãn đã gắn cho một phòng — Mã, Tên, Loại (trống = «Chưa phân loại»), kể cả nhãn đã Ngừng sử dụng (R-02-08-3). Tham số: <paramref name="command"/> — phòng đang mở; <paramref name="ct"/> — token huỷ.
    /// Trả về: danh sách sắp theo Mã. Tác dụng phụ: chỉ đọc. Phòng khách sạn khác ⇒ 403; không còn ⇒ «Dữ liệu không tồn tại». Tên nhãn tra THEO KHÁCH SẠN: dòng nối trỏ nhãn của khách sạn khác (dữ liệu chưa chuyển theo A-97) không hiện.
    /// </summary>
    /// <param name="command">Phòng đang mở.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách nhãn đã gắn.</returns>
    public async Task<APIResponse<List<RoomAdvancedNoteDTO>>> GetByRoom(RoomAdvancedNoteListCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.RoomId is not > 0)
                return APIResponseWith<List<RoomAdvancedNoteDTO>>.WithMessage(false, "Phòng không được để trống", nameof(RoomAdvancedNoteListCommand.RoomId));
            var roomId = command.RoomId.Value;
            if (await _roomRepository.GetByIdAsync(roomId, cancellationToken: ct) is null)   // khách sạn khác ⇒ 403
                return APIResponseWith<List<RoomAdvancedNoteDTO>>.WithMessage(false, ResponseMessages.NotFound, nameof(RoomAdvancedNoteListCommand.RoomId));

            var rows = await _repository.GetByRoomAsync(roomId, ct);
            var ids = rows.Select(x => x.AdvancedNoteId).Distinct().ToList();
            // Truy vấn THEO ĐIỀU KIỆN (lọc theo khách sạn, không ném): một dòng nối lệch khách sạn không được làm hỏng cả khối, và không lộ Mã / Tên nhãn của khách sạn khác (A-84).
            var notes = ids.Count == 0 ? [] : (await _noteRepository.GetAllAsync(x => ids.Contains(x.Id), ct)).ToDictionary(x => x.Id);
            var items = rows
                .Where(x => notes.ContainsKey(x.AdvancedNoteId))
                .Select(x => ToDto(roomId, notes[x.AdvancedNoteId]))
                .OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return APIResponseWith<List<RoomAdvancedNoteDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomAdvancedNoteDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: ô chọn nhãn — CHỈ nhãn đang Sử dụng và CHƯA gắn cho phòng (R-02-08 «Gắn nhãn» bước 1; R-02-08-1); tìm Mã / Tên chứa từ khoá, tối đa 50 mục, sắp theo Mã. Tham số: <paramref name="command"/> — phòng + từ khoá; <paramref name="ct"/> — token huỷ.
    /// Trả về: danh sách rút gọn — chỉ nhãn của khách sạn đang mở (A-97). Tác dụng phụ: chỉ đọc. Phòng khách sạn khác ⇒ 403.
    /// </summary>
    /// <param name="command">Phòng đang mở + từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Nhãn được phép chọn.</returns>
    public async Task<APIResponse<List<RoomAdvancedNoteOptionDTO>>> SearchNotes(RoomAdvancedNoteLookupCommand command, CancellationToken ct = default)
    {
        try
        {
            if (command.RoomId is not > 0)
                return APIResponseWith<List<RoomAdvancedNoteOptionDTO>>.WithMessage(false, "Phòng không được để trống", nameof(RoomAdvancedNoteLookupCommand.RoomId));
            var roomId = command.RoomId.Value;
            if (await _roomRepository.GetByIdAsync(roomId, cancellationToken: ct) is null)   // khách sạn khác ⇒ 403
                return APIResponseWith<List<RoomAdvancedNoteOptionDTO>>.WithMessage(false, ResponseMessages.NotFound, nameof(RoomAdvancedNoteLookupCommand.RoomId));

            var attached = (await _repository.GetByRoomAsync(roomId, ct)).Select(x => x.AdvancedNoteId).ToList();
            var key = (command.Key ?? string.Empty).Trim().ToLower();
            var notes = await _noteRepository.SearchTopAsync(
                MaxOptions,
                x => x.Status && !attached.Contains(x.Id) && (key == "" || x.Code.ToLower().Contains(key) || x.Name.ToLower().Contains(key)),
                q => q.OrderBy(x => x.Code),
                cancellationToken: ct);
            return APIResponseWith<List<RoomAdvancedNoteOptionDTO>>.StatusOk(
                notes.Select(x => new RoomAdvancedNoteOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name, Type = x.Type, DisplayName = $"{x.Code} - {x.Name}" }).ToList());
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomAdvancedNoteOptionDTO>>(ex); }
    }

    /// <summary>Gắn MỘT nhãn cho phòng.</summary>
    /// <param name="model">Phòng + nhãn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vừa gắn; hoặc lỗi dưới ô.</returns>
    /// <remarks>
    /// [Rule] Thứ tự kiểm: bắt buộc → phòng cùng khách sạn (khách sạn khác ⇒ 403; không còn ⇒ lỗi dưới ô — R-02-08-7) → nhãn CÙNG khách sạn (khác ⇒ 403, không ghi — A-97, A-84) → nhãn còn và đang Sử dụng ⇒ NOTE_INACTIVE «Chỉ gắn được ghi chú đang sử dụng» (R-02-08-1) → cặp đã có ⇒ DUPLICATE «Phòng đã có ghi chú này» (R-02-08-2; câu của gắn LẺ —
    /// gán hàng loạt dùng «Đã gắn ghi chú này»). Một phòng gắn được nhiều nhãn, kể cả <c>GuestFacing</c> / <c>InternalOnly</c> / chưa phân loại (R-02-08-4).
    /// [Side-effect] INSERT <c>dbo.RoomAdvancedNote</c> + MỘT dòng <c>adm.Log</c> theo phòng cùng giao dịch (R-02-08-9); KHÔNG phát sự kiện.
    /// [Concurrency] Kiểm trước NGOÀI giao dịch (báo sớm, không mở giao dịch cho lỗi nhập) rồi ĐỌC LẠI phòng + nhãn (còn / Sử dụng) + trùng TRONG giao dịch SERIALIZABLE ngay trước khi ghi
    /// (review danh mục đợt 2 — Lô 5, decisions #7 RoomAdvancedNote, A-140 C3, lessons #26): Xoá nhãn (<c>AdvancedNote.Delete</c>, Serializable) / Xoá phòng chen vào giữa phải chờ rồi đếm thấy dòng nối mới,
    /// hoặc lượt này thấy phòng / nhãn đã mất ⇒ không ghi dòng nối mồ côi. Nạn nhân bế tắc 1205 ⇒ <see cref="ResponseMessages.ConcurrentWrite"/>; khoá chính trùng khi hai request đua nhau ⇒ DUPLICATE.
    /// </remarks>
    public async Task<APIResponse<RoomAdvancedNoteDTO>> Create(CreateRoomAdvancedNoteCommand model, CancellationToken ct = default)
    {
        try
        {
            if (model.RoomId is not > 0)
                return APIResponseWith<RoomAdvancedNoteDTO>.WithMessage(false, "Phòng không được để trống", nameof(CreateRoomAdvancedNoteCommand.RoomId));
            if (model.AdvancedNoteId is not > 0)
                return APIResponseWith<RoomAdvancedNoteDTO>.WithMessage(false, "Ghi chú không được để trống", nameof(CreateRoomAdvancedNoteCommand.AdvancedNoteId));
            var roomId = model.RoomId.Value;
            var noteId = model.AdvancedNoteId.Value;

            var (precheck, _, _) = await CheckAttachableAsync(roomId, noteId, ct);
            if (precheck != null)
                return precheck;

            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                // ĐỌC LẠI trong giao dịch SERIALIZABLE: khoá hàng phòng, hàng nhãn và khoảng (RoomId, AdvancedNoteId) tới khi commit.
                var (blocked, room, note) = await CheckAttachableAsync(roomId, noteId, ct);
                if (blocked != null)
                    return blocked;

                await _repository.AddAsync(new RoomAdvancedNote { RoomId = roomId, AdvancedNoteId = noteId }, ct);
                await _logService.AddLogAsync("Room", room!.Id, $"Gắn ghi chú: {ChangeLogText.Empty} → {ChangeLogText.Quote(note!.Code)}");
                await _repository.SaveChangesAsync(ct);
                return APIResponseWith<RoomAdvancedNoteDTO>.StatusOk(ToDto(roomId, note));
            }, System.Data.IsolationLevel.Serializable, ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return APIResponseWith<RoomAdvancedNoteDTO>.WithMessage(false, MSG_DUPLICATE, nameof(CreateRoomAdvancedNoteCommand.AdvancedNoteId));
        }
        catch (Exception ex) when (ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
        {
            // Nạn nhân deadlock 1205 (giao dịch SERIALIZABLE tranh khoá khoảng với Xoá nhãn / Xoá phòng): SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ báo «thử lại», không phải lỗi hệ thống.
            _logger.LogInformation("Deadlock khi gắn ghi chú {NoteId} cho phòng {RoomId} — giao dịch đã huỷ, báo người dùng thử lại.", model.AdvancedNoteId, model.RoomId);
            return APIResponseWith<RoomAdvancedNoteDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomAdvancedNoteDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: kiểm một cặp (phòng, nhãn) có gắn được không — phòng còn và cùng khách sạn (khác ⇒ 403) → nhãn CÙNG khách sạn (khác ⇒ 403 — A-84), còn và đang Sử dụng (R-02-08-1) → cặp chưa có (R-02-08-2).
    /// Gọi hai lần: trước giao dịch (báo sớm) và TRONG giao dịch SERIALIZABLE (đọc lại ngay trước khi ghi). Tham số: <paramref name="roomId"/>, <paramref name="noteId"/>, <paramref name="ct"/>.
    /// Trả về: (lỗi dưới ô hoặc <c>null</c>, phòng, nhãn). Tác dụng phụ: chỉ đọc; có thể ném 403 qua phạm vi khách sạn.
    /// </summary>
    /// <param name="roomId">Phòng.</param>
    /// <param name="noteId">Nhãn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Lỗi (nếu có) + phòng + nhãn đã nạp.</returns>
    private async Task<(APIResponse<RoomAdvancedNoteDTO>? Error, Room? Room, AdvancedNote? Note)> CheckAttachableAsync(int roomId, int noteId, CancellationToken ct)
    {
        var room = await _roomRepository.GetByIdAsync(roomId, cancellationToken: ct);   // khách sạn khác ⇒ 403
        if (room is null)
            return (APIResponseWith<RoomAdvancedNoteDTO>.WithMessage(false, "Phòng không tồn tại", nameof(CreateRoomAdvancedNoteCommand.RoomId)), null, null);
        // [Guard] Khoá ngoại tới entity theo khách sạn (A-84): nhãn khách sạn khác ⇒ ném 403; không tồn tại ⇒ false.
        var note = await _noteRepository.ExistsInSameHotelAsync(noteId, ct)
            ? await _noteRepository.GetByIdAsync(noteId, cancellationToken: ct)
            : null;
        if (note is null || !note.Status)
            return (APIResponseWith<RoomAdvancedNoteDTO>.WithMessage(false, MSG_NOTE_INACTIVE, nameof(CreateRoomAdvancedNoteCommand.AdvancedNoteId)), room, null);
        if (await _repository.AnyAsync(x => x.RoomId == roomId && x.AdvancedNoteId == noteId, ct))
            return (APIResponseWith<RoomAdvancedNoteDTO>.WithMessage(false, MSG_DUPLICATE, nameof(CreateRoomAdvancedNoteCommand.AdvancedNoteId)), room, note);
        return (null, room, note);
    }

    /// <summary>Gỡ MỘT nhãn khỏi phòng (xoá thật dòng nối — R-02-08-6).</summary>
    /// <param name="roomId">Phòng đang mở.</param>
    /// <param name="advancedNoteId">Nhãn cần gỡ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng vừa gỡ; hoặc «Dữ liệu không tồn tại» khi nhãn không còn gắn (đã bị gỡ bởi người khác).</returns>
    /// <remarks>
    /// [Rule] Không đếm tham chiếu; KHÔNG đổi bản ghi <c>AdvancedNote</c> của MOD-01. Phòng khách sạn khác ⇒ 403.
    /// [Side-effect] DELETE <c>dbo.RoomAdvancedNote</c> + MỘT dòng <c>adm.Log</c> theo phòng cùng giao dịch.
    /// </remarks>
    public async Task<APIResponse<RoomAdvancedNoteDTO>> Delete(int roomId, int advancedNoteId, CancellationToken ct = default)
    {
        try
        {
            var room = await _roomRepository.GetByIdAsync(roomId, cancellationToken: ct);   // khách sạn khác ⇒ 403
            if (room is null)
                return APIResponseWith<RoomAdvancedNoteDTO>.WithMessage(false, ResponseMessages.NotFound);
            var row = await _repository.FirstOrDefaultAsync(x => x.RoomId == roomId && x.AdvancedNoteId == advancedNoteId, asNoTracking: false, cancellationToken: ct);
            if (row is null)
                return APIResponseWith<RoomAdvancedNoteDTO>.WithMessage(false, ResponseMessages.NotFound);
            // Chỉ để ghi nhật ký / trả DTO: truy vấn lọc theo khách sạn — dòng nối trỏ nhãn khách sạn khác vẫn GỠ được (nó thuộc phòng của khách sạn này), không lộ Mã nhãn đó.
            var note = await _noteRepository.FirstOrDefaultAsync(x => x.Id == advancedNoteId, cancellationToken: ct);

            await _transaction.ExecuteInTransactionAsync(async () =>
            {
                _repository.Delete(row);
                await _logService.AddLogAsync("Room", room.Id, $"Gỡ ghi chú: {ChangeLogText.Quote(note?.Code)} → {ChangeLogText.Empty}");
                await _repository.SaveChangesAsync(ct);
            }, cancellationToken: ct);

            return APIResponseWith<RoomAdvancedNoteDTO>.StatusOk(note is null ? new RoomAdvancedNoteDTO { RoomId = roomId, AdvancedNoteId = advancedNoteId } : ToDto(roomId, note));
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogInformation("Ghi chú {NoteId} của phòng {RoomId} không còn khi gỡ (đã bị gỡ bởi người khác) — trả 'Dữ liệu không tồn tại'.", advancedNoteId, roomId);
            return APIResponseWith<RoomAdvancedNoteDTO>.WithMessage(false, ResponseMessages.NotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<RoomAdvancedNoteDTO>(ex); }
    }

    /// <summary>Hàm làm gì: ánh xạ nhãn sang DTO dòng đã gắn của một phòng. Trả về: DTO. Tác dụng phụ: không.</summary>
    /// <param name="roomId">Phòng.</param>
    /// <param name="note">Nhãn.</param>
    /// <returns>Dòng DTO.</returns>
    private static RoomAdvancedNoteDTO ToDto(int roomId, AdvancedNote note)
        => new() { RoomId = roomId, AdvancedNoteId = note.Id, Code = note.Code, Name = note.Name, Type = note.Type, Status = note.Status };
}
