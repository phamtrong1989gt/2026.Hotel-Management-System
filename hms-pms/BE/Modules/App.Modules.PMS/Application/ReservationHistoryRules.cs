using System.Globalization;
using System.Text.RegularExpressions;
using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN của tab Lịch sử hộp chi tiết đơn (B5 GetHistory, ui-design-detail 2.6; DT-6): loại mục, nhóm tiền tố nhật ký, tiêu đề đọc được, tách câu nhật ký <c>adm.Log</c>
/// (<c>"&lt;Action&gt;: phòng-đơn &lt;id&gt; …: &lt;Trường&gt;: 'cũ' → 'mới', lý do '…'"</c> — dạng <c>ChangeLogText.Quote</c> của lõi) thành hành động · phòng-đơn · thay đổi · lý do, và con trỏ «tải thêm».
/// Giao diện KHÔNG tự phân tích chuỗi.
/// </summary>
public static partial class ReservationHistoryRules
{
    /// <summary>Thao tác đơn (adm.Log, trừ nhóm Giá / Đổi phòng / Hàng loạt).</summary>
    public const string KindLog = "LOG";

    /// <summary>Tiền (ghi dịch vụ / thu / huỷ / tách / chuyển giao dịch — nhật ký của Folio, decisions #157).</summary>
    public const string KindMoney = "MONEY";

    /// <summary>Giá (adm.Log của sửa giá theo đêm / đổi nhóm nguồn khách / đổi đối tác).</summary>
    public const string KindPrice = "PRICE";

    /// <summary>Đổi phòng (RoomMoveHistory).</summary>
    public const string KindMove = "MOVE";

    /// <summary>Hàng loạt (BatchOperation của đơn).</summary>
    public const string KindBatch = "BATCH";

    /// <summary>Mọi loại theo thứ tự hiển thị chip.</summary>
    public static readonly string[] AllKinds = [KindLog, KindMoney, KindPrice, KindMove, KindBatch];

    /// <summary>Số mục mặc định / tối đa mỗi lượt.</summary>
    public const int DefaultTake = 50;

    /// <summary>Số mục tối đa mỗi lượt.</summary>
    public const int MaxTake = 100;

    /// <summary>Tiền tố nhật ký thuộc nhóm Giá.</summary>
    public static readonly string[] PricePrefixes = ["EditRoomPrice:", "ChangePriceGroup:", "ChangePartner:"];

    /// <summary>
    /// Tiền tố nhật ký KHÔNG hiện ở nhóm Thao tác đơn vì đã có mục riêng: «ChangeRoom:» (mục MOVE từ RoomMoveHistory) và «M06-BATCH_» (mục BATCH từ BatchOperation) [AI-PROPOSED decisions #90];
    /// «Nhật ký đầy đủ» (hộp lõi) vẫn hiện mọi dòng.
    /// </summary>
    public static readonly string[] LogExcludedPrefixes = ["ChangeRoom:", ReservationBatchRules.TypePrefix];

    /// <summary>Thứ tự nguồn trong con trỏ khi cùng thời điểm (adm.Log &gt; đổi phòng &gt; lô).</summary>
    public const int RankLog = 3;

    /// <summary>Số dòng nhật ký tiền mới nhất đọc tối đa cho một đơn (danh sách có trần).</summary>
    public const int MaxMoneyLines = 10000;

    /// <summary>Hạng nguồn đổi phòng.</summary>
    public const int RankMove = 2;

    /// <summary>Hạng nguồn lô.</summary>
    public const int RankBatch = 1;

    /// <summary>Câu khi loại không hợp lệ.</summary>
    public const string MsgKindInvalid = "Loại lịch sử không hợp lệ (chỉ LOG, MONEY, PRICE, MOVE, BATCH)";

    /// <summary>Câu khi con trỏ hỏng.</summary>
    public const string MsgCursorInvalid = "Con trỏ tải thêm không hợp lệ — tải lại tab Lịch sử";

    private static readonly Dictionary<string, string> Titles = new(StringComparer.Ordinal)
    {
        ["Create"] = "Tạo đơn", ["Edit"] = "Sửa thông tin đơn", ["ConfirmHold"] = "Xác nhận đặt phòng", ["AddRoom"] = "Thêm phòng", ["EditRoom"] = "Sửa phòng",
        ["EditRoomPrice"] = "Sửa giá theo đêm", ["ChangePriceGroup"] = "Đổi nhóm đối tác", ["ChangePartner"] = "Đổi đối tác", ["ChangeRoomType"] = "Đổi loại phòng",
        ["ChangeRoom"] = "Đổi phòng", ["AssignRoom"] = "Xếp phòng", ["CheckIn"] = "Check-in", ["CheckOut"] = "Check-out", ["Cancel"] = "Huỷ phòng", ["NoShow"] = "NoShow",
        ["ChargeCancelFee"] = "Ghi phí huỷ", ["UndoCheckIn"] = "Hoàn tác Check-in", ["UndoCheckOut"] = "Hoàn tác Check-out", ["UndoCancel"] = "Hoàn tác huỷ / No-show",
        ["AddGuest"] = "Thêm khách", ["AddNewGuest"] = "Thêm khách mới", ["RemoveGuest"] = "Gỡ khách khỏi phòng", ["UpdateGuestTime"] = "Sửa giờ vào của khách",
        ["ToggleNoIdDocument"] = "Đổi «Không có giấy tờ»", ["Export"] = "Xuất danh sách phòng",
    };

    private static readonly Dictionary<string, string> FieldLabels = new(StringComparer.Ordinal)
    {
        ["PartnerId"] = "Đối tác", ["PartnerGroupId"] = "Nhóm đối tác", ["RoomId"] = "Phòng", ["RoomTypeId"] = "Loại phòng", ["Status"] = "Trạng thái",
        ["CheckInTime"] = "Giờ nhận", ["CheckOutTime"] = "Giờ trả", ["Adults"] = "Người lớn", ["Childrens"] = "Trẻ em", ["Babies"] = "Em bé", ["Note"] = "Ghi chú",
        ["IsBreakfast"] = "Có bữa sáng", ["IsDefaultPrice"] = "Theo bảng giá", ["PaymentId"] = "Hình thức thanh toán", ["BookingStatusId"] = "Nguồn đặt phòng",
        ["OrdererFullName"] = "Người đặt", ["OrdererPhone"] = "Điện thoại", ["OrdererEmail"] = "Email", ["BookingName"] = "Tên đặt phòng", ["IsHold"] = "Tạm giữ", ["HoldUntil"] = "Giữ phòng đến",
    };

    /// <summary>
    /// Hàm làm gì: đọc danh sách loại từ chuỗi ngăn dấu phẩy, giao với loại được phép. Tham số: chuỗi (trống = mọi loại được phép), tập được phép. Trả về: (loại cần lấy, lỗi) — giá trị lạ ⇒ lỗi.
    /// Tác dụng phụ: không.
    /// </summary>
    /// <param name="raw">Chuỗi loại.</param>
    /// <param name="allowed">Loại được phép theo quyền.</param>
    /// <returns>Loại cần lấy hoặc lỗi.</returns>
    public static (HashSet<string> Kinds, string? Error) ParseKinds(string? raw, IReadOnlyCollection<string> allowed)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return ([.. allowed], null);
        var asked = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(x => x.ToUpperInvariant()).ToHashSet();
        if (asked.Any(x => !AllKinds.Contains(x)))
            return ([], MsgKindInvalid);
        asked.IntersectWith(allowed);
        return (asked, null);
    }

    /// <summary>Tiêu đề đọc được của mã hành động (không có trong bảng ⇒ chính mã).</summary>
    /// <param name="action">Mã hành động.</param>
    /// <returns>Tiêu đề.</returns>
    public static string TitleOf(string action) => Titles.TryGetValue(action, out var title) ? title : action;

    /// <summary>
    /// Hàm làm gì: tách câu nhật ký thành (hành động, phòng-đơn, nội dung, thay đổi, lý do). Câu không theo mẫu ⇒ hành động «Khác», nội dung nguyên câu. Tác dụng phụ: không.
    /// </summary>
    /// <param name="text">Câu nhật ký.</param>
    /// <returns>Phần đã tách.</returns>
    public static (string Action, int? ReservationRoomId, string Detail, List<ReservationHistoryChangeDTO> Changes, string? Reason) ParseLog(string? text)
    {
        var raw = text ?? string.Empty;
        var mark = Mark().Match(raw);
        var source = AnyMark().Replace(raw, string.Empty);
        var head = ActionHead().Match(source);
        var action = head.Success ? head.Groups[1].Value : "Khác";
        var rest = head.Success ? source[head.Length..].Trim() : source;

        int? roomId = null;
        // Dòng mới mang dấu «[#id]»; dòng cũ ghi «phòng-đơn id».
        var room = mark.Success ? mark : RoomToken().Match(rest);
        if (room.Success && int.TryParse(room.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed))
            roomId = parsed;

        string? reason = null;
        var reasonMatch = ReasonTail().Match(rest);
        if (reasonMatch.Success)
        {
            reason = Unquote(reasonMatch.Groups[1].Value.Trim());
            rest = rest[..reasonMatch.Index].TrimEnd(',', ' ', ';');
        }

        var changes = ChangePair().Matches(rest).Select(m =>
        {
            var field = m.Groups[1].Value.Trim();
            return new ReservationHistoryChangeDTO { Field = field, Label = LabelOf(field), OldValue = Unquote(m.Groups[2].Value), NewValue = Unquote(m.Groups[3].Value) };
        }).ToList();
        return (action, roomId, rest, changes, reason);
    }

    /// <summary>Nhãn đọc được của tên trường nhật ký («giá dd/MM/yyyy» ⇒ «Giá đêm dd/MM/yyyy»).</summary>
    /// <param name="field">Tên trường.</param>
    /// <returns>Nhãn.</returns>
    public static string LabelOf(string field)
    {
        if (FieldLabels.TryGetValue(field, out var label))
            return label;
        return field.StartsWith("giá ", StringComparison.Ordinal) ? "Giá đêm " + field[4..] : field;
    }

    /// <summary>Chuỗi nhận diện dòng phòng trong câu nhật ký (lọc ở SQL bằng LIKE): dấu «[#id]» của dòng mới; dòng cũ «phòng-đơn {id}» theo sau bởi «:» / « » / «,» / «)».</summary>
    /// <param name="reservationRoomId">Phòng-đơn.</param>
    /// <returns>Các chuỗi.</returns>
    public static List<string> RoomTokens(int reservationRoomId)
    {
        var id = reservationRoomId.ToString(CultureInfo.InvariantCulture);
        return [PmsText.RoomMark(reservationRoomId), $"phòng-đơn {id}:", $"phòng-đơn {id} ", $"phòng-đơn {id},", $"phòng-đơn {id})"];
    }

    /// <summary>Dựng con trỏ mờ «ticks.hạng.id» của mục cuối lượt.</summary>
    /// <param name="at">Thời điểm.</param>
    /// <param name="rank">Hạng nguồn.</param>
    /// <param name="id">Id trong nguồn.</param>
    /// <returns>Con trỏ.</returns>
    public static string Cursor(DateTime at, int rank, int id) => string.Create(CultureInfo.InvariantCulture, $"{at.Ticks}.{rank}.{id}");

    /// <summary>Đọc con trỏ; hỏng ⇒ false.</summary>
    /// <param name="raw">Chuỗi con trỏ.</param>
    /// <param name="cursor">Con trỏ đọc được.</param>
    /// <returns>true khi hợp lệ.</returns>
    public static bool TryParseCursor(string? raw, out (DateTime At, int Rank, int Id) cursor)
    {
        cursor = default;
        var parts = (raw ?? string.Empty).Split('.');
        if (parts.Length != 3 || !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) || ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var rank) || !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var id))
            return false;
        cursor = (new DateTime(ticks), rank, id);
        return true;
    }

    /// <summary>
    /// Hàm làm gì: mục (thời điểm, hạng, id) có đứng SAU con trỏ trong thứ tự (thời điểm ↓, hạng ↓, id ↓) không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="at">Thời điểm của mục.</param>
    /// <param name="rank">Hạng nguồn của mục.</param>
    /// <param name="id">Id của mục.</param>
    /// <param name="cursor">Con trỏ.</param>
    /// <returns>true khi mục cũ hơn con trỏ.</returns>
    public static bool IsAfter(DateTime at, int rank, int id, (DateTime At, int Rank, int Id) cursor)
        => at < cursor.At || (at == cursor.At && (rank < cursor.Rank || (rank == cursor.Rank && id < cursor.Id)));

    private static string? Unquote(string value)
    {
        var v = value.Trim();
        return v.Length >= 2 && v[0] == '\'' && v[^1] == '\'' ? v[1..^1] : v;
    }

    [GeneratedRegex(@"^([A-Za-z][A-Za-z0-9_\-]*):\s")]
    private static partial Regex ActionHead();

    [GeneratedRegex(@"\[#(\d+)\]")]
    private static partial Regex Mark();

    [GeneratedRegex(@"\s*\[(?:#\d+|(?:page|folio|use|room)=-?\d*)\]")]
    private static partial Regex AnyMark();

    [GeneratedRegex(@"phòng-đơn (\d+)")]
    private static partial Regex RoomToken();

    [GeneratedRegex(@"(?:,\s*|;\s*|\s)lý do:?\s+('[^']*'|.+)$")]
    private static partial Regex ReasonTail();

    [GeneratedRegex(@"([\p{L}A-Za-z][\p{L}\w /]*?):\s*('[^']*'|\(trống\)|[^:,→]+?)\s*→\s*('[^']*'|\(trống\)|[^,;]+)")]
    private static partial Regex ChangePair();
}
