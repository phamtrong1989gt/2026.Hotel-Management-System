using System.Globalization;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kiểm GATE-06 của MOD-12 (Mở lại ngày, Sửa ngày hệ thống — F-12-05 R-12-05-25, 26): đếm dòng <c>StockMovement</c> có <c>Date</c> ≥ FromDate (trừ cặp huỷ tự sinh cả hai đầu ≥ FromDate); N &gt; 0 ⇒ MỘT vướng mức Chặn
/// <c>KHO_CO_BIEN_DONG_NGAY_MOI</c>. CHỈ ĐỌC; một truy vấn đếm theo khách sạn. FromDate = <c>context.BusinessDate</c> (cùng khuôn <see cref="FolioNewDayReopenCheck"/>).
/// </summary>
public sealed class StockNewDayReopenCheck : INightAuditCheck
{
    private readonly StockIntegrityCollector _collector;

    /// <summary>Khởi tạo kiểm. Tham số: <paramref name="collector"/> — bộ thu vướng dùng chung.</summary>
    /// <param name="collector">Bộ thu vướng của MOD-12.</param>
    public StockNewDayReopenCheck(StockIntegrityCollector collector) => _collector = collector;

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new(StockIntegrityCollector.IssueNewDay, StockIntegrityCollector.Module, NightAuditGate.Reopen);

    /// <inheritdoc />
    /// <remarks>[Rule] Dòng trước FromDate KHÔNG chặn; dòng Adjustment / Nhập kho / Chuyển kho ngày mới vẫn tính (R-12-05-25).</remarks>
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var from = context.BusinessDate.Date;
        var count = await _collector.NewDayMovementCountAsync(from, ct);
        if (count == 0)
            return NightAuditCheckResult.Pass();
        var day = StockTransferRules.FormatDate(from);
        var message = $"Kho đã có {count.ToString(CultureInfo.InvariantCulture)} dòng biến động mang ngày từ {day}; sửa số liệu kho bằng kiểm kê ở ngày hiện tại.";
        return NightAuditCheckResult.From([new NightAuditIssue(StockIntegrityCollector.IssueNewDay, message, NightAuditIssueLevel.Block, $"Từ ngày {day}", null, null, "/main/stock/movement")]);
    }
}
