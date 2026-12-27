namespace App.Tests.PMS.SqlServer;

/// <summary>Một CSDL tạm dùng chung cho cả lớp test khoá ngày hệ thống: hai khách sạn, mỗi khách sạn một dòng <c>TimeSystem</c> và một phòng. Vắng biến môi trường ⇒ không dựng gì (từng test tự bỏ qua).</summary>
public sealed class SystemDateLockFixture : IAsyncLifetime
{
    /// <summary>Ngày hệ thống gieo cho cả hai khách sạn.</summary>
    public static readonly DateTime Today = new(2026, 11, 21);

    /// <summary>CSDL tạm; <c>null</c> khi chưa bật test SQL Server.</summary>
    internal PmsSqlServerDatabase? Database { get; private set; }

    /// <summary>Khách sạn đang Đóng ngày.</summary>
    public int HotelA { get; private set; }

    /// <summary>Một phòng của <see cref="HotelA"/>.</summary>
    public int RoomOfA { get; private set; }

    /// <summary>Khách sạn khác trên cùng CSDL.</summary>
    public int HotelB { get; private set; }

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(PmsSqlServerDatabase.ServerEnvVar))) return;
        Database = await PmsSqlServerDatabase.CreateAsync("pms_ngay_lock", readCommittedSnapshot: true);
        HotelA = await SeedHotelAsync("KS_A", 11);
        RoomOfA = await SeedRoomAsync(HotelA);
        HotelB = await SeedHotelAsync("KS_B", 12);
    }

    /// <inheritdoc />
    public async Task DisposeAsync()
    {
        if (Database is not null) await Database.DisposeAsync();
    }

    private async Task<int> SeedHotelAsync(string code, int departmentId)
    {
        var now = new DateTime(2026, 1, 1);
        var hotel = await Database!.InsertAsync("Hotel", ("Code", code), ("DepartmentMappingId", departmentId), ("Name", "Khách sạn " + code), ("TaxCode", "0"),
            ("SettingCheckInTime", "14:00"), ("SettingCheckOutTime", "12:00"), ("CreatedDate", now), ("CreatedUser", 0));
        await Database.InsertAsync("TimeSystem", ("HotelId", hotel), ("Date", Today));
        return hotel;
    }

    private async Task<int> SeedRoomAsync(int hotelId)
    {
        var stamp = new (string, object)[] { ("CreatedDate", new DateTime(2026, 1, 1)), ("CreatedUser", 0) };
        var zone = await Database!.InsertAsync("Zone", [("HotelId", hotelId), ("Code", "KV"), ("Name", "Khu"), .. stamp]);
        var floor = await Database.InsertAsync("Floor", [("HotelId", hotelId), ("ZoneId", zone), ("Code", "T1"), ("Name", "Tầng 1"), ("Order", 1), .. stamp]);
        var type = await Database.InsertAsync("RoomType", [("HotelId", hotelId), ("Code", "STD"), ("Name", "Thường"), ("GuestNumber", 2), ("Order", 1), .. stamp]);
        return await Database.InsertAsync("Room", [("HotelId", hotelId), ("ZoneId", zone), ("FloorId", floor), ("RoomTypeId", type), ("Code", "101"), ("Order", 1), .. stamp]);
    }
}
