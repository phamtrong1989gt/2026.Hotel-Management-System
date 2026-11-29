using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Nhận ra lỗi do HAI NGƯỜI GHI CÙNG LÚC (R-04-02-12, R-04-03-12): vi phạm chỉ mục duy nhất (lõi <c>IsUniqueViolation</c>) hoặc bị chọn làm nạn nhân deadlock (SQL Server 1205 — đọc thuộc tính <c>Number</c> bằng phản chiếu,
/// vì bộ nhận deadlock sẵn có của lõi nằm trong module IdP mà module này không tham chiếu). Hàm thuần, dùng chung cho các dịch vụ bảng giá của module PMS.
/// </summary>
public static class ConcurrentWriteConflict
{
    /// <summary>Mã lỗi SQL Server «deadlock victim».</summary>
    private const int DeadlockVictim = 1205;

    /// <summary>Hàm làm gì: cho biết ngoại lệ (kể cả lồng nhiều tầng) là xung đột ghi đồng thời. Tham số: <paramref name="exception"/> — ngoại lệ bắt được. Trả về: true khi là vi phạm duy nhất hoặc deadlock. Tác dụng phụ: không.</summary>
    /// <param name="exception">Ngoại lệ.</param>
    /// <returns>Có phải xung đột hay không.</returns>
    public static bool IsConflict(Exception exception)
    {
        if (exception is DbUpdateException update && update.IsUniqueViolation())
            return true;

        for (Exception? current = exception; current is not null; current = current.InnerException)
            if (current is DbException database && database.GetType().GetProperty("Number")?.GetValue(database) is DeadlockVictim)
                return true;

        return false;
    }
}
