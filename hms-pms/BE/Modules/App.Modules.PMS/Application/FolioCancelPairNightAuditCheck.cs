using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-17 <c>TRANG_100_KHONG_CAN</c> (Chặn) — kiểm MOD-08 đăng ký vào GATE-05 (F-08-09 R-08-09-53). CHỈ ĐỌC. Trang 100 của ngày D phải gồm toàn CẶP tự triệt tiêu:
/// gốc + đúng MỘT giao dịch đảo dấu (<c>ReferentType</c> CreateCancel trỏ về gốc), tổng cặp bằng 0, và tổng theo (đơn, Folio) bằng 0. Lệnh «Chia cho các phòng» để lại cặp hai dòng
/// <c>ReferentType</c> Split trỏ lẫn nhau — cũng là một cặp hợp lệ [AI-PROPOSED: tính năng ra sau đặc tả].
/// Không có lối sửa trong ứng dụng ⇒ «Cần hỗ trợ kỹ thuật».
/// </summary>
public sealed class FolioCancelPairNightAuditCheck : INightAuditCheck
{
    /// <summary>Mã vướng.</summary>
    public const string IssueCode = "TRANG_100_KHONG_CAN";

    private const byte ReferentCreateCancel = 1;

    private readonly ITransactionRepository _transactions;
    private readonly IReservationRepository _reservations;
    private readonly IReservationRoomRepository _stays;
    private readonly IRoomRepository _catalog;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository giao dịch, đơn, phòng-đơn, phòng (có phạm vi khách sạn). Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="reservations">Repository đơn.</param>
    /// <param name="stays">Repository phòng-đơn (tên Folio trong thông điệp).</param>
    /// <param name="catalog">Repository phòng.</param>
    public FolioCancelPairNightAuditCheck(ITransactionRepository transactions, IReservationRepository reservations, IReservationRoomRepository stays, IRoomRepository catalog)
    {
        _transactions = transactions;
        _reservations = reservations;
        _stays = stays;
        _catalog = catalog;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-17", "MOD-08", NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06 R-11-06-10): NA-17 «Theo ngày» — điều kiện đọc theo ngày D.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var day = context.BusinessDate.Date;
        var next = day.AddDays(1);
        var rows = (await _transactions.SearchAsync(
            predicate: x => x.DateSystem >= day && x.DateSystem < next && x.Page == FolioRules.CancelledPage,
            select: x => new { x.Id, x.ReservationId, x.FolioReservationRoomId, x.ReferentType, x.ReferentId, x.Total, x.CreatedUser, x.CreatedDate },
            cancellationToken: ct)).ToList();
        if (rows.Count == 0)
            return NightAuditCheckResult.Pass();

        var byId = rows.ToDictionary(x => x.Id);
        var reversals = rows.Where(x => x.ReferentType == ReferentCreateCancel && x.ReferentId != null).ToLookup(x => x.ReferentId!.Value);
        var problems = new List<(int Id, int ReservationId, int? Folio, string Text, int CreatedUser, DateTime CreatedDate)>();
        foreach (var x in rows.OrderBy(x => x.Id))
        {
            string? problem = null;
            var id = FolioNightAuditText.Number(x.Id);
            if (x.ReferentType == ReferentCreateCancel)
            {
                if (x.ReferentId is not { } rootId || !byId.ContainsKey(rootId))
                    problem = $"Giao dịch đảo dấu {id} không có giao dịch gốc ở trang 100";
            }
            else if (x.ReferentType == FolioRules.ReferentSplit)
            {
                var partner = x.ReferentId is { } partnerId ? byId.GetValueOrDefault(partnerId) : null;
                if (partner is null || partner.ReferentType != FolioRules.ReferentSplit || partner.ReferentId != x.Id)
                    problem = $"Giao dịch đã chia {id} không có dòng đối ứng";
                else if (x.Id < partner.Id && x.Total + partner.Total != 0)
                    problem = $"Cặp chia {id} / {FolioNightAuditText.Number(partner.Id)} còn chênh {FolioNightAuditText.Money(x.Total + partner.Total)}";
            }
            else
            {
                var pairs = reversals[x.Id].ToList();
                if (pairs.Count == 0)
                    problem = $"Giao dịch {id} ở trang 100 không có giao dịch đảo dấu";
                else if (pairs.Count > 1)
                    problem = $"Giao dịch {id} có {FolioNightAuditText.Number(pairs.Count)} giao dịch đảo dấu";
                else if (x.Total + pairs[0].Total != 0)
                    problem = $"Cặp huỷ {id} / {FolioNightAuditText.Number(pairs[0].Id)} còn chênh {FolioNightAuditText.Money(x.Total + pairs[0].Total)}";
            }

            if (problem is not null)
                problems.Add((x.Id, x.ReservationId, x.FolioReservationRoomId, problem, x.CreatedUser, x.CreatedDate));
        }

        // Tổng theo (đơn, Folio): chỉ báo thêm khi nhóm đó chưa có vướng theo cặp (khỏi nêu hai lần cùng một chỗ lệch).
        var flagged = problems.Select(x => (x.ReservationId, x.Folio)).ToHashSet();
        var unbalanced = rows.GroupBy(x => (x.ReservationId, Folio: x.FolioReservationRoomId)).Where(g => g.Sum(x => x.Total) != 0 && !flagged.Contains(g.Key)).ToList();
        var labels = await FolioNightAuditText.StayLabelsAsync(_stays, _catalog, unbalanced.Where(g => g.Key.Folio != null).Select(g => g.Key.Folio!.Value).ToList(), ct);
        foreach (var group in unbalanced)
        {
            var last = group.OrderBy(x => x.CreatedDate).ThenBy(x => x.Id).Last();
            problems.Add((last.Id, group.Key.ReservationId, group.Key.Folio,
                $"Trang 100 của {FolioNightAuditText.FolioLabel(group.Key.Folio, labels)} còn {FolioNightAuditText.Money(group.Sum(x => x.Total))}", last.CreatedUser, last.CreatedDate));
        }

        if (problems.Count == 0)
            return NightAuditCheckResult.Pass();

        var bookings = await ReservationNightAuditText.BookingReferencesAsync(_reservations, problems.Select(x => x.ReservationId), ct);
        var total = FolioNightAuditText.Number(problems.Count);
        var dayText = NightAuditRules.Day(day);
        var issues = problems.OrderBy(x => x.ReservationId).ThenBy(x => x.Id).Select(x =>
        {
            var booking = bookings.GetValueOrDefault(x.ReservationId, FolioNightAuditText.Number(x.ReservationId));
            return new NightAuditIssue(IssueCode, $"Đơn {booking}: {x.Text}. Có {total} điểm không cân ở giao dịch đã huỷ ngày {dayText}. Cần hỗ trợ kỹ thuật.",
                NightAuditIssueLevel.Block, $"Đơn {booking}", x.CreatedUser, x.CreatedDate);
        });
        return NightAuditCheckResult.From(issues);
    }
}
