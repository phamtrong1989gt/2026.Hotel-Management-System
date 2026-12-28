using System.Text.Json;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Lớp DÙNG CHUNG chống gửi trùng lệnh ghi bằng <c>RequestId</c> + <c>CommandRequest</c> (DC-08, INV-19) — trích từ cách làm ĐÃ REVIEW của <c>RoomBlockService</c> (#12; <c>ReplayAsync</c> · <c>RejectStateAsync</c> · <c>StoreAsync</c> · <c>ConflictAsync</c>); RoomBlock CHƯA chuyển sang lớp này (việc <c>/vibe</c> sau).
/// <para>Hành vi (BẤT BIẾN — có test): (1) TRA (<c>HotelId</c>, <c>RequestId</c>) TRƯỚC khi ghi (<see cref="ReplayAsync{TResult}"/>); (2) đã <c>OK</c> ⇒ trả kết quả CŨ với <c>Status = true</c>, <c>IsDuplicate = true</c>, <c>ResultCode = "ERR-DUP"</c> và KHÔNG ghi lần hai;
/// đã <c>ERR-STATE</c> ⇒ trả lại ĐÚNG câu lỗi đã lưu; (3) CHỈ lưu <c>OK</c> (<see cref="StoreOkAsync"/>, CÙNG giao dịch với dòng nghiệp vụ) và <c>ERR-STATE</c> (<see cref="RejectStateAsync{TResult}"/>, giao dịch riêng) — mọi từ chối khác KHÔNG lưu để gửi lại sau khi sửa vẫn chạy;
/// (4) <c>ResultJson</c> do dịch vụ dựng, CHỈ Id + trường nghiệp vụ (KHÔNG tên / ảnh đại diện người dùng — dựng lại khi phát lại bằng hàm <c>rebuild</c>); (5) phạm vi theo <c>HotelId</c> nhờ <see cref="ICommandRequestRepository"/> có phạm vi khách sạn;
/// (6) hai lệnh đồng thời cùng <c>RequestId</c>: bên thua KHÔNG được báo lỗi khi bên thắng đã Thành công — (a) bên thua vỡ khoá chính khi ghi <c>OK</c> (<c>IsUniqueViolation</c>) ⇒ dịch vụ gọi lại <see cref="ReplayAsync{TResult}"/> rồi mới báo lỗi riêng của nó;
/// (b) bên thua bị từ chối <c>ERR-STATE</c> (lệch mốc / mất cuộc đua cập nhật) mà dòng của bên thắng đã có ⇒ <see cref="RejectStateAsync{TResult}"/> nuốt vỡ khoá chính rồi TRA LẠI và trả kết quả ĐÃ LƯU (<c>OK</c> ⇒ phát lại <c>ERR-DUP</c> với dữ liệu cũ; đã <c>ERR-STATE</c> ⇒ giữ <c>ERR-STATE</c>), KHÔNG dựng <c>ERR-STATE</c> mới đè lên thành công.</para>
/// Dịch vụ KHÔNG đăng ký lớp này vào DI: tự dựng từ <see cref="ICommandRequestRepository"/> + <see cref="ITransactionExecutor"/> + <see cref="ILogger"/> đã tiêm (cùng ngữ cảnh khách sạn / giao dịch của chính dịch vụ).
/// </summary>
public sealed class CommandRequestGuard
{
    /// <summary>Mã kết quả Thành công.</summary>
    public const string CodeOk = CommandRequest.ResultOk;

    /// <summary>Mã kết quả của lần gửi LẠI cùng <c>RequestId</c> đã Thành công (Status true, <c>IsDuplicate</c>).</summary>
    public const string CodeDuplicate = "ERR-DUP";

    /// <summary>Mã kết quả «xung đột trạng thái» (lưu theo <c>RequestId</c>; giao diện sinh <c>RequestId</c> MỚI).</summary>
    public const string CodeErrState = CommandRequest.ResultErrState;

    /// <summary>Độ dài tối đa của <c>RequestId</c> (cột <c>varchar(64)</c>).</summary>
    public const int RequestIdMaxLength = 64;

    /// <summary>Tên ô báo lỗi của <c>RequestId</c>.</summary>
    public const string FieldRequestId = "RequestId";

    /// <summary>Số mã tối đa một câu truy vấn của <see cref="ReadOkAsync{TResult}"/> (dưới trần tham số của SQL Server).</summary>
    public const int ReadChunk = 500;

    private const string MsgRequestIdRequired = "Mã yêu cầu không được để trống";

    private const string MsgRequestIdTooLong = "Mã yêu cầu tối đa 64 ký tự";

    private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

    private readonly ICommandRequestRepository _repository;
    private readonly ITransactionExecutor _transaction;
    private readonly ILogger _logger;

    /// <summary>
    /// Hàm làm gì: dựng lớp chống gửi trùng trên repository / giao dịch / log của DỊCH VỤ gọi. Tham số: <paramref name="repository"/> — repository <c>CommandRequest</c> có phạm vi khách sạn; <paramref name="transaction"/> — bộ chạy giao dịch của dịch vụ; <paramref name="logger"/> — log của dịch vụ.
    /// Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="repository">Repository CommandRequest (có phạm vi khách sạn).</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="logger">Log của dịch vụ.</param>
    public CommandRequestGuard(ICommandRequestRepository repository, ITransactionExecutor transaction, ILogger logger)
    {
        _repository = repository;
        _transaction = transaction;
        _logger = logger;
    }

    /// <summary>Hàm làm gì: chuẩn hoá <c>RequestId</c> client gửi (bỏ khoảng trắng đầu / cuối; null ⇒ rỗng). Tham số: <paramref name="requestId"/> — mã thô. Trả về: mã đã cắt. Tác dụng phụ: không.</summary>
    /// <param name="requestId">Mã thô.</param>
    /// <returns>Mã đã cắt.</returns>
    public static string Normalize(string? requestId) => (requestId ?? string.Empty).Trim();

    /// <summary>
    /// Hàm làm gì: kiểm HÌNH DẠNG <c>RequestId</c> (không trống, ≤ 64) — lỗi này KHÔNG lưu. Tham số: <paramref name="requestId"/> — mã đã chuẩn hoá.
    /// Trả về: phản hồi lỗi dưới ô <c>RequestId</c> hoặc <c>null</c> khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <typeparam name="TResult">Kiểu dữ liệu phản hồi.</typeparam>
    /// <param name="requestId">Mã đã chuẩn hoá.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static APIResponse<TResult>? ValidateRequestId<TResult>(string requestId)
    {
        if (requestId.Length == 0)
            return APIResponseWith<TResult>.WithMessage(false, MsgRequestIdRequired, FieldRequestId);
        if (requestId.Length > RequestIdMaxLength)
            return APIResponseWith<TResult>.WithMessage(false, MsgRequestIdTooLong, FieldRequestId);
        return null;
    }

    /// <summary>
    /// Hàm làm gì: tra <c>CommandRequest</c> theo (khách sạn, <paramref name="requestId"/>) TRƯỚC khi ghi. Tham số: <paramref name="requestId"/> — mã đã chuẩn hoá; <paramref name="stateFallback"/> — câu <c>ERR-STATE</c> khi bản lưu không đọc được; <paramref name="rebuild"/> — dựng lại phần KHÔNG lưu của kết quả cũ (tên người dùng …), có thể null; <paramref name="ct"/> — token huỷ.
    /// Trả về: <c>null</c> khi chưa có ⇒ chạy tiếp; đã <c>OK</c> ⇒ kết quả CŨ (Status true, <c>IsDuplicate</c>, <c>ERR-DUP</c>); đã <c>ERR-STATE</c> ⇒ lỗi với ĐÚNG câu cũ. Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <typeparam name="TResult">DTO kết quả của lệnh.</typeparam>
    /// <param name="requestId">Mã ý định thao tác.</param>
    /// <param name="stateFallback">Câu ERR-STATE dự phòng.</param>
    /// <param name="rebuild">Hàm dựng lại phần không lưu, hoặc null.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phản hồi phát lại hoặc null.</returns>
    public async Task<APIResponse<TResult>?> ReplayAsync<TResult>(string requestId, string stateFallback, Func<TResult, Task>? rebuild, CancellationToken ct)
        where TResult : class, ICommandRequestResult, new()
    {
        var stored = await _repository.GetByRequestIdAsync(requestId, ct);
        if (stored is null)
            return null;

        if (stored.ResultCode == CommandRequest.ResultErrState)
            return ErrState<TResult>(ReadMessage(stored.ResultJson) ?? stateFallback);

        var result = Parse<TResult>(stored.ResultJson);
        result.IsDuplicate = true;
        result.ResultCode = CodeDuplicate;
        if (rebuild is not null)
            await rebuild(result);
        return APIResponseWith<TResult>.StatusOk(result);
    }

    /// <summary>
    /// Hàm làm gì: đọc kết quả <c>OK</c> đã lưu của NHIỀU mã một lần (bảng phát lại của lô tìm khoản mỗi dòng đã ghi). Tham số: <paramref name="requestIds"/> — các mã; <paramref name="ct"/> — token huỷ.
    /// Trả về: mã → kết quả, chỉ gồm mã đã <c>OK</c> (so mã không phân biệt hoa thường như CSDL). Tác dụng phụ: chỉ đọc, mỗi <see cref="ReadChunk"/> mã một câu.
    /// </summary>
    /// <typeparam name="TResult">DTO kết quả của lệnh.</typeparam>
    /// <param name="requestIds">Các mã ý định thao tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mã → kết quả đã lưu.</returns>
    public async Task<Dictionary<string, TResult>> ReadOkAsync<TResult>(IReadOnlyCollection<string> requestIds, CancellationToken ct) where TResult : class, new()
    {
        var results = new Dictionary<string, TResult>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in requestIds.Chunk(ReadChunk))
        {
            var ids = part.ToList();
            var rows = await _repository.SearchAsync(predicate: x => ids.Contains(x.RequestId) && x.ResultCode == CommandRequest.ResultOk, select: x => new { x.RequestId, x.ResultJson }, cancellationToken: ct);
            foreach (var row in rows)
                results[row.RequestId] = Parse<TResult>(row.ResultJson);
        }

        return results;
    }

    /// <summary>
    /// Hàm làm gì: phản hồi LỖI xung đột trạng thái (ERR-STATE) — <c>Data.ResultCode = "ERR-STATE"</c> để giao diện sinh <c>RequestId</c> mới. Tham số: <paramref name="message"/> — câu lỗi.
    /// Trả về: phản hồi lỗi (Status false). Tác dụng phụ: không.
    /// </summary>
    /// <typeparam name="TResult">DTO kết quả của lệnh.</typeparam>
    /// <param name="message">Câu lỗi.</param>
    /// <returns>Phản hồi lỗi ERR-STATE.</returns>
    public static APIResponse<TResult> ErrState<TResult>(string message) where TResult : class, ICommandRequestResult, new()
    {
        var response = APIResponseWith<TResult>.WithMessage(false, message);
        response.Data = new TResult { ResultCode = CodeErrState };
        return response;
    }

    /// <summary>
    /// Hàm làm gì: từ chối vì xung đột trạng thái và LƯU kết quả <c>ERR-STATE</c> theo <c>RequestId</c> rồi trả lỗi. Khi lưu vỡ khoá chính (<c>IsUniqueViolation</c>) nghĩa là một lần gửi SONG SONG cùng <c>RequestId</c> đã lưu dòng của nó: nuốt lỗi, TRA LẠI dòng đó (<see cref="ReplayAsync{TResult}"/>)
    /// và trả KẾT QUẢ ĐÃ LƯU — dòng <c>OK</c> ⇒ phát lại <c>ERR-DUP</c> (Status true, <c>IsDuplicate</c>, dữ liệu cũ; lần đầu ĐÃ thành công nên không được báo lỗi), dòng <c>ERR-STATE</c> ⇒ đúng câu đã lưu; chỉ khi không đọc lại được dòng nào mới trả <c>ERR-STATE</c> với <paramref name="message"/>.
    /// Tham số: <paramref name="requestId"/> — mã ý định; <paramref name="reasonCode"/> — mã nguyên nhân (≤ 50); <paramref name="message"/> — câu lỗi; <paramref name="ct"/> — token huỷ; <paramref name="rebuild"/> — dựng lại phần không lưu của kết quả CŨ khi phát lại (xem <see cref="ReplayAsync{TResult}"/>), có thể null. Trả về: phản hồi ERR-STATE, hoặc kết quả đã lưu của lần gửi song song. Tác dụng phụ: ghi MỘT dòng <c>CommandRequest</c> trong giao dịch riêng (hoặc đọc lại dòng đã có).
    /// </summary>
    /// <typeparam name="TResult">DTO kết quả của lệnh.</typeparam>
    /// <param name="requestId">Mã ý định thao tác.</param>
    /// <param name="reasonCode">Mã nguyên nhân.</param>
    /// <param name="message">Câu lỗi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <param name="rebuild">Hàm dựng lại phần không lưu của kết quả cũ, hoặc null.</param>
    /// <returns>Phản hồi ERR-STATE hoặc kết quả đã lưu của lần gửi song song.</returns>
    public async Task<APIResponse<TResult>> RejectStateAsync<TResult>(string requestId, string reasonCode, string message, CancellationToken ct, Func<TResult, Task>? rebuild = null)
        where TResult : class, ICommandRequestResult, new()
    {
        try
        {
            await _transaction.ExecuteInTransactionAsync(
                async () => await InsertAsync(requestId, CodeErrState, reasonCode, JsonSerializer.Serialize(new Dictionary<string, string> { ["Message"] = message }), ct),
                cancellationToken: ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            _logger.LogInformation("CommandRequest {RequestId} đã được lưu bởi lần gửi song song — tra lại và trả kết quả đã lưu", requestId);
            return await ReplayAsync<TResult>(requestId, message, rebuild, ct) ?? ErrState<TResult>(message);
        }

        return ErrState<TResult>(message);
    }

    /// <summary>
    /// Hàm làm gì: ghi dòng <c>CommandRequest</c> <c>OK</c> — gọi TRONG giao dịch ghi của dịch vụ để dòng nghiệp vụ và dấu «đã xử lý» cùng commit hoặc cùng rollback. Tham số: <paramref name="requestId"/> — mã ý định; <paramref name="resultJson"/> — JSON kết quả đã bỏ dữ liệu cá nhân (xem <see cref="Serialize{TResult}"/>); <paramref name="ct"/> — token huỷ.
    /// Trả về: không. Tác dụng phụ: thêm + lưu một dòng.
    /// </summary>
    /// <param name="requestId">Mã ý định thao tác.</param>
    /// <param name="resultJson">JSON kết quả cũ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    public Task StoreOkAsync(string requestId, string resultJson, CancellationToken ct)
        => InsertAsync(requestId, CodeOk, reasonCode: null, resultJson, ct);

    /// <summary>
    /// Hàm làm gì: dựng chuỗi JSON lưu ở <c>ResultJson</c> từ DTO kết quả ĐÃ BỎ dữ liệu cá nhân (dịch vụ dựng bản «mỏng»: chỉ Id + trường nghiệp vụ). Tham số: <paramref name="slim"/> — DTO mỏng. Trả về: JSON. Tác dụng phụ: không.
    /// </summary>
    /// <typeparam name="TResult">DTO kết quả của lệnh.</typeparam>
    /// <param name="slim">DTO mỏng.</param>
    /// <returns>JSON để lưu.</returns>
    public static string Serialize<TResult>(TResult slim) where TResult : class => JsonSerializer.Serialize(slim, _json);

    private async Task InsertAsync(string requestId, string resultCode, string? reasonCode, string resultJson, CancellationToken ct)
    {
        await _repository.AddAsync(
            new CommandRequest { RequestId = requestId, ResultCode = resultCode, ReasonCode = reasonCode, ResultJson = resultJson, IsUsed = false, CreatedDate = AppClock.Now }, ct);
        await _repository.SaveChangesAsync(ct);
    }

    private static string? ReadMessage(string? json)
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

    private static TResult Parse<TResult>(string? json) where TResult : class, new()
    {
        if (string.IsNullOrWhiteSpace(json))
            return new TResult();
        try
        {
            return JsonSerializer.Deserialize<TResult>(json, _json) ?? new TResult();
        }
        catch (JsonException)
        {
            return new TResult();
        }
    }
}
