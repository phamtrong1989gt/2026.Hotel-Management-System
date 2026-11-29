namespace App.Modules.PMS.Persistence;

/// <summary>Chờ khoá hàng của TX-28 quá hạn (lỗi SQL Server 1222) — dịch vụ đổi thành <c>ERR-BUSY</c> (R-12-07-17).</summary>
public sealed class StockTransferLockTimeoutException : Exception
{
    /// <summary>Hàm làm gì: dựng ngoại lệ. Tham số: <paramref name="inner"/> — lỗi gốc của CSDL. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="inner">Lỗi gốc.</param>
    public StockTransferLockTimeoutException(Exception? inner = null) : base("Chờ khoá hàng của giao dịch chuyển kho quá hạn.", inner)
    {
    }
}
