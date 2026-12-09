namespace App.Modules.PMS.Application;

/// <summary>
/// Kiểm R-08-11-39 công bố cho Folio (F-08-04 huỷ, F-08-08 đảo dấu): Receivable đã được phân bổ bởi phiếu thu CHƯA bị đảo thì không huỷ / đảo dấu được («Khoản công nợ đã có phiếu thu phân bổ, đảo phiếu thu trước»).
/// Chưa có bên gọi — nối vào <c>FolioService.Cancel</c> / <c>.Adjust</c> ở backlog Folio (decisions #22).
/// </summary>
public interface IPartnerReceiptAllocationCheck
{
    /// <summary>
    /// Hàm làm gì: có giao dịch nào trong <paramref name="transactionIds"/> đang được phân bổ bởi một phiếu thu chưa bị đảo không. Tham số: <paramref name="transactionIds"/>, <paramref name="ct"/>.
    /// Trả về: tập Id giao dịch đang bị phân bổ (rỗng = không). Tác dụng phụ: hai lần đọc; gọi trong giao dịch đang giữ khoá giao dịch gốc để kết quả đúng (R-08-11-39).
    /// </summary>
    /// <param name="transactionIds">Giao dịch Receivable cần kiểm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các giao dịch đang bị phân bổ.</returns>
    Task<IReadOnlySet<int>> GetAllocatedAsync(IReadOnlyCollection<int> transactionIds, CancellationToken ct = default);
}
