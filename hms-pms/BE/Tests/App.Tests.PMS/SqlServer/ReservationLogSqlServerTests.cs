using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Modules.AuditLog.Domain;

namespace App.Tests.PMS.SqlServer;

/// <summary>
/// Lọc tab «Lịch sử» của đơn theo phòng trên SQL Server THẬT (A-238, K1-10). SQLite so chuỗi theo từng byte nên không lộ lỗi của collation: <c>SQL_Latin1_General_CP1_CI_AS</c> (CSDL đang dùng)
/// coi ký tự lạ là RỖNG, dấu lọc dùng ký tự như vậy thì lọc phòng 12 ra mọi dòng có «12» (ngày tháng, phòng 112).
/// Cần biến môi trường <c>TEST_PMS_SQLSERVER</c> (xem <see cref="PmsSqlServerDatabase"/>); vắng ⇒ BỎ QUA có lý do, KHÔNG phải «xanh».
/// </summary>
public sealed class ReservationLogSqlServerTests
{
    private const int Reservation = 7;
    private const int Room = 12;
    private static readonly DateTime At = new(2026, 12, 12, 9, 0, 0);

    [SkippableTheory]
    [InlineData("SQL_Latin1_General_CP1_CI_AS")]
    [InlineData("Vietnamese_100_CI_AS")]
    public async Task LocTheoPhong_ChiRaDongCuaPhongDo(string collation)
    {
        PmsSqlServerDatabase.ServerOrSkip();
        await using var database = await PmsSqlServerDatabase.CreateAsync("pms_lich_su", readCommittedSnapshot: true);
        await database.ExecuteAsync($"ALTER TABLE [adm].[Log] ALTER COLUMN [Action] nvarchar(1000) COLLATE {collation} NOT NULL;");
        string[] mine = [$"CheckIn: phòng 101 {PmsText.RoomMark(Room)} của đơn BK-1", $"EditRoom: phòng-đơn {Room}: Adults: '1' → '2'"];
        string[] others =
        [
            $"CheckIn: phòng 305 {PmsText.RoomMark(5)} của đơn BK-1: giờ nhận 12/12/2026 12:00", $"CheckIn: phòng 306 {PmsText.RoomMark(112)} của đơn BK-1",
            $"CheckIn: phòng 12 {PmsText.RoomMark(121)} của đơn BK-1", "AddGuest: khách #12 → #13 (gộp khách)", "EditRoom: phòng-đơn 112: Adults: '1' → '2'",
        ];
        await using var db = database.NewContext(new FixedHotelContext(1));
        db.Set<Log>().AddRange(mine.Concat(others).Select((action, i) => new Log { Action = action, Object = "Reservation", ObjectId = "7", CreatedDate = At.AddMinutes(i) }));
        await db.SaveChangesAsync();
        IReservationLogRepository logs = new ReservationLogRepository(db, new MemoryCache(new MemoryCacheOptions()));

        var found = await logs.ListForReservationAsync(Reservation, null, [], ReservationHistoryRules.RoomTokens(Room), null, false, 50);

        found.Select(x => x.Action).Should().BeEquivalentTo(mine, $"collation {collation}");
    }
}
