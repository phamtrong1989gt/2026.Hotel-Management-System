using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using FluentAssertions;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HỒI QUY lỗi 2 (dev chốt 2026-12-11): thêm «Trả cho phòng», GIỮ luật #147 / #148 (tiền tính theo phòng ĐÍNH). Tiền ghi ở sổ quỹ chung phải đính được phòng, không đổi bill.
/// </summary>
public sealed class FolioPayForRoomTests : IDisposable
{
    private readonly FolioRig _rig = new();

    public void Dispose() => _rig.Dispose();

    /// <summary>Tiền dịch vụ ghi ở sổ quỹ chung, đính phòng <paramref name="room"/> (đơn tự chuyển về bill chính).</summary>
    private int MainCharge(int room, decimal total) => _rig.SeedTransaction(_rig.Reservation, null, _rig.WaterService, total, useRoom: room);

    private async Task<IReadOnlyList<string>> GateCodes(FolioRequest request, int room)
        => (await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, room, FolioRig.Today.AddDays(2), false, null))).Select(x => x.Code).ToList();

    private PostFolioPaymentCommand MainPayment(decimal amount, string requestId, string? payFor, int? room = null, byte kind = 0, int? service = null)
    {
        var command = _rig.Payment(service ?? _rig.CardService, amount, kind, requestId, folioRoom: null);
        command.PayFor = payFor;
        command.PayForRoomId = room;
        return command;
    }

    [Fact]
    public async Task ThuOBillChinh_ChonPhong_TienTinhChoPhong_KhongDoiBill()
    {
        MainCharge(_rig.Room, 500_000m);
        var request = _rig.Request();

        var paid = await request.Service.PostPayment(MainPayment(500_000m, "p-1", "ROOM", _rig.Room));

        paid.Status.Should().BeTrue(paid.Message + request.Errors);
        var row = (await request.RowsAsync()).Single(x => x.Nature == 1);
        row.UseReservationRoomId.Should().Be(_rig.Room);
        row.FolioReservationRoomId.Should().BeNull("vẫn ở bill chính");
        (await GateCodes(request, _rig.Room)).Should().NotContain("LECH_THANH_TOAN_PHONG");
    }

    [Fact]
    public async Task CacPhongConThieu_MoiPhongMotDongDungSoThieu_PhanDuKhongGanPhong()
    {
        var second = _rig.SeedRoom(_rig.Reservation);
        MainCharge(_rig.Room, 300_000m);
        MainCharge(second, 200_000m);
        var request = _rig.Request();

        var paid = await request.Service.PostPayment(MainPayment(600_000m, "p-1", "DUE_ROOMS"));

        paid.Status.Should().BeTrue(paid.Message + request.Errors);
        paid.Data.TransactionIds.Should().HaveCount(3);
        (await request.RowsAsync()).Where(x => x.Nature == 1).Select(x => (x.UseReservationRoomId, x.FolioReservationRoomId, x.Total))
            .Should().BeEquivalentTo(new[] { ((int?)_rig.Room, (int?)null, -300_000m), ((int?)second, (int?)null, -200_000m), ((int?)null, (int?)null, -100_000m) });
        (await GateCodes(request, _rig.Room)).Should().NotContain("LECH_THANH_TOAN_PHONG");
        (await GateCodes(request, second)).Should().NotContain("LECH_THANH_TOAN_PHONG");
    }

    [Fact]
    public async Task HoanTien_KhongChonDuocCacPhongConThieu_PhongLaKhongPhaiCuaDonBiTuChoi()
    {
        var request = _rig.Request(FolioRig.Owner);
        var refund = _rig.SeedPaymentService("HT", 2);
        var (_, foreignRoom) = _rig.SeedOtherBooking(1, "BK-9");

        var due = await request.Service.PostPayment(MainPayment(1_000m, "r-1", "DUE_ROOMS", kind: 2, service: refund));
        var foreign = await request.Service.PostPayment(MainPayment(1_000m, "r-2", "ROOM", foreignRoom));

        due.Status.Should().BeFalse();
        due.Field.Should().Be(nameof(PostFolioPaymentCommand.PayFor));
        foreign.Status.Should().BeFalse();
        foreign.Field.Should().Be(nameof(PostFolioPaymentCommand.PayForRoomId));
        _rig.Transactions().Should().Be(0);
    }

    [Fact]
    public async Task CocLucTaoDon_MotPhongThiDinhPhongDo_NhieuPhongThiKhongDinh()
    {
        var request = _rig.Request();

        var single = await request.Service.PostDepositInTransactionAsync(new FolioDepositRequest(_rig.Reservation, DepositService(), 100_000m, null, FolioRig.Today));
        _rig.SeedRoom(_rig.Reservation);
        var group = await _rig.Request().Service.PostDepositInTransactionAsync(new FolioDepositRequest(_rig.Reservation, _depositService, 200_000m, null, FolioRig.Today));

        single.TransactionId.Should().NotBeNull(single.Message + request.Errors);
        var rows = await request.RowsAsync();
        rows.Single(x => x.Id == single.TransactionId).UseReservationRoomId.Should().Be(_rig.Room);
        rows.Single(x => x.Id == group.TransactionId).UseReservationRoomId.Should().BeNull();
    }

    private int _depositService;

    private int DepositService() => _depositService = _rig.SeedPaymentService("DC", 1);

    [Fact]
    public async Task CocGanPhongOBillChinh_KhongChanHoanTacCheckIn()
    {
        var request = _rig.Request();
        await request.Service.PostPayment(MainPayment(100_000m, "d-1", "ROOM", _rig.Room));

        var facts = await request.BalanceView.GetRoomFactsAsync(_rig.Room);

        facts!.EffectiveCount.Should().Be(0, "tiền giữ ở sổ quỹ chung chỉ đính phòng để cân tiền, không phải giao dịch của phòng (R-06-14)");
    }

    [Fact]
    public async Task KhoanDaThuKhongDinhPhong_ChiaGanPhong_CacBillGiuNguyen_QuaCong()
    {
        MainCharge(_rig.Room, 500_000m);
        var request = _rig.Request(FolioRig.Owner);
        var paid = await request.Service.PostPayment(MainPayment(700_000m, "p-1", null));
        paid.Status.Should().BeTrue(paid.Message + request.Errors);
        (await GateCodes(request, _rig.Room)).Should().Contain("LECH_THANH_TOAN_PHONG");

        var split = await request.Service.SplitPayment(new SplitFolioPaymentCommand
        {
            ReservationId = _rig.Reservation, TransactionId = paid.Data.TransactionIds.Single(), ExpectedDate = FolioRig.Today, RequestId = "s-1",
            Parts = [new SplitFolioPart { FolioKey = 0, Page = 1, Amount = 500_000m, UseRoomKey = _rig.Room }],
        });

        split.Status.Should().BeTrue(split.Message + request.Errors);
        var rows = (await request.RowsAsync()).Where(x => x.Page != FolioRules.CancelledPage).ToList();
        rows.Where(x => x.Nature == 1).Select(x => (x.UseReservationRoomId, x.FolioReservationRoomId, x.Page, x.Total))
            .Should().BeEquivalentTo(new[] { ((int?)_rig.Room, (int?)null, 1, -500_000m), ((int?)null, (int?)null, 1, -200_000m) });
        rows.Sum(x => x.Total).Should().Be(-200_000m, "số dư bill chính không đổi");
        (await GateCodes(request, _rig.Room)).Should().NotContain("LECH_THANH_TOAN_PHONG");
    }

    [Fact]
    public async Task ChiaTaiBillDangGiuPhieu_KhongChonPhong_BiTuChoi()
    {
        var request = _rig.Request(FolioRig.Owner);
        var paid = await request.Service.PostPayment(MainPayment(700_000m, "p-1", null));

        var split = await request.Service.SplitPayment(new SplitFolioPaymentCommand
        {
            ReservationId = _rig.Reservation, TransactionId = paid.Data.TransactionIds.Single(), ExpectedDate = FolioRig.Today, RequestId = "s-1",
            Parts = [new SplitFolioPart { FolioKey = 0, Page = 1, Amount = 500_000m }],
        });

        split.Status.Should().BeFalse("phần ở ngay bill đang giữ phiếu phải gắn phòng");
        _rig.Transactions().Should().Be(1);
    }

    [Fact]
    public async Task ThuTatCaBillConDu_BillChinhDinhTheoPhongConThieu()
    {
        var second = _rig.SeedRoom(_rig.Reservation);
        MainCharge(_rig.Room, 300_000m);
        MainCharge(second, 200_000m);
        var request = _rig.Request();

        var paid = await request.Service.PostPaymentAllBills(_rig.PayAll("pa-1", _rig.CardService, null, (null, 1, 500_000m)));

        paid.Status.Should().BeTrue(paid.Message + request.Errors);
        (await request.RowsAsync()).Where(x => x.Nature == 1).Select(x => (x.UseReservationRoomId, x.Total))
            .Should().BeEquivalentTo(new[] { ((int?)_rig.Room, -300_000m), ((int?)second, -200_000m) });
        (await GateCodes(request, _rig.Room)).Should().NotContain("LECH_THANH_TOAN_PHONG");
        (await GateCodes(request, second)).Should().NotContain("LECH_THANH_TOAN_PHONG");
    }

    [Fact]
    public async Task ThanhToanThayKhach_ChonPhong_DuocTinhChoPhong()
    {
        MainCharge(_rig.Room, 500_000m);
        var request = _rig.Request(FolioRig.Owner);
        var command = _rig.OnBehalf(_rig.CardService, 500_000m, "o-1", folioRoom: null);
        command.PayFor = "ROOM";
        command.PayForRoomId = _rig.Room;

        var paid = await request.Service.PostPaymentOnBehalf(command);

        paid.Status.Should().BeTrue(paid.Message + request.Errors);
        (await request.RowsAsync()).Single(x => x.Nature == 1).UseReservationRoomId.Should().Be(_rig.Room);
    }

    [Fact]
    public async Task CauChanLechTienPhong_GoiYCachGo()
    {
        MainCharge(_rig.Room, 500_000m);
        var request = _rig.Request();

        var issue = (await request.Gate.CheckCheckoutAsync(new FolioCheckoutGateRequest(_rig.Reservation, _rig.Room, FolioRig.Today.AddDays(2), false, null)))
            .Single(x => x.Code == "LECH_THANH_TOAN_PHONG");

        issue.Message.Should().Contain("Trả cho phòng").And.Contain("Chia cho các phòng");
    }
}
