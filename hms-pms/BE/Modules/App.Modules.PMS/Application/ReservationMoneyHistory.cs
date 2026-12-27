using System.Globalization;
using System.Text.RegularExpressions;
using PTCore.Modules.AuditLog.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN dựng các thao tác tiền của đơn từ nhật ký <c>adm.Log</c> ĐÃ CÓ (decisions #157): Folio ghi một dòng mã hành động rồi các dòng chi tiết dưới <c>Object</c> «Transaction» (riêng chuyển giao dịch: dòng
/// mã dưới «Folio», chi tiết dưới từng giao dịch). Không đổi cách ghi nhật ký nên thao tác cũ cũng hiện. Folio / trang / phòng hiện đúng LÚC làm thao tác: đi từ mới về cũ và đảo các dòng «trường: cũ → mới».
/// </summary>
public static partial class ReservationMoneyHistory
{
    /// <summary>Mã chuyển giao dịch (ghi dưới <c>Object</c> «Folio»).</summary>
    public const string MoveAction = "MoveTransaction";

    /// <summary>Tên đối tượng nhật ký của giao dịch.</summary>
    public const string TransactionObject = "Transaction";

    /// <summary>Tên đối tượng nhật ký của Folio (ObjectId = đơn).</summary>
    public const string FolioObject = "Folio";

    private const string ReplaceAction = "ReplaceTransaction";
    private const string ReplaceNewRowLine = "Thay thế giao dịch";
    private const string SplitPartLine = "Chia thành giao dịch";
    private const byte KindDeposit = 1;
    private const byte KindRefund = 2;
    private const byte KindReceivable = 3;

    private static readonly HashSet<string> Heads = new(StringComparer.Ordinal)
    {
        "PostService", "PostPayment", "PostRoomCharge", "ChargeCancelFee", "CancelTransaction", "SplitPayment", "AdjustTransaction", ReplaceAction,
    };

    private static readonly NumberFormatInfo Money = new() { NumberGroupSeparator = ".", NumberDecimalSeparator = "," };

    /// <summary>Một thao tác đang gom: dòng mở đầu và các dòng chi tiết theo giao dịch.</summary>
    private sealed record Group(Log Head, string Action)
    {
        public List<int> TransactionIds { get; } = [];

        public List<(int TransactionId, string Text)> Lines { get; } = [];
    }

    /// <summary>Vị trí của một giao dịch tại một thời điểm.</summary>
    private readonly record struct Place(int? Folio, int Page, int? Room);

    /// <summary>
    /// Hàm làm gì: gom dòng nhật ký thành thao tác. Tham số: <paramref name="lines"/> — dòng của đơn (mọi thứ tự); <paramref name="transactions"/> — mọi giao dịch của đơn theo mã (vị trí HIỆN TẠI).
    /// Trả về: thao tác (mới → cũ). Tác dụng phụ: không.
    /// </summary>
    /// <param name="lines">Dòng nhật ký.</param>
    /// <param name="transactions">Giao dịch của đơn.</param>
    /// <returns>Thao tác tiền.</returns>
    public static List<ReservationMoneyOperation> Build(IEnumerable<Log> lines, IReadOnlyDictionary<int, FolioLedgerRow> transactions, PmsRoomLabels? names = null)
    {
        var groups = Gather(lines);
        var places = transactions.ToDictionary(x => x.Key, x => new Place(x.Value.FolioReservationRoomId, x.Value.Page, x.Value.UseReservationRoomId));
        var operations = new List<ReservationMoneyOperation>();
        foreach (var group in groups.OrderByDescending(x => x.Head.Id))
        {
            var moved = new List<(int Id, Place Before, Place After)>();
            foreach (var id in group.TransactionIds)
            {
                var after = places.GetValueOrDefault(id);
                var before = Undo(after, group.Lines.Where(x => x.TransactionId == id).Select(x => x.Text));
                places[id] = before;
                moved.Add((id, before, after));
            }

            // Thay giao dịch (dữ liệu cũ) ghi hai khối: khối của khoản cũ chỉ đổi vị trí, khối của khoản mới là mục hiện ra.
            if (moved.Count == 0 || (group.Action == ReplaceAction && !group.Lines.Any(x => x.Text.StartsWith(ReplaceNewRowLine, StringComparison.Ordinal))))
                continue;
            operations.Add(ToOperation(group, moved, transactions, names ?? PmsRoomLabels.Empty));
        }

        return operations;
    }

    /// <summary>Gom theo thứ tự Id: dòng mã mở thao tác; dòng đổi vị trí không có mã riêng thuộc lần chuyển gần nhất.</summary>
    private static List<Group> Gather(IEnumerable<Log> lines)
    {
        var groups = new List<Group>();
        var own = new Dictionary<int, Group>();
        Group? move = null;
        foreach (var line in lines.OrderBy(x => x.Id))
        {
            if (line.Object == FolioObject)
            {
                if (line.Action == MoveAction)
                    groups.Add(move = new Group(line, MoveAction));
                continue;
            }

            if (line.Object != TransactionObject || !int.TryParse(line.ObjectId, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
                continue;
            if (Heads.Contains(line.Action))
            {
                var head = new Group(line, line.Action);
                head.TransactionIds.Add(id);
                groups.Add(own[id] = head);
                continue;
            }

            var target = own.GetValueOrDefault(id);
            if (move is not null && (PositionLine().IsMatch(line.Action) || PlaceMarkToken().IsMatch(line.Action)) && (target is null || move.Head.Id > target.Head.Id))
            {
                target = move;
                if (!move.TransactionIds.Contains(id))
                    move.TransactionIds.Add(id);
            }

            target?.Lines.Add((id, line.Action));
        }

        return groups;
    }

    private static Place Undo(Place after, IEnumerable<string> lines)
    {
        var place = after;
        foreach (var text in lines)
        {
            // Dòng mới: dấu «[khoá=giá trị cũ]»; dòng cũ: «TênTrường: cũ → mới».
            // Dấu thật luôn ở CUỐI dòng: ghi chú người dùng gõ đứng trước nó nên lấy lần khớp cuối.
            var match = PlaceMarkToken().Matches(text).LastOrDefault() ?? PositionLine().Match(text);
            if (!match.Success)
                continue;
            int? old = int.TryParse(match.Groups[2].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) ? value : null;
            place = match.Groups[1].Value switch
            {
                "Page" or "page" => place with { Page = old ?? place.Page },
                "FolioReservationRoomId" or "folio" => place with { Folio = old },
                "UseReservationRoomId" or "use" => place with { Room = old },
                _ => place,
            };
        }

        return place;
    }

    private static ReservationMoneyOperation ToOperation(Group group, List<(int Id, Place Before, Place After)> moved, IReadOnlyDictionary<int, FolioLedgerRow> transactions, PmsRoomLabels names)
    {
        var isMove = group.Action == MoveAction;
        var first = moved[0];
        var row = transactions.GetValueOrDefault(first.Id);
        var texts = group.Lines.Select(x => x.Text).ToList();

        var rooms = new HashSet<int>();
        foreach (var (_, before, after) in moved)
            foreach (var room in new[] { before.Folio, before.Room, after.Folio, after.Room })
                if (room is { } id)
                    rooms.Add(id);

        string detail;
        if (isMove && moved.Count > 1)
        {
            var from = moved.Select(x => x.Before.Folio).Distinct().ToList();
            var to = names.FolioTitle(first.After.Folio);
            detail = $"{moved.Count} giao dịch · " + (from.Count == 1 ? $"{names.FolioTitle(from[0])} → {to}" : $"chuyển sang {to}");
        }
        else
        {
            detail = row is null ? $"Giao dịch {first.Id}" : $"{row.ServiceName} · {Amount(row).ToString("#,##0.##", Money)}";
            detail += " · " + PlaceText(first.Before, names);
            if (isMove)
                detail += " → " + PlaceText(first.After, names);
            var parts = texts.Count(x => x.StartsWith(SplitPartLine, StringComparison.Ordinal));
            if (parts > 0)
                detail += $" · chia {parts} phần";
        }

        // Chuyển: phòng SAU khi chuyển; thao tác khác: phòng lúc làm. Nhiều phòng khác nhau ⇒ không ghi một phòng nào.
        var attached = moved.Select(x => isMove ? x.After.Room : x.Before.Room).Distinct().ToList();
        var reason = texts.Select(x => ReasonText().Match(x)).FirstOrDefault(x => x.Success)?.Groups[1].Value;

        return new ReservationMoneyOperation(group.Head.Id, group.Head.CreatedDate, group.Head.SystemUserId, group.Action, TitleOf(group.Action, row, texts),
            attached.Count == 1 ? attached[0] : null, rooms, detail, string.IsNullOrWhiteSpace(reason) ? null : reason);
    }

    /// <summary>Số dương theo loại người dùng đã nhập (như tổng của Folio): thanh toán lưu âm, hoàn tiền lưu dương; dịch vụ giữ dấu (giảm giá / đền bù âm).</summary>
    private static decimal Amount(FolioLedgerRow row) => row.Nature == 1 && row.PaymentKind != KindRefund ? -row.Total : row.Total;

    private static string PlaceText(Place place, PmsRoomLabels names)
        => place.Page is > 0 and not FolioRules.CancelledPage ? $"{names.FolioTitle(place.Folio)}, trang {place.Page.ToString(CultureInfo.InvariantCulture)}" : names.FolioTitle(place.Folio);

    private static string TitleOf(string action, FolioLedgerRow? row, IReadOnlyCollection<string> texts)
    {
        bool Starts(string prefix) => texts.Any(x => x.StartsWith(prefix, StringComparison.Ordinal));
        return action switch
        {
            "PostService" when Starts("Đền bù") => "Ghi đền bù",
            "PostService" when Starts("Giảm giá") => "Ghi giảm giá",
            "PostService" when Starts("Điều chỉnh một phần") => "Điều chỉnh một phần",
            "PostService" => "Ghi dịch vụ",
            "PostPayment" => row?.PaymentKind switch
            {
                KindDeposit => "Thu đặt cọc",
                KindRefund => "Hoàn tiền",
                KindReceivable => "Ghi công nợ đối tác",
                _ => "Thu tiền",
            },
            "PostRoomCharge" => "Ghi tiền phòng",
            "ChargeCancelFee" => "Ghi phí huỷ",
            "CancelTransaction" => "Huỷ giao dịch",
            "SplitPayment" => "Tách khoản thu",
            "AdjustTransaction" => "Điều chỉnh sau Check-out",
            ReplaceAction => "Thay giao dịch",
            MoveAction => "Chuyển giao dịch",
            _ => action,
        };
    }

    [GeneratedRegex(@"\[(page|folio|use|room)=(-?\d*)\]")]
    private static partial Regex PlaceMarkToken();

    [GeneratedRegex(@"^(Page|FolioReservationRoomId|UseReservationRoomId|RoomId): (\S+) → \S+")]
    private static partial Regex PositionLine();

    [GeneratedRegex(@"(?:[Ll]ý do|ghi chú):?\s+'(.*)'")]
    private static partial Regex ReasonText();
}
