namespace App.Modules.PMS.Application;

/// <summary>
/// Kiểm GATE-05 của MOD-12 — NA-21 phần kho (R-12-05-30, 31): dòng kho ghi sai ngày — mức Cảnh báo cần lý do. CHỈ ĐỌC (R-12-05-29); thân kiểm ở <see cref="StockIntegrityCollector"/> (tab Kiểm toàn vẹn kho chạy lại đúng truy vấn này — R-12-05-38).
/// Đăng ký bằng <c>AddScoped&lt;INightAuditCheck, StockWrongDateNightAuditCheck&gt;</c> (cặp (mã kiểm, MOD-12) thuộc danh sách bắt buộc NA-32 — R-12-05-27).
/// </summary>
public sealed class StockWrongDateNightAuditCheck : INightAuditCheck
{
    private readonly StockIntegrityCollector _collector;

    /// <summary>Khởi tạo kiểm. Tham số: <paramref name="collector"/> — bộ thu vướng dùng chung.</summary>
    /// <param name="collector">Bộ thu vướng của MOD-12.</param>
    public StockWrongDateNightAuditCheck(StockIntegrityCollector collector) => _collector = collector;

    /// <inheritdoc />
    public NightAuditCheckDescriptor Descriptor { get; } = new(StockIntegrityCollector.CheckWrongDate, StockIntegrityCollector.Module, NightAuditGate.Close);

    /// <inheritdoc />
    /// <remarks>Rà soát dữ liệu (R-12-05-36, 37): chế độ Scan chạy theo từng ngày của khoảng.</remarks>
    public bool SupportsScan => true;

    /// <inheritdoc />
    /// <remarks>[Rule] Một dòng kết quả kể cả khi đạt; tối đa 200 dòng chi tiết + bảng đếm theo người (do <see cref="NightAuditCheckResult.From"/>).</remarks>
    public async Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct)
    {
        var findings = context.Mode == NightAuditCheckMode.Scan
            ? await _collector.WrongDateScanAsync(context.BusinessDate, context.SystemDate, context.ScanToDate, context.LatestOpenClose?.CreatedDate, context.LastCloseAt, ct)
            : await _collector.WrongDateAsync(context.BusinessDate, context.LastCloseAt, ct);
        return findings.Count == 0 ? NightAuditCheckResult.Pass() : NightAuditCheckResult.From(findings.Select(x => x.ToIssue()));
    }
}
