using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.EInvoiceProvider;
using App.Tests.PMS.Modules.Reservation;

namespace App.Tests.PMS.Modules.ChannelOrder;

/// <summary>Màn Đơn từ kênh: danh sách, chi tiết, Đã xử lý tay, Bỏ qua, cách ly khách sạn; chỗ giữ của đơn chưa vào đặt phòng.</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class ChannelOrderScreenTests : IDisposable
{
    private readonly ChannelOrderRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private async Task<int> Stuck(string code = "HL-1")
    {
        await _rig.Pull(ChannelOrderRig.Booking(code, quantity: 3));
        var order = _rig.Order(code);
        order.Status.Should().Be(EChannelOrderStatus.NeedAction, order.ReasonMessage);
        return order.Id;
    }

    [Fact]
    public async Task DanhSach_DonVuongTruoc_LyDoNgan_ChipKhop()
    {
        await _rig.Pull(ChannelOrderRig.Booking("HL-VUONG", quantity: 3));
        await _rig.Pull(ChannelOrderRig.Booking("HL-XONG"));

        var page = await _rig.Side().Service.SearchPagedAsync(new ChannelOrderSearchPagedCommand { PageSize = 10 });

        page.Status.Should().BeTrue(page.Message);
        page.Data!.Select(x => x.Code).Should().Equal("HL-VUONG", "HL-XONG");
        page.Data![0].ReasonShort.Should().Be($"Hết phòng đêm {ReservationRig.Today.AddDays(1):dd/MM}, thiếu 1");
        page.Data![0].CanOverbook.Should().BeTrue();
        page.Data![1].ReservationCode.Should().NotBeNullOrEmpty();

        var byReservation = await _rig.Side().Service.SearchPagedAsync(new ChannelOrderSearchPagedCommand { ReservationCode = page.Data![1].ReservationCode });
        byReservation.Data!.Single().Code.Should().Be("HL-XONG");
        var byStatus = await _rig.Side().Service.SearchPagedAsync(new ChannelOrderSearchPagedCommand { Status = [EChannelOrderStatus.NeedAction] });
        byStatus.Data!.Single().Code.Should().Be("HL-VUONG");

        var chips = await _rig.Side().Service.Count(new ChannelOrderCountCommand());
        chips.Data!.Sum(x => x.Status is null ? 0 : x.Count).Should().Be(2);
        (await _rig.Side().Service.GetStatus()).Data!.Sources.Should().Equal("Agoda");
    }

    [Fact]
    public async Task ChiTiet_CoGiaTungDem_NhatKy_TenDocDuoc()
    {
        var id = await Stuck();

        var detail = await _rig.Side().Service.GetById(id);

        detail.Status.Should().BeTrue(detail.Message);
        detail.Data!.Phone.Should().Be("0903111222");
        detail.Data.Rooms.Single().RoomTypeName.Should().NotBeNullOrEmpty();
        detail.Data.Nights.Should().HaveCount(2);
        detail.Data.Events.Select(x => x.ActionName).Should().Equal("Nhận đơn", "Cần xử lý", "Đã báo kênh nhận đơn");
    }

    [Fact]
    public async Task DaXuLyTay_BatMaDatPhong_GhiMaKenh_VaTuChoiMaDaCoKenhKhac()
    {
        var id = await Stuck();
        var (manual, _) = _rig.Rig.SeedBooking("BK-TAY");
        _rig.Rig.Base.Execute($"UPDATE \"Reservation\" SET PaymentId = {_rig.Rig.Payment}, OrdererPhone = '0903000000' WHERE Id = {manual}");
        var (other, _) = _rig.Rig.SeedBooking("BK-KENH");
        _rig.Rig.Base.Execute($"UPDATE \"Reservation\" SET OnlineCode = 'HL-KHAC' WHERE Id = {other}");

        (await _rig.Side().Service.MarkHandled(new() { Id = id, Reason = "đã đặt tay" })).Field.Should().Be("BookingCode");
        (await _rig.Side().Service.MarkHandled(new() { Id = id, BookingCode = "BK-TAY" })).Field.Should().Be("Reason");
        var wrong = await _rig.Side().Service.MarkHandled(new() { Id = id, Reason = "đã đặt tay", BookingCode = "BK-KENH" });
        wrong.Status.Should().BeFalse();
        _rig.Order().Status.Should().Be(EChannelOrderStatus.NeedAction, "từ chối thì đơn về như cũ");

        var ok = await _rig.Side().Service.MarkHandled(new() { Id = id, Reason = "đã đặt tay", BookingCode = "BK-TAY" });

        ok.Status.Should().BeTrue(ok.Message);
        _rig.Order().Status.Should().Be(EChannelOrderStatus.Handled);
        _rig.Count("SELECT COUNT(*) FROM \"Reservation\" WHERE BookingReference = 'BK-TAY' AND OnlineCode = 'HL-1'").Should().Be(1);
        (await _rig.Side().Service.Ignore(new() { Id = id, Reason = "x" })).Message.Should().Be(ChannelOrderReasons.MsgHandled, "người bấm sau");
    }

    [Fact]
    public async Task BoQua_CanLyDo_KhongTaoDatPhong()
    {
        var id = await Stuck();

        (await _rig.Side().Service.Ignore(new() { Id = id })).Status.Should().BeFalse();
        (await _rig.Side().Service.Ignore(new() { Id = id, Reason = "đơn thử" })).Status.Should().BeTrue();

        _rig.Order().Status.Should().Be(EChannelOrderStatus.Ignored);
        _rig.Rig.Reservations().Should().Be(0);
        (await _rig.Side().Service.Retry(new() { Id = id })).Message.Should().Be(ChannelOrderReasons.MsgHandled);
    }

    [Fact]
    public async Task HaiNguoiCungNhan_ChiMotNguoiDuoc()
    {
        var id = await Stuck();
        var from = new[] { EChannelOrderStatus.NeedAction, EChannelOrderStatus.Failed };

        (await _rig.Side().Applier.ClaimAsync(id, from, 1, false)).Should().BeTrue();
        (await _rig.Side().Applier.ClaimAsync(id, from, 2, false)).Should().BeFalse();
        (await _rig.Side().Service.Ignore(new() { Id = id, Reason = "x" })).Message.Should().Be(ChannelOrderReasons.MsgHandled);
    }

    [Fact]
    public async Task KhachSanKhac_KhongThay_KhongLamDuoc()
    {
        var id = await Stuck();
        var other = _rig.Side(ReservationRig.Dept2).Service;

        (await other.SearchPagedAsync(new ChannelOrderSearchPagedCommand())).Data.Should().BeEmpty();
        (await other.GetById(id)).Message.Should().Be(ChannelOrderService.MsgNotFound);
        (await other.Ignore(new() { Id = id, Reason = "x" })).Status.Should().BeFalse();
        (await other.ApplyOverbook(new() { Id = id, Reason = "x" })).Status.Should().BeFalse();
        (await other.PullNow()).Status.Should().BeFalse();
        _rig.Order().Status.Should().Be(EChannelOrderStatus.NeedAction);
    }

    [Fact]
    public async Task GiuCho_DonChuaVaoDatPhong_TheoLoaiVaDem()
    {
        await Stuck();
        await _rig.Pull(ChannelOrderRig.Booking("HL-XONG", arrivalOffset: 10));

        var holds = await _rig.Side().Holds.GetAsync(ReservationRig.Today, ReservationRig.Today.AddDays(30));

        holds.Select(x => (x.ChannelOrderCode, x.RoomTypeId, x.Night, x.Rooms)).Should().Equal(
            ("HL-1", _rig.Rig.Type, ReservationRig.Today.AddDays(1), 3),
            ("HL-1", _rig.Rig.Type, ReservationRig.Today.AddDays(2), 3));
    }
}
