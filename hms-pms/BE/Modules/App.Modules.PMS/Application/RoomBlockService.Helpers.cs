using System.Globalization;
using System.Linq.Expressions;
using System.Text.Json;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Application.RoomChange;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Modules.Identity.Application.DTO;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần HÀM PHỤ của <see cref="RoomBlockService"/>: tra / lưu <c>CommandRequest</c> (DC-08 — chỉ lưu <c>OK</c> và <c>ERR-STATE</c>), chạy GATE-08 (cổng hỏng ⇒ Chặn), tính ba cột tính ra cho DTO, dựng dòng nhật ký K78 / K79 / K80 và phát EV-21.
/// </summary>
public partial class RoomBlockService
{
    private const string CodeGateBlocked = "GATE_BLOCKED";

    private const string CodeGateUnavailable = "GATE_UNAVAILABLE";

    private const string CodeErrState = "ERR-STATE";

    private const string ReasonOpenExists = "OPEN_EXISTS";

    private const string ReasonAlreadyClosed = "ALREADY_CLOSED";

    private const string ReasonNotExtendable = "NOT_EXTENDABLE";

    private const string MSG_GATE_UNAVAILABLE = "Không kiểm tra được phòng này; hãy thử lại";

    private const string MSG_GATE_BLOCKED = "Phòng đang bị giữ, không thể khoá phòng";

    private const string MSG_WARNING_DEFAULT = "Phòng có đơn đặt phòng trùng khoảng ngày khoá";

    private const string MSG_OPEN_EXISTS = "Phòng đã có khoá loại này đang hiệu lực";

    private const string MSG_ALREADY_CLOSED = "Khoá này đã được đóng";

    private const string MSG_NOT_EXTENDABLE = "Chỉ gia hạn được khoá hỏng tạm thời";

    private const string MSG_NO_SYSTEM_DATE = "Khách sạn chưa có ngày hệ thống";

    private const string MSG_REQUEST_ID = "Mã yêu cầu không được để trống";

    private const int RequestIdMaxLength = 64;

    private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Hàm làm gì: tên cột sắp đầu tiên hợp lệ (chặn sắp theo cột lạ — <c>ListStandard</c>). Tham số: <paramref name="sortBy"/> — chuỗi client gửi. Trả về: tên cột hoặc rỗng. Tác dụng phụ: không.</summary>
    /// <param name="sortBy">Chuỗi sắp client gửi.</param>
    /// <returns>Tên cột hoặc rỗng.</returns>
    private static string FirstSortColumn(string? sortBy)
    {
        var valid = ListStandard.ValidateSortBy(sortBy, _sortableFields);
        return valid.Length == 0 ? string.Empty : valid.Split(',')[0].Trim();
    }

    /// <summary>
    /// Hàm làm gì: dựng điều kiện lọc của danh sách / đếm bằng <c>SearchBuilder</c> của lõi (RoomId · Type) + điều kiện «đang hiệu lực / đã đóng» tự dựng (State không phải cột).
    /// Tham số: <paramref name="command"/> — bộ lọc; <paramref name="withState"/> — có áp lọc State không (đếm chip thì không). Trả về: biểu thức lọc. Tác dụng phụ: không.
    /// </summary>
    /// <param name="command">Bộ lọc.</param>
    /// <param name="withState">Có áp lọc State.</param>
    /// <returns>Biểu thức lọc.</returns>
    private static Expression<Func<RoomBlock, bool>> BuildPredicate(RoomBlockSearchPagedCommand command, bool withState)
    {
        Expression<Func<RoomBlock, bool>>? custom = null;
        if (withState && command.State == ERoomBlockState.Open)
            custom = x => x.ActualEndDate == null;
        else if (withState && command.State == ERoomBlockState.Closed)
            custom = x => x.ActualEndDate != null;
        return SearchBuilder.BuildPredicate<RoomBlock, RoomBlockSearchPagedCommand>(command, custom);
    }

    /// <summary>
    /// Hàm làm gì: nạp phòng của lệnh — cùng khách sạn (<c>RequireSameHotelAsync</c>: khác ⇒ 403 qua <c>HotelAccessDeniedException</c>; không còn ⇒ «Dữ liệu không tồn tại» dưới ô <paramref name="field"/>) (R-02-06-1).
    /// Tham số: <paramref name="roomId"/> — Id phòng; <paramref name="field"/> — tên ô báo lỗi; <paramref name="ct"/> — token huỷ. Trả về: (phòng, lỗi) — đúng MỘT trong hai khác null. Tác dụng phụ: hai lần đọc CSDL.
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu phản hồi lỗi.</typeparam>
    /// <param name="roomId">Id phòng.</param>
    /// <param name="field">Tên ô báo lỗi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phòng hoặc phản hồi lỗi.</returns>
    private async Task<(Room? Room, APIResponse<T>? Error)> LoadRoomAsync<T>(int roomId, string field, CancellationToken ct)
    {
        try
        {
            await _roomRepository.RequireSameHotelAsync(roomId, ct);
        }
        catch (HotelReferenceNotFoundException)
        {
            return (null, APIResponseWith<T>.WithMessage(false, ResponseMessages.NotFound, field));
        }

        var room = await _roomRepository.GetByIdAsync(roomId, cancellationToken: ct);
        return room is null ? (null, APIResponseWith<T>.WithMessage(false, ResponseMessages.NotFound, field)) : (room, null);
    }

    /// <summary>
    /// Hàm làm gì: đọc ngày hệ thống của khách sạn (<c>TimeSystem</c>, không đồng hồ máy — R-02-06-4 / 15 / 18). Tham số: <paramref name="ct"/> — token huỷ.
    /// Trả về: (ngày, lỗi) — chưa có dòng ngày hệ thống ⇒ lỗi NO_SYSTEM_DATE «Khách sạn chưa có ngày hệ thống». Tác dụng phụ: một lần đọc CSDL.
    /// </summary>
    /// <typeparam name="T">Kiểu dữ liệu phản hồi lỗi.</typeparam>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngày hệ thống hoặc phản hồi lỗi.</returns>
    private async Task<(DateTime Date, APIResponse<T>? Error)> RequireSystemDateAsync<T>(CancellationToken ct)
    {
        var date = await _timeSystemRepository.GetBusinessDateAsync(ct);
        return date is { } value ? (value.Date, null) : (default, APIResponseWith<T>.WithMessage(false, MSG_NO_SYSTEM_DATE));
    }

    /// <summary>Hàm làm gì: ngày hệ thống cho phía ĐỌC (cột tính ra) — chưa có dòng thì dùng ngày đồng hồ máy làm dự phòng HIỂN THỊ (không dùng để kiểm luật ghi). Trả về: ngày 00:00. Tác dụng phụ: một lần đọc CSDL.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngày hệ thống hoặc ngày máy.</returns>
    private async Task<DateTime> SystemDateForReadAsync(CancellationToken ct)
        => (await _timeSystemRepository.GetBusinessDateAsync(ct))?.Date ?? AppClock.Now.Date;

    /// <summary>
    /// Hàm làm gì: kiểm hình dạng lệnh có <c>RequestId</c> (R-02-06-10): <c>RequestId</c> không trống, ≤ 64 ký tự. Tham số: <paramref name="requestId"/> — mã đã cắt khoảng trắng. Trả về: phản hồi lỗi (KHÔNG lưu) hoặc <c>null</c>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="requestId">Mã ý định thao tác.</param>
    /// <returns>Lỗi hoặc null.</returns>
    private static APIResponse<RoomBlockSaveResultDTO>? ValidateRequestId(string requestId)
    {
        if (requestId.Length == 0)
            return APIResponseWith<RoomBlockSaveResultDTO>.WithMessage(false, MSG_REQUEST_ID, "RequestId");
        if (requestId.Length > RequestIdMaxLength)
            return APIResponseWith<RoomBlockSaveResultDTO>.WithMessage(false, "Mã yêu cầu tối đa 64 ký tự", "RequestId");
        return null;
    }

    /// <summary>
    /// Hàm làm gì: tra <c>CommandRequest</c> theo (khách sạn, <paramref name="requestId"/>) TRƯỚC khi ghi (R-02-06-11). Tham số: <paramref name="requestId"/> — mã ý định; <paramref name="ct"/> — token huỷ.
    /// Trả về: <c>null</c> khi chưa có ⇒ chạy tiếp; đã <c>OK</c> ⇒ kết quả CŨ (<c>Status = true</c>, <c>IsDuplicate</c>, <c>ERR-DUP</c>) và KHÔNG ghi lần hai; đã <c>ERR-STATE</c> ⇒ lỗi với ĐÚNG câu cũ. Tác dụng phụ: một lần đọc CSDL.
    /// </summary>
    /// <param name="requestId">Mã ý định thao tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phản hồi phát lại hoặc null.</returns>
    private async Task<APIResponse<RoomBlockSaveResultDTO>?> ReplayAsync(string requestId, CancellationToken ct)
    {
        var stored = await _commandRequests.GetByRequestIdAsync(requestId, ct);
        if (stored is null)
            return null;

        if (stored.ResultCode == CommandRequest.ResultErrState)
        {
            var message = ReadStoredMessage(stored.ResultJson) ?? MSG_OPEN_EXISTS;
            return ErrState(message);
        }

        var result = ParseStoredResult(stored.ResultJson);
        result.IsDuplicate = true;
        result.ResultCode = RoomBlockSaveResultDTO.CodeDuplicate;
        if (result.Block is not null)
            await _userMapping.MapUserObjectAsync<RoomBlockDTO, MinApplicationUserDTO>(result.Block);   // DỰNG LẠI người tạo / đóng — bảng nền tảng KHÔNG giữ tên / ảnh đại diện
        return APIResponseWith<RoomBlockSaveResultDTO>.StatusOk(result);
    }

    /// <summary>Hàm làm gì: phản hồi LỖI xung đột trạng thái (ERR-STATE) của K78 / K79 — <c>Data.ResultCode = "ERR-STATE"</c> để giao diện sinh <c>RequestId</c> mới (R-02-06-10). Tham số: <paramref name="message"/> — câu lỗi. Trả về: phản hồi lỗi. Tác dụng phụ: không.</summary>
    /// <param name="message">Câu lỗi.</param>
    /// <returns>Phản hồi lỗi ERR-STATE.</returns>
    private static APIResponse<RoomBlockSaveResultDTO> ErrState(string message)
    {
        var response = APIResponseWith<RoomBlockSaveResultDTO>.WithMessage(false, message);
        response.Data = new RoomBlockSaveResultDTO { ResultCode = RoomBlockSaveResultDTO.CodeErrState };
        return response;
    }

    /// <summary>
    /// Hàm làm gì: từ chối vì xung đột trạng thái và LƯU kết quả <c>ERR-STATE</c> theo <c>RequestId</c> (R-02-06-11) rồi trả lỗi. Lỗi khi lưu (vd lần gửi song song đã lưu cùng <c>RequestId</c>) KHÔNG che câu lỗi.
    /// Tham số: <paramref name="requestId"/> — mã ý định; <paramref name="reasonCode"/> — mã nguyên nhân; <paramref name="message"/> — câu lỗi; <paramref name="ct"/> — token huỷ. Trả về: phản hồi lỗi ERR-STATE. Tác dụng phụ: ghi MỘT dòng <c>CommandRequest</c> trong giao dịch riêng.
    /// </summary>
    /// <param name="requestId">Mã ý định thao tác.</param>
    /// <param name="reasonCode">Mã nguyên nhân.</param>
    /// <param name="message">Câu lỗi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phản hồi lỗi ERR-STATE.</returns>
    private async Task<APIResponse<RoomBlockSaveResultDTO>> RejectStateAsync(string requestId, string reasonCode, string message, CancellationToken ct)
    {
        try
        {
            await _transaction.ExecuteInTransactionAsync(
                async () => await StoreAsync(requestId, CommandRequest.ResultErrState, reasonCode, JsonSerializer.Serialize(new Dictionary<string, string> { ["Message"] = message }), ct),
                cancellationToken: ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            _logger.LogInformation("CommandRequest {RequestId} đã được lưu bởi lần gửi song song — giữ nguyên, trả lỗi ERR-STATE", requestId);
        }

        return ErrState(message);
    }

    /// <summary>
    /// Hàm làm gì: ghi MỘT dòng <c>CommandRequest</c> (HotelId do repository có phạm vi đóng dấu). CHỈ gọi cho <c>OK</c> / <c>ERR-STATE</c> (R-02-06-11). Tham số: mã ý định, mã kết quả, mã nguyên nhân, JSON kết quả, token huỷ.
    /// Trả về: không. Tác dụng phụ: thêm + lưu một dòng.
    /// </summary>
    /// <param name="requestId">Mã ý định thao tác.</param>
    /// <param name="resultCode">OK hoặc ERR-STATE.</param>
    /// <param name="reasonCode">Mã nguyên nhân (ERR-STATE).</param>
    /// <param name="resultJson">JSON kết quả cũ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private async Task StoreAsync(string requestId, string resultCode, string? reasonCode, string resultJson, CancellationToken ct)
    {
        await _commandRequests.AddAsync(
            new CommandRequest { RequestId = requestId, ResultCode = resultCode, ReasonCode = reasonCode, ResultJson = resultJson, IsUsed = false, CreatedDate = AppClock.Now }, ct);
        await _commandRequests.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Hàm làm gì: dựng chuỗi JSON lưu ở <c>CommandRequest.ResultJson</c> cho kết quả Thành công: chỉ Id khoá + trường nghiệp vụ + cảnh báo; <c>CreatedUserObject</c> / <c>UpdatedUserObject</c> (tên hiển thị, ảnh đại diện) KHÔNG được lưu vào bảng nền tảng — dựng lại khi phát lại ERR-DUP.
    /// Tham số: <paramref name="saved"/> — kết quả vừa trả cho người dùng (không bị sửa). Trả về: JSON. Tác dụng phụ: không.
    /// </summary>
    /// <param name="saved">Kết quả Thành công.</param>
    /// <returns>JSON đã bỏ dữ liệu cá nhân.</returns>
    private static string SerializeForStore(RoomBlockSaveResultDTO saved)
    {
        var block = saved.Block;
        var slim = new RoomBlockSaveResultDTO
        {
            Block = block is null ? null : new RoomBlockDTO
            {
                Id = block.Id, RoomId = block.RoomId, Type = block.Type, Reason = block.Reason, StartDate = block.StartDate, PlannedEndDate = block.PlannedEndDate, ActualEndDate = block.ActualEndDate,
                State = block.State, EffectiveFrom = block.EffectiveFrom, EffectiveTo = block.EffectiveTo, IsOverdue = block.IsOverdue,
                CreatedDate = block.CreatedDate, CreatedUser = block.CreatedUser, UpdatedDate = block.UpdatedDate, UpdatedUser = block.UpdatedUser,
            },
            Warnings = saved.Warnings,
            ResultCode = saved.ResultCode,
        };
        return JsonSerializer.Serialize(slim, _json);
    }

    /// <summary>Hàm làm gì: đọc câu lỗi đã lưu của ERR-STATE. Tham số: <paramref name="json"/> — <c>ResultJson</c>. Trả về: câu lỗi hoặc <c>null</c>. Tác dụng phụ: không.</summary>
    /// <param name="json">JSON đã lưu.</param>
    /// <returns>Câu lỗi hoặc null.</returns>
    private static string? ReadStoredMessage(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json, _json)?.GetValueOrDefault("Message");
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Hàm làm gì: đọc kết quả Thành công đã lưu (khi gửi lại cùng <c>RequestId</c>). Tham số: <paramref name="json"/> — <c>ResultJson</c>. Trả về: DTO kết quả (rỗng khi không đọc được). Tác dụng phụ: không.</summary>
    /// <param name="json">JSON đã lưu.</param>
    /// <returns>DTO kết quả.</returns>
    private static RoomBlockSaveResultDTO ParseStoredResult(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new RoomBlockSaveResultDTO();
        try
        {
            return JsonSerializer.Deserialize<RoomBlockSaveResultDTO>(json, _json) ?? new RoomBlockSaveResultDTO();
        }
        catch (JsonException)
        {
            return new RoomBlockSaveResultDTO();
        }
    }

    /// <summary>
    /// Hàm làm gì: chạy GATE-08 cho khoá MỘT lần cho cả tập phòng (R-02-06-13 / 14). Cổng NÉM lỗi hoặc trả <c>null</c> ⇒ MỌI phòng Chặn «Không kiểm tra được phòng này; hãy thử lại».
    /// Tham số: <paramref name="roomIds"/> — các phòng; <paramref name="startDate"/> / <paramref name="plannedEndDate"/> — khoảng ngày khoá; <paramref name="ct"/> — token huỷ. Trả về: kết quả cổng (không bao giờ null). Tác dụng phụ: do bên đăng ký quyết định; KHÔNG ghi.
    /// </summary>
    /// <param name="roomIds">Các phòng cần kiểm.</param>
    /// <param name="startDate">Ngày bắt đầu khoá.</param>
    /// <param name="plannedEndDate">Ngày cuối dự kiến.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả cổng.</returns>
    private async Task<RoomBlockGateResult> RunBlockGateAsync(IReadOnlyCollection<int> roomIds, DateTime startDate, DateTime? plannedEndDate, CancellationToken ct)
    {
        if (roomIds.Count == 0)
            return RoomBlockGateResult.AllValid();
        try
        {
            return await _gate.CheckBlockAsync(roomIds, startDate, plannedEndDate, ct) ?? RoomBlockGateResult.AllBlocked(roomIds, MSG_GATE_UNAVAILABLE);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GATE-08 (khoá phòng) không trả được kết quả ({Count} phòng) — coi là Chặn (R-02-06-14)", roomIds.Count);
            return RoomBlockGateResult.AllBlocked(roomIds, MSG_GATE_UNAVAILABLE);
        }
    }

    /// <summary>Hàm làm gì: thông điệp Chặn của một mục cổng (trống ⇒ câu mặc định). Tham số: mục cổng. Trả về: câu thông điệp. Tác dụng phụ: không.</summary>
    /// <param name="item">Mục kết quả cổng.</param>
    /// <returns>Thông điệp Chặn.</returns>
    private static string BlockedMessage(RoomBlockGateItem item) => string.IsNullOrWhiteSpace(item.Message) ? MSG_GATE_BLOCKED : item.Message;

    /// <summary>
    /// Hàm làm gì: đổi mục cổng mức Cảnh báo thành các dòng của hộp M5 — MỖI đơn trùng một dòng (mã đặt phòng, khoảng ngày, câu bên đăng ký); không nêu đơn nào thì MỘT dòng chỉ có câu cảnh báo. Mức khác Cảnh báo ⇒ rỗng.
    /// Tham số: <paramref name="item"/> — mục cổng. Trả về: danh sách cảnh báo. Tác dụng phụ: không.
    /// </summary>
    /// <param name="item">Mục kết quả cổng của phòng.</param>
    /// <returns>Các dòng cảnh báo.</returns>
    private static List<RoomBlockWarningDTO> ToWarnings(RoomBlockGateItem item)
    {
        if (item.Verdict != ERoomGateVerdict.Warning)
            return [];
        var message = item.Message ?? string.Empty;
        var orders = item.Orders ?? [];
        // Ghi chú KHÔNG gắn đơn (thiếu tồn theo loại phòng — đề bài «tồn phòng» 2026-12-26, R-02-06-13): mỗi ghi chú một dòng chỉ có Message, đặt SAU các dòng đơn (giao diện tự hiện dòng không gắn đơn).
        var notes = (item.Notes ?? []).Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => new RoomBlockWarningDTO { Message = n }).ToList();
        if (orders.Count == 0)
        {
            // Chỉ có ghi chú thiếu tồn (không đơn trùng, không câu chung) ⇒ KHÔNG chèn câu mặc định «Phòng có đơn đặt phòng trùng khoảng ngày khoá» — phòng này không có đơn trùng.
            if (notes.Count > 0 && string.IsNullOrWhiteSpace(message))
                return notes;
            return [new RoomBlockWarningDTO { Message = string.IsNullOrWhiteSpace(message) ? MSG_WARNING_DEFAULT : message }, .. notes];
        }

        return [.. orders.Select(o => new RoomBlockWarningDTO { ReservationCode = o.ReservationCode, FromDate = o.FromDate, ToDate = o.ToDate, Message = string.IsNullOrWhiteSpace(o.Message) ? message : o.Message }), .. notes];   // câu riêng của dòng (bản kiểm thật) thắng câu chung
    }

    /// <summary>
    /// Hàm làm gì: phản hồi «hệ thống bận» khi chờ khoá tồn / khoá hàng phòng quá hạn (Đóng ngày hoặc lệnh khác đang giữ — R-02-06-26): <c>ERR-BUSY</c> «Hệ thống đang đóng ngày, thử lại sau ít phút.», không ghi gì (giao dịch đã huỷ),
    /// KHÔNG lưu theo <c>RequestId</c> nên bấm lại vẫn chạy. Trả về: phản hồi lỗi kèm <c>Data.ResultCode = ERR-BUSY</c>. Tác dụng phụ: ghi log mức Information.
    /// </summary>
    /// <returns>Phản hồi lỗi ERR-BUSY.</returns>
    private APIResponse<RoomBlockSaveResultDTO> BusyResponse()
    {
        _logger.LogInformation("Chờ khoá tồn phòng quá hạn khi khoá phòng — giao dịch đã huỷ, báo ERR-BUSY (không lưu theo RequestId).");
        var response = APIResponseWith<RoomBlockSaveResultDTO>.WithMessage(false, ReservationRules.MsgBusy);
        response.Data = new RoomBlockSaveResultDTO { ResultCode = ReservationRules.CodeErrBusy };
        return response;
    }

    /// <summary>
    /// Hàm làm gì (đề bài «tồn phòng» 2026-12-26, mục 2 vòng sửa): so ngày hệ thống ĐỌC DƯỚI khoá (<see cref="IRoomStockLock.LockAsync"/>) với ngày đã đọc TRƯỚC giao dịch — Đóng ngày xong trong lúc chờ khoá thì ngày đã đọc là ngày CŨ và
    /// <c>closeDate</c> / <c>newStart</c> / kiểm ngày của khoá mới sai theo. Khác nhau ⇒ NÉM <see cref="ReservationLockTimeoutException"/> để lệnh đơn xử y như chờ khoá quá hạn (<c>ERR-BUSY</c>, không lưu theo <c>RequestId</c>, người dùng bấm lại sẽ chạy với ngày mới)
    /// và dòng lô thành dòng Lỗi <c>ERR-BUSY</c> (<c>HotelCatalogWriteErrors.MapBatchFailure</c>). Chưa có dòng ngày hệ thống dưới khoá (<c>null</c>) ⇒ không kiểm. Tác dụng phụ: ném ngoại lệ khi lệch.
    /// </summary>
    /// <param name="lockedDate">Ngày hệ thống đọc dưới khoá (null = chưa có).</param>
    /// <param name="readDate">Ngày hệ thống đã đọc trước giao dịch.</param>
    private static void RequireSameSystemDate(DateTime? lockedDate, DateTime readDate)
    {
        if (lockedDate is { } locked && locked.Date != readDate.Date)
            throw new ReservationLockTimeoutException();
    }

    /// <summary>Hàm làm gì: gán BA cột tính ra + State cho DTO bằng <see cref="RoomBlockRules"/> (R-02-06-22 / 23). Tham số: <paramref name="dto"/> — DTO đã ánh xạ từ entity; <paramref name="systemDate"/> — ngày hệ thống. Trả về: không. Tác dụng phụ: sửa DTO.</summary>
    /// <param name="dto">DTO khoá.</param>
    /// <param name="systemDate">Ngày hệ thống.</param>
    private static void ApplyComputed(RoomBlockDTO dto, DateTime systemDate)
    {
        dto.State = RoomBlockRules.StateOf(dto.ActualEndDate);
        dto.EffectiveFrom = RoomBlockRules.EffectiveFrom(dto.StartDate);
        dto.EffectiveTo = RoomBlockRules.EffectiveTo(dto.PlannedEndDate, dto.ActualEndDate, systemDate);
        dto.IsOverdue = RoomBlockRules.IsOverdue(dto.PlannedEndDate, dto.ActualEndDate, systemDate);
    }

    /// <summary>Hàm làm gì: dựng DTO đầy đủ của MỘT khoá (cột tính ra + người tạo / đóng). Tham số: entity, ngày hệ thống, token huỷ. Trả về: DTO. Tác dụng phụ: đọc tên người dùng.</summary>
    /// <param name="entity">Khoá.</param>
    /// <param name="systemDate">Ngày hệ thống.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>DTO khoá.</returns>
    private async Task<RoomBlockDTO> ToDtoAsync(RoomBlock entity, DateTime systemDate, CancellationToken ct)
    {
        var dto = _mapper.Map<RoomBlockDTO>(entity);
        ApplyComputed(dto, systemDate);
        await _userMapping.MapUserObjectAsync<RoomBlockDTO, MinApplicationUserDTO>(dto);
        return dto;
    }

    /// <summary>Hàm làm gì: gán cột tính ra + người tạo / đóng cho một trang DTO (danh sách và «Xuất đã chọn»). Tham số: <paramref name="items"/> — các DTO; <paramref name="ct"/> — token huỷ. Trả về: không. Tác dụng phụ: một lần đọc ngày hệ thống + đọc người dùng; sửa DTO.</summary>
    /// <param name="items">Các DTO cần hoàn thiện.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private async Task HydrateAsync(List<RoomBlockDTO>? items, CancellationToken ct)
    {
        if (items is null || items.Count == 0)
            return;
        var systemDate = await SystemDateForReadAsync(ct);
        foreach (var item in items)
            ApplyComputed(item, systemDate);
        await _userMapping.MapUserObjectsAsync<RoomBlockDTO, MinApplicationUserDTO>(items);   // WithSearchPaged không gắn kiểu MinApplicationUserDTO (R30)
    }

    /// <summary>Hàm làm gì: phát EV-21 qua <see cref="IEventPublisher"/> (trong cùng giao dịch logic — R-02-06-24). Tham số: khoá, loại sự kiện, khoá cũ (gia hạn), token huỷ. Trả về: tác vụ. Tác dụng phụ: phát sự kiện.</summary>
    /// <param name="block">Khoá (gia hạn: khoá MỚI).</param>
    /// <param name="changeType">DAT / DONG / GIA_HAN.</param>
    /// <param name="previousBlockId">Khoá cũ bị đóng (gia hạn).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    private Task PublishAsync(RoomBlock block, string changeType, int? previousBlockId, CancellationToken ct)
        => _events.PublishAsync(new RoomBlockChangedEvent(block.HotelId, block.Id, block.RoomId, block.Type, block.StartDate, block.PlannedEndDate, block.ActualEndDate, block.Reason, changeType, previousBlockId), ct);

    /// <summary>Hàm làm gì: ngày dạng <c>yyyy-MM-dd</c> cho dòng nhật ký (không phụ thuộc văn hoá); trống ⇒ <see cref="ChangeLogText.Empty"/>. Tham số: ngày. Trả về: chữ. Tác dụng phụ: không.</summary>
    /// <param name="date">Ngày.</param>
    /// <returns>Chữ ngày.</returns>
    private static string Day(DateTime? date) => date is { } value ? value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : ChangeLogText.Empty;

    /// <summary>Hàm làm gì: dòng nhật ký K78 «CreateRoomBlock: …» (R-02-06-27 / 29). Tham số: khoá mới, mã phòng. Trả về: câu nhật ký. Tác dụng phụ: không.</summary>
    /// <param name="block">Khoá mới.</param>
    /// <param name="roomCode">Mã phòng.</param>
    /// <returns>Câu nhật ký.</returns>
    private static string CreateLogText(RoomBlock block, string roomCode)
        => $"CreateRoomBlock: phòng {roomCode}, loại {block.Type.ToDisplayName()}, từ {Day(block.StartDate)}, đến {Day(block.PlannedEndDate)}, lý do {ChangeLogText.Quote(block.Reason, 200)}";

    /// <summary>Hàm làm gì: dòng nhật ký K80 «CloseRoomBlock: …» theo khuôn «trường: cũ → mới» (A-67). Tham số: khoá đã đóng, mã phòng. Trả về: câu nhật ký. Tác dụng phụ: không.</summary>
    /// <param name="block">Khoá đã đóng.</param>
    /// <param name="roomCode">Mã phòng.</param>
    /// <returns>Câu nhật ký.</returns>
    private static string CloseLogText(RoomBlock block, string roomCode)
        => $"CloseRoomBlock: phòng {roomCode}, loại {block.Type.ToDisplayName()}, Ngày kết thúc thực tế: {ChangeLogText.Empty} → {Day(block.ActualEndDate)}";

    /// <summary>Hàm làm gì: dòng nhật ký K79 ghi theo khoá CŨ (đóng). Tham số: khoá cũ đã đóng, mã phòng. Trả về: câu nhật ký. Tác dụng phụ: không.</summary>
    /// <param name="old">Khoá cũ đã đóng.</param>
    /// <param name="roomCode">Mã phòng.</param>
    /// <returns>Câu nhật ký.</returns>
    private static string ExtendOldLogText(RoomBlock old, string roomCode)
        => $"ExtendRoomBlock: phòng {roomCode}, đóng khoá cũ — Ngày kết thúc thực tế: {ChangeLogText.Empty} → {Day(old.ActualEndDate)}";

    /// <summary>Hàm làm gì: dòng nhật ký K79 ghi theo khoá MỚI. Tham số: khoá mới, Id khoá cũ, mã phòng. Trả về: câu nhật ký. Tác dụng phụ: không.</summary>
    /// <param name="block">Khoá mới.</param>
    /// <param name="previousBlockId">Id khoá cũ.</param>
    /// <param name="roomCode">Mã phòng.</param>
    /// <returns>Câu nhật ký.</returns>
    private static string ExtendNewLogText(RoomBlock block, int previousBlockId, string roomCode)
        => $"ExtendRoomBlock: phòng {roomCode}, ghi khoá mới thay khoá #{previousBlockId}, loại {block.Type.ToDisplayName()}, từ {Day(block.StartDate)}, đến {Day(block.PlannedEndDate)}, lý do {ChangeLogText.Quote(block.Reason, 200)}";
}
