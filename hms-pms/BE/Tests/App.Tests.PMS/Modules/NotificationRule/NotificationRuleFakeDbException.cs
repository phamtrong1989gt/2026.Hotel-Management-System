using System.Data.Common;

namespace App.Tests.PMS.Modules.NotificationRule;

/// <summary>Ngoại lệ CSDL giả mang mã lỗi SQL Server (bộ nhận của lõi đọc thuộc tính <c>Number</c>).</summary>
/// <param name="number">Mã lỗi.</param>
public sealed class NotificationRuleFakeDbException(int number) : DbException("lỗi giả")
{
    /// <summary>Mã lỗi.</summary>
    public int Number { get; } = number;
}
