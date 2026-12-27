using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// «Thêm phòng» (K03, <c>AddRoom</c>) kiểm giá nhập tay NGUYÊN ĐỒNG 0..9.999.999.999.999 như «Tạo đơn» (DC-11, R-06-02-13; cùng hàm <see cref="ReservationPriceGridRules.PriceValid"/>):
/// lẻ đồng hoặc ngoài khoảng ⇒ lỗi ở ô <c>ManualPrice</c> với câu <see cref="ReservationRules.MsgManualPrice"/>, KHÔNG ghi gì — trước đây lẻ đồng lọt qua máy chủ rồi vỡ ràng buộc
/// <c>CK_ReservationRoom_Price</c> / <c>CK_ReservationRoomPrice_Price</c> (Price = FLOOR(Price)) thành «lỗi hệ thống» chung.
/// Lô «Thêm nhiều phòng» (<c>ReservationBatchService</c> → <c>AddRoom(..., canSetManualPrice: false)</c>) KHÔNG mang giá tay (<c>ReservationBatchAddRoomLine</c> không có ô giá) nên luôn qua đường này với <c>UseManualPrice = false</c>.
/// Đột biến đã chạy (2026-12-23, sửa tạm trên cây làm việc rồi khôi phục nguyên văn): trả điều kiện cũ <c>manual &lt; 0 || manual &gt; MaxPrice</c> ở <c>RunAddRoomAsync</c> ⇒ ca 1.500.000,5 · 0,5 · 700.000,01 đỏ (ca −1 và 10^13 vẫn xanh vì điều kiện cũ đã chặn).
/// </summary>
public sealed class ReservationAddRoomManualPriceTests : IDisposable
{
    private const string Today = "2026-11-21";

    private readonly ReservationRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private AddReservationRoomCommand AddRoom(int reservation, decimal? manualPrice, string requestId = "ar-1") => new()
    {
        ReservationId = reservation, ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RoomTypeId = _rig.Type,
        CheckInTime = ReservationRig.Today.AddHours(14), CheckOutTime = ReservationRig.Today.AddDays(2).AddHours(12), IsBreakfast = false, RequestId = requestId,
        UseManualPrice = true, ManualPrice = manualPrice, ManualPriceReason = "Khách quen",
    };

    [Theory]
    [InlineData("1500000.5")]
    [InlineData("0.5")]
    [InlineData("700000.01")]
    [InlineData("-1")]
    [InlineData("10000000000000")]
    public async Task ThemPhong_GiaTayKhongNguyenDongHoacNgoaiKhoang_LoiODoGia_KhongGhiGi(string price)
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        var before = (_rig.ReservationRooms(), _rig.Prices(), _rig.Logs(), _rig.Requests());
        var r = _rig.Request();

        var result = await r.Service.AddRoom(AddRoom(reservation, decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture)), canSetManualPrice: true);

        result.Status.Should().BeFalse(r.Errors);
        result.Field.Should().Be(nameof(AddReservationRoomCommand.ManualPrice), "lỗi phải gắn đúng ô Giá, không phải lỗi hệ thống chung");
        result.Message.Should().Be(ReservationRules.MsgManualPrice);
        (_rig.ReservationRooms(), _rig.Prices(), _rig.Logs(), _rig.Requests()).Should().Be(before, "không thêm phòng của đơn / giá / nhật ký / RequestId");
    }

    [Fact]
    public async Task ThemPhong_GiaTayThieuGia_LoiODoGia()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");

        var result = await _rig.Request().Service.AddRoom(AddRoom(reservation, manualPrice: null), canSetManualPrice: true);

        result.Status.Should().BeFalse();
        result.Field.Should().Be(nameof(AddReservationRoomCommand.ManualPrice));
        result.Message.Should().Be(ReservationRules.MsgManualPrice);
    }

    [Theory]
    [InlineData("1500000")]
    [InlineData("1500000.0")]
    [InlineData("0")]
    public async Task ThemPhong_GiaTayNguyenDong_Ghi(string price)
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        var r = _rig.Request();

        var result = await r.Service.AddRoom(AddRoom(reservation, decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture)), canSetManualPrice: true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        _rig.Base.Count($"SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {result.Data.ReservationRoomId} AND CAST(Price AS REAL) = {decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture).ToString(System.Globalization.CultureInfo.InvariantCulture)} AND IsManual = 1")
            .Should().Be(2, "hai đêm, mỗi đêm một dòng giá tay");
    }

    [Fact]
    public async Task ThemNhieuPhong_Lo_KhongMangGiaTay_AddRoomChayVoiUseManualPriceFalse()
    {
        // Lô Thêm nhiều phòng gọi AddRoom không giá tay (canSetManualPrice: false): dòng lô không có ô giá, nên đường kiểm giá tay ở trên không thể bị né qua lô.
        typeof(ReservationBatchAddRoomLine).GetProperties().Select(x => x.Name).Should().NotContain(x => x.Contains("Price", StringComparison.OrdinalIgnoreCase));
        typeof(AddReservationRoomCommand).GetProperty(nameof(AddReservationRoomCommand.UseManualPrice))!.GetValue(new AddReservationRoomCommand()).Should().Be(false);
    }
}
