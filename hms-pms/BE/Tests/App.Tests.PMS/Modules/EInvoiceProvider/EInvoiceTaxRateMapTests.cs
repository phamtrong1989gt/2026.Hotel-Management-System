using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.EInvoiceProvider;

/// <summary>Ánh xạ mức thuế: cặp hợp lệ, trùng, sửa không đổi mức, xoá cứng, nạp ba mức, khung chưa ánh xạ, <c>RequestId</c>, khách sạn chéo (R-09-05-1…23).</summary>
[Collection(EInvoiceRig.EncryptionCollection)]
public sealed class EInvoiceTaxRateMapTests : IDisposable
{
    private readonly EInvoiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private static CreateEInvoiceTaxRateMapCommand Add(decimal? rate, ETaxRateType? type, string requestId) => new() { TaxRate = rate, TaxRateType = type, RequestId = requestId };

    private EInvoiceTaxRateMapService Service(int departmentId = EInvoiceRig.Dept1) => _rig.Request(departmentId).Tax;

    /// <summary>Mốc khoá lạc quan của dòng như giao diện thấy lúc mở hộp (UpdatedDate, chưa sửa thì CreatedDate — A-145).</summary>
    private async Task<DateTime> StampAsync(int id)
    {
        var row = (await Service().GetById(id)).Data;
        return CatalogEditStamp.Of(row.UpdatedDate, row.CreatedDate);
    }

    private static EditEInvoiceTaxRateMapCommand EditOf(int id, ETaxRateType type, string requestId, DateTime stamp)
        => new() { Id = id, TaxRateType = type, RequestId = requestId, ExpectedUpdatedDate = stamp };

    [Theory]
    [InlineData(0, ETaxRateType.Percent0)]
    [InlineData(0, ETaxRateType.KCT_KhongChiuThue)]
    [InlineData(0, ETaxRateType.KKKNT_KhongKeKhai)]
    [InlineData(5, ETaxRateType.Percent5)]
    [InlineData(8, ETaxRateType.Percent8)]
    [InlineData(10, ETaxRateType.Percent10)]
    public async Task CapHopLe_LuuDuoc(int rate, ETaxRateType type)
    {
        var response = await Service().CreateEInvoiceTaxRateMap(Add(rate, type, "t1"));

        response.Status.Should().BeTrue(response.Message);
        response.Data.Item!.TaxRate.Should().Be(rate);
        _rig.Base.Rows("SELECT HotelId, TaxRateType FROM \"EInvoiceTaxRateMap\"").Should().Equal($"1|{(int)type}");
        _rig.LogLines().Should().ContainSingle().Which.Should().StartWith($"Thêm ánh xạ mức thuế {rate}%: ");
    }

    [Theory]
    [InlineData("8", ETaxRateType.Percent10, "PAIR_MISMATCH", "Loại thuế suất Thuế suất 10% không khớp mức thuế 8%")]
    [InlineData("5", ETaxRateType.KCT_KhongChiuThue, "PAIR_MISMATCH", "Loại thuế suất Không chịu thuế không khớp mức thuế 5%")]
    [InlineData("3.5", ETaxRateType.Percent5, "PAIR_MISMATCH", "Loại thuế suất Thuế suất 5% không khớp mức thuế 3,5%")]
    [InlineData("100", ETaxRateType.Percent10, "PAIR_MISMATCH", "Loại thuế suất Thuế suất 10% không khớp mức thuế 100%")]
    [InlineData("-1", ETaxRateType.Percent0, "TAX_RATE_INVALID", "Mức thuế phải từ 0 đến 100, tối đa 3 chữ số thập phân")]
    [InlineData("100.5", ETaxRateType.Percent10, "TAX_RATE_INVALID", "Mức thuế phải từ 0 đến 100, tối đa 3 chữ số thập phân")]
    [InlineData("8.1234", ETaxRateType.Percent8, "TAX_RATE_INVALID", "Mức thuế phải từ 0 đến 100, tối đa 3 chữ số thập phân")]
    [InlineData("8", (ETaxRateType)9, "TAX_RATE_TYPE_INVALID", "Loại thuế suất không hợp lệ")]
    public async Task SaiCapHoacMien_KhongGhi(string rate, ETaxRateType type, string code, string message)
    {
        var response = await Service().CreateEInvoiceTaxRateMap(Add(decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture), type, "t1"));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be(code);
        response.Message.Should().Be(message);
        _rig.Rows("EInvoiceTaxRateMap").Should().Be(0);
        _rig.Rows("CommandRequest").Should().Be(0);
    }

    [Fact]
    public async Task ThieuTruong_KhongGhi()
    {
        (await Service().CreateEInvoiceTaxRateMap(Add(null, ETaxRateType.Percent0, "t1"))).Data.ResultCode.Should().Be("REQUIRED");
        (await Service().CreateEInvoiceTaxRateMap(Add(0, null, "t1"))).Data.ResultCode.Should().Be("REQUIRED");
        _rig.Rows("EInvoiceTaxRateMap").Should().Be(0);
    }

    [Fact]
    public async Task TrungMuc_KeCaKhacLoai_TuChoi_GuiLaiCungRequestId_ErrDup()
    {
        (await Service().CreateEInvoiceTaxRateMap(Add(0, ETaxRateType.Percent0, "t1"))).Status.Should().BeTrue();

        var duplicate = await Service().CreateEInvoiceTaxRateMap(Add(0.000m, ETaxRateType.KCT_KhongChiuThue, "t2"));
        duplicate.Data.ResultCode.Should().Be("DUPLICATE_TAX_RATE");
        duplicate.Message.Should().Be("Mức thuế đã được ánh xạ");

        var replay = await Service().CreateEInvoiceTaxRateMap(Add(0, ETaxRateType.Percent0, "t1"));
        replay.Data.ResultCode.Should().Be("ERR-DUP");
        replay.Data.IsDuplicate.Should().BeTrue();
        replay.Message.Should().Be(EInvoiceCodes.MsgDuplicate);
        _rig.Rows("EInvoiceTaxRateMap").Should().Be(1);
        _rig.LogLines().Should().HaveCount(1);
    }

    [Fact]
    public async Task HaiNguoiThemCungMuc_ChiMucDuyNhatChan_CungCauBaoTrung()
    {
        var request = _rig.Request(beforeTransaction: null, wrap: inner => new InsertBeforeSaveExecutor(inner, () =>
            _rig.Base.Execute("INSERT INTO \"EInvoiceTaxRateMap\" (HotelId, TaxRate, TaxRateType, CreatedDate, CreatedUser) VALUES (1, '8.0', 2, '2026-01-01 00:00:00', 0)")));

        var response = await request.Tax.CreateEInvoiceTaxRateMap(Add(8, ETaxRateType.Percent8, "t1"));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().BeOneOf("DUPLICATE_TAX_RATE");
        _rig.LogLines().Should().BeEmpty();
        _rig.Rows("CommandRequest").Should().Be(0);
    }

    [Fact]
    public async Task Sua_ChiDoiLoai_KhongDoiMuc_KhongDoiThiKhongGhi()
    {
        var id = (await Service().CreateEInvoiceTaxRateMap(Add(0, ETaxRateType.Percent0, "t1"))).Data.Id!.Value;

        var rateChange = await Service().Edit(new EditEInvoiceTaxRateMapCommand { Id = id, TaxRate = 5, TaxRateType = ETaxRateType.Percent5, RequestId = "e1", ExpectedUpdatedDate = await StampAsync(id) });
        rateChange.Data.ResultCode.Should().Be("TAX_RATE_IMMUTABLE");

        var mismatch = await Service().Edit(new EditEInvoiceTaxRateMapCommand { Id = id, TaxRateType = ETaxRateType.Percent8, RequestId = "e2", ExpectedUpdatedDate = await StampAsync(id) });
        mismatch.Data.ResultCode.Should().Be("PAIR_MISMATCH");

        var same = await Service().Edit(new EditEInvoiceTaxRateMapCommand { Id = id, TaxRate = 0, TaxRateType = ETaxRateType.Percent0, RequestId = "e3", ExpectedUpdatedDate = await StampAsync(id) });
        same.Status.Should().BeTrue();
        _rig.LogLines().Should().HaveCount(1);
        _rig.Base.Count("SELECT COUNT(*) FROM \"EInvoiceTaxRateMap\" WHERE UpdatedDate IS NOT NULL").Should().Be(0);

        var done = await Service().Edit(new EditEInvoiceTaxRateMapCommand { Id = id, TaxRate = 0, TaxRateType = ETaxRateType.KKKNT_KhongKeKhai, RequestId = "e4", ExpectedUpdatedDate = await StampAsync(id) });
        done.Status.Should().BeTrue(done.Message);
        _rig.Base.Rows("SELECT TaxRate, TaxRateType, UpdatedUser FROM \"EInvoiceTaxRateMap\"").Should().Equal($"0.0|5|{EInvoiceRig.ActorId}");
        _rig.LogLines().Last().Should().Be("Loại thuế suất: Thuế suất 0% → Không kê khai, không nộp thuế");
    }

    [Fact]
    public async Task Xoa_Cung_GuiLaiErrDup_DaXoaThiNotFound()
    {
        var id = (await Service().CreateEInvoiceTaxRateMap(Add(8, ETaxRateType.Percent8, "t1"))).Data.Id!.Value;

        (await Service().Delete(id, "")).Status.Should().BeFalse();
        var done = await Service().Delete(id, "d1");

        done.Status.Should().BeTrue(done.Message);
        _rig.Rows("EInvoiceTaxRateMap").Should().Be(0);
        _rig.LogLines().Last().Should().Be("Xoá ánh xạ mức thuế 8%: Thuế suất 8%");
        (await Service().Delete(id, "d1")).Data.ResultCode.Should().Be("ERR-DUP");
        var gone = await Service().Delete(id, "d2");
        gone.Data.ResultCode.Should().Be("NOT_FOUND");
        gone.Message.Should().Be("Dữ liệu không tồn tại");
        (await Service().Edit(new EditEInvoiceTaxRateMapCommand { Id = id, TaxRateType = ETaxRateType.Percent8, RequestId = "e1", ExpectedUpdatedDate = DateTime.Now })).Data.ResultCode.Should().Be("NOT_FOUND");
    }

    [Fact]
    public async Task BaMucPhoBien_ThemMucThieu_BoQuaDaCo_ChayLaiKhongGhiGi()
    {
        await Service().CreateEInvoiceTaxRateMap(Add(8, ETaxRateType.Percent8, "t1"));
        (await Service().GetOverviewAsync()).Data.CanSeedDefault.Should().BeTrue();

        var seeded = await Service().SeedDefault(new SeedDefaultEInvoiceTaxRateMapCommand { RequestId = "s1" });

        seeded.Status.Should().BeTrue(seeded.Message);
        seeded.Data.AddedRates.Should().Equal(5m, 10m);
        seeded.Data.SkippedRates.Should().Equal(8m);
        seeded.Message.Should().Be("Đã thêm mức 5%, 10%; bỏ qua mức đã có 8%");
        _rig.Base.Rows("SELECT TaxRate FROM \"EInvoiceTaxRateMap\" ORDER BY CAST(TaxRate AS REAL)").Should().Equal("5.0", "8.0", "10.0");
        _rig.LogLines().Skip(1).Should().Equal("Thêm ánh xạ mức thuế 5%: Thuế suất 5% (thêm ba mức phổ biến)", "Thêm ánh xạ mức thuế 10%: Thuế suất 10% (thêm ba mức phổ biến)");
        var replay = await Service().SeedDefault(new SeedDefaultEInvoiceTaxRateMapCommand { RequestId = "s1" });
        replay.Data.ResultCode.Should().Be("ERR-DUP");
        replay.Data.AddedRates.Should().Equal(5m, 10m);

        var requests = _rig.Rows("CommandRequest");
        var nothing = await Service().SeedDefault(new SeedDefaultEInvoiceTaxRateMapCommand { RequestId = "s2" });
        nothing.Status.Should().BeTrue();
        nothing.Message.Should().Be("Không có mức nào cần thêm");
        _rig.Rows("CommandRequest").Should().Be(requests, "không còn mức nào thì không ghi gì");
        _rig.Rows("EInvoiceTaxRateMap").Should().Be(3);
        (await Service().GetOverviewAsync()).Data.CanSeedDefault.Should().BeFalse();
        _rig.Base.Count("SELECT COUNT(*) FROM \"EInvoiceTaxRateMap\" WHERE CAST(TaxRate AS REAL) = 0").Should().Be(0, "không tự thêm mức 0");
    }

    [Fact]
    public async Task BaMucPhoBien_NguoiKhacVuaThemGiuaChung_ThuLai_BoQua()
    {
        var request = _rig.Request(wrap: inner => new InsertBeforeSaveExecutor(inner, () =>
            _rig.Base.Execute("INSERT INTO \"EInvoiceTaxRateMap\" (HotelId, TaxRate, TaxRateType, CreatedDate, CreatedUser) VALUES (1, '8.0', 2, '2026-01-01 00:00:00', 0)")));

        var response = await request.Tax.SeedDefault(new SeedDefaultEInvoiceTaxRateMapCommand { RequestId = "s1" });

        response.Status.Should().BeTrue(response.Message);
        response.Data.AddedRates.Should().Equal(5m, 10m);
        response.Data.SkippedRates.Should().Equal(8m);
        _rig.Rows("EInvoiceTaxRateMap").Should().Be(3);
        _rig.LogLines().Should().HaveCount(2);
        _rig.Rows("CommandRequest").Should().Be(1);
    }

    [Fact]
    public async Task KhungChuaAnhXa_ChiDoanhThuChuaOTrang100_CungKhachSan_MucLaKhongAnhXaDuoc()
    {
        _rig.SeedTransaction(1, "8.0");
        _rig.SeedTransaction(1, "8.0", page: 2);
        _rig.SeedTransaction(1, "3.5");
        _rig.SeedTransaction(1, "10.0");
        _rig.SeedTransaction(1, "10.0", page: 100);
        _rig.SeedTransaction(1, "0.0");
        _rig.SeedTransaction(1, "5.0");
        _rig.SeedTransaction(1, "7.0", nature: 1);
        _rig.SeedTransaction(1, "12.0", page: 100);
        _rig.SeedTransaction(2, "9.0");
        await Service().CreateEInvoiceTaxRateMap(Add(5, ETaxRateType.Percent5, "t1"));

        var overview = (await Service().GetOverviewAsync()).Data;

        overview.HotelName.Should().Be("Khách sạn Một");
        overview.Items.Select(x => x.TaxRate).Should().Equal(5m);
        overview.Unmapped.Select(x => (x.TaxRate, x.TransactionCount, x.CanMap)).Should().Equal(
            (0m, 1, true), (3.5m, 1, false), (8m, 2, true), (10m, 1, true));
        overview.Unmapped[0].AllowedTypes.Should().Equal(ETaxRateType.Percent0, ETaxRateType.KCT_KhongChiuThue, ETaxRateType.KKKNT_KhongKeKhai);
        overview.Unmapped[1].AllowedTypes.Should().BeEmpty();
    }

    /// <summary>
    /// A-145 (dev chốt): người khác đổi loại thuế suất SAU lúc mở hộp ⇒ lượt sửa cũ bị ERR-STATE dưới khoá ExpectedUpdatedDate, không ghi đè, không nhật ký; gửi lại cùng RequestId vẫn ERR-STATE (đã lưu);
    /// thiếu mốc ⇒ từ chối dưới cùng khoá; đọc lại mốc thì lưu được và mốc mới lớn hơn mốc cũ.
    /// </summary>
    [Fact]
    public async Task Sua_MocLech_ErrState_KhongGhiDe_ThieuMocTuChoi()
    {
        var id = (await Service().CreateEInvoiceTaxRateMap(Add(0, ETaxRateType.Percent0, "t1"))).Data.Id!.Value;
        var opened = await StampAsync(id);
        (await Service().Edit(EditOf(id, ETaxRateType.KCT_KhongChiuThue, "other", opened))).Status.Should().BeTrue();
        var logs = _rig.LogLines().Count;

        var stale = await Service().Edit(EditOf(id, ETaxRateType.KKKNT_KhongKeKhai, "mine", opened));

        (stale.Status, stale.Message, stale.Field, stale.Data.ResultCode).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field, "ERR-STATE"));
        _rig.Base.Rows("SELECT TaxRateType FROM \"EInvoiceTaxRateMap\"").Should().Equal(new[] { ((int)ETaxRateType.KCT_KhongChiuThue).ToString() }, "bản của người khác giữ nguyên");
        _rig.LogLines().Should().HaveCount(logs);
        (await Service().Edit(EditOf(id, ETaxRateType.KKKNT_KhongKeKhai, "mine", opened))).Data.ResultCode.Should().Be("ERR-STATE", "gửi lại cùng RequestId trả ERR-STATE đã lưu");

        var missing = await Service().Edit(new EditEInvoiceTaxRateMapCommand { Id = id, TaxRateType = ETaxRateType.KKKNT_KhongKeKhai, RequestId = "m1" });
        (missing.Status, missing.Field, missing.Message).Should().Be((false, CatalogEditStamp.Field, CatalogEditStamp.ExpectedRequiredMessage));

        var current = await StampAsync(id);
        var fresh = await Service().Edit(EditOf(id, ETaxRateType.KKKNT_KhongKeKhai, "f1", current));
        fresh.Status.Should().BeTrue(fresh.Message);
        fresh.Data.Item!.UpdatedDate.Should().BeAfter(current, "mốc luôn tăng (CatalogEditStamp.Next)");
        _rig.LogLines().Last().Should().Be("Loại thuế suất: Không chịu thuế → Không kê khai, không nộp thuế");
    }

    /// <summary>
    /// A-145: UpdatedDate là concurrency token — người khác ghi CHEN giữa lúc dịch vụ nạp dòng và lúc lưu (context giữ bản mốc cũ) ⇒ UPDATE … WHERE UpdatedDate = mốc cũ chạm 0 dòng ⇒ đọc lại: còn ⇒ ERR-STATE
    /// (Field ExpectedUpdatedDate), không ghi, không nhật ký. Bỏ <c>IsConcurrencyToken</c> ⇒ UPDATE theo Id ghi đè ⇒ test đỏ.
    /// </summary>
    [Fact]
    public async Task Sua_GhiChenGiuaNapVaLuu_ConcurrencyToken_ErrState()
    {
        var id = (await Service().CreateEInvoiceTaxRateMap(Add(0, ETaxRateType.Percent0, "t1"))).Data.Id!.Value;
        var opened = await StampAsync(id);
        var request = _rig.Request();
        await request.Db.Set<EInvoiceTaxRateMap>().FirstAsync(x => x.Id == id);   // context đã theo dõi bản mốc cũ ⇒ dịch vụ nạp lại đúng bản này
        _rig.Base.Execute($"UPDATE \"EInvoiceTaxRateMap\" SET TaxRateType = {(int)ETaxRateType.KCT_KhongChiuThue}, UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}");
        var logs = _rig.LogLines().Count;

        var result = await request.Tax.Edit(EditOf(id, ETaxRateType.KKKNT_KhongKeKhai, "mine", opened));

        (result.Status, result.Message, result.Field, result.Data.ResultCode).Should().Be((false, CatalogEditStamp.StateChangedMessage, CatalogEditStamp.Field, "ERR-STATE"));
        _rig.Base.Rows("SELECT TaxRateType FROM \"EInvoiceTaxRateMap\"").Should().Equal(((int)ETaxRateType.KCT_KhongChiuThue).ToString());
        _rig.LogLines().Should().HaveCount(logs);
    }

    /// <summary>A-145: Xoá gặp ghi chen (DELETE … WHERE UpdatedDate = mốc cũ chạm 0 dòng) ⇒ đọc lại: dòng còn ⇒ ERR-STATE, KHÔNG xoá bản người khác vừa đổi, không nhật ký.</summary>
    [Fact]
    public async Task Xoa_GhiChenGiuaNapVaXoa_ConLai_ErrState_KhongXoa()
    {
        var id = (await Service().CreateEInvoiceTaxRateMap(Add(0, ETaxRateType.Percent0, "t1"))).Data.Id!.Value;
        var request = _rig.Request();
        await request.Db.Set<EInvoiceTaxRateMap>().FirstAsync(x => x.Id == id);
        _rig.Base.Execute($"UPDATE \"EInvoiceTaxRateMap\" SET TaxRateType = {(int)ETaxRateType.KCT_KhongChiuThue}, UpdatedDate = '2030-01-01 00:00:00' WHERE Id = {id}");
        var logs = _rig.LogLines().Count;

        var result = await request.Tax.Delete(id, "d1");

        (result.Status, result.Message, result.Data.ResultCode).Should().Be((false, CatalogEditStamp.StateChangedMessage, "ERR-STATE"));
        _rig.Rows("EInvoiceTaxRateMap").Should().Be(1);
        _rig.LogLines().Should().HaveCount(logs);
    }

    /// <summary>A-145: UpdatedDate là concurrency token của ánh xạ mức thuế VÀ dòng cấu hình nhà cung cấp (bỏ cấu hình ⇒ đỏ).</summary>
    [Fact]
    public void UpdatedDate_LaConcurrencyToken()
    {
        var db = _rig.Request().Db;
        db.Model.FindEntityType(typeof(EInvoiceTaxRateMap))!.FindProperty(nameof(EInvoiceTaxRateMap.UpdatedDate))!.IsConcurrencyToken.Should().BeTrue();
        db.Model.FindEntityType(typeof(EInvoiceProviderConfig))!.FindProperty(nameof(EInvoiceProviderConfig.UpdatedDate))!.IsConcurrencyToken.Should().BeTrue();
    }

    [Fact]
    public async Task KhachSanKhac_KhongThay_DocSuaXoaBiTuChoi403()
    {
        var id = (await Service().CreateEInvoiceTaxRateMap(Add(8, ETaxRateType.Percent8, "t1"))).Data.Id!.Value;
        (await Service(EInvoiceRig.Dept2).GetOverviewAsync()).Data.Items.Should().BeEmpty();

        foreach (var act in new Func<EInvoiceTaxRateMapService, Task<bool>>[]
        {
            async s => (await s.GetById(id)).Status,
            async s => (await s.Edit(new EditEInvoiceTaxRateMapCommand { Id = id, TaxRateType = ETaxRateType.Percent8, RequestId = "x1", ExpectedUpdatedDate = DateTime.Now })).Status,
            async s => (await s.Delete(id, "x2")).Status,
        })
        {
            var request = _rig.Request(EInvoiceRig.Dept2);
            (await act(request.Tax)).Should().BeFalse();
            request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();
        }
        _rig.Rows("EInvoiceTaxRateMap").Should().Be(1);

        (await Service(EInvoiceRig.Dept2).CreateEInvoiceTaxRateMap(Add(8, ETaxRateType.Percent8, "t1"))).Status.Should().BeTrue("duy nhất theo khách sạn");
    }
}
