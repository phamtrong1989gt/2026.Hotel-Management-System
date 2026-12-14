using System.ComponentModel.DataAnnotations;
using System.Data;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.StockTransfer;

/// <summary>
/// Hành vi lệnh K58 <c>TransferStock</c> (F-12-07): một giao dịch ghi một phiếu + hai dòng đúng thứ tự (R-12-07-14), tồn nguồn tính dưới khoá (R-12-07-10 / 18), thứ tự và câu kiểm (R-12-07-4…10),
/// <c>ERR-INPUT / DAY / BUSY / STATE</c> + gửi lại <c>RequestId</c> (R-12-07-16…19), EV-13 (R-12-07-11 / 22), khách sạn chéo (R-12-07-2).
/// </summary>
public sealed class StockTransferWriteTests : IDisposable
{
    private readonly StockTransferRig _rig = new();

    /// <summary>Kho chính có 24, quầy bar có 6.</summary>
    public StockTransferWriteTests()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 24m);
        _rig.Movement(_rig.Beer, _rig.Bar, 0, 6m);
    }

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<(APIResponse<StockTransferSaveResultDTO> Response, StockTransferRequest Request)> SendAsync(CreateStockTransferCommand command, Action<StockTransferRequest>? arrange = null)
    {
        var request = _rig.Request();
        arrange?.Invoke(request);
        return (await request.Service.CreateStockTransfer(command), request);
    }

    private void NothingWritten()
    {
        _rig.Transfers().Should().Be(0);
        _rig.Movements().Should().Be(2, "chỉ còn hai dòng gieo sẵn");
        _rig.Logs().Should().Be(0);
    }

    [Fact]
    public async Task NhatKy_SoLuongKieuVietNam()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 2000m);

        var (response, request) = await SendAsync(_rig.Command(quantity: 1234.5m, expectedStock: 2024m));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{response.Data.Transfer!.Id}'").Should().ContainSingle()
            .Which.Should().StartWith("TransferStock: chuyển 1.234,5 chai ");
    }

    [Fact]
    public async Task ThanhCong_MotPhieu_HaiDongDungThuTu_MotNhatKy_VaLuuRequestId()
    {
        var command = _rig.Command();
        command.Note = "  Bổ sung quầy bar  ";

        var (response, request) = await SendAsync(command);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var id = response.Data.Transfer!.Id;
        response.Data.ResultCode.Should().Be("OK");
        response.Data.UnitName.Should().Be("chai");
        response.Data.Transfer.ProductName.Should().Be("Bia 333 lon");
        _rig.Base.Rows("SELECT HotelId, FromWarehouseId, ToWarehouseId, ProductId, CAST(Quantity AS REAL), Date, Note, CreatedUser FROM \"StockTransfer\"")
            .Should().Equal($"1|{_rig.Main}|{_rig.Bar}|{_rig.Beer}|10|2026-11-21 00:00:00|Bổ sung quầy bar|{StockTransferRig.ActorId}");
        _rig.Base.Rows($"SELECT Type, WarehouseId, HotelId, ProductId, CAST(Quantity AS REAL), Date, TransferId, ReferenceTransactionItemId IS NULL, Note FROM \"StockMovement\" WHERE TransferId IS NOT NULL ORDER BY Id")
            .Should().Equal(
                $"1|{_rig.Main}|1|{_rig.Beer}|10|2026-11-21 00:00:00|{id}|1|Chuyển kho {id}: Bổ sung quầy bar",   // Export kho nguồn ghi TRƯỚC
                $"0|{_rig.Bar}|1|{_rig.Beer}|10|2026-11-21 00:00:00|{id}|1|Chuyển kho {id}: Bổ sung quầy bar");   // Import kho đích ghi SAU
        _rig.Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}'").Should().ContainSingle()
            .Which.Should().StartWith("TransferStock:").And.Contain("Bia 333 lon").And.NotContain("Bổ sung", "nhật ký không chép ghi chú");
        _rig.Base.Rows("SELECT RequestId, ResultCode, HotelId FROM \"CommandRequest\"").Should().Equal("req-1|OK|1");
        _rig.Base.Rows("SELECT ResultJson FROM \"CommandRequest\"").Single().Should().NotContain("Bia 333", "ResultJson chỉ Id + trường nghiệp vụ");

        var stock = await _rig.Request().Service.GetStock(new StockTransferStockQuery { ProductId = _rig.Beer, FromWarehouseId = _rig.Main, ToWarehouseId = _rig.Bar });
        stock.Data.FromStock.Should().Be(14m);
        stock.Data.ToStock.Should().Be(16m);
        (stock.Data.FromStock + stock.Data.ToStock).Should().Be(30m, "tồn tổng không đổi (R-12-07-14)");
    }

    [Fact]
    public async Task ChuyenDungBangTon_DuocPhep_KhoNguonVe0()
    {
        var (response, request) = await SendAsync(_rig.Command(quantity: 24m));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        request.Events.Events.Should().BeEmpty("tồn 0 chưa âm");
    }

    [Fact]
    public async Task KhoaTheoThuTu_TimeSystemTruocProduct_TrongGiaoDich_ThoiHanMacDinh65Giay_ReadCommitted()
    {
        var (response, request) = await SendAsync(_rig.Command());

        response.Status.Should().BeTrue(response.Message + request.Errors);
        request.Journal.Should().Equal("date:65:tx=True", $"product:{_rig.Beer}:65:tx=True");
        request.Transaction.Levels.Should().Equal(IsolationLevel.ReadCommitted);
    }

    [Fact]
    public async Task ThoiHanKhoa_TheoCauHinhKhachSan_Cong5Giay()
    {
        _rig.SetGateRunTimeout(30);

        var (_, request) = await SendAsync(_rig.Command());

        request.Journal.Should().OnlyContain(x => x.Contains(":35:"));
    }

    [Fact]
    public async Task TonTinhSauKhiGiuKhoaProduct()
    {
        // Sổ đổi NGAY SAU khi giữ khoá sản phẩm (người trước vừa commit) ⇒ tồn tính sau khoá thấy số mới ⇒ ERR-STATE.
        var (response, _) = await SendAsync(_rig.Command(), r => r.Locks.AfterProductLock = () => _rig.Movement(_rig.Beer, _rig.Main, 1, 4m));

        response.Data.ResultCode.Should().Be("ERR-STATE", response.Message);
        response.Data.CurrentSourceStock.Should().Be(20m);
    }

    // ─── Thứ tự kiểm và câu chữ (R-12-07-4…10) ─────────────────────────────────

    public static TheoryData<string, string, string> InvalidCases => new()
    {
        { "no-product", "ProductId", "Vui lòng chọn sản phẩm." },
        { "untracked", "ProductId", "Sản phẩm không theo dõi kho" },
        { "inactive", "ProductId", "Sản phẩm đã ngừng sử dụng" },
        { "missing-product", "ProductId", "Dữ liệu không tồn tại" },
        { "no-source", "FromWarehouseId", "Vui lòng chọn kho nguồn." },
        { "source-other-hotel", "FromWarehouseId", "Kho nguồn không thuộc khách sạn này" },
        { "no-target", "ToWarehouseId", "Vui lòng chọn kho đích." },
        { "target-other-hotel", "ToWarehouseId", "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng" },
        { "target-closed", "ToWarehouseId", "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng" },
        { "same", "ToWarehouseId", "Kho nguồn và kho đích phải khác nhau" },
        { "quantity-null", "Quantity", "Số lượng chuyển phải lớn hơn 0" },
        { "quantity-zero", "Quantity", "Số lượng chuyển phải lớn hơn 0" },
        { "quantity-large", "Quantity", "Số lượng chuyển tối đa 9.999.999,999" },
        { "quantity-scale", "Quantity", "Số lượng chuyển tối đa 3 chữ số thập phân" },
        { "note-long", "Note", "Ghi chú tối đa 500 ký tự." },
        { "insufficient", "Quantity", "Kho nguồn chỉ còn 24 chai; không chuyển được 24,001." },
        // Nhiều lỗi cùng lúc: câu của lỗi ĐỨNG TRƯỚC theo R-12-07-9
        { "order-product-first", "ProductId", "Sản phẩm không theo dõi kho" },
        { "order-source-before-target", "FromWarehouseId", "Vui lòng chọn kho nguồn." },
        { "order-target-before-same-quantity", "ToWarehouseId", "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng" },
        { "order-same-before-quantity", "ToWarehouseId", "Kho nguồn và kho đích phải khác nhau" },
    };

    private CreateStockTransferCommand Invalid(string name)
    {
        var command = _rig.Command();
        switch (name)
        {
            case "no-product": command.ProductId = null; break;
            case "untracked": command.ProductId = _rig.SeedProduct(1, "NT", "Không kho", _rig.Bottle, tracked: false); break;
            case "inactive": command.ProductId = _rig.SeedProduct(1, "NG", "Đã ngừng", _rig.Bottle, active: false); break;
            case "missing-product": command.ProductId = 9999; break;
            case "no-source": command.FromWarehouseId = null; break;
            case "source-other-hotel": command.FromWarehouseId = _rig.OtherWarehouse; break;
            case "no-target": command.ToWarehouseId = null; break;
            case "target-other-hotel": command.ToWarehouseId = _rig.OtherWarehouse; break;
            case "target-closed": command.ToWarehouseId = _rig.Closed; break;
            case "same": command.ToWarehouseId = _rig.Main; break;
            case "quantity-null": command.Quantity = null; break;
            case "quantity-zero": command.Quantity = 0m; break;
            case "quantity-large": command.Quantity = 10_000_000m; break;
            case "quantity-scale": command.Quantity = 1.0001m; break;
            case "note-long": command.Note = new string('x', 501); break;
            case "insufficient": command.Quantity = 24.001m; break;
            case "order-product-first":
                command.ProductId = _rig.SeedProduct(1, "NT2", "Không kho 2", _rig.Bottle, tracked: false, active: false);
                command.FromWarehouseId = null;
                command.Quantity = 0m;
                break;
            case "order-source-before-target": command.FromWarehouseId = null; command.ToWarehouseId = null; command.Quantity = null; break;
            case "order-target-before-same-quantity": command.FromWarehouseId = _rig.Closed; command.ToWarehouseId = _rig.Closed; command.Quantity = 0m; break;
            case "order-same-before-quantity": command.ToWarehouseId = _rig.Main; command.Quantity = 0m; command.ExpectedStock = 1m; break;
            default: throw new ArgumentOutOfRangeException(nameof(name));
        }

        return command;
    }

    [Theory]
    [MemberData(nameof(InvalidCases))]
    public async Task LenhSai_DungMotCau_DuoiDungO_KhongGhiGi_KhongLuuRequestId(string name, string field, string message)
    {
        var (response, request) = await SendAsync(Invalid(name));

        response.Status.Should().BeFalse(request.Errors);
        response.Message.Should().Be(message);
        response.Field.Should().Be(field);
        NothingWritten();
        _rig.Requests().Should().Be(0);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    public async Task KhoNguonTonKhongDuong_KhongChuyenDuoc(string stockText)
    {
        var stock = decimal.Parse(stockText, System.Globalization.CultureInfo.InvariantCulture);
        var empty = _rig.SeedWarehouse(1, "TRONG", "Kho trống");
        if (stock != 0) _rig.Movement(_rig.Beer, empty, 2, stock);
        var before = _rig.Movements();
        var command = _rig.Command(quantity: 1m, expectedStock: stock);
        command.FromWarehouseId = empty;

        var (response, _) = await SendAsync(command);

        response.Message.Should().Be($"Kho nguồn chỉ còn {stockText} chai; không chuyển được 1.");
        _rig.Movements().Should().Be(before);
        _rig.Transfers().Should().Be(0);
    }

    [Fact]
    public async Task KhoNguonDaNgung_VanChuyenDuoc()
    {
        _rig.Movement(_rig.Beer, _rig.Closed, 0, 3m);
        var command = _rig.Command(quantity: 3m, expectedStock: 3m);
        command.FromWarehouseId = _rig.Closed;

        var (response, request) = await SendAsync(command);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.Transfer!.FromWarehouseActive.Should().BeFalse();
    }

    [Fact]
    public async Task SanPhamKhachSanKhac_BiTuChoi_KhongGhiGi()
    {
        var command = _rig.Command();
        command.ProductId = _rig.OtherProduct;

        var (response, request) = await SendAsync(command);

        response.Status.Should().BeFalse();
        request.Hotel.Violation.Should().NotBeNull("bộ lọc đổi thành 403 (H1)");
        NothingWritten();
        _rig.Requests().Should().Be(0);
    }

    // ─── Tồn tại ngày hệ thống (LF-M12-02) ─────────────────────────────────────

    [Fact]
    public async Task TonNguon_NhapTruXuatCongDieuChinhCoDau_ChiDenNgayHeThong_ChiKhachSanCuaMinh()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 1, 3.5m);                                                 // Xuất −3.5
        _rig.Movement(_rig.Beer, _rig.Main, 2, -2m);                                                  // Điều chỉnh −2
        _rig.Movement(_rig.Beer, _rig.Main, 2, 0.25m);                                                // Điều chỉnh +0.25
        _rig.Movement(_rig.Beer, _rig.Main, 0, 100m, StockTransferRig.Today.AddDays(1));              // ngày SAU ngày hệ thống: bỏ
        _rig.Movement(_rig.Beer, _rig.Main, 0, 1m, StockTransferRig.Today.AddDays(-30));              // quá khứ: tính
        _rig.Movement(_rig.Beer, _rig.Main, 0, 500m, hotelId: 2);                                     // khách sạn khác: bỏ
        const decimal expected = 24m - 3.5m - 2m + 0.25m + 1m;                                        // 19.75

        var stale = await SendAsync(_rig.Command(quantity: 1m, expectedStock: 24m));
        stale.Response.Data.CurrentSourceStock.Should().Be(expected, stale.Response.Message);

        var (response, request) = await SendAsync(_rig.Command(quantity: expected, expectedStock: expected, requestId: "req-2"));
        response.Status.Should().BeTrue(response.Message + request.Errors);
    }

    // ─── ERR-INPUT / ERR-DAY / NO_SYSTEM_DATE / ERR-BUSY ───────────────────────

    [Theory]
    [InlineData(null, "24")]
    [InlineData("21/11/2026", "24")]
    [InlineData("2026-11-21", null)]
    public async Task ThieuHoacSaiNgayVaTon_ErrInput_TruocKhiLayKhoa(string? date, string? stock)
    {
        var command = _rig.Command();
        command.ExpectedDate = date;
        command.ExpectedStock = stock is null ? null : decimal.Parse(stock, System.Globalization.CultureInfo.InvariantCulture);
        command.ProductId = null;   // ERR-INPUT đứng trước mọi kiểm dữ liệu

        var (response, request) = await SendAsync(command);

        response.Data.ResultCode.Should().Be("ERR-INPUT");
        response.Message.Should().Be("Lệnh thiếu ngày hệ thống hoặc ngày không hợp lệ, hãy tải lại màn hình rồi làm lại");
        request.Journal.Should().BeEmpty();
        NothingWritten();
        _rig.Requests().Should().Be(0);
    }

    [Fact]
    public async Task NgayHeThongDaDoi_ErrDay_KhongGhi_KhongLuu_GuiLaiCungRequestIdSauKhiTaiLaiVanChay()
    {
        var old = _rig.Command();
        old.ExpectedDate = "2026-11-20";

        var (response, request) = await SendAsync(old);

        response.Data.ResultCode.Should().Be("ERR-DAY");
        response.Data.SystemDate.Should().Be(StockTransferRig.Today);
        response.Message.Should().Be("Ngày hệ thống đã đổi từ 20/11/2026 sang 21/11/2026, vui lòng tải lại màn hình; chỉ ghi sang ngày mới sau khi bạn xác nhận lại.");
        request.Journal.Should().ContainSingle("không lấy khoá sản phẩm khi ngày đã đổi").Which.Should().StartWith("date:");
        NothingWritten();
        _rig.Requests().Should().Be(0);

        (await SendAsync(_rig.Command())).Response.Status.Should().BeTrue("cùng RequestId, ngày đúng");
    }

    [Fact]
    public async Task KhachSanChuaCoNgayHeThong_KhongGhi()
    {
        _rig.Base.Execute("DELETE FROM \"TimeSystem\"");

        var (response, _) = await SendAsync(_rig.Command());

        response.Data.ResultCode.Should().Be("NO_SYSTEM_DATE");
        response.Message.Should().Be("Khách sạn chưa có ngày hệ thống");
        NothingWritten();
        _rig.Requests().Should().Be(0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ChoKhoaQuaHan_ErrBusy_KhongGhi_KhongLuu_GuiLaiVanChay(bool onSystemDate)
    {
        var (response, _) = await SendAsync(_rig.Command(), r =>
        {
            r.Locks.TimeoutOnSystemDate = onSystemDate;
            r.Locks.TimeoutOnProduct = !onSystemDate;
        });

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("ERR-BUSY");
        response.Message.Should().Be("Hệ thống đang đóng ngày, thử lại sau ít phút");
        NothingWritten();
        _rig.Requests().Should().Be(0);

        (await SendAsync(_rig.Command())).Response.Status.Should().BeTrue("ERR-BUSY không lưu theo RequestId");
    }

    // ─── ERR-STATE và gửi lại RequestId (R-12-07-18 / 19) ──────────────────────

    [Fact]
    public async Task TonDaDoi_ErrState_KhongGhi_LuuTheoRequestId_GuiLaiTraDungCauCu()
    {
        var command = _rig.Command(expectedStock: 30m);

        var (first, _) = await SendAsync(command);

        first.Status.Should().BeFalse();
        first.Data.ResultCode.Should().Be("ERR-STATE");
        first.Data.CurrentSourceStock.Should().Be(24m);
        first.Message.Should().Be("Tồn của Bia 333 lon ở Kho chính đã đổi từ 30 sang 24 kể từ lúc bạn xem; kiểm tra lại số lượng rồi xác nhận.");
        NothingWritten();
        _rig.Base.Rows("SELECT ResultCode, ReasonCode FROM \"CommandRequest\"").Should().Equal("ERR-STATE|STOCK_CHANGED");

        var (again, request) = await SendAsync(_rig.Command(expectedStock: 24m));   // cùng req-1: vẫn trả câu cũ
        again.Status.Should().BeFalse();
        again.Message.Should().Be(first.Message);
        again.Data.ResultCode.Should().Be("ERR-STATE");
        request.Journal.Should().BeEmpty("tra RequestId TRƯỚC khi lấy khoá");
        NothingWritten();

        (await SendAsync(_rig.Command(requestId: "req-2"))).Response.Status.Should().BeTrue("RequestId mới + tồn đúng");
    }

    [Fact]
    public async Task ErrStateDungTruocKiemTonDu()
    {
        var (response, _) = await SendAsync(_rig.Command(quantity: 100m, expectedStock: 100m));

        response.Data.ResultCode.Should().Be("ERR-STATE", "tồn đã hiện khác tồn lúc ghi thì báo đổi trước, chưa xét thiếu hàng (luồng bước 7)");
    }

    [Fact]
    public async Task GuiLaiRequestIdDaThanhCong_TraKetQuaCu_KhongGhiLanHai_KhongLayKhoa()
    {
        var (first, _) = await SendAsync(_rig.Command());
        var changed = _rig.Command(quantity: 1m, expectedStock: 999m);
        changed.ExpectedDate = null;   // tra RequestId đứng trước cả ERR-INPUT

        var (second, request) = await SendAsync(changed);

        second.Status.Should().BeTrue(second.Message + request.Errors);
        second.Data.IsDuplicate.Should().BeTrue();
        second.Data.ResultCode.Should().Be("ERR-DUP");
        second.Data.Transfer!.Id.Should().Be(first.Data.Transfer!.Id);
        second.Data.Transfer.Quantity.Should().Be(10m);
        second.Data.Transfer.ProductName.Should().Be("Bia 333 lon", "tên dựng lại khi phát lại");
        second.Data.UnitName.Should().Be("chai");
        request.Journal.Should().BeEmpty();
        _rig.Transfers().Should().Be(1);
        _rig.Movements().Should().Be(4);
        _rig.Logs().Should().Be(1);
    }

    // ─── EV-13 (R-12-07-11 / 22) ───────────────────────────────────────────────

    [Fact]
    public async Task KhoDichConAm_PhatDungMotEv13_TrongGiaoDich_SauKhiGhiCaHaiDong()
    {
        _rig.Movement(_rig.Beer, _rig.Bar, 2, -21m);   // quầy bar: 6 − 21 = −15

        var (response, request) = await SendAsync(_rig.Command());

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var published = request.Events.Events.Should().ContainSingle().Subject;
        published.Event.WarehouseId.Should().Be(_rig.Bar);
        published.Event.ProductId.Should().Be(_rig.Beer);
        published.Event.HotelId.Should().Be(1);
        published.Event.CurrentStock.Should().Be(-5m);
        published.Event.BusinessDate.Should().Be(StockTransferRig.Today);
        published.InTransaction.Should().BeTrue("phát trong giao dịch, trước commit");
        published.Movements.Should().Be(5, "ba dòng gieo + Export + Import đã lưu lúc phát");
        published.Event.StockMovementId.Should().Be((int)_rig.Base.Count("SELECT MAX(Id) FROM \"StockMovement\""));
    }

    [Fact]
    public async Task KhoDichVe0_HoacDuong_KhongPhatSuKien()
    {
        _rig.Movement(_rig.Beer, _rig.Bar, 2, -16m);   // quầy bar: −10, nhập 10 ⇒ 0

        var (response, request) = await SendAsync(_rig.Command());

        response.Status.Should().BeTrue(response.Message + request.Errors);
        request.Events.Events.Should().BeEmpty();
    }

    // ─── Một giao dịch (R-12-07-14) ────────────────────────────────────────────

    [Fact]
    public async Task LoiGhiDongImport_KhongConPhieuNaoVaDongNao()
    {
        _rig.Base.Execute("CREATE TRIGGER fail_import BEFORE INSERT ON \"StockMovement\" WHEN NEW.Type = 0 BEGIN SELECT RAISE(ABORT, 'loi ghi (thu)'); END");

        var (response, _) = await SendAsync(_rig.Command());

        response.Status.Should().BeFalse();
        NothingWritten();
        _rig.Requests().Should().Be(0);
    }

    [Fact]
    public async Task BenNhanSuKienLoi_HoanCaGiaoDich()
    {
        _rig.Movement(_rig.Beer, _rig.Bar, 2, -21m);

        var (response, request) = await SendAsync(_rig.Command(), r => r.Events.Fail = true);

        response.Status.Should().BeFalse();
        request.Events.Events.Should().ContainSingle();
        _rig.Transfers().Should().Be(0);
        _rig.Movements().Should().Be(3);
        _rig.Logs().Should().Be(0);
        _rig.Requests().Should().Be(0);
    }

    [Fact]
    public async Task GhiChu500KyTu_PhieuGiuDu_DongKhoCat500()
    {
        var command = _rig.Command();
        command.Note = new string('n', 500);

        var (response, request) = await SendAsync(command);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Base.Count("SELECT LENGTH(Note) FROM \"StockTransfer\"").Should().Be(500);
        _rig.Base.Rows("SELECT LENGTH(Note), SUBSTR(Note, 1, 11) FROM \"StockMovement\" WHERE TransferId IS NOT NULL").Should().Equal("500|Chuyển kho ", "500|Chuyển kho ");
    }

    [Fact]
    public void GhiChu500KyTuKemKhoangTrangThua_QuaKiemMoHinh_501KyTu_BiTranCuaKhung()
    {
        var command = _rig.Command();
        command.Note = "  " + new string('n', 500) + "   ";
        var errors = new List<ValidationResult>();

        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true).Should().BeTrue("trần đo trên chuỗi đã cắt");
        command.Note.Should().HaveLength(500);

        command.Note = new string('n', 501);
        Validator.TryValidateObject(command, new ValidationContext(command), errors, validateAllProperties: true).Should().BeFalse();
        errors.Should().ContainSingle().Which.ErrorMessage.Should().Be("Ghi chú tối đa 500 ký tự.");
    }

    [Fact]
    public async Task GuiLaiRequestIdDaThanhCong_KemGhiChuQuaDai_VanTraKetQuaCu()
    {
        await SendAsync(_rig.Command());
        var resent = _rig.Command();
        resent.Note = new string('x', 501);

        var (response, request) = await SendAsync(resent);

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.ResultCode.Should().Be("ERR-DUP", "dịch vụ tra RequestId trước mọi kiểm (R-12-07-19)");
        _rig.Transfers().Should().Be(1);
    }

    [Fact]
    public async Task RequestIdTrong_BiTuChoi()
    {
        var (response, _) = await SendAsync(_rig.Command(requestId: "  "));

        response.Status.Should().BeFalse();
        response.Field.Should().Be("RequestId");
        NothingWritten();
    }
}
