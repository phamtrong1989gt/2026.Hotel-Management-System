using System.Data.Common;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>Ngoại lệ GIẢ mang mã SQL Server 1205 (nạn nhân deadlock) — <c>SqlConcurrencyErrors.IsDeadlock</c> của lõi đọc thuộc tính <c>Number</c> bằng phản chiếu nên nhận ra như lỗi thật.</summary>
public sealed class FakeDeadlockException : DbException
{
    /// <summary>Hàm làm gì: tạo ngoại lệ giả. Tham số / trả về / tác dụng phụ: không.</summary>
    public FakeDeadlockException() : base("Transaction was deadlocked on lock resources with another process and has been chosen as the deadlock victim.")
    {
    }

    /// <summary>Mã lỗi SQL Server (1205 = nạn nhân deadlock).</summary>
    public int Number => 1205;
}
