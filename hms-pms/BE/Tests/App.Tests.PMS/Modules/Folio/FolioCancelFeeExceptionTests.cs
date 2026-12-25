using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using FluentAssertions;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// Ngoại lệ có tên của Folio đóng sổ (R-08-04-8, R-08-01-18 b): phí huỷ (<c>CANCEL_FEE</c>) của phòng-đơn Cancel / NoShow trong ngày huỷ được để hoàn tác — dù phí nằm ở Folio của phòng hay ở sổ quỹ chung.
/// </summary>
public sealed class FolioCancelFeeExceptionTests : IDisposable
{
    private const decimal Fee = 300_000m;

    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>Phí ở Folio phòng lẫn sổ quỹ chung: huỷ được, dòng phí mang cờ; dòng khác trên cùng Folio đóng sổ vẫn bị chặn và không mang cờ.</summary>
    [Theory]
    [InlineData(false, EReservationRoomStatus.Cancel)]
    [InlineData(false, EReservationRoomStatus.NoShow)]
    [InlineData(true, EReservationRoomStatus.Cancel)]
    [InlineData(true, EReservationRoomStatus.NoShow)]
    public async Task PhongDaHuyTrongNgay_PhiHuyVanHuyDuoc_DongKhacVanBiChan(bool sharedFund, EReservationRoomStatus status)
    {
        var request = _rig.Request(FolioRig.Owner);
        int? folio = sharedFund ? null : _rig.Room;
        var (fee, water) = await ChargedThenClosedAsync(request, folio, status);

        var rows = await RowsAsync(request, folio);
        rows.Where(x => x.CanCancelWhenClosed).Select(x => x.Id).Should().Equal(fee);

        await _rig.AssertRejectedAsync(request, await request.Service.CancelTransaction(_rig.Cancel("w-1", "Ghi nhầm", water)), "FOLIO_CLOSED", 3);
        var response = await request.Service.CancelTransaction(_rig.Cancel("x-1", "Hoàn tác huỷ phòng", fee));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Transactions().Should().Be(4, "thêm đúng một dòng đảo của phí huỷ");
        (await request.BalanceView.GetRoomFactsAsync(_rig.Room, null, false, default))!.CancelFeeTotal.Should().BeNull("cổng hoàn tác CON_PHI_HUY hết vướng");
    }

    /// <summary>Phí của phòng A nằm ở Folio phòng B đã trả: huỷ sẽ làm Folio B lệch mà không thu chi được nữa ⇒ vẫn chặn (xét phòng của Folio).</summary>
    [Fact]
    public async Task PhiHuyNamOFolioPhongKhacDaTra_VanBiChan()
    {
        var request = _rig.Request(FolioRig.Owner);
        _rig.SeedBound("CANCEL_FEE");
        _rig.SetStatus(_rig.Room, (int)EReservationRoomStatus.Booked);
        var other = _rig.SeedRoom(_rig.Reservation, (int)EReservationRoomStatus.Booked);
        var posted = await request.Service.PostCancelFeeAsync(new FolioCancelFeeRequest(_rig.Reservation, _rig.Room, Fee, other, 1, FolioRig.Today, "fee"));
        posted.Status.Should().BeTrue(posted.Message + request.Errors);
        _rig.SeedTransaction(_rig.Reservation, other, _rig.CardService, -Fee, nature: 1, paymentKind: 0);
        _rig.SetStatus(other, (int)EReservationRoomStatus.Checkout);
        CloseRoom(EReservationRoomStatus.Cancel, "2026-11-21");
        var fee = posted.Data.TransactionIds.Single();

        (await RowsAsync(request, other)).Should().OnlyContain(x => !x.CanCancelWhenClosed);
        await _rig.AssertRejectedAsync(request, await request.Service.CancelTransaction(_rig.Cancel("x-1", "Hoàn tác", fee)), "FOLIO_CLOSED", 2);
    }

    /// <summary>Dòng phí bổ sung sau đóng ngày (PostMode 1) ở sổ quỹ chung không huỷ được (R-08-04-8).</summary>
    [Fact]
    public async Task PhiHuyBoSungSauDongNgay_VanBiChan()
    {
        _rig.SeedBound("CANCEL_FEE");
        var fee = _rig.SeedTransaction(_rig.Reservation, null, _rig.WaterService, Fee, useRoom: _rig.Room, bindingCode: "CANCEL_FEE", postMode: 1);
        _rig.SeedTransaction(_rig.Reservation, null, _rig.CardService, -Fee, nature: 1, paymentKind: 0);
        CloseRoom(EReservationRoomStatus.Cancel, "2026-11-21");
        var request = _rig.Request(FolioRig.Owner);

        (await RowsAsync(request, null)).Should().OnlyContain(x => !x.CanCancelWhenClosed);
        await _rig.AssertRejectedAsync(request, await request.Service.CancelTransaction(_rig.Cancel("x-1", "Hoàn tác", fee)), "FOLIO_CLOSED", 2);
    }

    /// <summary>Phòng huỷ từ ngày trước, hoặc phòng không ở trạng thái Cancel / NoShow (đã trả phòng): không có ngoại lệ.</summary>
    [Theory]
    [InlineData(false, EReservationRoomStatus.Cancel, "2026-11-20")]
    [InlineData(true, EReservationRoomStatus.NoShow, "2026-11-20")]
    [InlineData(false, EReservationRoomStatus.Checkout, "2026-11-21")]
    [InlineData(true, EReservationRoomStatus.Checkout, "2026-11-21")]
    public async Task KhongDungNgoaiLe_PhiHuyCungBiChan(bool sharedFund, EReservationRoomStatus status, string statusDate)
    {
        var request = _rig.Request(FolioRig.Owner);
        int? folio = sharedFund ? null : _rig.Room;
        var (fee, _) = await ChargedThenClosedAsync(request, folio, status, statusDate);

        (await RowsAsync(request, folio)).Should().OnlyContain(x => !x.CanCancelWhenClosed);
        await _rig.AssertRejectedAsync(request, await request.Service.CancelTransaction(_rig.Cancel("x-1", "Hoàn tác", fee)), "FOLIO_CLOSED", 3);
    }

    /// <summary>Ghi phí huỷ bằng lệnh thật (phòng còn Booked) kèm một dịch vụ, thu đủ cả hai, rồi đưa phòng về nhóm Cuối ⇒ Folio / sổ quỹ chung đóng sổ.</summary>
    private async Task<(int Fee, int Water)> ChargedThenClosedAsync(FolioRequest request, int? folio, EReservationRoomStatus status, string statusDate = "2026-11-21")
    {
        _rig.SeedBound("CANCEL_FEE");
        _rig.SetStatus(_rig.Room, (int)EReservationRoomStatus.Booked);
        var posted = await request.Service.PostCancelFeeAsync(new FolioCancelFeeRequest(_rig.Reservation, _rig.Room, Fee, folio, 1, FolioRig.Today, "fee"));
        posted.Status.Should().BeTrue(posted.Message + request.Errors);
        var water = _rig.SeedTransaction(_rig.Reservation, folio, _rig.WaterService, 20_000m);
        _rig.SeedTransaction(_rig.Reservation, folio, _rig.CardService, -(Fee + 20_000m), nature: 1, paymentKind: 0);
        CloseRoom(status, statusDate);
        return (posted.Data.TransactionIds.Single(), water);
    }

    private void CloseRoom(EReservationRoomStatus status, string statusDate)
        => _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = {(int)status}, StatusDateSystem = '{statusDate}' WHERE Id = {_rig.Room}");

    private async Task<List<FolioTransactionDTO>> RowsAsync(FolioRequest request, int? folio)
    {
        var response = await request.Service.SearchTransactions(new FolioTransactionSearchCommand { ReservationId = _rig.Reservation, FolioKey = folio ?? 0, Page = 1 });
        response.Status.Should().BeTrue(response.Message + request.Errors);
        return response.Data.Rows;
    }
}
