namespace App.Modules.PMS.Application;

/// <summary>
/// Kiểm R-08-11-54 công bố cho Folio (F-08-04 huỷ giao dịch): huỷ Receivable làm công nợ đối tác SAU huỷ nhỏ hơn 0 (phiếu thu đã thu không phân bổ vào Receivable đó ⇒ tổng thu vượt tổng nợ) thì chặn;
/// dùng CÙNG công thức công nợ của F-08-11 (R-08-11-10, <see cref="PartnerDebtMath"/>), cùng điều kiện «công nợ không âm» của DEV CHỐT 2 (phiếu thu không được vượt công nợ còn lại, R-08-11-19).
/// </summary>
public interface IPartnerDebtCancelCheck
{
    /// <summary>
    /// Hàm làm gì: trong các Receivable sắp huỷ <paramref name="receivableIds"/>, tìm những giao dịch mà đối tác của chúng sẽ có công nợ ÂM sau khi huỷ hết các Receivable của đối tác đó trong lệnh.
    /// Tham số: <paramref name="receivableIds"/> — Receivable gốc sắp huỷ; <paramref name="asOf"/> — ngày hệ thống; <paramref name="ct"/> — token huỷ.
    /// Trả về: «Id giao dịch → công nợ của đối tác SAU huỷ» (chỉ giao dịch làm giảm công nợ của đối tác mà công nợ sau huỷ &lt; 0); rỗng = được huỷ.
    /// Tác dụng phụ: chỉ đọc (ba lần đọc cho mỗi đối tác); gọi trong giao dịch đang giữ khoá giao dịch gốc (TX-07) để kết quả cùng thời điểm với kiểm R-08-11-39.
    /// </summary>
    /// <param name="receivableIds">Receivable gốc sắp huỷ.</param>
    /// <param name="asOf">Ngày hệ thống.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Giao dịch vướng và công nợ sau huỷ của đối tác.</returns>
    Task<IReadOnlyDictionary<int, decimal>> GetNegativeAfterCancelAsync(IReadOnlyCollection<int> receivableIds, DateTime asOf, CancellationToken ct = default);
}
