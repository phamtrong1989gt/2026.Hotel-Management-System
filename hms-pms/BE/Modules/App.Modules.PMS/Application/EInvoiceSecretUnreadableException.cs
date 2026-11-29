using System.Security.Cryptography;
using PTCore.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Không giải mã được khoá đã lưu của cấu hình hoá đơn điện tử (khoá mã hoá của hệ thống sai hoặc thiếu). Ném TRONG giao dịch ghi để huỷ cả giao dịch; dịch vụ đổi thành câu từ chối rõ, không lộ chi tiết (R-09-04-38).
/// </summary>
public sealed class EInvoiceSecretUnreadableException : Exception
{
    /// <summary>Hàm làm gì: bọc lỗi gốc của lượt nạp thực thể. Tham số: <paramref name="inner"/> — lỗi gốc. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="inner">Lỗi gốc.</param>
    public EInvoiceSecretUnreadableException(Exception inner)
        : base("Không giải mã được khoá đã lưu của cấu hình hoá đơn điện tử.", inner)
    {
    }

    /// <summary>
    /// Hàm làm gì: lỗi có phải do khoá mã hoá không — trong chuỗi lỗi (kể cả bị bọc) có <see cref="CryptographicException"/> (sai khoá / bản mã không xác thực được), hoặc <see cref="InvalidOperationException"/> khi bộ mã hoá CHƯA có khoá chủ.
    /// Tham số: <paramref name="exception"/> — lỗi bắt được. Trả về: đúng / sai. Tác dụng phụ: không.
    /// </summary>
    /// <param name="exception">Lỗi.</param>
    /// <returns>Có phải lỗi khoá.</returns>
    public static bool IsCausedByKey(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is CryptographicException || (current is InvalidOperationException && !ColumnEncryptorAccessor.Current.IsConfigured))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Hàm làm gì: chạy MỘT lượt nạp thực thể có cột mã hoá (cách nạp giữ nguyên); lỗi do khoá ⇒ <see cref="EInvoiceSecretUnreadableException"/>, lỗi khác đi tiếp như cũ. Tham số: <paramref name="load"/> — lượt nạp.
    /// Trả về: kết quả nạp. Tác dụng phụ: của lượt nạp.
    /// </summary>
    /// <typeparam name="T">Kiểu kết quả.</typeparam>
    /// <param name="load">Lượt nạp.</param>
    /// <returns>Kết quả.</returns>
    public static async Task<T> GuardAsync<T>(Func<Task<T>> load)
    {
        try
        {
            return await load();
        }
        catch (Exception ex) when (ex is not OperationCanceledException && IsCausedByKey(ex))
        {
            throw new EInvoiceSecretUnreadableException(ex);
        }
    }
}
