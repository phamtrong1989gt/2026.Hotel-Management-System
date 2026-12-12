using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// «Trả cho phòng» (R-08-03-41, dev chốt 2026-12-11): chọn phòng được TÍNH khoản tiền, độc lập với Folio chịu ghi. Luật tiền theo phòng giữ nguyên (Reservation decisions
/// #147 / #148: chỉ khoản ĐÍNH phòng được tính cho phòng) — ở đây chỉ quyết định đính phòng nào khi ghi; không chuyển bill, không tự chia khoản đã ghi.
/// </summary>
public partial class FolioService
{
    /// <summary>Một phần của khoản thu / hoàn: số dương và phòng được tính (null = không gắn).</summary>
    private sealed record PayPart(ReservationRoom? Room, decimal Amount);

    /// <summary>Lựa chọn «Trả cho phòng» hợp lệ với đơn và loại tiền chưa — trả (ô, câu) hoặc null; <paramref name="payFor"/> đã chuẩn hoá chữ hoa.</summary>
    private static (string Field, string Message)? CheckPayFor(FolioContext ctx, byte kind, string? payFor, int? roomId) => payFor switch
    {
        null or FolioRules.PayForNone => null,
        FolioRules.PayForRoom => roomId is { } id && ctx.Rooms.Any(x => x.Id == id) ? null : (nameof(PostFolioPaymentCommand.PayForRoomId), FolioRules.MsgPayForRoom),
        FolioRules.PayForDueRooms => kind == KindRefund ? (nameof(PostFolioPaymentCommand.PayFor), FolioRules.MsgPayForRefund) : null,
        _ => (nameof(PostFolioPaymentCommand.PayFor), FolioRules.MsgPayForInvalid),
    };

    /// <summary>Chia <paramref name="amount"/> theo lựa chọn đã qua <see cref="CheckPayFor"/>. Chỉ đọc; «Các phòng còn thiếu» gọi dưới khoá đơn độc quyền.</summary>
    private async Task<List<PayPart>> PayPartsAsync(FolioContext ctx, string payFor, int? roomId, decimal amount, CancellationToken ct)
        => payFor switch
        {
            FolioRules.PayForRoom => [new PayPart(ctx.Rooms.First(x => x.Id == roomId), amount)],
            FolioRules.PayForDueRooms => SplitByDue(ctx, await RoomDuesAsync(ctx.Reservation.Id, ct), amount, 1, null),
            _ => [new PayPart(null, amount)],
        };

    /// <summary>Tiền dịch vụ trừ tiền đã trả ĐÍNH từng phòng (dương = còn thiếu, âm = thu thừa) — cùng số của cổng trả phòng.</summary>
    private async Task<Dictionary<int, decimal>> RoomDuesAsync(int reservationId, CancellationToken ct)
    {
        var order = await _balanceView.GetOrderBalanceAsync(reservationId, null, ct);
        return order?.RoomMoney.ToDictionary(x => x.Key, x => x.Value.Charges + x.Value.Paid) ?? [];   // khoản thu ghi âm trong sổ
    }

    /// <summary>
    /// Chia theo các phòng lệch cùng chiều <paramref name="sign"/> (thu: còn thiếu; hoàn: thu thừa), phòng theo mã tăng dần, mỗi phòng tối đa đúng phần lệch;
    /// phần dư là một dòng của <paramref name="rest"/> (null = không gắn). Trừ vào <paramref name="due"/> để bill sau không tính lại.
    /// </summary>
    private static List<PayPart> SplitByDue(FolioContext ctx, Dictionary<int, decimal> due, decimal amount, int sign, ReservationRoom? rest)
    {
        var parts = new List<PayPart>();
        var left = amount;
        foreach (var roomKey in due.Keys.Order().ToList())
        {
            var open = due[roomKey] * sign;
            var room = ctx.Rooms.FirstOrDefault(x => x.Id == roomKey);
            if (left <= 0 || open <= 0 || room is null)
                continue;
            var part = Math.Min(left, decimal.Floor(open));
            if (part <= 0)
                continue;
            parts.Add(new PayPart(room, part));
            due[roomKey] -= part * sign;
            left -= part;
        }

        if (left > 0)
        {
            var same = parts.FindIndex(x => x.Room?.Id == rest?.Id);
            if (rest is not null && same >= 0)
                parts[same] = parts[same] with { Amount = parts[same].Amount + left };   // một phòng không ghi hai dòng
            else
                parts.Add(new PayPart(rest, left));
        }

        return parts;
    }

    /// <summary>Đính phòng được tính vào dòng tiền (null = không gắn).</summary>
    private static void Attribute(Transaction row, ReservationRoom? room)
    {
        row.UseReservationRoomId = room?.Id;
        row.RoomId = room?.RoomId;
    }
}
