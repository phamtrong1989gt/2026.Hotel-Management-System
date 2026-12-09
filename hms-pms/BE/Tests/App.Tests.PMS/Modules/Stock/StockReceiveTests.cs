using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Stock;

/// <summary>
/// HÀNH VI của K57 Nhập kho (F-12-03, A-118 DEV CHỐT 5): tồn sau nhập, chống gửi trùng <c>RequestId</c>, IDOR khách sạn khác, thứ tự khoá TX-13, các từ chối không ghi gì, EV-13 khi tồn vẫn âm.
/// </summary>
public sealed class StockReceiveTests : IDisposable
{
    private readonly StockRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private async Task<decimal?> StockAsync(int productId, int warehouseId)
        => (await _rig.Request().Service.GetStock(new StockReceiveStockQuery { ProductId = productId, WarehouseId = warehouseId })).Data.Stock;

    [Fact]
    public async Task Receive_ThanhCong_GhiMotDongImport_TonTangDungSoLuong_KhoaDungThuTu()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 24m);
        var request = _rig.Request();

        var result = await request.Service.Receive(_rig.Receive(quantity: 10m));

        Assert.True(result.Status, result.Message + request.Errors);
        Assert.Equal(CommandRequestGuard.CodeOk, result.Data.ResultCode);
        Assert.Equal(34m, result.Data.StockAfter);
        Assert.Equal(2, _rig.Movements());
        Assert.Equal(34m, await StockAsync(_rig.Beer, _rig.Main));
        var row = result.Data.Movement!;
        Assert.Equal(EStockMovementType.Import, row.Type);
        Assert.Equal(StockRig.Today, row.Date);
        Assert.Null(row.ReferenceTransactionItemId);
        Assert.Null(row.TransferId);
        Assert.Equal(1, _rig.Logs());
        Assert.Equal(1, _rig.Requests());
        Assert.Equal(["date:65:tx=True", $"product:{_rig.Beer}:65:tx=True"], request.Journal);   // R-12-03-13: TimeSystem trước, Product sau, trong giao dịch
        Assert.Equal([IsolationLevel.ReadCommitted], request.Transaction.Levels);
    }

    [Fact]
    public async Task Receive_GuiLaiCungRequestId_TraKetQuaCu_KhongGhiLanHai()
    {
        var first = await _rig.Request().Service.Receive(_rig.Receive(quantity: 3m, requestId: "dup-1"));
        Assert.True(first.Status, first.Message);

        var again = await _rig.Request().Service.Receive(_rig.Receive(quantity: 3m, requestId: "dup-1"));

        Assert.True(again.Data.IsDuplicate);
        Assert.Equal(1, _rig.Movements());
        Assert.Equal(3m, await StockAsync(_rig.Beer, _rig.Main));
    }

    [Fact]
    public async Task Receive_ThieuExpectedDate_ErrInput_KhongKhoa_KhongGhi()
    {
        var request = _rig.Request();

        var result = await request.Service.Receive(_rig.Receive(expected: null));

        Assert.Equal(StockTransferRules.CodeErrInput, result.Data.ResultCode);
        Assert.Empty(request.Journal);
        Assert.Equal(0, _rig.Movements());
        Assert.Equal(0, _rig.Requests());
    }

    [Fact]
    public async Task Receive_NgayHeThongDaDoi_ErrDay_KemNgayMoi_KhongLuuRequestId()
    {
        var result = await _rig.Request().Service.Receive(_rig.Receive(expected: "2026-11-20"));

        Assert.Equal(StockTransferRules.CodeErrDay, result.Data.ResultCode);
        Assert.Equal(StockRig.Today, result.Data.SystemDate);
        Assert.Equal(0, _rig.Movements());
        Assert.Equal(0, _rig.Requests());
    }

    [Fact]
    public async Task Receive_SanPhamKhachSanKhac_HotelMismatch_KhongGhi()
    {
        var result = await _rig.Request().Service.Receive(_rig.Receive(productId: _rig.OtherProduct));

        Assert.False(result.Status);
        Assert.Equal(StockRules.CodeHotelMismatch, result.Data.ResultCode);
        Assert.Equal(0, _rig.Movements());
    }

    [Fact]
    public async Task Receive_KhoKhachSanKhacHoacDaNgung_TuChoiTheoO()
    {
        foreach (var warehouse in new[] { _rig.OtherWarehouse, _rig.Closed })
        {
            var result = await _rig.Request().Service.Receive(_rig.Receive(warehouseId: warehouse, requestId: "w-" + warehouse));
            Assert.False(result.Status);
            Assert.Equal(StockRules.MsgWarehouseInvalid, result.Message);
            Assert.Equal(nameof(ReceiveStockCommand.WarehouseId), result.Field);
        }

        Assert.Equal(0, _rig.Movements());
    }

    [Fact]
    public async Task Receive_SanPhamKhongTheoDoiHoacDaNgung_TuChoi()
    {
        var untracked = await _rig.Request().Service.Receive(_rig.Receive(productId: _rig.Untracked, requestId: "u"));
        var stopped = await _rig.Request().Service.Receive(_rig.Receive(productId: _rig.Stopped, requestId: "s"));
        var missing = await _rig.Request().Service.Receive(_rig.Receive(productId: null, requestId: "m"));

        Assert.Equal(StockTransferRules.MsgProductNotTracked, untracked.Message);
        Assert.Equal(StockTransferRules.MsgProductInactive, stopped.Message);
        Assert.Equal(StockTransferRules.MsgProductRequired, missing.Message);
        Assert.Equal(0, _rig.Movements());
    }

    [Theory]
    [InlineData(null, StockRules.MsgQuantityNotPositive)]
    [InlineData("0", StockRules.MsgQuantityNotPositive)]
    [InlineData("-1", StockRules.MsgQuantityNotPositive)]
    [InlineData("10000000", StockRules.MsgQuantityTooLarge)]
    [InlineData("1.2345", StockRules.MsgQuantityScale)]
    public async Task Receive_SoLuongSai_DungMotThongDiep_KhongGhi(string? quantity, string message)
    {
        var value = quantity is null ? (decimal?)null : decimal.Parse(quantity, System.Globalization.CultureInfo.InvariantCulture);

        var result = await _rig.Request().Service.Receive(_rig.Receive(quantity: value));

        Assert.Equal(message, result.Message);
        Assert.Equal(0, _rig.Movements());
    }

    [Fact]
    public async Task Receive_NgayGuiKhacNgayHeThong_TuChoi()
    {
        var command = _rig.Receive();
        command.Date = "2026-11-20";

        var result = await _rig.Request().Service.Receive(command);

        Assert.Equal(StockRules.DateNotSystemMessage(StockRig.Today), result.Message);
        Assert.Equal(0, _rig.Movements());
    }

    [Fact]
    public async Task Receive_TonVanAmSauNhap_PhatEV13_TrongGiaoDich_KhongChan()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 1, 20m);
        var request = _rig.Request();

        var result = await request.Service.Receive(_rig.Receive(quantity: 5m));

        Assert.True(result.Status, result.Message + request.Errors);
        var negative = Assert.Single(request.Events.Events);
        Assert.Equal(-15m, negative.Event.CurrentStock);
        Assert.Equal(_rig.Main, negative.Event.WarehouseId);
        Assert.True(negative.InTransaction);
    }

    [Fact]
    public async Task Receive_TonKhongAm_KhongPhatEV13()
    {
        var request = _rig.Request();
        await request.Service.Receive(_rig.Receive(quantity: 5m));
        Assert.Empty(request.Events.Events);
    }

    [Fact]
    public async Task Receive_KhachSanChuaCoNgayHeThong_NoSystemDate()
    {
        var result = await _rig.Request(StockRig.Dept2).Service.Receive(_rig.Receive(productId: _rig.OtherProduct, warehouseId: _rig.OtherWarehouse));

        Assert.Equal(StockTransferRules.CodeNoSystemDate, result.Data.ResultCode);
        Assert.Equal(0, _rig.Movements());
    }
}
