using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.Declaration;

/// <summary>
/// Test HÀNH VI của màn gộp khai báo lưu trú (decisions #22–#24): lọc / sắp / đếm quá hạn, «Xuất tất cả» chỉ Sẵn sàng, cờ Can*, câu sai trạng thái,
/// tên người xuất / tên hồ sơ bị loại (không vào RequestId / nhật ký).
/// </summary>
public sealed class DeclarationMergedScreenTests : IDisposable
{
    private readonly DeclarationRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static DeclarationRefreshCommand Range() => new() { ArrivalDateFrom = new DateTime(2026, 11, 17), ArrivalDateTo = new DateTime(2026, 11, 21) };

    /// <summary>Gieo một phòng-đơn một khách đủ dữ liệu, đến lúc <paramref name="day"/>/11 14:00.</summary>
    private (int Stay, int Customer) SeedGuestStay(string room, int day, string name)
    {
        var (_, stay) = _rig.SeedStay(1, room, checkIn: new DateTime(2026, 11, day, 14, 0, 0));
        var customer = _rig.SeedCustomer(1, name, card: "0123456789" + room[^2..]);
        _rig.SeedGuest(1, stay, customer);
        return (stay, customer);
    }

    private async Task RefreshAsync() => (await _rig.Request().Service.RefreshAsync(Range())).Status.Should().BeTrue();

    private void NotYetDue(int id) => _rig.Execute($"UPDATE \"StayDeclaration\" SET DeadlineBasisAt = '2099-01-01 10:00:00' WHERE Id = {id}");

    [Fact]
    public async Task QuaHanOnly_ChiQuaHan_HanCuNhatTruoc_ChipDemCungTap()
    {
        var a = SeedGuestStay("101", 18, "Khách A");
        var b = SeedGuestStay("102", 19, "Khách B");
        var c = SeedGuestStay("103", 20, "Khách C");
        await RefreshAsync();
        var (idA, idB, idC) = (_rig.DeclarationId(a.Stay, a.Customer), _rig.DeclarationId(b.Stay, b.Customer), _rig.DeclarationId(c.Stay, c.Customer));
        NotYetDue(idC);
        var service = _rig.Request().Service;

        var all = await service.SearchPagedAsync(new DeclarationSearchCommand());
        var overdue = await service.SearchPagedAsync(new DeclarationSearchCommand { OverdueOnly = true });
        var counts = await service.CountAsync(new DeclarationSearchCommand { OverdueOnly = true });
        var declaredOnly = await service.SearchPagedAsync(new DeclarationSearchCommand { OverdueOnly = true, Status = [EStayDeclarationStatus.Declared] });
        var sorted = await service.SearchPagedAsync(new DeclarationSearchCommand { OverdueOnly = true, SortBy = "ArrivedAt", SortType = "desc" });

        all.Data!.Select(x => x.Id).Should().Equal(idC, idB, idA);
        overdue.Data!.Select(x => x.Id).Should().Equal(idA, idB);
        overdue.Total.Should().Be(2);
        overdue.Data!.Should().OnlyContain(x => x.IsOverdue && x.MinutesOverdue > 0);
        counts.Data!.Single(x => x.Status == EStayDeclarationStatus.Ready).Count.Should().Be(2);
        declaredOnly.Data!.Should().BeEmpty();
        sorted.Data!.Select(x => x.Id).Should().Equal(idB, idA);
    }

    [Fact]
    public async Task QuaHanOnly_CungHan_DenTruocXepTruoc()
    {
        int Seed(string room, int hour, int millisecond, out int customer)
        {
            var (_, stay) = _rig.SeedStay(1, room, checkIn: new DateTime(2026, 11, 18, hour, 0, 0, millisecond));
            customer = _rig.SeedCustomer(1, "Khách " + room, card: "0123456789" + room[^2..]);
            _rig.SeedGuest(1, stay, customer);
            return stay;
        }
        // Giờ đến thật có phần lẻ của giây. Trên SQL Server hạn tính tại CSDL giữ phần lẻ đó (nên repository so hạn tới PHÚT); SQLite bỏ phần lẻ nên test này KHÔNG tái hiện được lỗi ấy.
        var late = Seed("101", 16, 100, out var lateCustomer);      // gieo trước ⇒ Id nhỏ hơn nhưng đến SAU (phần lẻ nhỏ hơn)
        var early = Seed("102", 14, 900, out var earlyCustomer);
        await RefreshAsync();

        var overdue = await _rig.Request().Service.SearchPagedAsync(new DeclarationSearchCommand { OverdueOnly = true });

        overdue.Data!.Select(x => x.Id).Should().Equal(_rig.DeclarationId(early, earlyCustomer), _rig.DeclarationId(late, lateCustomer));
    }

    [Theory]
    [InlineData("arrivedAt", "asc", "ABC")]
    [InlineData("arrivedAt", "desc", "CBA")]
    [InlineData("fullName", "asc", "BCA")]
    [InlineData("fullName", "desc", "ACB")]
    [InlineData("status", "asc", "ACB")]
    [InlineData("status", "desc", "BAC")]
    public async Task QuaHanOnly_SapTheoDungChuFeGui_CaTangVaGiam(string sortBy, string sortType, string expected)
    {
        var a = SeedGuestStay("101", 18, "Khach C");
        var b = SeedGuestStay("102", 19, "Khach A");
        var c = SeedGuestStay("103", 20, "Khach B");
        await RefreshAsync();
        var ids = new Dictionary<char, int>
        {
            ['A'] = _rig.DeclarationId(a.Stay, a.Customer), ['B'] = _rig.DeclarationId(b.Stay, b.Customer), ['C'] = _rig.DeclarationId(c.Stay, c.Customer),
        };
        await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [ids['B']], RequestId = "sort-b" });   // B «Đã xuất» ⇒ có hai trạng thái để sắp

        var overdue = await _rig.Request().Service.SearchPagedAsync(new DeclarationSearchCommand { OverdueOnly = true, SortBy = sortBy, SortType = sortType });
        var plain = await _rig.Request().Service.SearchPagedAsync(new DeclarationSearchCommand { SortBy = sortBy, SortType = sortType });

        var wanted = expected.Select(x => ids[x]).ToList();
        overdue.Data!.Select(x => x.Id).Should().Equal(wanted);
        plain.Data!.Select(x => x.Id).Should().Equal(wanted);   // lưới không bật «Quá hạn» sắp y hệt
    }

    [Fact]
    public async Task XuatTatCa_ChiSanSang_SoTrenNutKhop_HoSoDaXuatVanXuatLaiTheoDong()
    {
        var a = SeedGuestStay("101", 18, "Khách A");
        var b = SeedGuestStay("102", 19, "Khách B");
        await RefreshAsync();
        var (idA, idB) = (_rig.DeclarationId(a.Stay, a.Customer), _rig.DeclarationId(b.Stay, b.Customer));
        await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [idA], RequestId = "one-a" });

        var count = await _rig.Request().Service.CountAsync(new DeclarationSearchCommand { ExportableOnly = true });
        var reverted = await _rig.Request().Service.CountAsync(new DeclarationSearchCommand { ExportableOnly = true, OnlyCheckinReverted = true });
        var all = await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { SelectAllByFilter = true, RequestId = "all-1" });
        var again = await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [idA], RequestId = "again-a" });

        count.Data!.Single(x => x.Status == EStayDeclarationStatus.Ready).Count.Should().Be(1);
        count.Data!.Where(x => x.Status != null && x.Status != EStayDeclarationStatus.Ready).Should().OnlyContain(x => x.Count == 0);   // phần tử null = «Tất cả»
        reverted.Data!.Should().OnlyContain(x => x.Count == 0);
        all.Data!.Batches.Single().RowCount.Should().Be(1);
        _rig.Column(idB, "LastExportId").Should().Be(all.Data!.Batches.Single().Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        again.Data!.Batches.Single().RowCount.Should().Be(1);   // chọn từng dòng vẫn xuất lại hồ sơ Đã xuất
    }

    [Fact]
    public async Task XuatTatCa_DangBatQuaHan_ChiXuatHoSoQuaHan()
    {
        var a = SeedGuestStay("101", 18, "Khách A");
        var b = SeedGuestStay("102", 19, "Khách B");
        await RefreshAsync();
        var (idA, idB) = (_rig.DeclarationId(a.Stay, a.Customer), _rig.DeclarationId(b.Stay, b.Customer));
        NotYetDue(idB);

        var all = await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { SelectAllByFilter = true, OverdueOnly = true, RequestId = "od-1" });

        all.Data!.Batches.Single().RowCount.Should().Be(1);
        _rig.Column(idA, "Status").Should().Be("2");
        _rig.Column(idB, "Status").Should().Be("1");
    }

    [Fact]
    public async Task CoCan_DoiTheoTrangThai_CungLuatVoiLenh()
    {
        var a = SeedGuestStay("101", 20, "Khách A");
        await RefreshAsync();
        var id = _rig.DeclarationId(a.Stay, a.Customer);

        async Task<(bool Export, bool Confirm, bool Report, bool Retry, bool Redeclare)> FlagsAsync()
        {
            var row = (await _rig.Request().Service.SearchPagedAsync(new DeclarationSearchCommand())).Data!.Single(x => x.Id == id);
            return (row.CanExport, row.CanConfirm, row.CanReportError, row.CanRetry, row.CanRedeclare);
        }

        (await FlagsAsync()).Should().Be((true, false, false, false, false));
        await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [id], RequestId = "f-1" });
        (await FlagsAsync()).Should().Be((true, true, true, false, false));
        await _rig.Request().Service.ReportErrorAsync(new DeclarationProcessCommand { Ids = [id], Text = "Sai tên", RequestId = "f-2" });
        (await FlagsAsync()).Should().Be((false, false, false, true, false));
        await _rig.Request().Service.RetryAsync(new DeclarationProcessCommand { Ids = [id], RequestId = "f-3" });
        await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [id], RequestId = "f-4" });
        await _rig.Request().Service.ConfirmAsync(new DeclarationProcessCommand { Ids = [id], RequestId = "f-5" });
        (await FlagsAsync()).Should().Be((false, false, false, false, true));
    }

    [Fact]
    public async Task SaiTrangThai_CauNeuDungLyDo_KhongNoiDuLieuDaThayDoi()
    {
        var a = SeedGuestStay("101", 20, "Khách A");
        await RefreshAsync();
        var id = _rig.DeclarationId(a.Stay, a.Customer);

        var confirm = (await _rig.Request().Service.ConfirmAsync(new DeclarationProcessCommand { Ids = [id], RequestId = "s-1" })).Data!.Rows.Single();
        var report = (await _rig.Request().Service.ReportErrorAsync(new DeclarationProcessCommand { Ids = [id], Text = "x", RequestId = "s-2" })).Data!.Rows.Single();
        var redeclare = (await _rig.Request().Service.RedeclareAsync(new DeclarationProcessCommand { Ids = [id], Text = "x", RequestId = "s-3" })).Data!.Rows.Single();

        confirm.Message.Should().Be("Chỉ xác nhận được hồ sơ Đã xuất; hồ sơ này đang Sẵn sàng");
        report.Message.Should().Be("Chỉ báo lỗi được hồ sơ Đã xuất; hồ sơ này đang Sẵn sàng");
        redeclare.Message.Should().Be("Chỉ khai báo lại được hồ sơ Đã khai báo; hồ sơ này đang Sẵn sàng");
        new[] { confirm, report, redeclare }.Should().OnlyContain(x => !x.Ok && x.ReasonCode == "ERR-STATE");
    }

    [Fact]
    public async Task TenNguoiXuat_TenHoSoBiLoai_ChiOPhanHoi_KhongVaoRequestIdVaNhatKy()
    {
        var a = SeedGuestStay("101", 20, "Nguyễn Văn Đủ");
        var (_, other) = _rig.SeedStay(1, "102");
        var noCard = _rig.SeedCustomer(1, "Trần Thị Thiếu", card: null, type: null);
        _rig.SeedGuest(1, other, noCard);
        await RefreshAsync();
        var (ready, incomplete) = (_rig.DeclarationId(a.Stay, a.Customer), _rig.DeclarationId(other, noCard));
        var command = new DeclarationExportCommand { Ids = [ready, incomplete], RequestId = "n-1" };

        var first = await _rig.Request().Service.ExportAsync(command);
        var replay = await _rig.Request().Service.ExportAsync(command);
        var batches = await _rig.Request().Service.SearchExportsAsync(new DeclarationExportSearchCommand());

        first.Data!.Excluded.Single().FullName.Should().Be("Trần Thị Thiếu");
        replay.Data!.IsDuplicate.Should().BeTrue();
        replay.Data!.Excluded.Single().FullName.Should().Be("Trần Thị Thiếu");
        batches.Data!.Single().CreatedUserName.Should().Be("Lễ tân Một");
        _rig.RequestJson().Should().NotContain("Trần").And.NotContain("Nguyễn");
        _rig.LogLines().Should().NotContain(x => x.Contains("Trần") || x.Contains("Nguyễn"));
    }

    [Fact]
    public async Task DuocMienQuaHan_KhongCoSoPhutQuaHan_KhongLotVaoNutQuaHan()
    {
        var (_, stay) = _rig.SeedStay(1, "101", status: 4, checkIn: new DateTime(2026, 11, 18, 14, 0, 0));
        var child = _rig.SeedCustomer(1, "Khách Miễn", card: null, type: null, birthday: new DateTime(1990, 1, 1));
        _rig.SeedGuest(1, stay, child, noIdDocument: true);
        await RefreshAsync();
        var id = _rig.DeclarationId(stay, child);
        var service = _rig.Request().Service;

        var row = (await service.SearchPagedAsync(new DeclarationSearchCommand())).Data!.Single(x => x.Id == id);
        var overdue = await service.SearchPagedAsync(new DeclarationSearchCommand { OverdueOnly = true });

        row.MissingCodes.Should().Be("THIEU_GIAY_TO");
        row.MinutesOverdue.Should().BeNull();
        row.IsOverdue.Should().BeFalse();
        overdue.Data!.Select(x => x.Id).Should().NotContain(id);
    }

    // ── Hai người cùng thao tác: lúc ghi lô phải khoá + đọc lại từng hồ sơ (decisions #23, R-07-02-19) ──

    /// <summary>Gieo hai hồ sơ Sẵn sàng.</summary>
    private async Task<(int A, int B)> SeedTwoReadyAsync()
    {
        var a = SeedGuestStay("101", 18, "Khách A");
        var b = SeedGuestStay("102", 19, "Khách B");
        await RefreshAsync();
        return (_rig.DeclarationId(a.Stay, a.Customer), _rig.DeclarationId(b.Stay, b.Customer));
    }

    /// <summary>Lệnh xuất của «tôi»; <paramref name="otherSql"/> chạy ngay trước lần khoá hồ sơ đầu tiên (người khác vừa thao tác xong).</summary>
    private async Task<DeclarationExportResultDTO> ExportWhileOtherActsAsync(DeclarationExportCommand command, string otherSql)
    {
        var mine = _rig.Request();
        mine.Lock.BeforeLock = () => mine.Db.Database.ExecuteSqlRawAsync(otherSql);
        var response = await mine.Service.ExportAsync(command);
        response.Status.Should().BeTrue(response.Message);
        return response.Data!;
    }

    [Fact]
    public async Task XuatTatCa_NguoiKhacVuaXuatMotHoSo_HoSoDoKhongVaoFileLanHai()
    {
        var (idA, idB) = await SeedTwoReadyAsync();

        var result = await ExportWhileOtherActsAsync(
            new DeclarationExportCommand { SelectAllByFilter = true, RequestId = "race-all" },
            $"UPDATE \"StayDeclaration\" SET Status = 2, LastExportId = 900 WHERE Id = {idA}");

        result.Batches.Single().RowCount.Should().Be(1);
        result.Excluded.Single().Id.Should().Be(idA);
        result.Excluded.Single().Message.Should().Be(DeclarationRules.MsgExportedMeanwhile);
        _rig.Column(idA, "LastExportId").Should().Be("900");
        _rig.History(idA).Should().NotContain(x => x.Contains(":EXPORT:"));
        _rig.LockJournal.Where(x => x.StartsWith("decl:", StringComparison.Ordinal)).Should().Equal($"decl:{Math.Min(idA, idB)}:tx=True", $"decl:{Math.Max(idA, idB)}:tx=True");
    }

    [Fact]
    public async Task XuatTatCa_HoSoDuyNhatVuaBiXuat_KhongTaoLoRong()
    {
        var a = SeedGuestStay("101", 18, "Khách A");
        await RefreshAsync();
        var idA = _rig.DeclarationId(a.Stay, a.Customer);

        var result = await ExportWhileOtherActsAsync(
            new DeclarationExportCommand { SelectAllByFilter = true, RequestId = "race-only" },
            $"UPDATE \"StayDeclaration\" SET Status = 2, LastExportId = 900 WHERE Id = {idA}");

        result.Batches.Should().BeEmpty();
        result.Excluded.Single().Id.Should().Be(idA);
        _rig.Count("StayDeclarationExport").Should().Be(0);
    }

    [Theory]
    [InlineData("Status = 3")]                                            // vừa được xác nhận đã khai báo
    [InlineData("Status = 0, MissingCodes = 'THIEU_GIAY_TO'")]            // vừa được làm mới thành Chưa đủ
    public async Task XuatTungDong_HoSoDoiTrangThaiTrongLucCho_BiLoai(string change)
    {
        var (idA, idB) = await SeedTwoReadyAsync();

        var result = await ExportWhileOtherActsAsync(
            new DeclarationExportCommand { Ids = [idA, idB], RequestId = "race-pick" },
            $"UPDATE \"StayDeclaration\" SET {change} WHERE Id = {idA}");

        result.Batches.Single().RowCount.Should().Be(1);
        result.Excluded.Single().ReasonCode.Should().Be("ERR-STATE");
        _rig.Column(idA, "LastExportId").Should().Be("-");
    }

    [Fact]
    public async Task Xuat_HoSoDangBiNguoiKhacGiu_ChiHoSoDoBiLoai()
    {
        var (idA, idB) = await SeedTwoReadyAsync();
        var mine = _rig.Request();
        mine.Lock.BusyIds.Add(idA);

        var result = (await mine.Service.ExportAsync(new DeclarationExportCommand { Ids = [idA, idB], RequestId = "busy" })).Data!;

        result.Batches.Single().RowCount.Should().Be(1);
        result.Excluded.Single().ReasonCode.Should().Be(DeclarationRules.CodeBusy);
        _rig.Column(idA, "Status").Should().Be("1");
    }
}
