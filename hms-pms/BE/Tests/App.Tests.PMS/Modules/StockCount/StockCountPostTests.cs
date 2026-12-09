using System.Data;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Stock;

namespace App.Tests.PMS.Modules.StockCount;

/// <summary>
/// HÀNH VI của K61 Ghi phiếu + Xác nhận tồn mới (F-12-04, A-132 DEV CHỐT 1, 3, 4, 9): dòng Điều chỉnh đúng dấu / kho / ngày / người, CF-21 từng dòng ⇒ Chờ duyệt, phiếu qua ngày bị chặn gửi duyệt,
/// «ghi dở dang» khi tồn đổi, khoá theo thứ tự TimeSystem → StockCount → Product (ProductId TĂNG DẦN — A-125), RequestId ERR-DUP, IDOR khách sạn 2.
/// </summary>
public sealed class StockCountPostTests : IDisposable
{
    private readonly StockCountRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Post_TrongNguong_GhiMotDongDieuChinh_DungDauKhoNgayNguoi_PhieuDaGhi()
    {
        _rig.Stock.Movement(_rig.Stock.Beer, _rig.Stock.Main, 0, 24m);
        var id = _rig.Count();
        var line = _rig.Line(id, _rig.Stock.Beer, expected: 24m, counted: 22m);
        var request = _rig.Request();

        var result = await request.Service.Post(_rig.Post(id));

        Assert.True(result.Status, result.Message + request.Errors);
        Assert.Equal(EStockCountStatus.Posted, result.Data.Status);
        Assert.Equal(1, result.Data.PostedCount);
        var movement = Assert.Single(_rig.Adjustments());
        Assert.Equal(-2m, movement.Quantity);                                // R-12-04-27: lệch có dấu, âm giảm tồn
        Assert.Equal(_rig.Stock.Main, movement.WarehouseId);
        Assert.Equal(StockRig.Today, movement.Date);                         // NGÀY HỆ THỐNG lúc ghi
        Assert.Equal(StockCountRig.Creator, movement.CreatedUser);
        Assert.Null(movement.ReferenceTransactionItemId);
        Assert.StartsWith($"Phiếu kiểm kê {id}. Kiểm kê cuối tháng", movement.Note);   // R-12-04-28
        var saved = Assert.Single(_rig.Lines(id));
        Assert.Equal(line, saved.Id);
        Assert.Equal(EStockCountLineResult.Posted, saved.Result);
        Assert.Equal(-2m, saved.Difference);
        Assert.Equal(24m, saved.StockAtPosting);
        Assert.Equal(movement.Id, saved.StockMovementId);
        Assert.Equal(EStockCountStatus.Posted, _rig.Read(id)!.Status);
        Assert.All(request.Transaction.Levels, x => Assert.Equal(IsolationLevel.ReadCommitted, x));
    }

    [Fact]
    public async Task Post_KhoaDungThuTu_TimeSystemTruoc_PhieuSau_SanPhamTangDan_MoiSanPhamMotGiaoDich()
    {
        var id = _rig.Count();
        _rig.Line(id, _rig.Water, expected: 0m, counted: 1m);      // Id sản phẩm LỚN thêm TRƯỚC
        _rig.Line(id, _rig.Stock.Beer, expected: 0m, counted: 2m); // Id sản phẩm NHỎ thêm SAU
        var request = _rig.Request();

        var result = await request.Service.Post(_rig.Post(id));

        Assert.True(result.Status, result.Message + request.Errors);
        Assert.Equal(
        [
            "date:65:tx=True", $"count:{id}:tx=True",                                                     // giao dịch đầu phiếu
            "date:65:tx=True", $"count:{id}:tx=True", $"product:{_rig.Stock.Beer}:65:tx=True",            // sản phẩm Id nhỏ trước (A-125)
            "date:65:tx=True", $"count:{id}:tx=True", $"product:{_rig.Water}:65:tx=True",
            "date:65:tx=True", $"count:{id}:tx=True",                                                     // tính trạng thái
        ], request.Journal);
        Assert.Equal(4, request.Transaction.Levels.Count);
        Assert.Equal(2, _rig.Adjustments().Count);
    }

    [Fact]
    public async Task Post_CoDongVuotNguong_CaPhieuChoDuyet_KhongGhiDongKhoNao()
    {
        _rig.Threshold(10000m);
        var id = _rig.Count();
        _rig.Line(id, _rig.Coke, expected: 0m, counted: 2m, unitPrice: 15000m);   // 30.000 > 10.000 ⇒ vượt
        _rig.Line(id, _rig.Water, expected: 0m, counted: 1m, unitPrice: 5000m);   // 5.000 ≤ 10.000 — không vượt nhưng CŨNG không ghi (R-12-04-23)

        var result = await _rig.Request().Service.Post(_rig.Post(id));

        Assert.True(result.Status, result.Message);
        Assert.True(result.Data.MovedToPending);
        Assert.Empty(_rig.Adjustments());
        var row = _rig.Read(id)!;
        Assert.Equal(EStockCountStatus.PendingApproval, row.Status);
        Assert.Equal(StockCountRig.Creator, row.SubmittedUser);
        Assert.Equal(10000m, row.ThresholdAtSubmit);
        Assert.All(_rig.Lines(id), x => Assert.Equal(EStockCountLineResult.NotPosted, x.Result));
        Assert.Contains(_rig.LogActions(), x => x.StartsWith("PostStockCount:", StringComparison.Ordinal) && x.Contains("Chờ duyệt", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Post_GiaTriLechBangNguong_KhongVuot_GhiNgay()
    {
        _rig.Threshold(30000m);
        var id = _rig.Count();
        _rig.Line(id, _rig.Coke, expected: 0m, counted: 2m, unitPrice: 15000m);   // = 30.000 ⇒ KHÔNG vượt (R-12-04-22)

        var result = await _rig.Request().Service.Post(_rig.Post(id));

        Assert.True(result.Status, result.Message);
        Assert.False(result.Data.MovedToPending);
        Assert.Single(_rig.Adjustments());
        Assert.Equal(EStockCountStatus.Posted, _rig.Read(id)!.Status);
    }

    [Fact]
    public async Task Post_PhieuQuaNgay_CoDongVuotNguong_ChanGuiDuyet_KhongDoiGi()
    {
        _rig.Threshold(0m);
        var id = _rig.Count(countDate: StockRig.Today.AddDays(-1));
        _rig.Line(id, _rig.Coke, expected: 0m, counted: 1m, unitPrice: 15000m);
        var before = _rig.Read(id)!;

        var result = await _rig.Request().Service.Post(_rig.Post(id));

        Assert.False(result.Status);
        Assert.Equal(StockCountRules.CodeSubmitAfterDay, result.Data.ResultCode);
        Assert.Equal(StockCountRules.SubmitAfterDayMessage(StockRig.Today.AddDays(-1)), result.Message);
        var after = _rig.Read(id)!;
        Assert.Equal(EStockCountStatus.Draft, after.Status);
        Assert.Equal(before.UpdatedDate, after.UpdatedDate);                 // không đổi UpdatedDate (R-12-04-24)
        Assert.Empty(_rig.Adjustments());
        Assert.Equal(0, _rig.Stock.Requests());                             // từ chối không lưu theo RequestId
    }

    [Fact]
    public async Task Post_PhieuQuaNgay_KhongDatNguong_VanGhiDuoc()
    {
        var id = _rig.Count(countDate: StockRig.Today.AddDays(-1));
        _rig.Line(id, _rig.Coke, expected: 0m, counted: 1m, unitPrice: 15000m);

        var result = await _rig.Request().Service.Post(_rig.Post(id));

        Assert.True(result.Status, result.Message);
        Assert.Single(_rig.Adjustments());
    }

    [Fact]
    public async Task Post_TonDoiSauKhiDem_DongTonDaDoi_KhongGhi_PhieuGiuNhap_RoiXacNhanTonMoiThiGhi()
    {
        _rig.Stock.Movement(_rig.Stock.Beer, _rig.Stock.Main, 0, 24m);
        var id = _rig.Count();
        var lineId = _rig.Line(id, _rig.Stock.Beer, expected: 24m, counted: 22m);
        _rig.Stock.Movement(_rig.Stock.Beer, _rig.Stock.Main, 1, 1m);      // bán 1 sau lúc bắt đầu đếm ⇒ tồn 23

        var first = await _rig.Request().Service.Post(_rig.Post(id, "post-a"));

        Assert.True(first.Status, first.Message);
        Assert.Equal(1, first.Data.StockChangedCount);
        Assert.Empty(_rig.Adjustments());
        var line = Assert.Single(_rig.Lines(id));
        Assert.Equal(EStockCountLineResult.StockChanged, line.Result);
        Assert.Equal(23m, line.StockAtPosting);
        Assert.Contains("đã đổi từ 24 sang 23", line.ResultMessage);
        Assert.Equal(EStockCountStatus.Draft, _rig.Read(id)!.Status);        // kết cục «ghi dở dang» (R-12-04-33)
        Assert.Contains(_rig.LogActions(), x => x.StartsWith("PostStockCount:", StringComparison.Ordinal) && x.Contains("ghi dở dang", StringComparison.Ordinal));

        // Đếm mù: dòng Tồn đã đổi được lộ tồn lúc bắt đầu đếm + tồn lúc ghi (M5 cần).
        var shown = await _rig.Request().Service.SearchLines(new StockCountLineSearchCommand { StockCountId = id, PageIndex = 1, PageSize = 50 });
        Assert.False(Assert.Single(shown.Data).StockHidden);

        var confirm = _rig.Post(id, "confirm-a");
        confirm.Lines = [new StockCountExpectedStockItem { LineId = lineId, ExpectedStock = 23m }];
        var second = await _rig.Request().Service.ConfirmPost(confirm);

        Assert.True(second.Status, second.Message);
        Assert.Equal(EStockCountStatus.Posted, second.Data.Status);
        Assert.Equal(-1m, Assert.Single(_rig.Adjustments()).Quantity);      // 22 − 23
        Assert.Equal(23m, Assert.Single(_rig.Lines(id)).ExpectedStock);     // ExpectedStock lưu theo lệnh (R-12-04-34)
    }

    [Fact]
    public async Task Post_GuiLaiCungRequestId_TraKetQuaCu_KhongGhiLanHai()
    {
        var id = _rig.Count();
        _rig.Line(id, _rig.Stock.Beer, expected: 0m, counted: 3m);
        var command = _rig.Post(id, "dup-post");

        var first = await _rig.Request().Service.Post(command);
        var again = await _rig.Request().Service.Post(command);
        command.ExpectedDate = null;                                         // R-12-04-38: tra RequestId TRƯỚC khi so ExpectedDate
        var lost = await _rig.Request().Service.Post(command);

        Assert.True(first.Status, first.Message);
        Assert.True(again.Status);
        Assert.True(again.Data.IsDuplicate);
        Assert.Equal(CommandRequestGuard.CodeDuplicate, again.Data.ResultCode);
        Assert.True(lost.Data.IsDuplicate, lost.Message);
        Assert.Single(_rig.Adjustments());
    }

    [Fact]
    public async Task Post_LechVuotGioiHanMotDongKho_GiuChuaGhi_DongKhacVanGhi()
    {
        _rig.Stock.Movement(_rig.Stock.Beer, _rig.Stock.Main, 1, 5m);   // tồn −5
        var id = _rig.Count();
        _rig.Line(id, _rig.Stock.Beer, expected: -5m, counted: 9999999.999m);   // lệch 10,000,004.999 > giới hạn
        _rig.Line(id, _rig.Water, expected: 0m, counted: 4m);

        var result = await _rig.Request().Service.Post(_rig.Post(id));

        Assert.True(result.Status, result.Message);
        Assert.Equal(1, result.Data.NotPostedCount);
        var lines = _rig.Lines(id);
        Assert.Equal(StockCountRules.MsgQuantityLimit, lines.Single(x => x.ProductId == _rig.Stock.Beer).ResultMessage);
        Assert.Null(lines.Single(x => x.ProductId == _rig.Stock.Beer).StockAtPosting);   // A-139 (3): dòng còn Chưa ghi không lưu tồn (đếm mù)
        Assert.Equal(EStockCountLineResult.Posted, lines.Single(x => x.ProductId == _rig.Water).Result);
        Assert.Equal(EStockCountStatus.Draft, _rig.Read(id)!.Status);
    }

    [Fact]
    public async Task Post_SanPhamTatTheoDoiKho_DongBoQua_TinhNhuXong()
    {
        var id = _rig.Count();
        _rig.Line(id, _rig.Stock.Untracked, expected: 0m, counted: 1m);

        var result = await _rig.Request().Service.Post(_rig.Post(id));

        Assert.True(result.Status, result.Message);
        Assert.Equal(EStockCountLineResult.Skipped, Assert.Single(_rig.Lines(id)).Result);
        Assert.Empty(_rig.Adjustments());
        Assert.Equal(EStockCountStatus.Posted, _rig.Read(id)!.Status);
    }

    [Fact]
    public async Task Post_DongThieuSoDem_TuChoiDuoiDong_KhongGhiGi()
    {
        var id = _rig.Count();
        var lineId = _rig.Line(id, _rig.Stock.Beer, expected: 0m, counted: null);

        var result = await _rig.Request().Service.Post(_rig.Post(id));

        Assert.False(result.Status);
        Assert.Equal(StockCountRules.CodeCountInvalid, result.Data.ResultCode);
        Assert.Equal(lineId, Assert.Single(result.Data.Lines).LineId);
        Assert.Equal(StockCountRules.MsgCountRequired, result.Message);
        Assert.Empty(_rig.Adjustments());
    }

    [Fact]
    public async Task Post_MangTonTrongLenh_TuChoi_ChiXacNhanTonMoiDuocMang()
    {
        var id = _rig.Count();
        var lineId = _rig.Line(id, _rig.Stock.Beer, expected: 0m, counted: 1m);
        var command = _rig.Post(id);
        command.Lines = [new StockCountExpectedStockItem { LineId = lineId, ExpectedStock = 5m }];

        var result = await _rig.Request().Service.Post(command);

        Assert.False(result.Status);
        Assert.Equal(StockCountRules.MsgPostNoExpected, result.Message);
        Assert.Empty(_rig.Adjustments());
    }

    [Fact]
    public async Task Post_MocSuaDaDoi_ErrState_LuuTheoRequestId_KhongGhi()
    {
        var id = _rig.Count(updated: "2026-11-21 09:00:00");
        _rig.Line(id, _rig.Stock.Beer, expected: 0m, counted: 1m);
        var command = _rig.Post(id, "stale");
        command.ExpectedUpdatedDate = new DateTime(2026, 11, 21, 8, 59, 0);

        var result = await _rig.Request().Service.Post(command);
        var again = await _rig.Request().Service.Post(command);

        Assert.False(result.Status);
        Assert.Equal(CommandRequestGuard.CodeErrState, result.Data.ResultCode);
        Assert.Equal(StockCountRules.StateChangedMessage(id, EStockCountStatus.Draft), result.Message);
        Assert.Equal(1, _rig.Stock.Requests());                              // ERR-STATE lưu theo RequestId
        Assert.Equal(result.Message, again.Message);
        Assert.Empty(_rig.Adjustments());
    }

    [Fact]
    public async Task Post_NgayHeThongDaDoi_ErrDay_KhongLuu_KhongGhi()
    {
        var id = _rig.Count();
        _rig.Line(id, _rig.Stock.Beer, expected: 0m, counted: 1m);

        var result = await _rig.Request().Service.Post(_rig.Post(id, expectedDate: "2026-11-20"));

        Assert.False(result.Status);
        Assert.Equal("ERR-DAY", result.Data.ResultCode);
        Assert.Equal(StockRig.Today, result.Data.SystemDate);
        Assert.Equal(0, _rig.Stock.Requests());
        Assert.Empty(_rig.Adjustments());
    }

    [Fact]
    public async Task Post_ThieuExpectedDate_ErrInput_TruocKhiKhoa()
    {
        var id = _rig.Count();
        _rig.Line(id, _rig.Stock.Beer, expected: 0m, counted: 1m);
        var request = _rig.Request();

        var result = await request.Service.Post(_rig.Post(id, expectedDate: null));

        Assert.Equal("ERR-INPUT", result.Data.ResultCode);
        Assert.Empty(request.Journal);
    }

    [Fact]
    public async Task Post_PhieuCuaKhachSan2_KhongTonTai_KhongGhi()
    {
        var other = _rig.Count(hotelId: 2);
        _rig.Line(other, _rig.Stock.OtherProduct, expected: 0m, counted: 5m, hotelId: 2);
        var command = new PostStockCountCommand { Id = other, ExpectedStatus = EStockCountStatus.Draft, ExpectedDate = StockCountRig.TodayText, RequestId = "idor" };

        var result = await _rig.Request().Service.Post(command);

        Assert.False(result.Status);
        Assert.Equal(StockCountRules.CodeNotFound, result.Data.ResultCode);
        Assert.Empty(_rig.Adjustments());
        Assert.Equal(EStockCountStatus.Draft, _rig.Read(other)!.Status);
    }

    [Fact]
    public async Task Post_ChoKhoaQuaHan_ErrBusy_KhongLuu()
    {
        var id = _rig.Count();
        _rig.Line(id, _rig.Stock.Beer, expected: 0m, counted: 1m);
        var request = _rig.Request();
        request.Locks.TimeoutOnSystemDate = true;

        var result = await request.Service.Post(_rig.Post(id));

        Assert.Equal("ERR-BUSY", result.Data.ResultCode);
        Assert.Equal(0, _rig.Stock.Requests());
    }

    [Fact]
    public async Task ConfirmPost_DongChuaGhi_ErrInput_KhongLoTon_KhongDoiKetQua()
    {
        _rig.Stock.Movement(_rig.Stock.Beer, _rig.Stock.Main, 0, 24m);
        var id = _rig.Count();
        var lineId = _rig.Line(id, _rig.Stock.Beer, expected: 24m, counted: 20m);
        var command = _rig.Post(id, "probe");
        command.Lines = [new StockCountExpectedStockItem { LineId = lineId, ExpectedStock = 24m }];   // dò tồn sổ của dòng chưa ghi (A-139 (1))

        var result = await _rig.Request().Service.ConfirmPost(command);

        Assert.False(result.Status);
        Assert.Equal("ERR-INPUT", result.Data.ResultCode);
        Assert.Equal(StockCountRules.MsgConfirmInvalid, result.Message);
        Assert.Empty(result.Data.Lines);
        var line = Assert.Single(_rig.Lines(id));
        Assert.Equal(EStockCountLineResult.NotPosted, line.Result);
        Assert.Null(line.StockAtPosting);
        Assert.Empty(_rig.Adjustments());
    }

    [Fact]
    public async Task ConfirmPost_TonKhacTonLucGhiDaHien_HoacSaiDang_ErrInput()
    {
        var id = _rig.Count();
        var lineId = _rig.Line(id, _rig.Stock.Beer, expected: 24m, counted: 20m, result: EStockCountLineResult.StockChanged, stockAtPosting: 23m);
        var other = _rig.Post(id, "c-1");
        other.Lines = [new StockCountExpectedStockItem { LineId = lineId, ExpectedStock = 22m }];
        var scale = _rig.Post(id, "c-2");
        scale.Lines = [new StockCountExpectedStockItem { LineId = lineId, ExpectedStock = 23.0001m }];

        var wrong = await _rig.Request().Service.ConfirmPost(other);
        var bad = await _rig.Request().Service.ConfirmPost(scale);

        Assert.Equal(StockCountRules.MsgConfirmInvalid, wrong.Message);
        Assert.Equal(StockCountRules.MsgExpectedStockInvalid, bad.Message);
        Assert.Equal(24m, Assert.Single(_rig.Lines(id)).ExpectedStock);
    }

    [Fact]
    public async Task Post_DongDoiGiuaGiaoDichDauPhieuVaGiaoDichDong_KhongGhi_BaoCanXemLai()
    {
        _rig.Threshold(10000m);
        var id = _rig.Count();
        var lineId = _rig.Line(id, _rig.Coke, expected: 0m, counted: 0m, unitPrice: 15000m);   // lúc xét CF-21: lệch 0 ⇒ không vượt
        var request = _rig.Request();
        // Tab thứ hai Lưu nháp chen vào SAU giao dịch đầu phiếu (lần khoá phiếu thứ hai = giao dịch của dòng): số đếm 100 ⇒ lệch 1.500.000 > CF-21.
        request.CountLock.AfterLock = call =>
        {
            if (call == 2) _rig.Stock.Base.Execute($"UPDATE \"StockCountLine\" SET \"CountedQuantity\" = '100.0' WHERE \"Id\" = {lineId}");
        };

        var result = await request.Service.Post(_rig.Post(id));

        Assert.True(result.Status, result.Message + request.Errors);
        Assert.Equal(1, result.Data.NeedsReviewCount);
        Assert.True(Assert.Single(result.Data.Lines).NeedsReview);
        Assert.Empty(_rig.Adjustments());                                       // A-139 (2): giá trị chưa qua CF-21 KHÔNG được ghi
        Assert.Equal(EStockCountLineResult.NotPosted, Assert.Single(_rig.Lines(id)).Result);
        Assert.Equal(EStockCountStatus.Draft, _rig.Read(id)!.Status);
    }
}
