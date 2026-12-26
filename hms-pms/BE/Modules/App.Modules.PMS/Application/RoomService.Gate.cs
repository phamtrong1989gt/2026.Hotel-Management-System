using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.RoomChange;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần CỔNG GATE-08 của <see cref="RoomService"/> (R-02-05-10/11/36/37; A-90 mục 4): gọi <see cref="IRoomChangeGate"/> MỘT lần cho cả tập phòng (bước kiểm gom / xem trước), coi cổng không trả được là Chặn (R-02-05-10), áp kết quả cho Sửa (Chặn ⇒ không ghi; Cảnh báo ⇒ chỉ ghi khi người dùng xác nhận)
/// và cho hàng loạt (Chặn ⇒ dòng lỗi GATE_BLOCKED; Cảnh báo ⇒ chạy tiếp vì lần gọi hàng loạt đã là xác nhận MỘT lần), cùng endpoint xem trước <c>CheckGate</c>.
/// Từ 2026-12-26 (đề bài «tồn phòng»; R-02-05-37): hàng loạt còn chạy LẠI cổng cho TỪNG phòng trong giao dịch của phòng đó, sau khi lấy khoá tồn + khoá hàng phòng (<see cref="EnsureGateAllowsAsync"/>); Xoá phòng đang Sử dụng chạy cổng (<c>Deactivate</c>) trong giao dịch xoá (R-02-05-14).
/// Cổng kiểm cả TỒN THEO LOẠI PHÒNG (R-06-03-18 mục d): loại thiếu ⇒ Chặn mọi phòng của loại trong tập.
/// </summary>
public partial class RoomService
{
    /// <summary>Mã lỗi của dòng hàng loạt bị cổng chặn.</summary>
    private const string CodeGateBlocked = "GATE_BLOCKED";

    /// <summary>Câu báo khi cổng không trả được kết quả (R-02-05-10: tính là vướng mức chặn; lấy câu của BR-M02-041).</summary>
    private const string MSG_GATE_UNAVAILABLE = "Không kiểm tra được phòng này; hãy thử lại";

    /// <summary>Câu mặc định khi bên đăng ký Chặn mà không nêu thông điệp [AI-PROPOSED].</summary>
    private const string MSG_GATE_BLOCKED = "Phòng đang bị giữ, không thể thực hiện thay đổi này";

    /// <summary>
    /// Hàm làm gì: chạy GATE-08 MỘT lần cho cả tập phòng. Cổng ném ngoại lệ / trả <c>null</c> ⇒ MỌI phòng bị Chặn với câu «Không kiểm tra được phòng này; hãy thử lại» (R-02-05-10) — không bao giờ cho qua khi cổng hỏng.
    /// Huỷ yêu cầu (<see cref="OperationCanceledException"/>) được ném tiếp. Tác dụng phụ: do bên đăng ký quyết định; KHÔNG ghi.
    /// </summary>
    /// <param name="roomIds">Các Id phòng (cùng khách sạn).</param>
    /// <param name="kind">Loại thay đổi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả cổng cho tập phòng.</returns>
    private async Task<RoomGateResult> RunGateAsync(IReadOnlyCollection<int> roomIds, ERoomChangeKind kind, CancellationToken ct)
    {
        if (roomIds.Count == 0)
            return RoomGateResult.AllValid();
        try
        {
            return await _gate.CheckAsync(roomIds, kind, ct) ?? RoomGateResult.AllBlocked(roomIds, MSG_GATE_UNAVAILABLE);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GATE-08 không trả được kết quả (loại {Kind}, {Count} phòng) — coi là Chặn (R-02-05-10)", kind, roomIds.Count);
            return RoomGateResult.AllBlocked(roomIds, MSG_GATE_UNAVAILABLE);
        }
    }

    /// <summary>
    /// Hàm làm gì: áp GATE-08 cho SỬA MỘT phòng (gọi TRONG giao dịch ghi — TX-11): đổi loại ⇒ cổng <c>ChangeRoomType</c>; tắt Trạng thái ⇒ cổng <c>Deactivate</c>. Chặn ⇒ lỗi dưới ô tương ứng, không ghi (R-02-05-10);
    /// Cảnh báo mà thiếu xác nhận ⇒ lỗi dưới ô <c>ConfirmWarnings</c> nêu các cảnh báo, không ghi (R-02-05-11). Không đổi loại / không tắt ⇒ KHÔNG gọi cổng (R-02-05-9/12).
    /// </summary>
    /// <param name="roomId">Id phòng.</param>
    /// <param name="typeChanged">Có đổi loại phòng.</param>
    /// <param name="deactivating">Có tắt Trạng thái.</param>
    /// <param name="confirm">Người dùng đã xác nhận cảnh báo mềm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Lỗi hoặc <c>null</c> = cho ghi.</returns>
    private async Task<APIResponse<RoomDTO>?> CheckEditGateAsync(int roomId, bool typeChanged, bool deactivating, bool confirm, CancellationToken ct)
    {
        var warnings = new List<string>();
        foreach (var (kind, field, applies) in new[]
        {
            (ERoomChangeKind.ChangeRoomType, nameof(EditRoomCommand.RoomTypeId), typeChanged),
            (ERoomChangeKind.Deactivate, nameof(EditRoomCommand.Status), deactivating),
        })
        {
            if (!applies)
                continue;
            var item = (await RunGateAsync([roomId], kind, ct)).For(roomId);
            if (item.Verdict == ERoomGateVerdict.Blocked)
                return APIResponseWith<RoomDTO>.WithMessage(false, string.IsNullOrWhiteSpace(item.Message) ? MSG_GATE_BLOCKED : item.Message, field);
            if (item.Verdict == ERoomGateVerdict.Warning)
                warnings.Add(string.IsNullOrWhiteSpace(item.Message) ? "Phòng đang có đơn đặt giữ phòng" : item.Message);
        }

        if (warnings.Count > 0 && !confirm)
            return APIResponseWith<RoomDTO>.WithMessage(false, "Cần xác nhận cảnh báo trước khi lưu: " + string.Join("; ", warnings), nameof(EditRoomCommand.ConfirmWarnings));
        return null;
    }

    /// <summary>
    /// Hàm làm gì (R-02-05-37, đề bài «tồn phòng» 2026-12-26): chạy LẠI GATE-08 cho ĐÚNG MỘT phòng trong giao dịch của phòng đó (sau khi đã lấy khoá tồn + khoá hàng phòng) — Chặn hoặc cổng không trả được ⇒ NÉM <see cref="BatchRowException"/>
    /// mã <c>GATE_BLOCKED</c> / <c>GATE_UNAVAILABLE</c> như bước kiểm cả tập (<see cref="GateFailuresAsync"/>), dòng này KHÔNG ghi, phòng khác vẫn chạy. Cảnh báo mềm KHÔNG chặn (lần gọi hàng loạt là xác nhận MỘT lần).
    /// </summary>
    /// <param name="roomId">Phòng sắp ghi.</param>
    /// <param name="kind">Loại thay đổi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tác vụ hoàn tất khi cổng cho qua.</returns>
    private async Task EnsureGateAllowsAsync(int roomId, ERoomChangeKind kind, CancellationToken ct)
    {
        if ((await GateFailuresAsync([roomId], kind, ct)).GetValueOrDefault(roomId) is { } failure)
            throw new BatchRowException(failure.Message, failure.Code);
    }

    /// <summary>
    /// Hàm làm gì: xem trước GATE-08 cho một tập phòng — KHÔNG ghi (R-02-05-36). FE gọi trước khi xác nhận Sửa / hàng loạt để dựng hộp «Hợp lệ / Cảnh báo / Chặn».
    /// Tham số: <paramref name="command"/> — tập phòng + loại thay đổi; <paramref name="ct"/> — token huỷ. Trả về: kết quả MỌI phòng yêu cầu (phòng không có vướng ⇒ Hợp lệ). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="command">Tập phòng + loại thay đổi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả cổng từng phòng, hoặc lỗi tập rỗng / quá trần lô.</returns>
    /// <remarks>[Rule] Id phòng khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403) CẢ LỆNH (nạp bằng <c>GetByIdsAsync</c> có phạm vi); Id không còn ⇒ bỏ qua. Quá 100 phòng ⇒ từ chối như hàm lô khác (R53.G).</remarks>
    public async Task<APIResponse<List<RoomGateItemDTO>>> CheckGate(RoomGateCheckCommand command, CancellationToken ct = default)
    {
        try
        {
            var ids = (command.RoomIds ?? []).Distinct().ToList();
            if (ids.Count == 0)
                return APIResponseWith<List<RoomGateItemDTO>>.WithMessage(false, "Cần chọn ít nhất một phòng", nameof(RoomGateCheckCommand.RoomIds));
            if (ids.Count > MaxBatchSize)
                return APIResponseWith<List<RoomGateItemDTO>>.WithMessage(false, $"Số lượng vượt quá giới hạn cho phép ({MaxBatchSize} dòng/lần).", nameof(RoomGateCheckCommand.RoomIds));
            if (command.Kind is null)
                return APIResponseWith<List<RoomGateItemDTO>>.WithMessage(false, "Loại thay đổi không được để trống", nameof(RoomGateCheckCommand.Kind));
            // [Guard] Giá trị ngoài enum (vd 7 gửi thẳng vào dịch vụ) KHÔNG được đưa cho cổng — che đường gọi không qua [EnumDataType] của lệnh.
            if (!Enum.IsDefined(command.Kind.Value))
                return APIResponseWith<List<RoomGateItemDTO>>.WithMessage(false, "Loại thay đổi không hợp lệ", nameof(RoomGateCheckCommand.Kind));

            var rooms = await _repository.GetByIdsAsync(ids, ct);   // THEO ID: Id khách sạn khác ⇒ 403; Id không còn ⇒ bỏ qua
            var result = await RunGateAsync(rooms.Select(x => x.Id).ToList(), command.Kind.Value, ct);
            var items = rooms
                .OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
                .Select(x =>
                {
                    var item = result.For(x.Id);
                    return new RoomGateItemDTO { RoomId = x.Id, Code = x.Code, Verdict = item.Verdict, Message = item.Message ?? string.Empty };
                })
                .ToList();
            return APIResponseWith<List<RoomGateItemDTO>>.StatusOk(items);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<RoomGateItemDTO>>(ex); }
    }
}
