using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Tests.PMS.Modules.Folio;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>
/// IDOR khách sạn khác ở đường TIỀN (review #41 major 3; A-10, A-84, R-13-02-1, R-13-03-1): gắn giao dịch của khách sạn 2, ghi đền bù với phòng-đơn / Folio của khách sạn 2 ⇒ bị chặn, không ghi; hai điểm nối của Folio
/// (VW-05, CMD-02 trong tiến trình) tự lọc khách sạn. Kèm deadlock 1205 ⇒ ERR-BUSY không lưu (Q1 điều phối chốt).
/// </summary>
public sealed class ComplaintIdorTests : IDisposable
{
    private readonly ComplaintRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task GanGiaoDichKhachSanKhac_KhongDuDieuKien_KhongGhi()
    {
        var (id, stamp) = await _rig.CreateAsync("i0");
        var foreignCompensation = _rig.Folio.SeedTransaction(_rig.OtherReservation, _rig.OtherRoom, _rig.CompensationService, -5_000m, hotelId: 2, bindingCode: "COMPENSATION");
        var foreignRefund = _rig.Folio.SeedTransaction(_rig.OtherReservation, _rig.OtherRoom, _rig.Folio.CashService, 5_000m, hotelId: 2, nature: 1, paymentKind: 2, postMode: 1);

        var compensation = await _rig.Request().Service.LinkCompensation(Link(id, stamp, foreignCompensation, "i1"));
        var refund = await _rig.Request().Service.LinkRefund(Link(id, stamp, foreignRefund, "i2"));

        compensation.Data.ResultCode.Should().Be("TRANSACTION_NOT_ELIGIBLE");
        refund.Data.ResultCode.Should().Be("TRANSACTION_NOT_ELIGIBLE");
        var state = await _rig.StateAsync(id);
        state.Transaction.Should().BeNull();
        state.Refund.Should().BeNull();
    }

    [Fact]
    public async Task GhiDenBu_PhongDonHoacFolioKhachSanKhac_LoiTheoO_KhongGoiFolio_KhongGhi()
    {
        var (id, stamp) = await _rig.CreateAsync("j0");
        var request = _rig.Request();

        var foreignUse = _rig.Compensate(id, EComplaintStatus.Open, stamp, 10_000m, "j1");
        foreignUse.UseReservationRoomId = _rig.OtherRoom;
        var use = await request.Service.Compensate(foreignUse);

        var foreignFolio = _rig.Compensate(id, EComplaintStatus.Open, stamp, 10_000m, "j2", folioRoom: _rig.OtherRoom);
        var folio = await request.Service.Compensate(foreignFolio);

        use.Field.Should().Be("UseReservationRoomId");
        use.Data.ResultCode.Should().Be("RESERVATION_ROOM_MISMATCH");
        folio.Field.Should().Be("FolioReservationRoomId");
        folio.Data.ResultCode.Should().Be("RESERVATION_ROOM_MISMATCH");
        request.Journal.Should().NotContain(x => x.StartsWith("reservation:"), "chặn TRƯỚC khi gọi Folio (không lấy khoá đơn)");
        _rig.CompensationRows().Should().Be(0);
        _rig.Base.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId IN ('j1','j2')").Should().Be(0);
    }

    [Fact]
    public async Task VW05_ChiTraGiaoDichCuaKhachSanDangMo()
    {
        var mine = _rig.Folio.SeedTransaction(_rig.Reservation, _rig.ReservationRoom, _rig.CompensationService, -1_000m, bindingCode: "COMPENSATION");
        var foreign = _rig.Folio.SeedTransaction(_rig.OtherReservation, _rig.OtherRoom, _rig.CompensationService, -1_000m, hotelId: 2, bindingCode: "COMPENSATION");
        var folio = _rig.Folio.Request();
        var view = new FolioTransactionView(new App.Modules.PMS.Persistence.TransactionRepository(folio.Db, new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()), folio.Hotel));

        (await view.GetByIdsAsync([mine, foreign])).Select(x => x.Id).Should().Equal(mine);
        (await view.ListLinkCandidatesAsync(_rig.OtherReservation, EFolioLinkKind.Compensation)).Should().BeEmpty();
    }

    [Fact]
    public async Task PosterFolio_PhongDonKhachSanKhac_Nem403_KhongGhi()
    {
        var folio = _rig.Folio.Request();
        var act = () => folio.Service.PostCompensationInTransactionAsync(new FolioCompensationRequest(_rig.Reservation, _rig.OtherRoom, _rig.ReservationRoom, 1, 1_000m, "Thử", FolioRig.Today));

        await act.Should().ThrowAsync<HotelAccessDeniedException>("tham chiếu phòng của đơn khách sạn khác ⇒ 403 (A-84 mục 2)");
        _rig.CompensationRows().Should().Be(0);
    }

    [Fact]
    public async Task Deadlock1205_ErrBusy_KhongLuuRequestId_KhongGhi_BamLaiChayDuoc()
    {
        var (id, stamp) = await _rig.CreateAsync("k0");
        var request = _rig.Request();
        request.Lock.BeforeLock = () => throw new FakeDeadlockException();

        var busy = await request.Service.Start(new ComplaintStateCommand { Id = id, ExpectedStatus = EComplaintStatus.Open, ExpectedUpdatedDate = stamp, RequestId = "k1" });

        busy.Status.Should().BeFalse();
        busy.Data.ResultCode.Should().Be("ERR-BUSY");
        _rig.Base.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId = 'k1'").Should().Be(0, "ERR-BUSY không lưu theo RequestId");

        var compensate = _rig.Request();
        compensate.Lock.BeforeLock = () => throw new FakeDeadlockException();
        var money = await compensate.Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, 10_000m, "k2"));
        money.Data.ResultCode.Should().Be("ERR-BUSY");
        _rig.CompensationRows().Should().Be(0, "deadlock sau khi Folio ghi ⇒ hoàn lại cả dòng sổ cái");

        var retry = await _rig.Request().Service.Compensate(_rig.Compensate(id, EComplaintStatus.Open, stamp, 10_000m, "k2"));
        retry.Status.Should().BeTrue("không lưu nên bấm lại cùng mã vẫn chạy — " + retry.Message);
    }

    private static LinkComplaintTransactionCommand Link(int id, DateTime stamp, int tx, string requestId) => new()
    {
        Id = id, ExpectedStatus = EComplaintStatus.Open, ExpectedUpdatedDate = stamp, TransactionId = tx, RequestId = requestId,
    };
}
