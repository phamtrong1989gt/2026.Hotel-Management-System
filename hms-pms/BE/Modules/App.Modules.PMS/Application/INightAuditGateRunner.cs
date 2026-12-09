namespace App.Modules.PMS.Application;

/// <summary>Chủ cổng GATE-05 / GATE-06 của MOD-11 (R-11-02-9…20, R-11-03-11…14): chạy kiểm sẵn + mọi <see cref="INightAuditCheck"/> đã đăng ký của cổng, ép hạn CF-12 / CF-31, đổi lỗi / quá hạn thành vướng Chặn, chạy NA-32 sau cùng (GATE-05).</summary>
public interface INightAuditGateRunner
{
    /// <summary>
    /// Hàm làm gì: chạy cổng của <paramref name="context"/>. Tham số: <paramref name="context"/> — ngữ cảnh; <paramref name="limits"/> — CF-12 / CF-31; <paramref name="stopAtFirstBlock"/> — dừng ở vướng Chặn đầu tiên (TX-08); <paramref name="ct"/> — token huỷ.
    /// Trả về: kết quả lần chạy. Tác dụng phụ: chỉ đọc (qua các kiểm).
    /// </summary>
    /// <param name="context">Ngữ cảnh cổng.</param>
    /// <param name="limits">Thời hạn.</param>
    /// <param name="stopAtFirstBlock">Dừng ở Chặn đầu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả lần chạy.</returns>
    Task<NightAuditGateRun> RunAsync(NightAuditCheckContext context, NightAuditGateLimits limits, bool stopAtFirstBlock, CancellationToken ct);

    /// <summary>Mọi kiểm đã đăng ký DI (cả hai cổng) — Rà soát (F-11-06) chọn kiểm GATE-05 khai <see cref="INightAuditCheck.SupportsScan"/> theo danh mục <see cref="NightAuditScanCatalog"/>.</summary>
    IReadOnlyList<INightAuditCheck> Registered { get; }

    /// <summary>
    /// Hàm làm gì: chạy ĐÚNG danh sách kiểm <paramref name="checks"/> (không kiểm sẵn, không NA-32) với cùng ép hạn CF-12 / CF-31 và đổi lỗi / quá hạn thành vướng Chặn (R-11-06-13, 16).
    /// Tham số: các kiểm; ngữ cảnh (chế độ Scan); thời hạn; token huỷ. Trả về: kết quả lần chạy (một lượt một ngày). Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="checks">Các kiểm cần chạy (theo thứ tự).</param>
    /// <param name="context">Ngữ cảnh.</param>
    /// <param name="limits">Thời hạn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả lần chạy.</returns>
    Task<NightAuditGateRun> RunChecksAsync(IReadOnlyList<INightAuditCheck> checks, NightAuditCheckContext context, NightAuditGateLimits limits, CancellationToken ct);
}
