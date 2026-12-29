using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// Mã lưu cho dòng Lỗi của lô (decisions #106): lỗi hệ thống là <c>ERR-ROW</c>, từ chối theo ô nhập là <c>ERR-INPUT</c>. Bảng kết quả xem lại chỉ còn mã, nên lưu nhầm thì người dùng thấy «Dữ liệu chưa hợp lệ» dù không nhập sai gì.
/// </summary>
public sealed class FolioBatchRowErrorTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <summary>Gieo khách sạn, dịch vụ tiền phòng theo giờ (không thuế phí) và số phòng của phòng chính.</summary>
    public FolioBatchRowErrorTests()
    {
        _rig.SetHotel();
        _rig.SeedBound(FolioRules.BindingRoomHour);
        var (zone, floor, type) = _rig.Base.SeedBasics(1, "A");
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET RoomId = {_rig.Base.SeedRoom(1, zone, floor, type, "101")} WHERE Id = {_rig.Room}");
    }

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Theory]
    [InlineData("TRUNG", "Quantity", "TRUNG")]
    [InlineData("ERR-INPUT", null, FolioRules.CodeErrInput)]
    [InlineData(null, "Quantity", FolioRules.CodeErrInput)]
    [InlineData("", "Quantity", FolioRules.CodeErrInput)]
    [InlineData(null, null, FolioRules.RowUnexpected)]
    [InlineData("", "", FolioRules.RowUnexpected)]
    public void MaCuaDongBiTuChoi(string? resultCode, string? field, string expected) => FolioRules.RejectedRowCode(resultCode, field).Should().Be(expected);

    [Fact]
    public async Task LoiHeThongMotDong_LuuErrRow_DongKhacVanGhi_GuiLaiVanErrRow_ThuLaiGhiDuoc()
    {
        var broken = Hourly(60);
        var fine = Hourly(120);
        var prices = new FakeHourPriceLookup { Reply = x => x.Minutes == 60 ? throw new InvalidOperationException("mất kết nối CSDL") : new HourPriceResult { Price = 150_000m, PriceBasis = HourPriceResult.HourPriceBasis } };
        var command = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomHour, "er-1", (broken, 150_000m), (fine, 150_000m));

        var first = await _rig.Request(hourPrices: prices).Service.PostRoomCharge(command);

        first.Data.Rows.Select(x => (x.ReservationRoomId, x.Result, x.ResultCode)).Should().Equal([
            (broken, (byte)EBatchItemResult.Error, FolioRules.RowUnexpected), (fine, (byte)EBatchItemResult.Processed, "OK")], first.Message);
        first.Data.Rows[0].Message.Should().NotBeNullOrEmpty().And.NotContain("mất kết nối CSDL", "không lộ chi tiết kỹ thuật ra màn");

        var again = await _rig.Request(hourPrices: prices).Service.PostRoomCharge(command);
        (again.Data.ResultCode, again.Data.Rows[0].ResultCode).Should().Be(("ERR-DUP", FolioRules.RowUnexpected), "bảng xem lại chỉ còn mã");

        prices.Reply = _ => new HourPriceResult { Price = 150_000m, PriceBasis = HourPriceResult.HourPriceBasis };
        var retry = FolioDot3Kit.RoomCharge(FolioRules.BindingRoomHour, "er-1b", (broken, 150_000m), (fine, 150_000m));
        retry.RetryOfRequestId = "er-1";
        (await _rig.Request(hourPrices: prices).Service.PostRoomCharge(retry)).Data.CountProcessed.Should().Be(2);
        _rig.Transactions().Should().Be(2);
    }

    [Fact]
    public async Task TuChoiTheoO_VanLaErrInput()
    {
        var failing = _rig.Request();
        failing.Locks.TimeoutOnSystemDate = true;
        (await failing.Service.PostServiceByRoom(Water("er-2", null))).Data.CountError.Should().Be(1);
        var session = _rig.Request();
        // Dịch vụ bị ngừng ngay giữa lúc kiểm dòng và lúc ghi ⇒ lệnh ghi từ chối theo ô «Dịch vụ», không kèm mã.
        session.Locks.OnBatchesLock = () => session.Db.Database.ExecuteSql($"UPDATE \"Service\" SET Status = 0 WHERE Id = {_rig.WaterService}");

        var r = await session.Service.PostServiceByRoom(Water("er-2b", "er-2"));

        var row = r.Data.Rows.Single();
        (row.Result, row.ResultCode, row.Message).Should().Be(((byte)EBatchItemResult.Error, FolioRules.CodeErrInput, "Dịch vụ không dùng được để ghi giao dịch doanh thu"), r.Message + session.Errors);
        _rig.Transactions().Should().Be(0);
    }

    private int Hourly(int minutes)
    {
        var morning = FolioRig.Today.AddHours(8);
        return _rig.SeedStay(_rig.Reservation, rental: 1, checkIn: morning, actualIn: morning, actualOut: morning.AddMinutes(minutes));
    }

    private PostFolioServiceByRoomCommand Water(string requestId, string? retryOf) => new()
    {
        Preview = false, ExpectedDate = FolioRig.Today, RequestId = requestId, RetryOfRequestId = retryOf, Lines = [new FolioServiceByRoomLine { ReservationRoomId = _rig.Room, ServiceId = _rig.WaterService, Quantity = 1, Page = 1 }],
    };
}
