using App.Tests.PMS.SqlServer;
using Microsoft.Data.SqlClient;

namespace App.Tests.PMS.Modules.StockTransfer;

/// <summary>
/// CSDL tạm (<see cref="PmsSqlServerDatabase"/>, tên <c>pms_stock_lock_&lt;mã&gt;</c>) đã gieo một khách sạn có tồn kho — nền cho bộ test khoá ghi tồn trên máy chủ THẬT.
/// </summary>
internal sealed class StockLockSqlServerDatabase : PmsSqlServerDatabase
{
    private StockLockSqlServerDatabase(SqlConnectionStringBuilder server) : base(server, "pms_stock_lock")
    {
    }

    /// <summary>Khách sạn đã gieo.</summary>
    public int HotelId { get; private set; }

    /// <summary>Sản phẩm theo dõi kho đã gieo (tồn 24 ở kho chính).</summary>
    public int ProductId { get; private set; }

    /// <summary>Sản phẩm theo dõi kho thứ hai, Id LỚN HƠN <see cref="ProductId"/> (chưa có tồn) — thử thứ tự khoá tăng dần của phiếu nhập hai dòng.</summary>
    public int SecondProductId { get; private set; }

    /// <summary>Kho chính.</summary>
    public int MainId { get; private set; }

    /// <summary>Quầy bar.</summary>
    public int BarId { get; private set; }

    /// <summary>Tạo CSDL tạm, đặt <c>READ_COMMITTED_SNAPSHOT</c>, dựng lược đồ và gieo một khách sạn có tồn 24 ở kho chính.</summary>
    /// <param name="readCommittedSnapshot">Bật <c>READ_COMMITTED_SNAPSHOT</c>.</param>
    /// <param name="today">Ngày hệ thống của khách sạn.</param>
    /// <param name="departmentId">Đơn vị ánh xạ tới khách sạn.</param>
    /// <returns>CSDL vừa tạo; người gọi giải phóng để xoá.</returns>
    public static Task<StockLockSqlServerDatabase> CreateAsync(bool readCommittedSnapshot, DateTime today, int departmentId)
        => CreateAsync(new StockLockSqlServerDatabase(ServerOrSkip()), readCommittedSnapshot, database => database.SeedAsync(today, departmentId));

    /// <summary>Đặt <c>Hotel.GateRunTimeoutSeconds</c> (thời hạn chờ khoá = giá trị này + 5 giây).</summary>
    /// <param name="seconds">Số giây.</param>
    /// <returns>Số dòng đổi.</returns>
    public Task<int> SetGateTimeoutAsync(int seconds)
        => ExecuteAsync("UPDATE dbo.Hotel SET GateRunTimeoutSeconds = @seconds WHERE Id = @id", ("@seconds", seconds), ("@id", HotelId));

    /// <summary>Một kết nối KHÁC giữ khoá độc quyền hàng sản phẩm (cùng gợi ý khoá với ứng dụng) tới khi giải phóng.</summary>
    /// <returns>Giao dịch đang giữ khoá; giải phóng = rollback.</returns>
    public Task<IAsyncDisposable> HoldProductLockAsync()
        => HoldAsync("SELECT [Id] FROM [dbo].[Product] WITH (XLOCK, HOLDLOCK, ROWLOCK) WHERE [Id] = @id AND [HotelId] = @hotel", ("@id", ProductId), ("@hotel", HotelId));

    private async Task SeedAsync(DateTime today, int departmentId)
    {
        var now = new DateTime(2026, 1, 1);
        HotelId = await InsertAsync("Hotel", ("Code", "KS_THU"), ("DepartmentMappingId", departmentId), ("Name", "Khách sạn thử khoá"), ("TaxCode", "0"),
            ("SettingCheckInTime", "14:00"), ("SettingCheckOutTime", "12:00"), ("CreatedDate", now), ("CreatedUser", 0));
        var unit = await InsertAsync("Unit", ("HotelId", HotelId), ("Code", "CHAI"), ("Name", "chai"), ("CreatedDate", now), ("CreatedUser", 0));
        ProductId = await InsertAsync("Product", ("HotelId", HotelId), ("Code", "BIA333"), ("Name", "Bia 333 lon"), ("UnitId", unit), ("Price", 0m), ("ImportPrice", 0m),
            ("UseWarehouse", true), ("CreatedDate", now), ("CreatedUser", 0));
        SecondProductId = await InsertAsync("Product", ("HotelId", HotelId), ("Code", "LAC01"), ("Name", "Lạc rang"), ("UnitId", unit), ("Price", 0m), ("ImportPrice", 0m),
            ("UseWarehouse", true), ("CreatedDate", now), ("CreatedUser", 0));
        MainId = await InsertAsync("Warehouse", ("HotelId", HotelId), ("Code", "KHO_CHINH"), ("Name", "Kho chính"), ("CreatedDate", now), ("CreatedUser", 0));
        BarId = await InsertAsync("Warehouse", ("HotelId", HotelId), ("Code", "BAR"), ("Name", "Quầy bar"), ("CreatedDate", now), ("CreatedUser", 0));
        await InsertAsync("TimeSystem", ("HotelId", HotelId), ("Date", today));
        await InsertAsync("StockMovement", ("HotelId", HotelId), ("ProductId", ProductId), ("WarehouseId", MainId), ("Type", 0), ("Quantity", 24m), ("Date", today),
            ("CreatedDate", now), ("CreatedUser", 0));
    }
}
