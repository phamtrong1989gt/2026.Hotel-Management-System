using Microsoft.Extensions.Logging;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Chạy lại CẢ giao dịch khi SQL Server chọn lượt đó làm nạn nhân deadlock 1205 (A-213). Mức Serializable khoá theo khoảng khoá nên hai lượt ghi KHÔNG đụng cùng dữ liệu vẫn có thể bế tắc; lượt bị chọn đã được rollback trọn vẹn nên chạy lại là an toàn.
/// </summary>
internal static class DeadlockRetry
{
    /// <summary>Số lượt chạy tối đa, tính cả lượt đầu.</summary>
    internal const int Attempts = 3;

    /// <summary>
    /// Hàm làm gì: chạy <paramref name="transaction"/>; bị deadlock thì nghỉ vài chục mili giây rồi chạy lại, tối đa <see cref="Attempts"/> lượt.
    /// Tham số: <paramref name="transaction"/> — phải TỰ MỞ giao dịch của mình (không nằm trong giao dịch bọc ngoài) và đọc lại mọi thứ từ CSDL bên trong; <paramref name="logger"/>; <paramref name="ct"/>.
    /// Trả về: kết quả của lượt chạy được. Lỗi khác, hoặc deadlock ở lượt cuối, được ném nguyên cho nơi gọi. Tác dụng phụ: một dòng log mỗi lần chạy lại.
    /// </summary>
    internal static async Task<T> RunAsync<T>(Func<Task<T>> transaction, ILogger logger, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await transaction();
            }
            catch (Exception ex) when (attempt < Attempts && ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex))
            {
                logger.LogInformation("Deadlock — chạy lại giao dịch, lượt {Attempt}/{Attempts}.", attempt + 1, Attempts);
                await Task.Delay(Random.Shared.Next(20, 80) * attempt, ct);   // lệch nhau để hai lượt không đụng lại đúng nhịp
            }
        }
    }
}
