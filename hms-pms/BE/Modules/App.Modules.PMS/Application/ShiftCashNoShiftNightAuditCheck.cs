using App.Modules.PMS.Persistence;
using PTCore.Modules.Identity.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// NA-11 <c>TIEN_MAT_KHONG_CA</c> (mức Chặn) — kiểm MOD-10 đăng ký vào GATE-05 (F-10-07 R-10-07-26; A-126 mục 2). CHỈ ĐỌC, MỘT truy vấn theo khách sạn:
/// giao dịch có <c>DateSystem</c> = D, <c>IsCash</c> (snapshot, DC-05) và <c>ShiftId</c> trống — kể cả giao dịch đảo dấu ở trang 100; mỗi giao dịch một vướng
/// (<c>ActorUser</c> = <c>CreatedUser</c>, <c>ActedAt</c> = <c>CreatedDate</c>), sắp mã đơn rồi <c>CreatedDate</c> (R-10-07-13). MOD-10 KHÔNG gắn / sửa / gỡ <c>ShiftId</c>.
/// </summary>
public sealed class ShiftCashNoShiftNightAuditCheck : INightAuditCheck
{
    private readonly ITransactionRepository _transactions;
    private readonly IUserMappingService _userMapping;

    /// <summary>Hàm làm gì: dựng kiểm. Tham số: repository giao dịch (có phạm vi khách sạn), ánh xạ tên người dùng. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="transactions">Repository giao dịch.</param>
    /// <param name="userMapping">Ánh xạ tên người dùng.</param>
    public ShiftCashNoShiftNightAuditCheck(ITransactionRepository transactions, IUserMappingService userMapping)
    {
        _transactions = transactions;
        _userMapping = userMapping;
    }

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new("NA-11", ShiftDayCutRules.Module, NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06, A-135 mục 3 — THÊM ở đợt 3 của #24): NA-11 «Theo ngày» (R-11-06-10): giao dịch tiền mặt DateSystem = D không gắn ca — đọc theo ngày.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        var day = context.BusinessDate.Date;
        var next = day.AddDays(1);
        var rows = await _transactions.SearchAsync(
            predicate: x => x.DateSystem >= day && x.DateSystem < next && x.IsCash && x.ShiftId == null,
            orderBy: q => q.OrderBy(x => x.ReservationId).ThenBy(x => x.CreatedDate).ThenBy(x => x.Id),
            select: x => new { x.Id, x.ReservationId, x.Total, x.CreatedUser, x.CreatedDate },
            cancellationToken: ct);
        if (rows.Count == 0)
            return NightAuditCheckResult.Pass();

        var perUser = rows.GroupBy(x => x.CreatedUser).ToDictionary(g => g.Key, g => g.Count());
        var shown = rows.Take(NightAuditCheckResult.MaxDetailRows).ToList();
        var names = await ShiftNightAuditText.NamesAsync(_userMapping, shown.Select(x => x.CreatedUser), ct);
        var dayText = NightAuditRules.Day(day);
        var total = ShiftNightAuditText.Number(rows.Count);

        // Bảng đếm theo người tính trên TOÀN BỘ vướng (R-10-07-12) ⇒ dựng vướng cho mọi dòng; chi tiết cắt 200 dòng ở NightAuditCheckResult.From.
        var issues = rows.Select((x, index) =>
        {
            var name = index < shown.Count ? ShiftNightAuditText.Name(names, x.CreatedUser) : ShiftNightAuditText.Number(x.CreatedUser);
            var message = $"Giao dịch tiền mặt {ShiftNightAuditText.Number(x.Id)} ngày {dayText}, {ShiftRules.FormatMoney(x.Total)}, của {name} ghi lúc {ShiftRules.FormatTime(x.CreatedDate)} không gắn ca. "
                          + $"Ngày {dayText} có {total} giao dịch như vậy, {ShiftNightAuditText.Number(perUser[x.CreatedUser])} giao dịch của {name}. Cần hỗ trợ kỹ thuật: gắn ca ngoài ứng dụng.";
            return new NightAuditIssue(ShiftDayCutRules.CashNoShift, message, NightAuditIssueLevel.Block, $"Giao dịch {ShiftNightAuditText.Number(x.Id)}", x.CreatedUser, x.CreatedDate,
                ShiftNightAuditText.FolioLink(x.ReservationId));
        });
        return NightAuditCheckResult.From(issues);
    }
}
