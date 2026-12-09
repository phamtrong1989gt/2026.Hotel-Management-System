namespace App.Modules.PMS.Persistence;

/// <summary>Chờ khoá hàng <c>Room</c> của TX-12 quá hạn (CF-31 + 5 giây) — dịch vụ buồng phòng đổi thành <c>ERR-BUSY</c> (F-05-03 R-05-03-10).</summary>
public sealed class HousekeepingLockTimeoutException : Exception
{
    /// <summary>Hàm làm gì: dựng ngoại lệ. Tham số: <paramref name="inner"/> — lỗi gốc của CSDL. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="inner">Lỗi gốc.</param>
    public HousekeepingLockTimeoutException(Exception? inner = null) : base("Chờ khoá hàng phòng của giao dịch cập nhật buồng phòng quá hạn.", inner)
    {
    }
}
