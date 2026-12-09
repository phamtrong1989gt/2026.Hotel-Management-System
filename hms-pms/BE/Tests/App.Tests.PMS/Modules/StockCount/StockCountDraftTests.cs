using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Stock;

namespace App.Tests.PMS.Modules.StockCount;

/// <summary>
/// HÀNH VI của K60 Lập phiếu, thao tác con (Lưu nháp · Thêm dòng · Thêm mọi sản phẩm · Bỏ dòng · Lấy lại tồn) và K62 Xoá phiếu nháp (F-12-04; A-132 DEV CHỐT 1, 5, 9):
/// đếm mù, so sánh-rồi-ghi (ERR-STATE lưu), xoá thật, IDOR khách sạn 2, RequestId.
/// </summary>
public sealed class StockCountDraftTests : IDisposable
{
    private readonly StockCountRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private CreateStockCountCommand Create(string requestId = "create-1", int? warehouseId = -1, string? reason = "Kiểm kê cuối tháng", int? productId = null, string? expected = StockCountRig.TodayText) => new()
    {
        WarehouseId = warehouseId == -1 ? _rig.Stock.Main : warehouseId, Reason = reason, ProductId = productId, ExpectedDate = expected, RequestId = requestId,
    };

    [Fact]
    public async Task Create_ThanhCong_PhieuNhap_NgayHeThong_CoDongSanPham_NhatKy_GuiLaiTraPhieuCu()
    {
        _rig.Stock.Movement(_rig.Coke, _rig.Stock.Main, 0, 12m);

        var first = await _rig.Request().Service.Create(Create(productId: _rig.Coke));
        var again = await _rig.Request().Service.Create(Create(productId: _rig.Coke));

        Assert.True(first.Status, first.Message);
        var row = _rig.Read(first.Data.Id)!;
        Assert.Equal(EStockCountStatus.Draft, row.Status);
        Assert.Equal(StockRig.Today, row.CountDate);
        Assert.Equal(StockCountRig.Creator, row.CreatedUser);
        var line = Assert.Single(_rig.Lines(row.Id));
        Assert.Equal(12m, line.ExpectedStock);
        Assert.Equal(15000m, line.UnitPrice);                                // R-12-04-14 chép giá bán
        Assert.True(again.Data.IsDuplicate);
        Assert.Equal(first.Data.Id, again.Data.Id);
        Assert.Equal(1, _rig.Stock.Base.Count("SELECT COUNT(*) FROM \"StockCount\""));
        Assert.Contains(_rig.LogActions(), x => x.StartsWith("CreateStockCount:", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(null, "Kiểm", "Vui lòng chọn kho.")]
    [InlineData(-2, "Kiểm", "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng")]   // kho khách sạn 2
    [InlineData(-3, "Kiểm", "Kho không thuộc khách sạn này hoặc đã ngừng sử dụng")]   // kho đã ngừng
    [InlineData(-1, "   ", "Vui lòng nhập lý do kiểm kê.")]
    public async Task Create_KhoHoacLyDoSai_TuChoiDuoiO_KhongTaoPhieu(int? warehouse, string reason, string message)
    {
        var warehouseId = warehouse switch { -2 => _rig.Stock.OtherWarehouse, -3 => _rig.Stock.Closed, -1 => _rig.Stock.Main, _ => (int?)null };

        var result = await _rig.Request().Service.Create(Create(warehouseId: warehouseId, reason: reason));

        Assert.False(result.Status);
        Assert.Equal(message, result.Message);
        Assert.Equal(0, _rig.Stock.Base.Count("SELECT COUNT(*) FROM \"StockCount\""));
        Assert.Equal(0, _rig.Stock.Requests());
    }

    [Fact]
    public async Task Create_LyDoQua400_TuChoi()
    {
        var result = await _rig.Request().Service.Create(Create(reason: new string('a', 401)));

        Assert.Equal(StockCountRules.MsgReasonTooLong, result.Message);
    }

    [Fact]
    public async Task DemMu_PhieuNhap_KhongTraTonSo_PhieuChoDuyetThiCoTonHienTai()
    {
        _rig.Stock.Movement(_rig.Stock.Beer, _rig.Stock.Main, 0, 24m);
        var draft = _rig.Count();
        _rig.Line(draft, _rig.Stock.Beer, expected: 24m, counted: 20m);
        var pending = _rig.Count(EStockCountStatus.PendingApproval, threshold: 0m);
        _rig.Line(pending, _rig.Stock.Beer, expected: 25m, counted: 20m);
        var service = _rig.Request().Service;

        var blind = Assert.Single((await service.SearchLines(new StockCountLineSearchCommand { StockCountId = draft, PageIndex = 1, PageSize = 50 })).Data);
        var review = Assert.Single((await service.SearchLines(new StockCountLineSearchCommand { StockCountId = pending, PageIndex = 1, PageSize = 50 })).Data);
        var list = (await service.SearchPagedAsync(new StockCountSearchPagedCommand { PageIndex = 1, PageSize = 50 })).Data;

        Assert.True(blind.StockHidden);                                     // DEV CHỐT 1
        Assert.Null(blind.ExpectedStock);
        Assert.Null(blind.ExpectedDifference);
        Assert.Null(blind.DifferenceValue);
        Assert.Null(blind.OverThreshold);
        Assert.Equal(20m, blind.CountedQuantity);
        Assert.Null(list.Single(x => x.Id == draft).DiffLineCount);
        Assert.False(review.StockHidden);
        Assert.Equal(25m, review.ExpectedStock);
        Assert.Equal(24m, review.CurrentStock);                             // R-12-06-10: tồn hiện tại
        Assert.True(review.StockDiffers);
        Assert.Equal(-4m, review.CurrentDifference);
        Assert.Equal(1, list.Single(x => x.Id == pending).DiffLineCount);
    }

    [Fact]
    public async Task AddLine_ThemDong_KhongTraTon_ThemLanHaiBiChan_SanPhamKhongTheoDoiBiChan()
    {
        _rig.Stock.Movement(_rig.Coke, _rig.Stock.Main, 0, 7m);
        var id = _rig.Count();

        var added = await _rig.Request().Service.AddLine(Add(id, _rig.Coke, "add-1"));
        var twice = await _rig.Request().Service.AddLine(Add(id, _rig.Coke, "add-2"));
        var untracked = await _rig.Request().Service.AddLine(Add(id, _rig.Stock.Untracked, "add-3"));

        Assert.True(added.Status, added.Message);
        Assert.Equal(7m, Assert.Single(_rig.Lines(id)).ExpectedStock);
        Assert.Equal(StockCountRules.MsgLineDuplicate, twice.Message);
        Assert.Equal("Sản phẩm không theo dõi kho", untracked.Message);
        Assert.Single(_rig.Lines(id));
        Assert.True(_rig.Read(id)!.UpdatedDate is not null);
    }

    [Fact]
    public async Task AddAllLines_ChiSanPhamTheoDoiKho_CuaKhachSanDangMo_KeCaDaNgung()
    {
        var id = _rig.Count();

        var result = await _rig.Request().Service.AddAllLines(_rig.State<StockCountStateCommand>(id, "all-1"));

        Assert.True(result.Status, result.Message);
        var products = _rig.Lines(id).Select(x => x.ProductId).ToHashSet();
        Assert.Contains(_rig.Stock.Stopped, products);                       // R-12-04-10: mọi Status
        Assert.DoesNotContain(_rig.Stock.Untracked, products);
        Assert.DoesNotContain(_rig.Stock.OtherProduct, products);
        Assert.Equal(products.Count, result.Data.AddedCount);
    }

    [Fact]
    public async Task SaveDraft_LuuSoDemVaGhiChu_MocMoiLonHon_MocCuThiErrState()
    {
        var id = _rig.Count();
        var lineId = _rig.Line(id, _rig.Stock.Beer, expected: 0m, counted: null);
        var command = _rig.State<SaveStockCountDraftCommand>(id, "draft-1");
        command.Lines = [new StockCountDraftLineItem { LineId = lineId, CountedQuantity = 12.5m, Note = "  tủ phòng 101 " }];

        var saved = await _rig.Request().Service.SaveDraft(command);
        var stale = _rig.State<SaveStockCountDraftCommand>(id, "draft-2");
        stale.ExpectedUpdatedDate = null;                                     // màn còn giữ mốc cũ (trước lần lưu)
        stale.Lines = [new StockCountDraftLineItem { LineId = lineId, CountedQuantity = 99m }];
        var conflict = await _rig.Request().Service.SaveDraft(stale);

        Assert.True(saved.Status, saved.Message);
        var line = Assert.Single(_rig.Lines(id));
        Assert.Equal(12.5m, line.CountedQuantity);
        Assert.Equal("tủ phòng 101", line.Note);
        Assert.Equal(saved.Data.UpdatedDate, _rig.Read(id)!.UpdatedDate);
        Assert.False(conflict.Status);
        Assert.Equal(CommandRequestGuard.CodeErrState, conflict.Data.ResultCode);
        Assert.Equal(12.5m, Assert.Single(_rig.Lines(id)).CountedQuantity);
    }

    [Fact]
    public async Task SaveDraft_SoDemSaiHoacDongLapLai_TuChoi_KhongDoiDongNao()
    {
        var id = _rig.Count();
        var a = _rig.Line(id, _rig.Stock.Beer, expected: 0m, counted: 1m);
        var b = _rig.Line(id, _rig.Water, expected: 0m, counted: 1m);
        var bad = _rig.State<SaveStockCountDraftCommand>(id, "bad-1");
        bad.Lines = [new StockCountDraftLineItem { LineId = a, CountedQuantity = 5m }, new StockCountDraftLineItem { LineId = b, CountedQuantity = 1.0001m }];
        var repeated = _rig.State<SaveStockCountDraftCommand>(id, "bad-2");
        repeated.Lines = [new StockCountDraftLineItem { LineId = a, CountedQuantity = 2m }, new StockCountDraftLineItem { LineId = a, CountedQuantity = 2m }];

        var invalid = await _rig.Request().Service.SaveDraft(bad);
        var twice = await _rig.Request().Service.SaveDraft(repeated);

        Assert.Equal(StockCountRules.MsgCountInvalid, invalid.Message);
        Assert.Equal(b, Assert.Single(invalid.Data.Lines).LineId);
        Assert.Equal(StockCountRules.MsgLineRepeated, twice.Message);
        Assert.All(_rig.Lines(id), x => Assert.Equal(1m, x.CountedQuantity));
    }

    [Fact]
    public async Task RemoveLine_ConLaiMoiDongDaXong_PhieuSangDaGhi()
    {
        var id = _rig.Count();
        _rig.Line(id, _rig.Stock.Beer, expected: 3m, counted: 3m, result: EStockCountLineResult.Matched, stockAtPosting: 3m);
        var open = _rig.Line(id, _rig.Water, expected: 0m, counted: null);
        var command = _rig.State<RemoveStockCountLineCommand>(id, "remove-1");
        command.LineId = open;

        var result = await _rig.Request().Service.RemoveLine(command);

        Assert.True(result.Status, result.Message);
        Assert.Equal(EStockCountStatus.Posted, _rig.Read(id)!.Status);      // R-12-04-19
        Assert.Single(_rig.Lines(id));
    }

    [Fact]
    public async Task Delete_PhieuNhapChuaGhi_XoaThat_PhieuCoDongDaXong_TuChoi()
    {
        var empty = _rig.Count();
        _rig.Line(empty, _rig.Stock.Beer, expected: 0m, counted: 1m);
        var partial = _rig.Count();
        _rig.Line(partial, _rig.Stock.Beer, expected: 0m, counted: 0m, result: EStockCountLineResult.Matched, stockAtPosting: 0m);
        _rig.Line(partial, _rig.Water, expected: 0m, counted: 1m);

        var deleted = await _rig.Request().Service.Delete(_rig.State<StockCountStateCommand>(empty, "delete-1"));
        var kept = await _rig.Request().Service.Delete(_rig.State<StockCountStateCommand>(partial, "delete-2"));

        Assert.True(deleted.Status, deleted.Message);
        Assert.Null(_rig.Read(empty));                                       // xoá THẬT (DEV CHỐT 5)
        Assert.Empty(_rig.Lines(empty));
        Assert.Contains(_rig.LogActions(), x => x.StartsWith("DeleteStockCount:", StringComparison.Ordinal));
        Assert.Equal(StockCountRules.CodeDeleteNotAllowed, kept.Data.ResultCode);
        Assert.NotNull(_rig.Read(partial));
    }

    [Fact]
    public async Task Idor_PhieuKhachSan2_KhongDocKhongSuaKhongXoa()
    {
        var other = _rig.Count(hotelId: 2);
        var line = _rig.Line(other, _rig.Stock.OtherProduct, expected: 0m, counted: 1m, hotelId: 2);
        var service = _rig.Request().Service;
        var draft = new SaveStockCountDraftCommand { Id = other, ExpectedStatus = EStockCountStatus.Draft, RequestId = "x-1", Lines = [new StockCountDraftLineItem { LineId = line, CountedQuantity = 50m }] };

        var read = await service.GetById(other);
        var lines = await service.SearchLines(new StockCountLineSearchCommand { StockCountId = other, PageIndex = 1, PageSize = 50 });
        var save = await service.SaveDraft(draft);
        var delete = await service.Delete(new StockCountStateCommand { Id = other, ExpectedStatus = EStockCountStatus.Draft, RequestId = "x-2" });

        Assert.False(read.Status);
        Assert.False(lines.Status);
        Assert.Equal(StockCountRules.CodeNotFound, save.Data.ResultCode);
        Assert.Equal(StockCountRules.CodeNotFound, delete.Data.ResultCode);
        Assert.Equal(1m, Assert.Single(_rig.Lines(other)).CountedQuantity);
        Assert.NotNull(_rig.Read(other));
    }

    [Fact]
    public async Task RefreshStock_TinhLaiTonVaGia_KhongDoiSoDem()
    {
        _rig.Stock.Movement(_rig.Coke, _rig.Stock.Main, 0, 9m);
        var id = _rig.Count();
        _rig.Line(id, _rig.Coke, expected: 1m, counted: 4m, unitPrice: 1m);

        var result = await _rig.Request().Service.RefreshStock(_rig.State<StockCountStateCommand>(id, "refresh-1"));

        Assert.True(result.Status, result.Message);
        var line = Assert.Single(_rig.Lines(id));
        Assert.Equal(9m, line.ExpectedStock);
        Assert.Equal(15000m, line.UnitPrice);
        Assert.Equal(4m, line.CountedQuantity);
    }

    [Fact]
    public async Task DanhSach_LocTrangThaiVaKho_TuNgayLonHonDenNgay_TuChoi()
    {
        _rig.Count();
        _rig.Count(EStockCountStatus.PendingApproval, threshold: 0m);
        _rig.Count(warehouseId: _rig.Stock.Bar);
        var service = _rig.Request().Service;

        var pending = await service.SearchPagedAsync(new StockCountSearchPagedCommand { Status = [EStockCountStatus.PendingApproval], PageIndex = 1, PageSize = 50 });
        var bar = await service.SearchPagedAsync(new StockCountSearchPagedCommand { WarehouseId = [_rig.Stock.Bar], PageIndex = 1, PageSize = 50 });
        var otherHotel = await service.SearchPagedAsync(new StockCountSearchPagedCommand { WarehouseId = [_rig.Stock.OtherWarehouse], PageIndex = 1, PageSize = 50 });
        var range = await service.SearchPagedAsync(new StockCountSearchPagedCommand { DateFrom = new DateOnly(2026, 11, 22), DateTo = new DateOnly(2026, 11, 21), PageIndex = 1, PageSize = 50 });
        var chips = await service.Count(new StockCountSearchPagedCommand { Status = [EStockCountStatus.PendingApproval] });
        var review = await service.SearchReview(new StockCountSearchPagedCommand { PageIndex = 1, PageSize = 50 });

        Assert.Single(pending.Data);
        Assert.Single(bar.Data);
        Assert.False(otherHotel.Status);
        Assert.Equal("Từ ngày không được lớn hơn Đến ngày.", range.Message);
        Assert.Equal(3, chips.Data[0].Count);                                // «Tất cả» bỏ qua Status
        Assert.Equal(2, chips.Data.Single(x => x.Status == EStockCountStatus.Draft).Count);
        Assert.All(review.Data, x => Assert.NotNull(x.SubmittedUser));       // M4 chỉ phiếu đã gửi duyệt
        Assert.Single(review.Data);
    }

    private AddStockCountLineCommand Add(int id, int productId, string requestId)
    {
        var command = _rig.State<AddStockCountLineCommand>(id, requestId);
        command.ProductId = productId;
        return command;
    }
}
