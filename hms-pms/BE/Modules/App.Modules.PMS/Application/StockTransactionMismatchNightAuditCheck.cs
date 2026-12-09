namespace App.Modules.PMS.Application;

/// <summary>
/// Kiểm GATE-05 của MOD-12 — NA-29 (R-12-05-34, 35): kho lệch giao dịch ngày D — mức Cảnh báo. CHỈ ĐỌC (R-12-05-29); thân kiểm ở <see cref="StockIntegrityCollector"/> (tab Kiểm toàn vẹn kho chạy lại đúng truy vấn này — R-12-05-38).
/// Đăng ký bằng <c>AddScoped&lt;INightAuditCheck, StockTransactionMismatchNightAuditCheck&gt;</c> (cặp (mã kiểm, MOD-12) thuộc danh sách bắt buộc NA-32 — R-12-05-27).
/// </summary>
public sealed class StockTransactionMismatchNightAuditCheck : INightAuditCheck
{
    private readonly StockIntegrityCollector _collector;

    /// <summary>Khởi tạo kiểm. Tham số: <paramref name="collector"/> — bộ thu vướng dùng chung.</summary>
    /// <param name="collector">Bộ thu vướng của MOD-12.</param>
    public StockTransactionMismatchNightAuditCheck(StockIntegrityCollector collector) => _collector = collector;

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new(StockIntegrityCollector.CheckMismatch, StockIntegrityCollector.Module, NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (F-11-06, A-135 mục 3 — THÊM ở đợt 3 của #24): NA-29 «Theo ngày» (R-11-06-10): dòng chi tiết giao dịch DateSystem = D ↔ dòng kho tự sinh — đọc theo ngày.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    /// <remarks>[Rule] Một dòng kết quả kể cả khi đạt; tối đa 200 dòng chi tiết + bảng đếm theo người (do <see cref="NightAuditCheckResult.From"/>).</remarks>
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var findings = await _collector.TransactionMismatchAsync(context.BusinessDate, ct);
        return findings.Count == 0 ? NightAuditCheckResult.Pass() : NightAuditCheckResult.From(findings.Select(x => x.ToIssue()));
    }
}
