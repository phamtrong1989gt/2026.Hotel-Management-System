namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI cổng huỷ GATE-07 phần MOD-08 (K16; R-08-04-5…16, 44): đảo dấu đúng, gốc đổi ĐÚNG ba cột, chặn HAS_ADJUSTMENT · DAY_CLOSED · ALREADY_CANCELLED · FOLIO_CLOSED, MỘT giao dịch vướng ⇒ từ chối CẢ lệnh (nguyên tử), 200 giao dịch, một bill.
/// Đột biến đã chạy: bỏ kiểm huỷ lại · bỏ kiểm ngày · bỏ kiểm Folio đóng sổ · bỏ kiểm dòng điều chỉnh · gom lỗi thành «chỉ chặn khi MỌI giao dịch vướng».
/// </summary>
public sealed class FolioCancelGateTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Huy_GiaoDichDoanhThu_DaoDauDung_GocDoiDungBaCot_BangVaSoDuVeKhong()
    {
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, _rig.WaterService, 2m, "svc");
        var before = (await request.RowsAsync()).Single();

        var response = await request.Service.CancelTransaction(_rig.Cancel("c-1", "Ghi nhầm", id));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.BillBalance.Should().Be(0m);
        var rows = await request.RowsAsync();
        var original = rows.Single(x => x.Id == id);
        var reversal = rows.Single(x => x.Id != id);
        (reversal.Quantity, reversal.Total, reversal.TotalFirstTax, reversal.Price).Should().Be((-before.Quantity, -before.Total, -before.TotalFirstTax, before.Price));
        (reversal.Page, reversal.ReferentId, reversal.ReferentType, reversal.Note, reversal.PaymentRef).Should().Be((100, id, (byte?)1, "Ghi nhầm", null));
        reversal.DateSystem.Should().Be(before.DateSystem);
        reversal.ShiftId.Should().BeNull("Revenue không gắn ca");
        original.Page.Should().Be(100);
        original.ReferentId.Should().Be(reversal.Id);
        original.ReferentType.Should().Be(0);
        (original.Total, original.Quantity, original.ServiceId, original.Note, original.DateSystem).Should().Be((before.Total, before.Quantity, before.ServiceId, before.Note, before.DateSystem));
    }

    [Fact]
    public async Task Huy_LanHai_ALREADY_CANCELLED_KhongSinhThemDongDaoDau()
    {
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, _rig.WaterService, 1m, "svc");
        (await request.Service.CancelTransaction(_rig.Cancel("c-1", "Sai", id))).Status.Should().BeTrue();
        var after = _rig.Transactions();

        var second = await request.Service.CancelTransaction(_rig.Cancel("c-2", "Sai nữa", id));

        await _rig.AssertRejectedAsync(request, second, "ALREADY_CANCELLED", after);
    }

    [Fact]
    public async Task Huy_GiaoDichNgayKhac_DAY_CLOSED_VaGiamGiaDenBuNoiHuongBu()
    {
        var old = _rig.SeedTransaction(_rig.Reservation, _rig.Room, _rig.WaterService, 20_000m, dateSystem: "2026-11-20 00:00:00");
        var request = _rig.Request(FolioRig.Owner);

        var response = await request.Service.CancelTransaction(_rig.Cancel("c-1", "Ghi nhầm hôm qua", old));

        await _rig.AssertRejectedAsync(request, response, "DAY_CLOSED", 1);
        response.Message.Should().Contain("20/11/2026").And.Contain("Điều chỉnh sau Check-out");
    }

    [Fact]
    public async Task Huy_FolioDaDongSo_FOLIO_CLOSED()
    {
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, _rig.WaterService, 1m, "svc");
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 4 WHERE Id = {_rig.Room}");

        var response = await request.Service.CancelTransaction(_rig.Cancel("c-1", "Sai", id));

        await _rig.AssertRejectedAsync(request, response, "FOLIO_CLOSED", 1);
    }

    [Fact]
    public async Task Huy_MotGiaoDichVuong_TuChoiCaLenh_GocKhacNguyenVen()
    {
        var request = _rig.Request(FolioRig.Owner);
        var clean = await _rig.PostAsync(request, _rig.WaterService, 1m, "a");
        var withAdjustment = await _rig.PostAsync(request, _rig.WaterService, 2m, "b");
        var adjust = await request.Service.AdjustPartial(new App.Modules.PMS.Application.Command.AdjustFolioPartialCommand
        {
            ReservationId = _rig.Reservation, TransactionIds = [withAdjustment], Mode = "quantity", Quantity = 1m, Reason = "Trả 1", ExpectedDate = FolioRig.Today, RequestId = "adj",
        });
        adjust.Status.Should().BeTrue(adjust.Message);
        var before = _rig.Transactions();

        var response = await request.Service.CancelTransaction(_rig.Cancel("c-1", "Huỷ cả hai", clean, withAdjustment));

        await _rig.AssertRejectedAsync(request, response, "HAS_ADJUSTMENT", before);
        response.Message.Should().Contain(withAdjustment.ToString());
        var rows = await request.RowsAsync();
        rows.Single(x => x.Id == clean).Page.Should().Be(1, "lệnh nguyên tử: giao dịch sạch cũng KHÔNG bị huỷ");
        rows.Single(x => x.Id == clean).ReferentId.Should().BeNull();
        _rig.Requests().Should().Be(3, "từ chối KHÔNG lưu theo RequestId (chỉ ba lần ghi thành công đã lưu)");
    }

    [Fact]
    public async Task Huy_KhacBill_Va_QuaHaiTramGiaoDich_BiChan()
    {
        var request = _rig.Request(FolioRig.Owner);
        var onPage1 = await _rig.PostAsync(request, _rig.WaterService, 1m, "a");
        var onPage2 = await _rig.PostAsync(request, _rig.WaterService, 1m, "b", page: 2);

        var twoBills = await request.Service.CancelTransaction(_rig.Cancel("c-1", "Sai", onPage1, onPage2));
        var tooMany = await request.Service.CancelTransaction(_rig.Cancel("c-2", "Sai", [.. Enumerable.Range(1000, 201)]));
        var none = await request.Service.CancelTransaction(_rig.Cancel("c-3", "Sai"));

        twoBills.Status.Should().BeFalse();
        tooMany.Status.Should().BeFalse();
        tooMany.Message.Should().Contain("201");
        none.Status.Should().BeFalse();
        (await request.RowsAsync()).Should().OnlyContain(x => x.Page != 100);
    }

    [Fact]
    public async Task Huy_ThieuLyDo_BiChan_KhongLuuRequestId()
    {
        var request = _rig.Request(FolioRig.Owner);
        var id = await _rig.PostAsync(request, _rig.WaterService, 1m, "a");
        var requestsBefore = _rig.Requests();

        var response = await request.Service.CancelTransaction(_rig.Cancel("c-1", "   ", id));

        response.Status.Should().BeFalse();
        response.Message.Should().Contain("lý do");
        _rig.Requests().Should().Be(requestsBefore);
    }
}
