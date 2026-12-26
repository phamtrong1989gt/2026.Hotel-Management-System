namespace App.Modules.PMS.Application;

public partial class FolioService
{
    /// <summary>
    /// MỘT cửa kiểm trần HOÀN TIỀN cho cả ba đường tạo dòng Hoàn tiền (A-232; F-08-03 R-08-03-13, R-08-03-28; F-08-08 R-08-08-16): lệnh Hoàn tiền (theo BILL), PAY_ALL_BILLS (theo BILL, từ chối cả lệnh) và dòng cân của
    /// Điều chỉnh sau Check-out (theo CẢ ĐƠN). Chạy TRƯỚC mọi lần ghi. Trần = <see cref="FolioMoney.RefundableMax"/> = min(số khách đang thừa, tiền thật đã thu ròng — KHÔNG gồm công nợ đối tác); chặn khi <paramref name="refund"/> lớn hơn trần.
    /// Đường Điều chỉnh sau Check-out truyền <c>Balance</c> = −(phần hoàn CẦN để các bill bị chạm về 0) và <paramref name="refund"/> = min(dòng cân gõ, phần cần): số thừa của từng trang do cặp dòng cân bảo đảm nên trần thực chất là tiền thật của đơn
    /// (R-08-08-16 «Làm rõ A-232») — vẫn MỘT định nghĩa tiền, không có công thức thứ hai.
    /// Tham số: <paramref name="money"/> — tiền của phạm vi (bill hoặc đơn) đọc DƯỚI khoá; <paramref name="refund"/> — tổng số hoàn dương cần kiểm trong phạm vi đó; <paramref name="wholeOrder"/> — true = câu «của đơn»;
    /// <paramref name="overSurplus"/> — câu GỐC khi số hoàn vượt số khách đang thừa (chỉ đường Hoàn tiền theo bill giữ câu cũ + gợi ý; hai đường kia để null vì số thừa đã được bảo đảm bằng cặp dòng cân / số kỳ vọng);
    /// <paramref name="messagePrefix"/> — đầu câu thêm (PAY_ALL_BILLS: «Bill (Folio [tên], trang [n]): »).
    /// Trả về: (<c>REFUND_CAP</c>, câu) khi bị chặn, null khi được ghi. Tác dụng phụ: không.
    /// </summary>
    private static (string Code, string Message)? EnsureRefundAllowed(FolioMoney money, decimal refund, bool wholeOrder, Func<string>? overSurplus = null, string messagePrefix = "")
    {
        if (refund <= 0)
            return null;
        if (overSurplus is not null && refund > Math.Max(0m - money.Balance, 0m))
            return (FolioRules.CodeRefundCap, overSurplus());
        if (refund <= money.RefundableMax)
            return null;
        return (FolioRules.CodeRefundCap, messagePrefix + FolioRules.MsgRefundCap(money, wholeOrder));
    }
}
