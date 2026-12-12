using App.Modules.PMS.Application;
using FluentAssertions;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>Kiểm của MOD-06 (R-06-07-41..44): NA-25 xung đột phòng (bốn điểm) · NA-26 trạng thái đơn lệch với phòng-đơn.</summary>
public sealed class NightAuditReservationChecksTests : NightAuditCheckTestBase
{
    private const string Module = "MOD-06";

    private string ReservationLink(int order) => $"/main/reservation?reservationId={Id(order)}";

    private void CheckedIn(int stay, int? room)
        => SetStay(stay, $"Status = 3, RoomId = {(room is { } id ? Id(id) : "NULL")}, StatusDateSystem = NULL, CheckInTime = '{Day(0, 14)}', CheckOutTime = '{Day(2, 12)}'");

    private void DropUniqueRoomIndexes()
    {
        var names = new List<string>();
        using (var command = Rig.Base.Connection.CreateCommand())
        {
            command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'index' AND tbl_name = 'ReservationRoom' AND sql LIKE 'CREATE UNIQUE%RoomId%'";
            using var reader = command.ExecuteReader();
            while (reader.Read())
                names.Add(reader.GetString(0));
        }

        foreach (var name in names)
            Sql($"DROP INDEX \"{name}\"");
    }

    // ---------- NA-25 ----------

    [Fact]
    public async Task NA25_PhongGanDung_LichNoiTiep_Dat()
    {
        var room = PhysicalRoom("101");
        CheckedIn(Stay, room);
        var (_, next) = Rig.Folio.SeedOtherBooking(1, "BK-2");
        SetStay(next, $"Status = 1, RoomId = {Id(room)}, CheckInTime = '{Day(2, 14)}', CheckOutTime = '{Day(3, 12)}'");

        (await RunAsync("NA-25", Module)).Total.Should().Be(0);
    }

    [Fact]
    public async Task NA25_HaiPhongDonCungInHouse_MotPhong_Chan()
    {
        DropUniqueRoomIndexes();   // dữ liệu hỏng mà chỉ mục duy nhất ngăn được — kiểm vẫn phải bắt nếu CSDL thiếu chỉ mục
        var room = PhysicalRoom("101");
        CheckedIn(Stay, room);
        var (order, other) = Rig.Folio.SeedOtherBooking(1, "BK-2");
        CheckedIn(other, room);

        var issue = (await RunAsync("NA-25", Module)).Issues.Should().ContainSingle("cặp đã tính ở điểm (a) không đếm lại ở điểm giao lịch").Subject;

        issue.IssueCode.Should().Be("PHONG_CHECKIN_TRUNG");
        issue.Level.Should().Be(NightAuditIssueLevel.Block);
        issue.FixLink.Should().Be(ReservationLink(order));
        issue.Message.Should().Contain("101").And.Contain("BK-1").And.Contain("BK-2");
    }

    [Fact]
    public async Task NA25_InHouseKhongCoPhong_Chan_KhongDuongDan()
    {
        CheckedIn(Stay, null);

        var issue = (await RunAsync("NA-25", Module)).Issues.Should().ContainSingle().Subject;

        issue.IssueCode.Should().Be("CHECKIN_THIEU_PHONG");
        issue.Level.Should().Be(NightAuditIssueLevel.Block);
        issue.FixLink.Should().BeNull();
        issue.GroupKey.Should().Be("Đơn BK-1");
    }

    [Fact]
    public async Task NA25_LichGiaoNhau_KeCaThoiGianDon_CanhBao()
    {
        var room = PhysicalRoom("101");
        CheckedIn(Stay, room);
        var (order, other) = Rig.Folio.SeedOtherBooking(1, "BK-2");
        SetStay(other, $"Status = 1, RoomId = {Id(room)}, CheckInTime = '{Day(2, 12)}', CheckOutTime = '{Day(3, 12)}'");   // đến đúng giờ phòng trước đi
        (await RunAsync("NA-25", Module)).Total.Should().Be(0);

        Sql("UPDATE \"Hotel\" SET CleaningBufferMinutes = 60 WHERE Id = 1");
        var issue = (await RunAsync("NA-25", Module)).Issues.Should().ContainSingle().Subject;

        issue.IssueCode.Should().Be("LICH_PHONG_GIAO_NHAU");
        issue.Level.Should().Be(NightAuditIssueLevel.Warning);
        issue.FixLink.Should().Be(ReservationLink(order));
    }

    [Fact]
    public async Task NA25_InHouseOPhongNgungHoacDangKhoa_CanhBao_KhoaDaHetThiThoi()
    {
        var room = PhysicalRoom("101");
        CheckedIn(Stay, room);
        var block = Rig.Base.SeedRaw("RoomBlock", ("HotelId", 1), ("RoomId", room), ("Type", 0), ("Reason", "sửa"), ("StartDate", Day(-5)), ("PlannedEndDate", Day(-2)), ("ActualEndDate", Day(-2)),
            ("CreatedDate", Stamp), ("CreatedUser", 0));
        (await RunAsync("NA-25", Module)).Total.Should().Be(0, "khoá đã đóng từ trước ngày D");

        Sql($"UPDATE \"RoomBlock\" SET ActualEndDate = NULL, PlannedEndDate = '{Day(3)}' WHERE Id = {Id(block)}");
        var locked = (await RunAsync("NA-25", Module)).Issues.Should().ContainSingle().Subject;
        locked.IssueCode.Should().Be("CHECKIN_PHONG_KHOA");
        locked.Level.Should().Be(NightAuditIssueLevel.Warning);
        locked.Message.Should().Contain("đang bị khoá");

        Sql($"DELETE FROM \"RoomBlock\" WHERE Id = {Id(block)}");
        Sql($"UPDATE \"Room\" SET Status = 0 WHERE Id = {Id(room)}");
        (await RunAsync("NA-25", Module)).Issues.Should().ContainSingle().Which.Message.Should().Contain("ngừng sử dụng");
    }

    // ---------- NA-26 ----------

    [Fact]
    public async Task NA26_TrangThaiKhop_Dat_DonNgoaiPhamViKhongXet()
    {
        (await RunAsync("NA-26", Module)).Total.Should().Be(0);

        SetOrder(Order, "Status = 1");   // lệch, nhưng đơn tạo trước lần đóng gần nhất và không phòng nào đổi trạng thái hôm nay
        (await RunAsync("NA-26", Module, Context(lastCloseAt: Today.AddDays(-1)))).Total.Should().Be(0);
    }

    [Fact]
    public async Task NA26_TrangThaiLuuKhacTrangThaiTinh_CanhBaoCanLyDo()
    {
        SetOrder(Order, "Status = 1");
        SetStay(Stay, $"Status = 3, StatusDateSystem = '{Today:yyyy-MM-dd}'");

        var issue = (await RunAsync("NA-26", Module, Context(lastCloseAt: Today.AddDays(-1)))).Issues.Should().ContainSingle().Subject;

        issue.IssueCode.Should().Be("TRANG_THAI_DON_LECH");
        issue.Level.Should().Be(NightAuditIssueLevel.ReasonWarning);
        issue.Message.Should().Be("Đơn BK-1 đang lưu Booked, tính theo phòng-đơn phải là In-house");
        issue.FixLink.Should().Be(ReservationLink(Order));

        (await RunAsync("NA-26", Module)).Total.Should().Be(1, "chưa đóng ngày lần nào thì xét mọi đơn, không đếm trùng đơn đã vào phạm vi");
    }
}
