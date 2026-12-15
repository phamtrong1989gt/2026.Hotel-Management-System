using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Stock;

/// <summary>
/// HÀNH VI của phiếu nhập kho (F-12-03, A-197): K57 <c>ReceiveStock</c> lập phiếu nhiều dòng, K81 <c>CancelStockReceipt</c> huỷ phiếu — một giao dịch TX-13 (thứ tự khoá, một nhật ký), các từ chối không ghi gì,
/// chống gửi trùng <c>RequestId</c>, IDOR khách sạn khác, EV-13 khi tồn âm (không chặn), cùng các đường đọc của màn (danh sách, đếm, ô lọc, ngữ cảnh hộp, chi tiết) và phân loại dòng sổ.
/// </summary>
public sealed class StockReceiptTests : IDisposable
{
    private const string Actor = "Lễ tân A";

    private readonly StockRig _rig = new();

    public void Dispose() => _rig.Dispose();

    // ─── Dựng và gửi ──────────────────────────────────────────────────────────

    private async Task<(APIResponse<StockReceiptSaveResultDTO> Response, StockRequest Request)> SendAsync(CreateStockReceiptCommand command, Action<StockRequest>? setup = null, int department = StockRig.Dept1)
    {
        var request = _rig.Request(department);
        setup?.Invoke(request);
        return (await request.Receipts.Create(command), request);
    }

    private async Task<(APIResponse<StockReceiptSaveResultDTO> Response, StockRequest Request)> CancelAsync(CancelStockReceiptCommand command, Action<StockRequest>? setup = null, int department = StockRig.Dept1)
    {
        var request = _rig.Request(department);
        setup?.Invoke(request);
        return (await request.Receipts.Cancel(command), request);
    }

    /// <summary>Lập một phiếu thành công (mỗi lần một <c>RequestId</c> mới) và trả số phiếu.</summary>
    private async Task<int> PostAsync(int? warehouseId = -1, string? supplier = null, string? expected = StockRig.TodayText, params (int? ProductId, decimal? Quantity)[] lines)
    {
        var (response, request) = await SendAsync(_rig.Receipt(warehouseId, "post-" + Guid.NewGuid().ToString("N")[..10], expected, supplier, null, lines));
        response.Status.Should().BeTrue(response.Message + request.Errors);
        return response.Data.Receipt!.Id;
    }

    private void SetSystemDate(DateTime day) => _rig.Base.Execute($"UPDATE \"TimeSystem\" SET Date = '{StockRig.Text(day)}' WHERE HotelId = 1");

    private (long Receipts, long Movements, long Logs, long Requests) Snapshot()
        => (_rig.Base.Count("SELECT COUNT(*) FROM \"StockReceipt\""), _rig.Movements(), _rig.Logs(), _rig.Requests());

    private async Task<APIResponse<StockReceiptSaveResultDTO>> RejectedAsync(CreateStockReceiptCommand command, string? field, string message, Action<StockRequest>? setup = null)
    {
        var before = Snapshot();
        var (response, request) = await SendAsync(command, setup);
        response.Status.Should().BeFalse(request.Errors);
        response.Message.Should().Be(message);
        response.Field.Should().Be(field);
        Snapshot().Should().Be(before, "mọi từ chối KHÔNG ghi phiếu, dòng sổ, nhật ký hay RequestId (R-12-03-24)");
        return response;
    }

    private async Task<APIResponse<StockReceiptDetailDTO>> DetailAsync(int id, int department = StockRig.Dept1, Dictionary<int, string>? names = null)
        => await _rig.Request(department, names).Receipts.GetById(id);

    // ─── Lập phiếu thành công ─────────────────────────────────────────────────

    [Fact]
    public async Task Create_NhieuDong_MotPhieu_MoiDongMotImport_MotNhatKy_KhoaDungThuTu()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 24m);
        var before = Snapshot();

        var (response, request) = await SendAsync(_rig.Receipt(requestId: "req-1", supplier: "  Công ty Bia Sài Gòn ", note: " Hàng sáng ", lines: [(_rig.Peanut, 5.5m), (_rig.Beer, 10m)]));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var receipt = response.Data.Receipt!;
        var id = receipt.Id;
        response.Data.ResultCode.Should().Be("OK");
        response.Data.SystemDate.Should().Be(StockRig.Today);
        response.Data.NegativeProducts.Should().BeEmpty();
        (receipt.LineCount, receipt.WarehouseName, receipt.Status).Should().Be((2, "Kho chính", EStockReceiptStatus.Posted));
        receipt.ProductNames.Should().Equal("Lạc rang", "Bia 333 lon");
        _rig.Base.Rows("SELECT HotelId, WarehouseId, Date, SupplierName, Note, Status, CreatedUser, CancelledDate IS NULL FROM \"StockReceipt\"")
            .Should().Equal($"1|{_rig.Main}|2026-11-21 00:00:00|Công ty Bia Sài Gòn|Hàng sáng|1|{StockRig.ActorId}|1");
        _rig.Base.Rows("SELECT Type, WarehouseId, HotelId, ProductId, CAST(Quantity AS REAL), Date, StockReceiptId, ReferenceTransactionItemId IS NULL, TransferId IS NULL, Note IS NULL, CreatedUser FROM \"StockMovement\" WHERE StockReceiptId IS NOT NULL ORDER BY Id")
            .Should().Equal(
                $"0|{_rig.Main}|1|{_rig.Peanut}|5.5|2026-11-21 00:00:00|{id}|1|1|1|{StockRig.ActorId}",
                $"0|{_rig.Main}|1|{_rig.Beer}|10|2026-11-21 00:00:00|{id}|1|1|1|{StockRig.ActorId}");
        var log = _rig.Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}'").Should().ContainSingle().Subject;
        log.Should().StartWith("ReceiveStock: lập phiếu nhập kho số").And.Contain("5,5").And.Contain("Công ty Bia Sài Gòn").And.NotContain("Hàng sáng", "nhật ký không chép ghi chú");
        _rig.Base.Rows("SELECT RequestId, ResultCode, HotelId FROM \"CommandRequest\"").Should().Equal("req-1|OK|1");
        _rig.Base.Rows("SELECT ResultJson FROM \"CommandRequest\"").Single().Should().NotContain("Bia 333", "ResultJson chỉ Id + trường nghiệp vụ");
        Snapshot().Should().Be((before.Receipts + 1, before.Movements + 2, before.Logs + 1, before.Requests + 1));
        request.Journal.Should().Equal("date:65:tx=True", $"product:{_rig.Beer}:65:tx=True", $"product:{_rig.Peanut}:65:tx=True");   // R-12-03-13: TimeSystem trước, Product theo Id TĂNG, trong giao dịch
        request.Transaction.Levels.Should().Equal(IsolationLevel.ReadCommitted);
        request.Events.Events.Should().BeEmpty();

        var detail = (await DetailAsync(id)).Data;
        detail.Lines.Select(x => (x.ProductId, x.CurrentStock)).Should().Equal((_rig.Peanut, 5.5m), (_rig.Beer, 34m));
    }

    [Fact]
    public async Task Create_NhatKy_SoLuongKieuVietNam()
    {
        var (response, request) = await SendAsync(_rig.Receipt(lines: [(_rig.Beer, 1234.5m)]));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        _rig.Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{response.Data.Receipt!.Id}'").Should().ContainSingle()
            .Which.Should().StartWith("ReceiveStock: lập phiếu nhập kho số").And.Contain("1.234,5");
    }

    [Fact]
    public async Task Create_NhaCungCapVaGhiChuDungBien_VaTrongThiLuuNull()
    {
        var edge = await SendAsync(_rig.Receipt(requestId: "edge", supplier: new string('a', 200), note: new string('b', 500)));
        var blank = await SendAsync(_rig.Receipt(requestId: "blank", supplier: "   ", note: ""));

        edge.Response.Status.Should().BeTrue(edge.Response.Message);
        blank.Response.Status.Should().BeTrue(blank.Response.Message);
        _rig.Base.Rows("SELECT SupplierName IS NULL, Note IS NULL FROM \"StockReceipt\" ORDER BY Id").Should().Equal("0|0", "1|1");
    }

    [Fact]
    public async Task Create_ThoiHanKhoa_TheoCauHinhKhachSan_Cong5Giay()
    {
        _rig.Base.Execute("UPDATE \"Hotel\" SET GateRunTimeoutSeconds = 30 WHERE Id = 1");

        var (_, request) = await SendAsync(_rig.Receipt());

        request.Journal.Should().OnlyContain(x => x.Contains(":35:"));
    }

    [Fact]
    public async Task Create_GuiLaiCungRequestId_TraKetQuaCu_KhongGhiLanHai()
    {
        var first = await SendAsync(_rig.Receipt(requestId: "dup-1", lines: [(_rig.Beer, 3m), (_rig.Peanut, 2m)]));
        first.Response.Status.Should().BeTrue(first.Response.Message);
        var before = Snapshot();

        var again = await SendAsync(_rig.Receipt(requestId: "dup-1", lines: [(_rig.Beer, 3m), (_rig.Peanut, 2m)]));

        again.Response.Status.Should().BeTrue(again.Response.Message);
        again.Response.Data.IsDuplicate.Should().BeTrue();
        again.Response.Data.ResultCode.Should().Be("ERR-DUP");
        again.Response.Data.Receipt!.Id.Should().Be(first.Response.Data.Receipt!.Id);
        again.Response.Data.Receipt.LineCount.Should().Be(2, "phần không lưu được dựng lại khi phát lại");
        Snapshot().Should().Be(before);
        again.Request.Journal.Should().BeEmpty("tra RequestId TRƯỚC khi lấy khoá (R-12-03-15)");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_ThieuRequestId_TuChoiTheoO(string requestId)
    {
        var response = await RejectedAsync(_rig.Receipt(requestId: requestId), "RequestId", "Mã yêu cầu không được để trống");
        response.Data?.ResultCode.Should().NotBe("OK");
    }

    // ─── Từ chối: ngày hệ thống, khoá, khách sạn ─────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("khong-phai-ngay")]
    public async Task Create_ThieuHoacSaiExpectedDate_ErrInput_KhongKhoa_KhongGhi(string? expected)
    {
        var before = Snapshot();

        var (response, request) = await SendAsync(_rig.Receipt(expected: expected));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be(StockTransferRules.CodeErrInput);
        response.Message.Should().Be(StockTransferRules.MsgErrInput);
        request.Journal.Should().BeEmpty();
        Snapshot().Should().Be(before);
    }

    [Fact]
    public async Task Create_NgayHeThongDaDoi_ErrDay_KemNgayMoi_KhongLuuRequestId_GuiLaiDuocSauKhiTaiLai()
    {
        var before = Snapshot();

        var (response, _) = await SendAsync(_rig.Receipt(requestId: "day-1", expected: "2026-11-20"));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be(StockTransferRules.CodeErrDay);
        response.Data.SystemDate.Should().Be(StockRig.Today);
        response.Message.Should().Be(StockTransferRules.DayChangedMessage(new DateTime(2026, 11, 20), StockRig.Today));
        Snapshot().Should().Be(before);

        (await SendAsync(_rig.Receipt(requestId: "day-1"))).Response.Status.Should().BeTrue("ERR-DAY không lưu theo RequestId");
    }

    [Fact]
    public async Task Create_KhachSanChuaCoNgayHeThong_NoSystemDate_KhongGhi()
    {
        var before = Snapshot();

        var (response, _) = await SendAsync(_rig.Receipt(warehouseId: _rig.OtherWarehouse, lines: [(_rig.OtherProduct, 1m)]), department: StockRig.Dept2);

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be(StockTransferRules.CodeNoSystemDate);
        response.Message.Should().Be(StockTransferRules.MsgNoSystemDate);
        Snapshot().Should().Be(before);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Create_ChoKhoaQuaHan_ErrBusy_KhongGhi_KhongLuu_GuiLaiVanChay(bool onSystemDate)
    {
        var before = Snapshot();

        var (response, _) = await SendAsync(_rig.Receipt(requestId: "busy-1"), r =>
        {
            r.Locks.TimeoutOnSystemDate = onSystemDate;
            r.Locks.TimeoutOnProduct = !onSystemDate;
        });

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be(StockTransferRules.CodeErrBusy);
        response.Message.Should().Be(StockTransferRules.MsgErrBusy);
        Snapshot().Should().Be(before);

        (await SendAsync(_rig.Receipt(requestId: "busy-1"))).Response.Status.Should().BeTrue("ERR-BUSY không lưu theo RequestId");
    }

    [Fact]
    public async Task Create_SanPhamKhachSanKhac_HotelMismatch_KhongGhi()
    {
        var before = Snapshot();

        var (response, _) = await SendAsync(_rig.Receipt(lines: [(_rig.Beer, 1m), (_rig.OtherProduct, 1m)]));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be(StockRules.CodeHotelMismatch);
        Snapshot().Should().Be(before);
    }

    // ─── Từ chối: kho, dòng, số lượng, chữ ───────────────────────────────────

    [Fact]
    public async Task Create_ThieuKho_TuChoiTheoO()
        => await RejectedAsync(_rig.Receipt(warehouseId: null), "WarehouseId", StockRules.MsgWarehouseRequired);

    [Theory]
    [InlineData("khac")]
    [InlineData("ngung")]
    [InlineData("khong-co")]
    public async Task Create_KhoKhachSanKhacDaNgungHoacKhongCo_TuChoiTheoO(string kind)
    {
        var warehouse = kind switch { "khac" => _rig.OtherWarehouse, "ngung" => _rig.Closed, _ => 999_999 };
        await RejectedAsync(_rig.Receipt(warehouseId: warehouse), "WarehouseId", StockRules.MsgWarehouseInvalid);
    }

    [Fact]
    public async Task Create_KhongCoDong_TuChoi()
    {
        var command = _rig.Receipt();
        command.Lines = [];
        await RejectedAsync(command, "Lines", StockReceiptRules.MsgNoLines);
    }

    [Fact]
    public async Task Create_QuaHaiTramDong_TuChoi_TruocKhiLayKhoaSanPham()
    {
        var command = _rig.Receipt();
        command.Lines = Enumerable.Range(0, StockReceiptRules.MaxLines + 1).Select(_ => new StockReceiptLineItem { ProductId = _rig.Beer, Quantity = 1m }).ToList();

        var (response, request) = await SendAsync(command);

        response.Status.Should().BeFalse();
        response.Message.Should().Be(StockReceiptRules.MsgTooManyLines);
        response.Field.Should().Be("Lines");
        request.Journal.Should().Equal("date:65:tx=True");
        _rig.Movements().Should().Be(0);
    }

    [Fact]
    public async Task Create_DongThieuSanPham_NeuDungSoDong()
        => await RejectedAsync(_rig.Receipt(lines: [(_rig.Beer, 1m), (null, 1m)]), "Lines", "Dòng 2: Vui lòng chọn sản phẩm.");

    [Fact]
    public async Task Create_DongNull_NeuDungSoDong_KhongNemNgoaiLe()
    {
        var command = _rig.Receipt();
        command.Lines = [new StockReceiptLineItem { ProductId = _rig.Beer, Quantity = 1m }, null!];
        await RejectedAsync(command, "Lines", "Dòng 2: Vui lòng chọn sản phẩm.");
    }

    [Fact]
    public void NhatKy_TenDaiVaNhieuDong_KhongVuot1000KyTu_CaLapVaHuy()
    {
        var lines = Enumerable.Range(1, 40).Select(i => (Name: new string('S', 200) + i, Quantity: 1234.5m)).ToList();
        var warehouse = new string('K', 400);

        StockReceiptRules.ReceiveLogText(1234, warehouse, DateTime.Today, new string('N', 300), lines).Length.Should().BeLessThanOrEqualTo(1000, "cột adm.Log.Action chỉ rộng 1000 ký tự");
        StockReceiptRules.CancelLogText(1234, warehouse, DateTime.Today, lines, new string('L', 600)).Length.Should().BeLessThanOrEqualTo(1000);
        StockReceiptRules.CancelLogText(7, "Kho chính", DateTime.Today, lines.Take(1).ToList(), "Nhập nhầm").Should().NotEndWith("…", "chuỗi ngắn giữ nguyên, không bị cắt");
    }

    [Fact]
    public async Task Create_SanPhamKhongTonTai_TuChoi()
        => await RejectedAsync(_rig.Receipt(lines: [(999_999, 1m)]), "Lines", StockReceiptRules.MsgProductMissing);

    [Fact]
    public async Task Create_HaiDongCungSanPham_TuChoi_NeuTenSanPham()
        => await RejectedAsync(_rig.Receipt(lines: [(_rig.Beer, 1m), (_rig.Peanut, 1m), (_rig.Beer, 2m)]), "Lines", "Sản phẩm Bia 333 lon bị nhập hai dòng");

    [Fact]
    public async Task Create_SanPhamKhongTheoDoiKho_NeuDungDong()
        => await RejectedAsync(_rig.Receipt(lines: [(_rig.Beer, 1m), (_rig.Untracked, 1m)]), "Lines", "Khăn lạnh: Sản phẩm không theo dõi kho");

    [Fact]
    public async Task Create_SanPhamDaNgung_NeuDungDong()
        => await RejectedAsync(_rig.Receipt(lines: [(_rig.Stopped, 1m)]), "Lines", "Hàng cũ: Sản phẩm đã ngừng sử dụng");

    [Theory]
    [InlineData(null, StockRules.MsgQuantityNotPositive)]
    [InlineData("0", StockRules.MsgQuantityNotPositive)]
    [InlineData("-1", StockRules.MsgQuantityNotPositive)]
    [InlineData("10000000", StockRules.MsgQuantityTooLarge)]
    [InlineData("1.2345", StockRules.MsgQuantityScale)]
    public async Task Create_SoLuongSai_MotThongDiepKemTenSanPham_KhongGhi(string? quantity, string message)
    {
        var value = quantity is null ? (decimal?)null : decimal.Parse(quantity, System.Globalization.CultureInfo.InvariantCulture);

        await RejectedAsync(_rig.Receipt(lines: [(_rig.Peanut, 1m), (_rig.Beer, value)]), "Lines", $"Bia 333 lon: {message}");
    }

    [Fact]
    public async Task Create_SoLuongDungBien_DuocGhi()
    {
        var (response, _) = await SendAsync(_rig.Receipt(lines: [(_rig.Beer, 9_999_999.999m), (_rig.Peanut, 0.001m)]));

        response.Status.Should().BeTrue(response.Message);
    }

    [Fact]
    public async Task Create_NhaCungCapQuaDai_TuChoiTheoO()
        => await RejectedAsync(_rig.Receipt(supplier: new string('a', 201)), "SupplierName", StockReceiptRules.MsgSupplierTooLong);

    [Fact]
    public async Task Create_GhiChuQuaDai_TuChoiTheoO()
        => await RejectedAsync(_rig.Receipt(note: new string('b', 501)), "Note", StockTransferRules.MsgNoteTooLong);

    // ─── Tồn âm không chặn, EV-13, nguyên tử ─────────────────────────────────

    [Fact]
    public async Task Create_TonVanAmSauNhap_PhatEV13_MoiSanPhamMotLan_TrongGiaoDich_KhongChan()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 1, 20m);

        var (response, request) = await SendAsync(_rig.Receipt(lines: [(_rig.Beer, 5m), (_rig.Peanut, 3m)]));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        var negative = request.Events.Events.Should().ContainSingle().Subject;
        (negative.Event.ProductId, negative.Event.WarehouseId, negative.Event.CurrentStock, negative.Event.BusinessDate).Should().Be((_rig.Beer, _rig.Main, -15m, StockRig.Today));
        negative.InTransaction.Should().BeTrue();
        negative.Movements.Should().Be(3, "dòng sổ đã lưu trước khi phát (một dòng xuất tay + hai dòng nhập)");
        response.Data.NegativeProducts.Should().ContainSingle().Which.Should().BeEquivalentTo(new StockReceiptNegativeProductDTO { ProductId = _rig.Beer, ProductName = "Bia 333 lon", StockAfter = -15m });
    }

    [Fact]
    public async Task Create_PhatEV13Loi_HoanCaGiaoDich_KhongPhieu_KhongDong_KhongNhatKy_KhongRequestId()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 1, 20m);
        var before = Snapshot();

        var (response, _) = await SendAsync(_rig.Receipt(lines: [(_rig.Beer, 5m)]), r => r.Events.Fail = true);

        response.Status.Should().BeFalse();
        Snapshot().Should().Be(before, "nhập kho là MỘT giao dịch: lỗi ở bên nhận sự kiện hoàn lại phiếu, dòng, nhật ký và RequestId");
    }

    // ─── Huỷ phiếu ────────────────────────────────────────────────────────────

    [Fact]
    public async Task Cancel_ThanhCong_MoiDongMotExport_NgayHeThongLucHuy_PhieuDaHuy_HaiNhatKy()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 24m);
        var id = await PostAsync(lines: [(_rig.Beer, 10m), (_rig.Peanut, 4m)]);
        SetSystemDate(new DateTime(2026, 11, 22));
        var before = Snapshot();

        var (response, request) = await CancelAsync(_rig.CancelReceipt(id, "  Nhập nhầm sản phẩm ", "cancel-1"));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.ResultCode.Should().Be("OK");
        response.Data.SystemDate.Should().Be(new DateTime(2026, 11, 22));
        (response.Data.Receipt!.Status, response.Data.Receipt.CancelReason, response.Data.Receipt.CancelledUser).Should().Be((EStockReceiptStatus.Cancelled, "Nhập nhầm sản phẩm", StockRig.ActorId));
        _rig.Base.Rows("SELECT Status, CancelledUser, CancelReason, Date, CancelledDate IS NOT NULL FROM \"StockReceipt\"")
            .Should().Equal($"2|{StockRig.ActorId}|Nhập nhầm sản phẩm|2026-11-21 00:00:00|1");
        _rig.Base.Rows("SELECT Type, WarehouseId, ProductId, CAST(Quantity AS REAL), Date, StockReceiptId, Note, CreatedUser FROM \"StockMovement\" WHERE Type = 1 ORDER BY Id")
            .Should().Equal(
                $"1|{_rig.Main}|{_rig.Beer}|10|2026-11-22 00:00:00|{id}|Huỷ phiếu nhập số {id}|{StockRig.ActorId}",
                $"1|{_rig.Main}|{_rig.Peanut}|4|2026-11-22 00:00:00|{id}|Huỷ phiếu nhập số {id}|{StockRig.ActorId}");
        var logs = _rig.Base.Rows($"SELECT Action FROM \"Log\" WHERE ObjectId = '{id}' ORDER BY Id");
        logs.Should().HaveCount(2);
        logs[0].Should().StartWith("ReceiveStock:");
        logs[1].Should().StartWith("CancelStockReceipt: huỷ phiếu nhập kho số").And.Contain("Bia 333 lon").And.Contain("Nhập nhầm sản phẩm");
        Snapshot().Should().Be((before.Receipts, before.Movements + 2, before.Logs + 1, before.Requests + 1));
        request.Journal.Should().Equal("date:65:tx=True", $"product:{_rig.Beer}:65:tx=True", $"product:{_rig.Peanut}:65:tx=True");

        var detail = (await DetailAsync(id)).Data;
        detail.Lines.Select(x => (x.ProductId, x.CurrentStock)).Should().Equal((_rig.Beer, 24m), (_rig.Peanut, 0m));   // tồn về như trước khi nhập
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Cancel_ThieuLyDo_TuChoiTheoO_KhongGhi(string? reason)
    {
        var id = await PostAsync(lines: [(_rig.Beer, 1m)]);
        var before = Snapshot();

        var (response, _) = await CancelAsync(_rig.CancelReceipt(id, reason));

        response.Status.Should().BeFalse();
        (response.Message, response.Field).Should().Be((StockReceiptRules.MsgReasonRequired, "Reason"));
        Snapshot().Should().Be(before);
    }

    [Fact]
    public async Task Cancel_LyDoQuaDai_TuChoi_VaDungBienDuocChap()
    {
        var id = await PostAsync(lines: [(_rig.Beer, 1m)]);

        var tooLong = await CancelAsync(_rig.CancelReceipt(id, new string('x', 501), "long-1"));
        var edge = await CancelAsync(_rig.CancelReceipt(id, new string('x', 500), "long-2"));

        (tooLong.Response.Message, tooLong.Response.Field).Should().Be((StockReceiptRules.MsgReasonTooLong, "Reason"));
        edge.Response.Status.Should().BeTrue(edge.Response.Message + edge.Request.Errors);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(999_999)]
    public async Task Cancel_PhieuKhongCo_KhongTimThay_KhongGhi(int? id)
    {
        var before = Snapshot();

        var (response, _) = await CancelAsync(_rig.CancelReceipt(id));

        response.Status.Should().BeFalse();
        response.Message.Should().Be(StockReceiptRules.MsgNotFound);
        Snapshot().Should().Be(before);
    }

    [Fact]
    public async Task Cancel_PhieuKhachSanKhac_CoiNhuKhongTimThay_PhieuGiuNguyen()
    {
        _rig.SeedSystemDate(2, StockRig.Today);
        var (posted, _) = await SendAsync(_rig.Receipt(requestId: "other-1", warehouseId: _rig.OtherWarehouse, lines: [(_rig.OtherProduct, 5m)]), department: StockRig.Dept2);
        posted.Status.Should().BeTrue(posted.Message);
        var otherId = posted.Data.Receipt!.Id;
        var before = Snapshot();

        var (response, _) = await CancelAsync(_rig.CancelReceipt(otherId));

        response.Status.Should().BeFalse();
        response.Message.Should().Be(StockReceiptRules.MsgNotFound);
        Snapshot().Should().Be(before);
        _rig.Base.Rows("SELECT Status FROM \"StockReceipt\"").Should().Equal("1");
        (await DetailAsync(otherId)).Status.Should().BeFalse("khách sạn 1 không đọc được phiếu của khách sạn 2");
    }

    [Fact]
    public async Task Cancel_LanHai_ErrState_KhongGhi_KhongLuuRequestId()
    {
        var id = await PostAsync(lines: [(_rig.Beer, 10m)]);
        (await CancelAsync(_rig.CancelReceipt(id, requestId: "c-1"))).Response.Status.Should().BeTrue();
        var before = Snapshot();

        var (response, _) = await CancelAsync(_rig.CancelReceipt(id, requestId: "c-2"));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("ERR-STATE");
        response.Message.Should().Be(StockReceiptRules.MsgAlreadyCancelled);
        Snapshot().Should().Be(before, "ERR-STATE không lưu theo RequestId (R-12-03-15) và không ghi dòng đối ứng lần hai");
    }

    [Fact]
    public async Task Cancel_GuiLaiCungRequestId_TraKetQuaCu_KhongGhiLanHai()
    {
        var id = await PostAsync(lines: [(_rig.Beer, 10m)]);
        var first = await CancelAsync(_rig.CancelReceipt(id, requestId: "c-1"));
        first.Response.Status.Should().BeTrue();
        var before = Snapshot();

        var again = await CancelAsync(_rig.CancelReceipt(id, requestId: "c-1"));

        again.Response.Status.Should().BeTrue(again.Response.Message);
        again.Response.Data.IsDuplicate.Should().BeTrue();
        again.Response.Data.ResultCode.Should().Be("ERR-DUP");
        Snapshot().Should().Be(before);
    }

    [Fact]
    public async Task Cancel_DocLaiTrangThaiSauKhiCoKhoa_PhieuVuaBiHuyBoiNguoiKhac_ErrState_KhongGhi()
    {
        var id = await PostAsync(lines: [(_rig.Beer, 10m)]);
        var before = Snapshot();

        var (response, _) = await CancelAsync(_rig.CancelReceipt(id), r => r.Locks.AfterProductLock = () => _rig.Base.Execute($"UPDATE \"StockReceipt\" SET Status = 2 WHERE Id = {id}"));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("ERR-STATE");
        _rig.Movements().Should().Be(before.Movements, "không ghi dòng đối ứng khi phiếu đã huỷ (R-12-03-13)");
    }

    [Fact]
    public async Task Cancel_GayTonAm_KhongChan_PhatEV13_BaoNegativeProducts()
    {
        var id = await PostAsync(lines: [(_rig.Beer, 10m)]);
        _rig.Movement(_rig.Beer, _rig.Main, 1, 8m);   // đã bán 8 ⇒ còn 2

        var (response, request) = await CancelAsync(_rig.CancelReceipt(id));

        response.Status.Should().BeTrue(response.Message + request.Errors);
        response.Data.NegativeProducts.Should().ContainSingle().Which.StockAfter.Should().Be(-8m);
        var negative = request.Events.Events.Should().ContainSingle().Subject;
        (negative.Event.CurrentStock, negative.Event.ProductId, negative.InTransaction).Should().Be((-8m, _rig.Beer, true));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cancel_ChoKhoaQuaHan_ErrBusy_KhongGhi(bool onSystemDate)
    {
        var id = await PostAsync(lines: [(_rig.Beer, 10m)]);
        var before = Snapshot();

        var (response, _) = await CancelAsync(_rig.CancelReceipt(id), r =>
        {
            r.Locks.TimeoutOnSystemDate = onSystemDate;
            r.Locks.TimeoutOnProduct = !onSystemDate;
        });

        response.Data.ResultCode.Should().Be(StockTransferRules.CodeErrBusy);
        Snapshot().Should().Be(before);
    }

    [Fact]
    public async Task Cancel_PhatEV13Loi_HoanCaGiaoDich_PhieuVanDaNhap()
    {
        var id = await PostAsync(lines: [(_rig.Beer, 10m)]);
        _rig.Movement(_rig.Beer, _rig.Main, 1, 8m);
        var before = Snapshot();

        var (response, _) = await CancelAsync(_rig.CancelReceipt(id), r => r.Events.Fail = true);

        response.Status.Should().BeFalse();
        Snapshot().Should().Be(before);
        _rig.Base.Rows("SELECT Status FROM \"StockReceipt\"").Should().Equal("1");
    }

    // ─── Đọc: chi tiết, danh sách, đếm, ô lọc, ngữ cảnh hộp ───────────────────

    [Fact]
    public async Task GetById_DongTheoThuTuGhi_TonHienTai_TenNguoiLapVaNguoiHuy()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 24m);
        var id = await PostAsync(supplier: "Công ty A", lines: [(_rig.Beer, 10m), (_rig.Peanut, 4m)]);
        await CancelAsync(_rig.CancelReceipt(id));
        var names = new Dictionary<int, string> { [StockRig.ActorId] = Actor };

        var response = await DetailAsync(id, names: names);

        response.Status.Should().BeTrue(response.Message);
        var detail = response.Data;
        (detail.Id, detail.SupplierName, detail.Status, detail.SystemDate).Should().Be((id, "Công ty A", EStockReceiptStatus.Cancelled, StockRig.Today));
        (detail.CreatedUserObject?.DisplayName, detail.CancelledUserObject?.DisplayName).Should().Be((Actor, Actor));
        detail.Lines.Select(x => (x.ProductCode, x.ProductName, x.UnitName, x.Quantity, x.CurrentStock)).Should().Equal(
            ("BIA333", "Bia 333 lon", "lon", 10m, 24m), ("LAC01", "Lạc rang", "lon", 4m, 0m));
    }

    [Fact]
    public async Task GetById_KhongCo_BaoKhongTimThay()
    {
        var response = await DetailAsync(999_999);

        response.Status.Should().BeFalse();
        response.Message.Should().Be(StockReceiptRules.MsgNotFound);
    }

    /// <summary>Gieo ba phiếu: P1 (21/11, Kho chính, Bia), P2 (22/11, Quầy bar, Lạc + Bia, «Siêu thị B»), P3 (22/11, Kho chính, Bia) rồi huỷ P3; thêm một phiếu của khách sạn 2.</summary>
    private async Task<(int P1, int P2, int P3)> SeedThreeAsync()
    {
        var p1 = await PostAsync(supplier: "Công ty A", lines: [(_rig.Beer, 10m)]);
        SetSystemDate(new DateTime(2026, 11, 22));
        var p2 = await PostAsync(_rig.Bar, "Siêu thị B", "2026-11-22", (_rig.Peanut, 2m), (_rig.Beer, 3m));
        var p3 = await PostAsync(expected: "2026-11-22", lines: [(_rig.Beer, 1m)]);
        (await CancelAsync(_rig.CancelReceipt(p3))).Response.Status.Should().BeTrue();
        _rig.SeedSystemDate(2, new DateTime(2026, 11, 22));
        (await SendAsync(_rig.Receipt(requestId: "o-1", expected: "2026-11-22", warehouseId: _rig.OtherWarehouse, lines: [(_rig.OtherProduct, 1m)]), department: StockRig.Dept2)).Response.Status.Should().BeTrue();
        return (p1, p2, p3);
    }

    private async Task<List<int>> ListAsync(StockReceiptSearchPagedCommand command, Dictionary<int, string>? names = null)
    {
        var response = await _rig.Request(names: names).Receipts.SearchPagedAsync(command);
        response.Status.Should().BeTrue(response.Message);
        return response.Data.Select(x => x.Id).ToList();
    }

    [Fact]
    public async Task SearchPaged_MacDinhIdGiamDan_ChiKhachSanDangMo_KemKhoSoDongVaHaiSanPhamDau()
    {
        var (p1, p2, p3) = await SeedThreeAsync();

        var response = await _rig.Request(names: new Dictionary<int, string> { [StockRig.ActorId] = Actor }).Receipts.SearchPagedAsync(new StockReceiptSearchPagedCommand { PageIndex = 1, PageSize = 20 });

        response.Status.Should().BeTrue(response.Message);
        response.Data.Select(x => x.Id).Should().Equal(p3, p2, p1);
        response.Total.Should().Be(3, "phiếu khách sạn 2 không hiện");
        var row = response.Data.Single(x => x.Id == p2);
        (row.WarehouseName, row.WarehouseActive, row.LineCount, row.SupplierName, row.CreatedUserObject?.DisplayName).Should().Be(("Quầy bar", true, 2, "Siêu thị B", Actor));
        row.ProductNames.Should().Equal("Lạc rang", "Bia 333 lon");
        var cancelled = response.Data.Single(x => x.Id == p3);
        (cancelled.Status, cancelled.CancelledUserObject?.DisplayName, cancelled.CancelReason).Should().Be((EStockReceiptStatus.Cancelled, Actor, "Nhập nhầm"));
    }

    [Fact]
    public async Task SearchPaged_BoLoc_TrangThai_Kho_SanPham_NhaCungCap_Ngay_Nguoi()
    {
        var (p1, p2, p3) = await SeedThreeAsync();

        (await ListAsync(new() { Status = EStockReceiptStatus.Cancelled, PageSize = 20 })).Should().Equal(p3);
        (await ListAsync(new() { Status = EStockReceiptStatus.Posted, PageSize = 20 })).Should().Equal(p2, p1);
        (await ListAsync(new() { WarehouseId = [_rig.Bar], PageSize = 20 })).Should().Equal(p2);
        (await ListAsync(new() { WarehouseId = [_rig.Bar, _rig.Main], PageSize = 20 })).Should().Equal(p3, p2, p1);
        (await ListAsync(new() { ProductId = _rig.Peanut, PageSize = 20 })).Should().Equal(p2);
        (await ListAsync(new() { SupplierName = " SIÊU ", PageSize = 20 })).Should().Equal(p2);
        (await ListAsync(new() { DateFrom = new DateOnly(2026, 11, 22), DateTo = new DateOnly(2026, 11, 22), PageSize = 20 })).Should().Equal(p3, p2);
        (await ListAsync(new() { DateTo = new DateOnly(2026, 11, 21), PageSize = 20 })).Should().Equal(p1);
        (await ListAsync(new() { CreatedUser = StockRig.ActorId, PageSize = 20 })).Should().Equal(p3, p2, p1);
        (await ListAsync(new() { CreatedUser = 424_242, PageSize = 20 })).Should().BeEmpty();
        (await ListAsync(new() { Id = p2, PageSize = 20 })).Should().Equal(p2);
    }

    [Fact]
    public async Task SearchPaged_SapVaPhanTrang()
    {
        var (p1, p2, p3) = await SeedThreeAsync();

        (await ListAsync(new() { SortBy = "Id", SortType = "asc", PageIndex = 1, PageSize = 2 })).Should().Equal(p1, p2);
        (await ListAsync(new() { SortBy = "Id", SortType = "asc", PageIndex = 2, PageSize = 2 })).Should().Equal(p3);
        (await ListAsync(new() { SortBy = "KhongCo", PageSize = 20 })).Should().Equal(p3, p2, p1);
    }

    [Fact]
    public async Task SearchPaged_BoLocSai_BaoLoi_KhongDoc()
    {
        var service = _rig.Request().Receipts;
        var bad = new[]
        {
            new StockReceiptSearchPagedCommand { Id = 0 },
            new StockReceiptSearchPagedCommand { CreatedUser = -1 },
            new StockReceiptSearchPagedCommand { ProductId = 0 },
            new StockReceiptSearchPagedCommand { WarehouseId = [0] },
            new StockReceiptSearchPagedCommand { WarehouseId = Enumerable.Range(1, 101).ToList() },
            new StockReceiptSearchPagedCommand { Status = (EStockReceiptStatus)9 },
        };

        foreach (var command in bad)
        {
            var response = await service.SearchPagedAsync(command);
            response.Status.Should().BeFalse();
            response.Message.Should().Be(StockTransferRules.MsgFilterInvalid);
            (await service.Count(command)).Status.Should().BeFalse();
        }

        var range = await service.SearchPagedAsync(new StockReceiptSearchPagedCommand { DateFrom = new DateOnly(2026, 11, 22), DateTo = new DateOnly(2026, 11, 21) });
        (range.Status, range.Message, range.Field).Should().Be((false, StockTransferRules.MsgRangeInvalid, "DateFrom"));
    }

    [Fact]
    public async Task Count_BoQuaTrangThai_TatCaBangDaNhapCongDaHuy()
    {
        await SeedThreeAsync();
        var service = _rig.Request().Receipts;

        var all = (await service.Count(new StockReceiptSearchPagedCommand { Status = EStockReceiptStatus.Cancelled })).Data;
        var bar = (await service.Count(new StockReceiptSearchPagedCommand { WarehouseId = [_rig.Bar] })).Data;

        (all.All, all.Posted, all.Cancelled).Should().Be((3, 2, 1));
        (bar.All, bar.Posted, bar.Cancelled).Should().Be((1, 1, 0));
    }

    [Fact]
    public async Task GetFilterOptions_NapSan_MoiKho_SanPhamTheoDoiKho_NguoiLapVaNguoiHuy()
    {
        await SeedThreeAsync();
        _rig.Base.SeedRaw("StockReceipt", ("HotelId", 1), ("WarehouseId", _rig.Main), ("Date", StockRig.Text(StockRig.Today)), ("Status", 1), ("CreatedDate", StockRig.Stamp), ("CreatedUser", 0));

        var response = await _rig.Request(names: new Dictionary<int, string> { [StockRig.ActorId] = Actor }).Receipts.GetFilterOptions();

        response.Status.Should().BeTrue(response.Message);
        response.Data.Warehouses.Select(x => (x.Name, x.Active)).Should().Equal(("Quầy bar", true), ("Kho cũ", false), ("Kho chính", true));
        response.Data.Products.Select(x => x.Code).Should().Equal("BIA333", "CU01", "LAC01");
        response.Data.Users.Select(x => (x.Id, x.Name)).Should().Equal((0, StockRules.SystemUserName), (StockRig.ActorId, Actor));
    }

    [Fact]
    public async Task GetFormContext_KhoDangSuDung_SanPhamTheoDoiKho_TonTungKho_BoDongTonKhong()
    {
        _rig.Movement(_rig.Beer, _rig.Main, 0, 24m);
        _rig.Movement(_rig.Beer, _rig.Bar, 0, 6m);
        _rig.Movement(_rig.Beer, _rig.Closed, 0, 5m);   // kho đã ngừng không hiện
        _rig.Movement(_rig.Peanut, _rig.Main, 0, 3m);
        _rig.Movement(_rig.Peanut, _rig.Main, 1, 3m);   // tồn 0 ⇒ bỏ

        var response = await _rig.Request().Receipts.GetFormContext();

        response.Status.Should().BeTrue(response.Message);
        var context = response.Data;
        context.SystemDate.Should().Be(StockRig.Today);
        context.Warehouses.Select(x => (x.Code, x.IsMain)).Should().Equal(("BAR", false), ("KHO_CHINH", true));
        context.Products.Select(x => (x.Code, x.UnitName)).Should().Equal(("BIA333", "lon"), ("LAC01", "lon"));
        context.Products[0].Stocks.Select(x => (x.WarehouseId, x.Quantity)).Should().Equal((_rig.Main, 24m), (_rig.Bar, 6m));
        context.Products[1].Stocks.Should().BeEmpty();
    }

    [Fact]
    public async Task GetFormContext_ChuaCoNgayHeThong_KhongNgay_KhongTon()
    {
        var response = await _rig.Request(StockRig.Dept2).Receipts.GetFormContext();

        response.Status.Should().BeTrue(response.Message);
        response.Data.SystemDate.Should().BeNull();
        response.Data.Products.Should().OnlyContain(x => x.Stocks.Count == 0);
    }

    // ─── Sổ biến động: phân loại dòng của phiếu ──────────────────────────────

    [Fact]
    public async Task SoBienDong_DongNhapLaNhapKho_DongDoiUngLaHuyNhap_CungNhomNhapHang_StockReceiptId()
    {
        var id = await PostAsync(lines: [(_rig.Beer, 10m)]);
        await CancelAsync(_rig.CancelReceipt(id));
        _rig.Movement(_rig.Beer, _rig.Main, 1, 2m);                       // xuất tay thường — KHÔNG thuộc nhóm Nhập hàng
        var service = _rig.Request().Service;

        var receive = await service.SearchPagedAsync(new StockMovementSearchPagedCommand { OperationGroup = [(int)EStockOperationGroup.Receive], PageSize = 50 });
        var chips = (await service.Count(new StockMovementSearchPagedCommand { PageSize = 50 })).Data;

        receive.Status.Should().BeTrue(receive.Message);
        receive.Data.Select(x => (x.Type, x.Operation, x.StockReceiptId)).Should().BeEquivalentTo(new[]
        {
            (EStockMovementType.Import, (EStockOperation?)EStockOperation.Receive, (int?)id),
            (EStockMovementType.Export, (EStockOperation?)EStockOperation.ReceiptCancelled, (int?)id),
        });
        chips.Single(x => x.Status == EStockOperationGroup.Receive).Count.Should().Be(2);
    }
}
