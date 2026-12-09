namespace App.Modules.PMS.Application;

/// <summary>
/// VW-20 «Thu công nợ đối tác» — hợp đồng CHỈ ĐỌC công bố cho MOD-15 (F-15-05) dạng dịch vụ trong tiến trình (R-08-11-43…46; decisions #21). Cột chỉ thêm, không đổi nghĩa (CR-01).
/// </summary>
public interface IPartnerDebtView
{
    /// <summary>
    /// Hàm làm gì: công nợ, dư chưa phân bổ, tuổi nợ, phần còn nợ từng Receivable và phiếu của một đối tác tại <c>AsOfDate</c>.
    /// Tham số: <paramref name="query"/> — tham số VW-20; <paramref name="ct"/> — token huỷ. Trả về: kết quả (từ chối ⇒ <c>IsAccepted</c> false + mã / thông điệp). Tác dụng phụ: chỉ đọc; đối tác khách sạn khác ⇒ 403.
    /// </summary>
    /// <param name="query">Tham số VW-20.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả VW-20.</returns>
    Task<PartnerDebtViewResult> GetAsync(PartnerDebtViewQuery query, CancellationToken ct = default);
}
