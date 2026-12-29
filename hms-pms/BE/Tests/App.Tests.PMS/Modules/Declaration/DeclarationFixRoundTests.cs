using System.Text;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PTCore.Common;
using PTCore.Tests.TestHelpers;

namespace App.Tests.PMS.Modules.Declaration;

/// <summary>
/// Test HÀNH VI của vòng sửa sau review #37 (A-130): giữ chỗ RequestId của Xuất, ký tự không hợp lệ XML, kho tệp (quyền, dọn hết hạn, không đánh dấu khi file vắng), khoá hàng + mỗi hồ sơ độc lập,
/// hạn / quá hạn tính tại CSDL, NA-05 / NA-31, nhật ký xem do máy chủ quyết, IDOR lệnh Xuất. Đột biến chạy trên bản sao ngoài cây git (lessons #3).
/// </summary>
[Collection("AppClockGlobal")]
public sealed class DeclarationFixRoundTests : IDisposable
{
    private readonly DeclarationRig _rig = new();

    /// <summary>Đồng hồ cố định cho các test cần mốc KHÔNG phụ thuộc đồng hồ máy (đặt bằng <c>AppClock.SetInstance</c> trong <c>using var _ = new AppClockScope(...)</c>).</summary>
    private sealed class FixedClock(DateTime now) : IClock
    {
        public DateTime Now => now;
        public DateTime UtcNow => now.ToUniversalTime();
        public DateTimeKind Kind => DateTimeKind.Local;
    }

    /// <summary>Hàm làm gì: dọn giàn. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static DeclarationRefreshCommand Range() => new() { ArrivalDateFrom = new DateTime(2026, 11, 19), ArrivalDateTo = new DateTime(2026, 11, 21) };

    private async Task<(int Stay, int A, int B)> TwoReadyAsync(string nameA = "Nguyễn Văn An", string nameB = "Lê Văn Bình", int nationalityB = 1)
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var a = _rig.SeedCustomer(1, nameA, card: "012345678901");
        var b = _rig.SeedCustomer(1, nameB, nationalityId: nationalityB, card: "098765432109");
        _rig.SeedGuest(1, stay, a);
        _rig.SeedGuest(1, stay, b);
        (await _rig.Request().Service.RefreshAsync(Range())).Status.Should().BeTrue();
        return (stay, a, b);
    }

    // ── 1. Giữ chỗ RequestId (A-130 mục 1) ──

    [Fact]
    public async Task Xuat_RequestIdDangGiuCho_TraInProgress_KhongTaoLoKhongFile()
    {
        var (stay, a, _) = await TwoReadyAsync();
        _rig.SeedPendingRequest("x-run", AppClock.Now);

        var result = await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [_rig.DeclarationId(stay, a)], RequestId = "x-run" });

        result.Status.Should().BeFalse();
        result.Data!.ResultCode.Should().Be("IN_PROGRESS");
        _rig.Count("StayDeclarationExport").Should().Be(0);
        _rig.Files.Files.Should().BeEmpty();
    }

    [Fact]
    public async Task Xuat_GiuChoBoDoQua15Phut_NhanLai_XongGhiKetQuaVaoDongGiuCho()
    {
        var (stay, a, _) = await TwoReadyAsync();
        _rig.SeedPendingRequest("x-old", AppClock.Now.AddHours(-1));

        var result = await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [_rig.DeclarationId(stay, a)], RequestId = "x-old" });

        result.Status.Should().BeTrue();
        _rig.Count("StayDeclarationExport").Should().Be(1);
        _rig.RequestRows("x-old").Should().Equal("-|1");
    }

    [Fact]
    public async Task Xuat_LanDau_GiuChoRoiChot_GuiLaiTraKetQuaCu()
    {
        var (stay, a, _) = await TwoReadyAsync();
        var id = _rig.DeclarationId(stay, a);
        await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [id], RequestId = "x-1" });
        _rig.RequestRows("x-1").Should().Equal("-|1");

        var again = await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [id], RequestId = "x-1" });

        again.Data!.IsDuplicate.Should().BeTrue();
        _rig.Count("StayDeclarationExport").Should().Be(1);
    }

    [Fact]
    public async Task Xuat_KhongConHoSo_LuuErrState_GuiLaiTraDungCau_KhongTreoDangXuLy()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var noCard = _rig.SeedCustomer(1, "X", card: null, type: null);
        _rig.SeedGuest(1, stay, noCard);
        await _rig.Request().Service.RefreshAsync(Range());

        var command = new DeclarationExportCommand { Ids = [_rig.DeclarationId(stay, noCard)], RequestId = "x-none" };
        (await _rig.Request().Service.ExportAsync(command)).Message.Should().StartWith("NOTHING_TO_EXPORT");
        _rig.RequestRows("x-none").Should().Equal("NOTHING_TO_EXPORT|1");

        var again = await _rig.Request().Service.ExportAsync(command);
        again.Message.Should().StartWith("NOTHING_TO_EXPORT");
        again.Data!.ResultCode.Should().Be("ERR-STATE");
        _rig.Count("StayDeclarationExport").Should().Be(0);
    }

    [Fact]
    public async Task IDOR_KhachSan2_XuatHoSoKhachSan1_KhongTaoLo()
    {
        var (stay, a, _) = await TwoReadyAsync();
        var result = await _rig.Request(DeclarationRig.Dept2).Service.ExportAsync(new DeclarationExportCommand { Ids = [_rig.DeclarationId(stay, a)], RequestId = "i-x" });
        result.Message.Should().StartWith("NOTHING_TO_EXPORT");
        _rig.Count("StayDeclarationExport").Should().Be(0);
        _rig.Column(_rig.DeclarationId(stay, a), "Status").Should().Be("1");
    }

    // ── 2. Ký tự không hợp lệ XML (A-130 mục 4) ──

    [Fact]
    public async Task Xuat_HoSoCoKyTuDieuKhien_LoaiRieng_HoSoKhacVanXuat_ThoatKyTuDung()
    {
        var (stay, a, b) = await TwoReadyAsync(nameA: "Sai\u0001Tên", nameB: "A & <B> \"C\"");
        var bad = _rig.DeclarationId(stay, a);
        var good = _rig.DeclarationId(stay, b);

        var batch = (await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [bad, good], RequestId = "x-ch" })).Data!.Batches.Single();

        batch.Result.Should().Be(EStayDeclarationExportResult.PartiallySucceeded);
        _rig.Column(bad, "Status").Should().Be("4");
        _rig.History(bad).Last().Should().Be("2>4:EXPORT:KY_TU_KHONG_HOP_LE");
        _rig.Column(good, "Status").Should().Be("2");
        var xml = Encoding.UTF8.GetString(_rig.Files.Files.Single().Value);
        xml.Should().Contain("<HoTen>A &amp; &lt;B&gt; \"C\"</HoTen>").And.NotContain("Sai");
    }

    [Theory]
    [InlineData("bình thường", true)]
    [InlineData("a\u0001b", false)]
    [InlineData("😀 Emoji", true)]             // cặp đủ
    [InlineData("\t\r\n", true)]
    public void KyTuXml_KiemTungKyTu(string text, bool valid) => DeclarationFileFormatter.IsValidXmlText(text).Should().Be(valid);

    [Fact]
    public void KyTuXml_SurrogateLe_KhongHopLe_CapDu_HopLe()
    {
        // Dựng bằng mã ký tự (xUnit đổi surrogate lẻ trong InlineData thành U+FFFD).
        DeclarationFileFormatter.IsValidXmlText(new string([(char)0xD800])).Should().BeFalse();
        DeclarationFileFormatter.IsValidXmlText("a" + new string([(char)0xDC00])).Should().BeFalse();
        DeclarationFileFormatter.IsValidXmlText(new string([(char)0xD800, 'x'])).Should().BeFalse();
        DeclarationFileFormatter.IsValidXmlText(new string([(char)0xD83D, (char)0xDE00])).Should().BeTrue();
    }

    // ── 3. Kho tệp (A-130 mục 2) ──

    [Fact]
    public async Task KhoTep_DonFileHetHan_GiuFileConHan_XoaFileVangTraFalse()
    {
        var root = Path.Combine(Path.GetTempPath(), "decl-store-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new DeclarationTempFileStore(root);
            var now = new DateTime(2026, 12, 1, 10, 0, 0);
            await store.SaveAsync(1, "old.xml", [1], now.AddMinutes(-1));
            await store.SaveAsync(1, "new.xml", [2], now.AddHours(1));

            new DeclarationFileSweeper(store, Microsoft.Extensions.Options.Options.Create(new DeclarationFileStoreOptions()), new ServiceCollection().BuildServiceProvider(),
                Microsoft.Extensions.Logging.Abstractions.NullLogger<DeclarationFileSweeper>.Instance).SweepOnce(now).Should().Be(1);

            (await store.ReadAsync(1, "old.xml")).Should().BeNull();
            (await store.ReadAsync(1, "new.xml")).Should().Equal(2);
            store.Delete(1, "missing.xml").Should().BeFalse();
            store.Delete(1, "new.xml").Should().BeTrue();
            if (OperatingSystem.IsWindows())
                System.IO.FileSystemAclExtensions.GetAccessControl(new DirectoryInfo(root)).AreAccessRulesProtected.Should().BeTrue();
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void KhoTep_MacDinh_KhongNamTrongThuMucTamChung()
        => DeclarationFileStoreOptions.DefaultRoot().Should().NotStartWith(Path.GetTempPath());

    [Fact]
    public async Task TaiFile_HetHanMaFileVangTrenMayNay_KhongDanhDauDaXoa()
    {
        var (stay, a, _) = await TwoReadyAsync();
        var id = _rig.DeclarationId(stay, a);
        await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [id], RequestId = "d-1" });
        var batchId = _rig.Column(id, "LastExportId");
        _rig.Files.Files.Clear();
        _rig.Execute($"UPDATE \"StayDeclarationExport\" SET FileExpiresAt = '2026-01-01 00:00:00' WHERE Id = {batchId}");

        (await _rig.Request().Service.DownloadExportAsync(int.Parse(batchId, System.Globalization.CultureInfo.InvariantCulture))).Message.Should().StartWith("FILE_EXPIRED");

        _rig.Base.Rows($"SELECT COALESCE(CAST(FileDeletedAt AS TEXT), '-') FROM \"StayDeclarationExport\" WHERE Id = {batchId}").Single().Should().Be("-");
    }

    [Fact]
    public async Task TaiFile_ConHanMaFileVang_BaoKhongCoTrenMayNay_KhongDanhDau()
    {
        var (stay, a, _) = await TwoReadyAsync();
        var id = _rig.DeclarationId(stay, a);
        await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [id], RequestId = "d-2" });
        var batchId = _rig.Column(id, "LastExportId");
        _rig.Files.Files.Clear();

        (await _rig.Request().Service.DownloadExportAsync(int.Parse(batchId, System.Globalization.CultureInfo.InvariantCulture))).Message.Should().StartWith("FILE_NOT_ON_SERVER");
        _rig.Base.Rows($"SELECT COALESCE(CAST(FileDeletedAt AS TEXT), '-') FROM \"StayDeclarationExport\" WHERE Id = {batchId}").Single().Should().Be("-");
    }

    // ── 4. Khoá hàng + mỗi hồ sơ độc lập ──

    private async Task<(int A, int B)> TwoExportedAsync()
    {
        var (stay, a, b) = await TwoReadyAsync();
        var ida = _rig.DeclarationId(stay, a);
        var idb = _rig.DeclarationId(stay, b);
        await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [ida, idb], RequestId = "e-both" });
        _rig.LockJournal.Clear();
        return (ida, idb);
    }

    [Fact]
    public async Task XacNhan_KhoaTungHoSoTrongGiaoDich_TheoIdTang_HoSoBan_ErrBusy_HoSoKhacVanXuLy()
    {
        var (ida, idb) = await TwoExportedAsync();
        var request = _rig.Request();
        request.Lock.BusyIds.Add(idb);

        var rows = (await request.Service.ConfirmAsync(new DeclarationProcessCommand { Ids = [idb, ida], RequestId = "k-1" })).Data!.Rows;

        _rig.LockJournal.Where(x => x.StartsWith("decl:")).Should().Equal($"decl:{ida}:tx=True", $"decl:{idb}:tx=True");
        rows.Select(x => x.Id).Should().Equal(idb, ida);   // kết quả theo thứ tự gửi
        rows.Single(x => x.Id == idb).ReasonCode.Should().Be("ERR-BUSY");
        rows.Single(x => x.Id == ida).Ok.Should().BeTrue();
        _rig.Column(ida, "Status").Should().Be("3");
        _rig.Column(idb, "Status").Should().Be("2");
    }

    [Fact]
    public async Task XacNhan_PhienKhacDoiTrangThaiTruocKhiKhoa_DocLaiSauKhoa_ErrState_KhongGhi()
    {
        var (ida, _) = await TwoExportedAsync();
        var first = _rig.Request();
        // Mô phỏng phiên khác xác nhận xong (commit) đúng lúc lệnh này chờ khoá: đổi trạng thái bằng SQL trong CÙNG kết nối / giao dịch của lệnh.
        first.Lock.BeforeLock = () => first.Db.Database.ExecuteSqlRawAsync("UPDATE \"StayDeclaration\" SET Status = 3 WHERE Id = {0}", ida);

        var row = (await first.Service.ConfirmAsync(new DeclarationProcessCommand { Ids = [ida], RequestId = "k-mine" })).Data!.Rows.Single();

        row.ReasonCode.Should().Be("ERR-STATE");
        _rig.History(ida).Should().NotContain(x => x.EndsWith(":CONFIRM:", StringComparison.Ordinal));
        _rig.Column(ida, "DeclaredBy").Should().Be("-");
    }

    [Fact]
    public async Task XuLy_Qua100Id_CauRieng()
        => (await _rig.Request().Service.ConfirmAsync(new DeclarationProcessCommand { Ids = Enumerable.Range(1, 101).ToList(), RequestId = "k-many" })).Message.Should().StartWith("TOO_MANY_IDS");

    [Fact]
    public async Task LamMoi_KhoaChiaSeKhachBan_NhomLoi_KhongGhiGi()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        _rig.SeedGuest(1, stay, _rig.SeedCustomer(1, "A"));
        var request = _rig.Request();
        request.Lock.CustomersBusy = true;

        var result = await request.Service.RefreshAsync(Range());

        result.Data!.FailedRooms.Should().Be(1);
        _rig.Count("StayDeclaration").Should().Be(0);
        _rig.LockJournal.Should().Contain(x => x.StartsWith("cust:") && x.EndsWith("tx=True"));
    }

    // ── 6. Hạn / quá hạn tại CSDL (A-130 mục 5) + NA-05 / NA-31 ──

    [Fact]
    public async Task QuaHan_TaiCsdl_NuocNgoai_ChuaXacDinh_ConHan_KhopQuyTacTrongBoNho()
    {
        var (stay, a, b) = await TwoReadyAsync(nationalityB: 2);   // a Việt Nam, b Hoa Kỳ — đến 20/11 14:00 ⇒ cả hai quá hạn
        var (_, stay2) = _rig.SeedStay(1, "102");
        var unknown = _rig.SeedCustomer(1, "Không rõ quốc tịch", nationalityId: 99);
        _rig.SeedGuest(1, stay2, unknown);
        var (_, stay3) = _rig.SeedStay(1, "103");
        var fresh = _rig.SeedCustomer(1, "Mới đến");
        _rig.SeedGuest(1, stay3, fresh);
        await _rig.Request().Service.RefreshAsync(Range());
        using var clockScope = new AppClockScope(DateTimeKind.Local);
        AppClock.SetInstance(new FixedClock(new DateTime(2026, 11, 21, 10, 0, 0)));   // mốc CỐ ĐỊNH, không phụ thuộc đồng hồ máy: ngày hệ thống = ngày đồng hồ = 21/11 ⇒ giờ nghiệp vụ = 10:00 (ĐỔI 2026-12-23, R-07-04-16)
        _rig.SystemDate = new DateTime(2026, 11, 21);
        var freshId = _rig.DeclarationId(stay3, fresh);
        _rig.Execute($"UPDATE \"StayDeclaration\" SET DeadlineBasisAt = '2026-11-21 09:59:00' WHERE Id = {freshId}");
        var service = _rig.Request().Service;

        var overdue = (await service.SearchOverdueAsync(new DeclarationOverdueSearchCommand())).Data!;
        var undetermined = (await service.SearchOverdueAsync(new DeclarationOverdueSearchCommand { DeadlineState = 2 })).Data!;
        var within = (await service.SearchOverdueAsync(new DeclarationOverdueSearchCommand { DeadlineState = 1 })).Data!;
        var counts = (await service.GetOverdueCountsAsync()).Data!;

        overdue.Select(x => x.Id).Should().BeEquivalentTo([_rig.DeclarationId(stay, a), _rig.DeclarationId(stay, b)]);
        overdue.Should().OnlyContain(x => x.DeadlineState == 0);
        undetermined.Select(x => x.Id).Should().Equal(_rig.DeclarationId(stay2, unknown));
        within.Select(x => x.Id).Should().Equal(freshId);
        within.Should().OnlyContain(x => x.DeadlineState == 1);
        counts.OverdueVietnam.Should().Be(1);
        counts.OverdueForeign.Should().Be(1);
        counts.Undetermined.Should().Be(1);
    }

    [Fact]
    public async Task NA05_MotVuongCanhBao_DungCauDacTa_DemTheoGioNghiepVuCuaNgayDongKhongPhaiGioChay()
    {
        await TwoReadyAsync(nationalityB: 2);   // a Việt Nam (hạn 23:00 ngày 20/11) và b Hoa Kỳ (hạn 02:00 ngày 21/11): cả hai đã quá hạn ở cuối ngày hệ thống 21/11
        var (_, stay2) = _rig.SeedStay(1, "102", checkIn: new DateTime(2026, 11, 21, 20, 0, 0));
        _rig.SeedGuest(1, stay2, _rig.SeedCustomer(1, "Charlie Brown", nationalityId: 2, card: "055555555555"));   // khách nước ngoài mốc 21/11 20:00 ⇒ hạn 08:00 ngày 22/11: SAU cuối ngày 21/11 nhưng TRƯỚC giờ chạy
        await _rig.Request().Service.RefreshAsync(Range());
        var result = await _rig.Request().Overdue.RunAsync(new NightAuditCheckContext { HotelId = 1, Now = new DateTime(2026, 11, 22, 9, 0, 0), BusinessDate = new DateTime(2026, 11, 21) }, CancellationToken.None);   // ĐỔI 2026-12-23 (R-07-04-21): đếm tại giờ nghiệp vụ của ngày đang đóng (cuối ngày 21/11) — đếm theo giờ chạy 22/11 09:00 thì thêm hồ sơ thứ ba và câu báo thành «3 hồ sơ (1 khách Việt Nam, 2 khách nước ngoài)»

        var issue = result.Issues.Single();
        issue.IssueCode.Should().Be("KHAI_BAO_QUA_HAN");
        issue.Level.Should().Be(NightAuditIssueLevel.Warning);
        issue.Message.Should().Be("Còn 2 hồ sơ khai báo lưu trú quá hạn (1 khách Việt Nam, 1 khách nước ngoài, 0 chưa có khách). Hãy khai báo hoặc xử lý trước khi đóng ngày.");
    }

    [Fact]
    public async Task NA31_PhongDangOChuaCoHoSo_MotVuong_KhongCoThiDat()
    {
        _rig.SeedStay(1, "103");
        var request = _rig.Request();
        var context = new NightAuditCheckContext { HotelId = 1, Now = AppClock.Now, BusinessDate = new DateTime(2026, 11, 20) };

        var result = await request.Missing.RunAsync(context, CancellationToken.None);
        result.Issues.Single().Message.Should().StartWith("Còn 1 phòng đang ở (chưa nhập khách) chưa có hồ sơ khai báo lưu trú.");

        await request.Service.RefreshAsync(Range());
        (await _rig.Request().Missing.RunAsync(context, CancellationToken.None)).Issues.Should().BeEmpty();
    }

    // ── 7. Nhật ký xem do máy chủ quyết (A-130 mục 3) ──

    [Fact]
    public async Task DanhSachKhach_TrangDau_GhiNhatKy_KeCaKhiCoLogViewFalse_TrangSauKhongGhi()
    {
        await TwoReadyAsync();
        var service = _rig.Request().Service;

        await service.SearchGuestListAsync(new DeclarationGuestListCommand { FromDate = new DateTime(2026, 11, 20), PageIndex = 1, LogView = false });
        _rig.LogLines().Count(x => x.StartsWith("ViewGuestList")).Should().Be(1, "trang đầu: máy chủ ghi dù client gửi LogView = false");

        await service.SearchGuestListAsync(new DeclarationGuestListCommand { FromDate = new DateTime(2026, 11, 20), PageIndex = 2, PageSize = 20, LogView = true });
        _rig.LogLines().Count(x => x.StartsWith("ViewGuestList")).Should().Be(1, "trang sau không ghi thêm dù client gửi LogView = true");
    }
}
