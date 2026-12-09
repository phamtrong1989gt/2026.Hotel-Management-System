namespace App.Modules.PMS.Application;

/// <summary>
/// CƠ CHẾ ĐĂNG KÝ kiểm vào GATE-05 (Đóng ngày) / GATE-06 (Mở lại ngày) của MOD-11 (A-114 mục 2; R-11-02-11, R-11-03-13): module SỞ HỮU dữ liệu cài lớp này trong module của mình và đăng ký
/// <c>services.AddScoped&lt;INightAuditCheck, …&gt;()</c>; <c>NightAuditGateRunner</c> chạy, gộp, hiển thị — KHÔNG viết lại điều kiện và KHÔNG đổi mức.
/// <para>Hợp đồng: CHỈ ĐỌC (không ghi, không khoá ghi, không phát sự kiện — R-11-02-34, R-10-07-11); viết dạng tập theo khách sạn; luôn trả MỘT kết quả kể cả khi đạt (R-08-09-45);
/// tôn trọng <c>CancellationToken</c> (hạn CF-12 / CF-31 do chủ cổng ép bằng huỷ — quá hạn ⇒ <c>QUA_THOI_GIAN</c>, ném lỗi ⇒ <c>KIEM_TRA_LOI</c>).</para>
/// Mẫu cổng trong tiến trình: <see cref="IFolioCheckoutGate"/>.
/// </summary>
public interface INightAuditCheck
{
    /// <summary>Khoá (mã kiểm, module, cổng) của kiểm.</summary>
    NightAuditCheckDescriptor Descriptor { get; }

    /// <summary>
    /// Kiểm GATE-05 chạy được ở chế độ <see cref="NightAuditCheckMode.Scan"/> (Rà soát dữ liệu F-11-06, A-135 mục 3): <c>true</c> khi điều kiện của kiểm ĐÚNG cho một ngày đã qua với
    /// <c>BusinessDate</c> = ngày rà soát D (và <c>DayStartAt</c> / <c>DayEndAt</c> / <c>LatestOpenClose</c> của D). MẶC ĐỊNH <c>false</c>: Rà soát hiện dòng «không hỗ trợ rà soát» (không giả đạt).
    /// Module chủ chỉ THÊM thuộc tính này (và nhánh Scan nếu cần) khi đã xác minh điều kiện đọc theo ngày.
    /// </summary>
    bool SupportsScan => false;

    /// <summary>
    /// Hàm làm gì: chạy kiểm trên khách sạn của <paramref name="context"/>. Tham số: <paramref name="context"/> — ngữ cảnh cổng; <paramref name="ct"/> — token huỷ (mang hạn CF-12 / CF-31).
    /// Trả về: kết quả (đạt / vướng, ≤ 200 dòng chi tiết + đếm thật). Tác dụng phụ: chỉ đọc CSDL.
    /// </summary>
    /// <param name="context">Ngữ cảnh cổng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả kiểm.</returns>
    Task<NightAuditCheckResult> RunAsync(NightAuditCheckContext context, CancellationToken ct);
}
