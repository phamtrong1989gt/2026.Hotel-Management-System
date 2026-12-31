using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.EInvoiceProvider;
using App.Tests.PMS.Modules.Reservation;
using Microsoft.EntityFrameworkCore;
using PTCore.Modules.Category.Domain;

namespace App.Tests.PMS.Modules.ChannelOrder;

/// <summary>F-16-07: áp đơn tạo / sửa / huỷ vào đặt phòng và từng mã vướng.</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelOrderApplyTests : IDisposable
{
    private readonly ChannelOrderRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private async Task<string> Blocked(string expectedCode)
    {
        var order = _rig.Order();
        (order.Status, order.ReasonCode).Should().Be((EChannelOrderStatus.NeedAction, expectedCode), order.ReasonMessage);
        await Task.CompletedTask;
        return order.ReasonMessage ?? string.Empty;
    }

    [Fact]
    public async Task HaiPhongCungLoai_MotDatPhong_HaiPhongDon_GiaTungDem()
    {
        await _rig.Pull(ChannelOrderRig.Booking(quantity: 2, nights: 3));

        _rig.Order().Status.Should().Be(EChannelOrderStatus.Applied, _rig.Order().ReasonMessage);
        _rig.Rig.Reservations().Should().Be(1);
        _rig.BookedRooms().Should().Be(2);
        _rig.Rig.Prices().Should().Be(6);
        _rig.Count("SELECT COUNT(*) FROM \"ReservationRoom\" WHERE RoomId IS NULL").Should().Be(2, "không xếp phòng cụ thể");
    }

    [Fact]
    public async Task Sua_DoiGiaVaThemPhong_RoiHuy_KhongNhanDoi()
    {
        await _rig.Pull(ChannelOrderRig.Booking());

        await _rig.Pull(ChannelOrderRig.Booking(type: "Modified", quantity: 2, nights: 3, rate: 900_000m));

        var order = _rig.Order();
        order.Status.Should().Be(EChannelOrderStatus.Applied, order.ReasonMessage);
        _rig.Rig.Reservations().Should().Be(1);
        _rig.BookedRooms().Should().Be(2);
        _rig.Count("SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE IsEffective = 1 AND IsNET = 1 AND CAST(Price AS REAL) = 900000").Should().Be(6);
        _rig.Count("SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE IsEffective = 1 AND CAST(Price AS REAL) <> 900000").Should().Be(0);

        // Áp lại đúng phiên bản đó (lượt sau, thử lại): không thêm phòng, không thêm giá.
        var prices = _rig.Rig.Prices();
        _rig.Rig.Base.Execute($"UPDATE \"ChannelOrder\" SET Status = {(int)EChannelOrderStatus.Pending}, NextAttemptAt = NULL WHERE Id = {order.Id}");
        await _rig.Pull();
        _rig.BookedRooms().Should().Be(2);
        _rig.Rig.Prices().Should().Be(prices);

        await _rig.Pull(ChannelOrderRig.Booking(type: "Cancelled", quantity: 2, nights: 3, rate: 900_000m));

        _rig.Order().Status.Should().Be(EChannelOrderStatus.Applied, _rig.Order().ReasonMessage);
        _rig.BookedRooms().Should().Be(0);
        _rig.Count("SELECT COUNT(*) FROM \"ReservationRoom\"").Should().Be(2, "huỷ, không tạo thêm");
    }

    [Fact]
    public async Task Sua_BotPhong_HuyPhongThua()
    {
        await _rig.Pull(ChannelOrderRig.Booking(quantity: 2));
        await _rig.Pull(ChannelOrderRig.Booking(type: "Modified", quantity: 1));

        _rig.Order().Status.Should().Be(EChannelOrderStatus.Applied, _rig.Order().ReasonMessage);
        _rig.BookedRooms().Should().Be(1);
    }

    [Fact]
    public async Task HuyDonKhongCoDatPhong_CoiNhuXong()
    {
        await _rig.Pull(ChannelOrderRig.Booking(type: "Cancelled"));

        var order = _rig.Order();
        (order.Status, order.ReasonMessage).Should().Be((EChannelOrderStatus.Applied, ChannelOrderReasons.MsgNoReservationToCancel));
        _rig.Rig.Reservations().Should().Be(0);
    }

    [Fact]
    public async Task SuaDonDaNhanPhong_DaCheckIn()
    {
        await _rig.Pull(ChannelOrderRig.Booking());
        _rig.Rig.Base.Execute("UPDATE \"ReservationRoom\" SET Status = 3");

        await _rig.Pull(ChannelOrderRig.Booking(type: "Modified", rate: 900_000m));

        await Blocked(ChannelOrderReasons.CheckedIn);
    }

    [Fact]
    public async Task SuaDonDaHuy_DatPhongDaHuy()
    {
        await _rig.Pull(ChannelOrderRig.Booking());
        _rig.Rig.Base.Execute("UPDATE \"ReservationRoom\" SET Status = 5");

        await _rig.Pull(ChannelOrderRig.Booking(type: "Modified", rate: 900_000m));

        await Blocked(ChannelOrderReasons.Cancelled);
    }

    [Fact]
    public async Task HaiDatPhongCungMaKenh_TrungMa()
    {
        await _rig.Pull(ChannelOrderRig.Booking());
        var (second, _) = _rig.Rig.SeedBooking("BK-TAY");
        _rig.Rig.Base.Execute("DROP INDEX IF EXISTS \"UX_Reservation_HotelId_OnlineCode\"");
        _rig.Rig.Base.Execute($"UPDATE \"Reservation\" SET OnlineCode = 'HL-1' WHERE Id = {second}");

        await _rig.Pull(ChannelOrderRig.Booking(type: "Cancelled"));

        await Blocked(ChannelOrderReasons.DuplicateCode);
    }

    [Fact]
    public async Task ChuaChonMacDinh_ThieuCauHinh()
    {
        _rig.Rig.Base.Execute("UPDATE \"ChannelConnection\" SET PartnerId = NULL");

        await _rig.Pull(ChannelOrderRig.Booking());

        await Blocked(ChannelOrderReasons.MissingDefaults);
        _rig.Rig.Reservations().Should().Be(0);
        _rig.Link.Acked.Should().Equal(["HL-1"], "đã đọc hết nội dung đơn");
    }

    [Fact]
    public async Task ThieuGiaMotDem_ThieuGia()
    {
        var booking = ChannelOrderRig.Booking();
        booking.Rooms![0].RoomRate!.RatePerNights!.RemoveAt(1);

        await _rig.Pull(booking);

        (await Blocked(ChannelOrderReasons.MissingPrice)).Should().Contain(ReservationRig.Today.AddDays(2).ToString("dd/MM/yyyy"));
    }

    [Fact]
    public async Task NgoaiTe_ChuaCoTyGia_NhapRoiThuLai_QuyDoiTron()
    {
        await _rig.Pull(ChannelOrderRig.Booking(currency: "USD", rate: 40.5m));
        await Blocked(ChannelOrderReasons.MissingExchange);

        _rig.Nationalities.Add(new Nationality { Id = 1, Currency = "USD", Exchange = 25_001m, IsUseCurrency = true });
        var retry = await _rig.Side().Service.Retry(new() { Id = _rig.Order().Id });

        retry.Data!.Status.Should().Be(EChannelOrderStatus.Applied, retry.Data.ReasonMessage);
        _rig.Count("SELECT COUNT(*) FROM \"ReservationRoomPrice\" WHERE CAST(Price AS REAL) = 1012541").Should().Be(2, "40,5 × 25.001 = 1.012.540,5 làm tròn đồng");
    }

    [Fact]
    public async Task HetPhong_BaoThieu_ApDuHetPhong_ChiKhiBamVaCoLyDo()
    {
        await _rig.Pull(ChannelOrderRig.Booking(quantity: 3));

        (await Blocked(ChannelOrderReasons.NoRooms)).Should().Contain("thiếu 1 phòng").And.Contain(ReservationRig.Today.AddDays(1).ToString("dd/MM/yyyy"));
        _rig.Rig.Reservations().Should().Be(0);
        var id = _rig.Order().Id;

        (await _rig.Side().Service.ApplyOverbook(new() { Id = id, Reason = " " })).Status.Should().BeFalse("lý do bắt buộc");
        (await _rig.Side().Service.ApplyOverbook(new() { Id = id, Reason = new string('x', 201) })).Status.Should().BeFalse();
        var done = await _rig.Side().Service.ApplyOverbook(new() { Id = id, Reason = "Quản lý đồng ý" });

        done.Data!.Status.Should().Be(EChannelOrderStatus.Applied, done.Data.ReasonMessage);
        _rig.BookedRooms().Should().Be(3);
        _rig.Count("SELECT COUNT(*) FROM \"ChannelOrderEvent\" WHERE Action = 'OVERBOOK' AND Note = 'Quản lý đồng ý'").Should().Be(1);
    }

    [Fact]
    public async Task LoiHeThong_ThuLaiTheoNhip_Qua5LanThiLoi()
    {
        await _rig.Pull(ChannelOrderRig.Booking(type: "Cancelled", code: "HL-9"));
        _rig.Rig.Base.Execute("DELETE FROM \"TimeSystem\" WHERE HotelId = 1");
        _rig.Rig.SeedBooking("BK-9");
        _rig.Rig.Base.Execute("UPDATE \"Reservation\" SET OnlineCode = 'HL-9'");
        _rig.Rig.Base.Execute($"UPDATE \"ChannelOrder\" SET Status = {(int)EChannelOrderStatus.Pending}, NextAttemptAt = NULL, NotificationType = {(int)EChannelNotificationType.Cancelled}");

        for (var attempt = 1; attempt <= 6; attempt++)
        {
            await _rig.Side().Applier.ApplyDueAsync(null);
            var order = _rig.Order("HL-9");
            order.Attempts.Should().Be(attempt);
            if (attempt <= ChannelOrderRules.MaxAttempts)
            {
                order.Status.Should().Be(EChannelOrderStatus.Pending);
                order.NextAttemptAt.Should().NotBeNull();
                await _rig.Side().Applier.ApplyDueAsync(null);
                _rig.Order("HL-9").Attempts.Should().Be(attempt, "chưa tới giờ thử lại");
                _rig.Rig.Base.Execute("UPDATE \"ChannelOrder\" SET NextAttemptAt = NULL");
            }
            else
            {
                (order.Status, order.ReasonCode).Should().Be((EChannelOrderStatus.Failed, ChannelOrderReasons.SystemError));
            }
        }
    }

    [Fact]
    public async Task BanMoiHon_ThayDonDangVuong_NewSauHuyThiHoiNguoi()
    {
        await _rig.Pull(ChannelOrderRig.Booking(quantity: 3));
        var stuck = _rig.Order();

        await _rig.Pull(ChannelOrderRig.Booking(type: "Cancelled", quantity: 3));

        _rig.Orders(EChannelOrderStatus.Superseded).Should().Be(1);
        _rig.Order().Status.Should().Be(EChannelOrderStatus.Applied);
        (await _rig.Side().Service.Retry(new() { Id = stuck.Id })).Message.Should().Be(ChannelOrderReasons.MsgHandled);

        await _rig.Pull(ChannelOrderRig.Booking(quantity: 1));

        _rig.Order().ReasonCode.Should().Be(ChannelOrderReasons.Cancelled, "New đứng cuối khi đơn đang huỷ = trang bán mở lại ⇒ người xem");
        _rig.Rig.Reservations().Should().Be(0);
    }
}
