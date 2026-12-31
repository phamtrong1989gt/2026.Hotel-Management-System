using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using App.Modules.PMS.Application.HotelLink;

namespace App.Modules.PMS.Application;

/// <summary>Luật thuần của việc đẩy số phòng trống (F-16-04, F-16-05): chia đoạn, gộp ngày, thang thử lại, đọc số Hotel Link. Không đọc CSDL, không đọc giờ.</summary>
public static class ChannelPushRules
{
    /// <summary>Số đêm tối đa một lần gọi Hotel Link (đọc 31 ngày một lần từng bị từ chối).</summary>
    public const int ChunkDays = 10;

    public const string CodeUnmapped = "CHUA_GHEP";
    public const string CodeTest = "CHAY_THU";
    public const string CodePast = "QUA_NGAY";
    public const string CodeOutOfRange = "NGOAI_PHAM_VI";
    public const string SourceManual = "MANUAL";
    public const string CodeResolved = "DA_DAY";

    public const string MsgBusy = "Đang có lượt đẩy khác, thử lại sau ít phút";
    public const string MsgNoAnswer = "Hotel Link chưa trả lời, thử lại sau ít phút";
    public const string MsgKeyRejected = "Hotel Link từ chối khoá, vào Cấu hình Hotel Link kiểm tra lại kết nối";
    public const string MsgChanged = "Cấu hình Hotel Link vừa đổi, đã dừng gửi";
    public const string MsgLeaseLost = "Lượt đẩy bị gián đoạn, thử lại sau ít phút";
    public const string MsgTimeout = "Chưa gửi hết trong lượt này";
    public const string MsgRejected = "Một số ô bị Hotel Link từ chối";
    public const string MsgNoPull = "Chưa đẩy vì chưa nhận được đơn";
    public const string MsgDecreaseOnly = "Chưa nhận được đơn mới, chỉ đẩy các ô giảm số phòng";
    public const string MsgTestNotSent = "Chạy thử: không gửi";
    public const string MsgNoIncrease = "Chưa nhận đủ đơn từ Hotel Link nên chưa tăng số phòng được, thử lại sau ít phút";
    public const string MsgPushLimit = "Chỉ đẩy được tới {0:dd/MM/yyyy} theo Số ngày đẩy trước ở Cấu hình Hotel Link";
    public const string MsgReadTooSoon = "Vừa đọc số, đợi vài giây rồi đọc lại";

    /// <summary>Trong lượt tự động dài, quá ngần này từ lần kéo đơn gần nhất thì kéo lại trước đoạn kế.</summary>
    public static readonly TimeSpan PullAgainAfter = TimeSpan.FromMinutes(2);

    /// <summary>Đêm đầu tiên được đẩy: ngày muộn hơn giữa ngày hệ thống và ngày đồng hồ (ngày hệ thống trễ không gửi ngày đã qua).</summary>
    public static DateTime PushStart(DateTime systemDate, DateTime now) => systemDate.Date > now.Date ? systemDate.Date : now.Date;

    /// <summary>Đêm cuối được đẩy theo «Số ngày đẩy trước».</summary>
    /// <summary>Công tắc kênh bán của khách sạn đổi SAU lượt kéo gần nhất ⇒ vừa bật lại (lúc tắt không kéo): phải kéo bù như lúc mới Chạy thật (R-16-01-8).</summary>
    public static bool SwitchedSince(DateTime? switchedAt, DateTime? lastPullAt) => switchedAt is { } changed && lastPullAt is { } pulled && changed > pulled;

    public static DateTime PushUntil(DateTime start, int pushDays) => start.AddDays(Math.Max(1, pushDays) - 1);

    /// <summary>Chưa biết hết đơn: chỉ gửi số CHẮC không cao hơn số kênh đang giữ (0, hoặc nhỏ hơn số đã biết).</summary>
    public static bool SafeWhenUnsure(int? held, int quantity) => quantity == 0 || held > quantity;

    private static readonly TimeSpan[] Delays = [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(30)];

    /// <summary>Chờ bao lâu trước lần thử kế sau lần hỏng thứ <paramref name="attempts"/> (R-16-04-7).</summary>
    public static TimeSpan RetryDelay(int attempts) => Delays[Math.Clamp(attempts, 1, Delays.Length) - 1];   // quá thang thì giữ 30 phút, không bỏ

    /// <summary>Chia các đêm cần làm thành đoạn dài tối đa <see cref="ChunkDays"/> ngày lịch, đoạn gần nhất trước (R-16-04-8).</summary>
    public static List<(DateTime From, DateTime To)> Chunks(IEnumerable<DateTime> nights)
    {
        var chunks = new List<(DateTime From, DateTime To)>();
        foreach (var night in nights.Select(x => x.Date).Distinct().OrderBy(x => x))
        {
            if (chunks.Count > 0 && night < chunks[^1].From.AddDays(ChunkDays))
                chunks[^1] = (chunks[^1].From, night);
            else
                chunks.Add((night, night));
        }

        return chunks;
    }

    /// <summary>Gộp các đêm LIỀN NHAU cùng số của một loại phòng thành một dòng gửi.</summary>
    public static List<HotelLinkInventoryLine> Merge(IEnumerable<(string RoomCode, DateTime Night, int Quantity)> cells)
    {
        var lines = new List<HotelLinkInventoryLine>();
        foreach (var (code, night, quantity) in cells.OrderBy(x => x.RoomCode, StringComparer.Ordinal).ThenBy(x => x.Night))
        {
            var day = DateOnly.FromDateTime(night);
            if (lines.Count > 0 && lines[^1] is { } last && last.RoomId == code && last.Quantity == quantity && last.To.AddDays(1) == day)
                lines[^1] = last with { To = day };
            else
                lines.Add(new HotelLinkInventoryLine(code, day, day, quantity));
        }

        return lines;
    }

    /// <summary>Đọc các khoảng Hotel Link trả về thành số theo đêm, chỉ trong [from, to]. Thiếu ngày hoặc thiếu số ⇒ không có ô.</summary>
    public static void Collect(HotelLinkInventoryList list, DateTime from, DateTime to, Dictionary<(string RoomCode, DateTime Night), int> values)
    {
        foreach (var room in list.Inventories ?? [])
        {
            if (room.RoomId?.Trim() is not { Length: > 0 } code)
                continue;
            foreach (var availability in room.Availabilities ?? [])
            {
                if (availability.Quantity is not { } quantity || availability.DateRange?.From is not { } start)
                    continue;
                var first = start.ToDateTime(TimeOnly.MinValue);
                var last = (availability.DateRange.To ?? start).ToDateTime(TimeOnly.MinValue);
                for (var night = first < from ? from : first; night <= last && night <= to; night = night.AddDays(1))
                {
                    if (quantity == decimal.Truncate(quantity) && quantity is >= int.MinValue and <= int.MaxValue)
                        values[(code, night)] = (int)quantity;
                }
            }
        }
    }

    /// <summary>Gộp thân gửi / nhận của nhiều lần gọi thành MỘT JSON, để bộ che của nhật ký đọc được (không nối chuỗi thô).</summary>
    public static string? Payload(IReadOnlyList<string> bodies)
    {
        if (bodies.Count == 0)
            return null;
        if (bodies.Count == 1)
            return bodies[0];
        var array = new JsonArray();
        var length = 0;
        foreach (var body in bodies)
        {
            if (length > Domain.ChannelSyncLog.PayloadMaxLength)
                break;
            length += body.Length;
            array.Add(Node(body));
        }

        return array.ToJsonString();
    }

    public static string Scope(IReadOnlyCollection<(int RoomTypeId, DateTime Night)> cells)
        => cells.Count == 0 ? "Đẩy phòng trống"
            : string.Format(CultureInfo.InvariantCulture, "{0:dd/MM} – {1:dd/MM} · {2} loại phòng", cells.Min(x => x.Night), cells.Max(x => x.Night), cells.Select(x => x.RoomTypeId).Distinct().Count());

    private static JsonNode? Node(string body)
    {
        try
        {
            return JsonNode.Parse(body);
        }
        catch (JsonException)
        {
            return JsonValue.Create(body);
        }
    }
}
