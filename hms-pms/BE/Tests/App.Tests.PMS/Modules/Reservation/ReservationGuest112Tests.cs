using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// #112 (dev báo 2026-12-05 «Khách mới không lưu»): AddNewGuest gọi CMD-04 KHÔNG đặt <c>Mode</c> ⇒ CMD-04 chạy chế độ Check (chỉ dự kiến, không ghi) ⇒ trả «Created» mà
/// CustomerId trống ⇒ AddNewGuest trả StatusOk mà KHÔNG gán (tái hiện thật trên CSDL dev: đáp ứng Created, GetRoomGuests rỗng, không có sự kiện EV-19).
/// Giả <see cref="FakeCustomerCommands.HonorMode"/> cư xử như CMD-04 thật. Đột biến đã chạy: bỏ <c>Mode = Apply</c> ⇒ <c>ThemKhachMoi_GoiCmd04CheDoApply_VaGanThat</c> đỏ;
/// bỏ nhánh «Created không mã» ⇒ <c>Cmd04CreatedKhongCoMa_BaoLoi_KhongTraThanhCong</c> đỏ.
/// </summary>
public sealed class ReservationGuest112Tests : IDisposable
{
    private readonly ReservationRig _rig = new();

    private (int Room, ReservationRequest Request) Booking()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00112", roomId: _rig.Room101);
        var r = _rig.Request();
        r.Customers.Add(1, 900, "Khách thử 112");
        return (room, r);
    }

    private static AddNewGuestCommand NewGuest(int room, string id) => new()
    {
        ReservationRoomId = room, FullName = "Khách thử 112", Sex = ESex.Male, NationalityId = 1, Phone = "0900000112", ExpectedStatus = EReservationRoomStatus.Booked, RequestId = id,
    };

    [Fact]
    public async Task ThemKhachMoi_GoiCmd04CheDoApply_VaGanThat()
    {
        var (room, r) = Booking();
        r.CustomerCommands.HonorMode = true;   // như CMD-04 thật: Mode khác Apply chỉ dự kiến

        var saved = await r.Service.AddNewGuest(NewGuest(room, "n-112"));

        saved.Status.Should().BeTrue(r.Errors + saved.Message);
        r.CustomerCommands.Created.Single().Mode.Should().Be(ECustomerCommandMode.Apply, "thêm khách mới phải GHI hồ sơ (không phải dự kiến)");
        saved.Data.Outcome.Should().Be("Created");
        saved.Data.CustomerId.Should().Be(900);
        saved.Data.ReservationRoomCustomerId.Should().BeGreaterThan(0, "có dòng khách trong phòng");
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE ReservationRoomId = {room} AND CustomerId = 900").Should().Be(1);
    }

    [Fact]
    public async Task Cmd04CreatedKhongCoMa_BaoLoi_KhongTraThanhCong()
    {
        var (room, r) = Booking();
        r.CustomerCommands.CreatedWithoutId = true;   // tình huống cũ: CMD-04 trả Created không mã hồ sơ

        var result = await r.Service.AddNewGuest(NewGuest(room, "n-112-null"));

        result.Status.Should().BeFalse("«Created» không mã hồ sơ KHÔNG được báo xong");
        result.Message.Should().Be(App.Modules.PMS.Application.ReservationRules.MsgGuestNotCreated);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE ReservationRoomId = {room}").Should().Be(0, "không gán gì");
    }

    /// <summary>
    /// #116 N1 (review lần 6): CMD-04 trả kết quả NGOÀI Created / Existing / Duplicate (ở đây <c>None</c>, kèm mã hồ sơ) ⇒ CÙNG lỗi «chưa tạo được», không trả «xong» rỗng, không gán.
    /// Đột biến đã chạy: bỏ điều kiện «ngoài ba kết quả» ⇒ đỏ (trước #116 trả StatusOk + Outcome «None»).
    /// </summary>
    [Fact]
    public async Task Cmd04KetQuaNone_BaoLoiChuaTao_KhongGan()
    {
        var (room, r) = Booking();
        r.CustomerCommands.NextOutcome = App.Modules.PMS.Application.DTO.ECustomerCommandOutcome.None;

        var result = await r.Service.AddNewGuest(NewGuest(room, "n-116-none"));

        result.Status.Should().BeFalse("kết quả None KHÔNG được báo xong");
        result.Message.Should().Be(App.Modules.PMS.Application.ReservationRules.MsgGuestNotCreated);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomCustomer\" WHERE ReservationRoomId = {room}").Should().Be(0, "không gán gì");
    }

    public void Dispose() => _rig.Dispose();
}
