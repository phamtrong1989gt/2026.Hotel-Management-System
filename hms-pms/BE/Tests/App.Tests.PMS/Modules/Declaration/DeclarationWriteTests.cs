using System.Text;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Declaration;

/// <summary>
/// Test HÀNH VI của module khai báo lưu trú (#37 — A-120 mục 6) trên SQLite + repository thật: lập / làm mới hồ sơ, xuất file, xác nhận / báo lỗi / thử lại / khai báo lại,
/// RequestId, IDOR khách sạn khác, quá hạn, dữ liệu cá nhân không vào nhật ký / dấu RequestId. Mỗi nhánh một ca; đột biến chạy trên bản sao ngoài cây git (lessons #3).
/// </summary>
public sealed class DeclarationWriteTests : IDisposable
{
    private readonly DeclarationRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static DeclarationRefreshCommand Range() => new() { ArrivalDateFrom = new DateTime(2026, 11, 19), ArrivalDateTo = new DateTime(2026, 11, 21) };

    private async Task<(int Stay, int Full, int NoCard)> SeedTwoGuestsAsync()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var full = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        var noCard = _rig.SeedCustomer(1, "Trần Thị Bình", card: null, type: null);
        _rig.SeedGuest(1, stay, full);
        _rig.SeedGuest(1, stay, noCard);
        (await _rig.Request().Service.RefreshAsync(Range())).Status.Should().BeTrue();
        return (stay, full, noCard);
    }

    [Fact]
    public async Task LamMoi_LapHoSo_KhachDu_SanSang_ThieuGiayTo_ChuaDu_PhongTrong_DongThieuKhach()
    {
        var (_, empty) = _rig.SeedStay(1, "102");
        var (stay, full, noCard) = await SeedTwoGuestsAsync();

        _rig.Declarations().Should().HaveCount(3);
        _rig.Column(_rig.DeclarationId(stay, full), "Status").Should().Be("1");
        _rig.Column(_rig.DeclarationId(stay, noCard), "Status").Should().Be("0");
        _rig.Column(_rig.DeclarationId(stay, noCard), "MissingCodes").Should().Be("THIEU_GIAY_TO");
        var placeholder = _rig.DeclarationId(empty, null);
        _rig.Column(placeholder, "MissingCodes").Should().Be("THIEU_KHACH");
        _rig.History(placeholder).Should().Equal("->0:REFRESH:THIEU_KHACH");
        _rig.LogLines().Should().ContainSingle(x => x.StartsWith("RefreshDeclaration:") && x.Contains("3 hồ sơ mới"));
        _rig.LogLines().Should().NotContain(x => x.Contains("Nguyễn") || x.Contains("012345678901"));
    }

    [Fact]
    public async Task LamMoi_LanHai_KhongTaoTrung_KhongTangPhienBan_KhongThemLichSu()
    {
        var (stay, full, _) = await SeedTwoGuestsAsync();
        var history = _rig.Count("StayDeclarationHistory");

        (await _rig.Request().Service.RefreshAsync(Range())).Data!.Created.Should().Be(0);

        _rig.Declarations().Should().HaveCount(2);
        _rig.Column(_rig.DeclarationId(stay, full), "ContentVersion").Should().Be("1");
        _rig.Count("StayDeclarationHistory").Should().Be(history);
    }

    [Fact]
    public async Task LamMoi_KhoangQua31Ngay_TuChoi_KhongGhi()
    {
        var result = await _rig.Request().Service.RefreshAsync(new DeclarationRefreshCommand { ArrivalDateFrom = new DateTime(2026, 10, 1), ArrivalDateTo = new DateTime(2026, 11, 1) });
        result.Status.Should().BeFalse();
        result.Message.Should().StartWith("RANGE_TOO_LARGE");
        _rig.Count("Log").Should().Be(0);
    }

    [Fact]
    public async Task LamMoi_KhachSanKhac_KhongDungHoSoKhachSan1()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        _rig.SeedGuest(1, stay, _rig.SeedCustomer(1, "A"));
        await _rig.Request(DeclarationRig.Dept2).Service.RefreshAsync(Range());
        _rig.Count("StayDeclaration").Should().Be(0);
    }

    [Fact]
    public async Task LamMoi_MienTheoTuoi_TreDuoiNguong_SanSang()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var child = _rig.SeedCustomer(1, "Bé", card: null, type: null, birthday: new DateTime(2020, 1, 1));
        _rig.SeedGuest(1, stay, child, noIdDocument: true);
        await _rig.Request().Service.RefreshAsync(Range());
        _rig.Column(_rig.DeclarationId(stay, child), "Status").Should().Be("1");
    }

    [Fact]
    public async Task LamMoi_KhachAnDanh_KhongTaoHoSo()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        _rig.SeedGuest(1, stay, _rig.SeedCustomer(1, "X", anonymized: true));
        await _rig.Request().Service.RefreshAsync(Range());
        _rig.Count("StayDeclaration").Should().Be(0);
    }

    [Fact]
    public async Task LamMoi_PhongDonRoiTapCheckin_HoSoChuaKhaiBao_HetHieuLuc_GhiOBSOLETE()
    {
        var (stay, full, _) = await SeedTwoGuestsAsync();
        _rig.Execute($"UPDATE \"ReservationRoom\" SET Status = 1 WHERE Id = {stay}");
        (await _rig.Request().Service.RefreshAsync(Range())).Data!.Obsoleted.Should().Be(2);
        var id = _rig.DeclarationId(stay, full);
        _rig.Column(id, "IsObsolete").Should().Be("1");
        _rig.History(id).Last().Should().Be("->1:OBSOLETE:");
    }

    [Fact]
    public async Task Xuat_SanSang_SangDaXuat_TaoLo_File_KhongDuLieuCaNhanTrongTenFile_NhatKy_Dau()
    {
        var (stay, full, _) = await SeedTwoGuestsAsync();
        var id = _rig.DeclarationId(stay, full);

        var result = await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [id], RequestId = "x-1" });

        result.Status.Should().BeTrue();
        var batch = result.Data!.Batches.Single();
        batch.Result.Should().Be(EStayDeclarationExportResult.Succeeded);
        batch.RowCount.Should().Be(1);
        batch.CanDownload.Should().BeTrue();
        _rig.Column(id, "Status").Should().Be("2");
        _rig.Column(id, "ExportedContentVersion").Should().Be("1");
        _rig.Column(id, "LastExportId").Should().Be(batch.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        _rig.History(id).Last().Should().Be("1>2:EXPORT:");
        var file = _rig.Files.Files.Single();
        file.Key.FileName.Should().StartWith("KhaiBaoLuuTru_1_").And.EndWith(".xml").And.NotContain("Nguyễn").And.NotContain("012345678901");
        var xml = Encoding.UTF8.GetString(file.Value);
        xml.Should().Contain("<HoTen>Nguyễn Văn An</HoTen>").And.Contain("<SoGiayTo>012345678901</SoGiayTo>").And.Contain("<NgayDen>2026-11-20</NgayDen>");
        _rig.LogLines().Should().NotContain(x => x.Contains("Nguyễn") || x.Contains("012345678901"));
        _rig.RequestJson().Should().NotContain("Nguyễn").And.NotContain("012345678901");
    }

    [Fact]
    public async Task Xuat_GuiLaiCungRequestId_TraKetQuaCu_KhongTaoLoThuHai()
    {
        var (stay, full, _) = await SeedTwoGuestsAsync();
        var id = _rig.DeclarationId(stay, full);
        await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [id], RequestId = "x-1" });

        var again = await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [id], RequestId = "x-1" });

        again.Data!.IsDuplicate.Should().BeTrue();
        _rig.Count("StayDeclarationExport").Should().Be(1);
        _rig.Files.Files.Should().HaveCount(1);
    }

    [Fact]
    public async Task Xuat_ChonQua500_TuChoi_ThieuRequestId_TuChoi()
    {
        var service = _rig.Request().Service;
        (await service.ExportAsync(new DeclarationExportCommand { Ids = Enumerable.Range(1, 501).ToList(), RequestId = "x" })).Message.Should().StartWith("EXPORT_LIMIT");
        (await service.ExportAsync(new DeclarationExportCommand { Ids = [1] })).Status.Should().BeFalse();
        _rig.Count("CommandRequest").Should().Be(0);
    }

    [Fact]
    public async Task Xuat_HoSoChuaDu_Loai_KhongConGi_KhongTaoLo()
    {
        var (stay, _, noCard) = await SeedTwoGuestsAsync();
        var result = await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [_rig.DeclarationId(stay, noCard)], RequestId = "x-2" });
        result.Status.Should().BeFalse();
        result.Message.Should().StartWith("NOTHING_TO_EXPORT");
        _rig.Count("StayDeclarationExport").Should().Be(0);
    }

    [Fact]
    public async Task Xuat_KhachAnDanhSauKhiSanSang_HoSoLoi_KHONG_DOC_DUOC_LoThanhCongMotPhan()
    {
        var (stay, full, _) = await SeedTwoGuestsAsync();
        var other = _rig.SeedCustomer(1, "Lê C", card: "098765432109");
        _rig.SeedGuest(1, stay, other);
        await _rig.Request().Service.RefreshAsync(Range());
        _rig.Execute($"UPDATE \"Customer\" SET IsAnonymized = 1 WHERE Id = {full}");
        var a = _rig.DeclarationId(stay, full);
        var b = _rig.DeclarationId(stay, other);

        var batch = (await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [a, b], RequestId = "x-3" })).Data!.Batches.Single();

        batch.Result.Should().Be(EStayDeclarationExportResult.PartiallySucceeded);
        batch.FailedCount.Should().Be(1);
        _rig.Column(a, "Status").Should().Be("4");
        _rig.Column(a, "ErrorCode").Should().Be("KHONG_DOC_DUOC_GIAY_TO");
        _rig.Column(b, "Status").Should().Be("2");
    }

    [Fact]
    public async Task Xuat_LoiGhiFile_MoiHoSoCuaLo_Loi_LOI_TAO_FILE_LoFailed()
    {
        var (stay, full, _) = await SeedTwoGuestsAsync();
        _rig.Files.FailWrites = true;
        var batch = (await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [_rig.DeclarationId(stay, full)], RequestId = "x-4" })).Data!.Batches.Single();
        batch.Result.Should().Be(EStayDeclarationExportResult.Failed);
        _rig.Column(_rig.DeclarationId(stay, full), "ErrorCode").Should().Be("LOI_TAO_FILE");
    }

    private async Task<int> ExportedAsync()
    {
        var (stay, full, _) = await SeedTwoGuestsAsync();
        var id = _rig.DeclarationId(stay, full);
        await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { Ids = [id], RequestId = "exp-" + id });
        return id;
    }

    [Fact]
    public async Task XacNhan_DaXuat_ThanhDaKhaiBao_GhiNguoiVaPhienBan_LichSuCONFIRM()
    {
        var id = await ExportedAsync();
        var result = await _rig.Request().Service.ConfirmAsync(new DeclarationProcessCommand { Ids = [id], Text = "Đã nộp", RequestId = "c-1" });

        result.Data!.Rows.Single().Ok.Should().BeTrue();
        _rig.Column(id, "Status").Should().Be("3");
        _rig.Column(id, "DeclaredBy").Should().Be(DeclarationRig.ActorId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        _rig.Column(id, "DeclaredContentVersion").Should().Be("1");
        _rig.History(id).Last().Should().Be("2>3:CONFIRM:");
        _rig.LogLines().Should().Contain(x => x.StartsWith("ConfirmDeclared: Trạng thái: Đã xuất → Đã khai báo; Ghi chú: đã đổi"));
        _rig.LogLines().Should().NotContain(x => x.Contains("Đã nộp"));
    }

    [Fact]
    public async Task XacNhan_HoSoSanSang_ErrState_KhongDoi()
    {
        var (stay, full, _) = await SeedTwoGuestsAsync();
        var id = _rig.DeclarationId(stay, full);
        var row = (await _rig.Request().Service.ConfirmAsync(new DeclarationProcessCommand { Ids = [id], RequestId = "c-2" })).Data!.Rows.Single();
        row.Ok.Should().BeFalse();
        row.ReasonCode.Should().Be("ERR-STATE");
        _rig.Column(id, "Status").Should().Be("1");
    }

    [Fact]
    public async Task XacNhan_DuLieuKhachDoiSauXuat_LoaiContentChanged_HoSoVeSanSang()
    {
        var id = await ExportedAsync();
        _rig.Execute($"UPDATE \"Customer\" SET FullName = 'Tên mới' WHERE Id = (SELECT CustomerId FROM \"StayDeclaration\" WHERE Id = {id})");

        var row = (await _rig.Request().Service.ConfirmAsync(new DeclarationProcessCommand { Ids = [id], RequestId = "c-3" })).Data!.Rows.Single();

        row.ReasonCode.Should().Be("CONTENT_CHANGED");
        _rig.Column(id, "Status").Should().Be("1");
        _rig.Column(id, "ContentVersion").Should().Be("2");
    }

    [Fact]
    public async Task XacNhan_GuiLaiCungRequestId_KhongGhiLanHai()
    {
        var id = await ExportedAsync();
        await _rig.Request().Service.ConfirmAsync(new DeclarationProcessCommand { Ids = [id], RequestId = "c-4" });
        var history = _rig.Count("StayDeclarationHistory");

        var again = await _rig.Request().Service.ConfirmAsync(new DeclarationProcessCommand { Ids = [id], RequestId = "c-4" });

        again.Data!.IsDuplicate.Should().BeTrue();
        _rig.Count("StayDeclarationHistory").Should().Be(history);
    }

    [Fact]
    public async Task IDOR_KhachSan2_XacNhanHoSoKhachSan1_NotFound_KhongDoi()
    {
        var id = await ExportedAsync();
        var service = _rig.Request(DeclarationRig.Dept2).Service;

        (await service.ConfirmAsync(new DeclarationProcessCommand { Ids = [id], RequestId = "i-1" })).Data!.Rows.Single().ReasonCode.Should().Be("NOT_FOUND");
        (await service.GetByIdAsync(id)).Status.Should().BeFalse();
        (await service.DownloadExportAsync(int.Parse(_rig.Column(id, "LastExportId"), System.Globalization.CultureInfo.InvariantCulture))).Status.Should().BeFalse();
        _rig.Column(id, "Status").Should().Be("2");
    }

    [Fact]
    public async Task BaoLoi_LyDoBatBuoc_DaXuat_ThanhLoi_CONG_TU_CHOI()
    {
        var id = await ExportedAsync();
        var service = _rig.Request().Service;
        (await service.ReportErrorAsync(new DeclarationProcessCommand { Ids = [id], RequestId = "e-1" })).Message.Should().StartWith("REQUIRED");

        (await service.ReportErrorAsync(new DeclarationProcessCommand { Ids = [id], Text = "Cổng từ chối", RequestId = "e-2" })).Data!.Rows.Single().Ok.Should().BeTrue();

        _rig.Column(id, "Status").Should().Be("4");
        _rig.Column(id, "ErrorCode").Should().Be("CONG_TU_CHOI");
        _rig.History(id).Last().Should().Be("2>4:REPORT_ERROR:CONG_TU_CHOI");
    }

    [Fact]
    public async Task BaoLoi_ChuoiSoGiayTo_TuChoi_TruKhiXacNhanKhongPhaiSo()
    {
        var id = await ExportedAsync();
        var service = _rig.Request().Service;
        var rejected = await service.ReportErrorAsync(new DeclarationProcessCommand { Ids = [id], Text = "Sai số 012345678", RequestId = "e-3" });
        rejected.Message.Should().StartWith("ID_NUMBER_IN_TEXT");
        _rig.Column(id, "Status").Should().Be("2");

        (await service.ReportErrorAsync(new DeclarationProcessCommand { Ids = [id], Text = "Sai số 012345678", NotIdNumberConfirmed = true, RequestId = "e-4" }))
            .Data!.Rows.Single().Ok.Should().BeTrue();
    }

    [Fact]
    public async Task ThuLai_Loi_DuDuLieu_ThanhSanSang_DetailGiuMaLoi()
    {
        var id = await ExportedAsync();
        await _rig.Request().Service.ReportErrorAsync(new DeclarationProcessCommand { Ids = [id], Text = "Cổng từ chối", RequestId = "r-1" });

        (await _rig.Request().Service.RetryAsync(new DeclarationProcessCommand { Ids = [id], RequestId = "r-2" })).Data!.Rows.Single().Ok.Should().BeTrue();

        _rig.Column(id, "Status").Should().Be("1");
        _rig.Column(id, "ErrorCode").Should().Be("-");
        _rig.History(id).Last().Should().Be("4>1:RETRY:CONG_TU_CHOI");
    }

    [Fact]
    public async Task ThuLai_HoSoKhongLoi_RetryNotAllowed()
    {
        var id = await ExportedAsync();
        (await _rig.Request().Service.RetryAsync(new DeclarationProcessCommand { Ids = [id], RequestId = "r-3" })).Data!.Rows.Single().ReasonCode.Should().Be("RETRY_NOT_ALLOWED");
        _rig.Column(id, "Status").Should().Be("2");
    }

    [Fact]
    public async Task KhaiBaoLai_DaKhaiBao_ThanhSanSang_MocHanMoi_LyDoChiVaoNhatKy()
    {
        var id = await ExportedAsync();
        await _rig.Request().Service.ConfirmAsync(new DeclarationProcessCommand { Ids = [id], RequestId = "d-1" });
        var basis = _rig.Column(id, "DeadlineBasisAt");

        (await _rig.Request().Service.RedeclareAsync(new DeclarationProcessCommand { Ids = [id], Text = "Sai phòng", RequestId = "d-2" })).Data!.Rows.Single().Ok.Should().BeTrue();

        _rig.Column(id, "Status").Should().Be("1");
        _rig.Column(id, "DeadlineBasisAt").Should().NotBe(basis);
        _rig.Column(id, "DeclaredContentVersion").Should().Be("1");
        _rig.History(id).Last().Should().Be("3>1:REDECLARE:");
        _rig.Column(id, "Note").Should().Be("-");
        _rig.LogLines().Should().Contain(x => x.StartsWith("RedeclareStay:") && x.Contains("Sai phòng"));
    }

    [Fact]
    public async Task KhaiBaoLai_HoSoChuaKhaiBao_ErrState()
    {
        var id = await ExportedAsync();
        (await _rig.Request().Service.RedeclareAsync(new DeclarationProcessCommand { Ids = [id], Text = "x", RequestId = "d-3" })).Data!.Rows.Single().ReasonCode.Should().Be("ERR-STATE");
    }

    [Fact]
    public async Task LamMoi_DaKhaiBao_NoiDungDoi_VeChuaDuRoiSanSang_HaiDongLichSu()
    {
        var id = await ExportedAsync();
        await _rig.Request().Service.ConfirmAsync(new DeclarationProcessCommand { Ids = [id], RequestId = "k-1" });
        _rig.Execute($"UPDATE \"Customer\" SET IdentificationCard = '079999999999' WHERE Id = (SELECT CustomerId FROM \"StayDeclaration\" WHERE Id = {id})");

        await _rig.Request().Service.RefreshAsync(Range());

        _rig.Column(id, "Status").Should().Be("1");
        _rig.History(id).TakeLast(2).Should().Equal("3>0:REFRESH:", "0>1:REFRESH:");
    }

    [Fact]
    public async Task DanhSach_MacDinh_AnHetHieuLuc_VaYeuCauXoa_MoiDenTruoc()
    {
        var (_, empty) = _rig.SeedStay(1, "102", checkIn: new DateTime(2026, 11, 20, 9, 0, 0));   // đến sớm hơn ⇒ xếp sau (R-07-01-40, decisions #24)
        var (stay, full, noCard) = await SeedTwoGuestsAsync();
        _rig.Execute($"UPDATE \"StayDeclaration\" SET ErasureRequestedAt = '2026-11-25 00:00:00' WHERE Id = {_rig.DeclarationId(stay, noCard)}");

        var page = await _rig.Request().Service.SearchPagedAsync(new DeclarationSearchCommand());

        page.Data!.Select(x => x.Id).Should().Equal(_rig.DeclarationId(stay, full), _rig.DeclarationId(empty, null));
        page.Data![1].FullName.Should().Be("Chưa có khách");
        page.Data![0].BookingReference.Should().Be("BK-101");
        page.Data![0].RoomCode.Should().Be("101");
        page.Data![0].GuestKind.Should().Be(0);
    }

    [Fact]
    public async Task QuaHan_HoSoChuaDuDenTuLau_LaQuaHan_TheDemDung()
    {
        await SeedTwoGuestsAsync();
        var service = _rig.Request().Service;

        var overdue = await service.SearchOverdueAsync(new DeclarationOverdueSearchCommand());
        var counts = await service.GetOverdueCountsAsync();

        overdue.Data!.Should().HaveCount(2).And.OnlyContain(x => x.DeadlineState == 0 && x.MinutesOverdue > 0);
        counts.Data!.OverdueVietnam.Should().Be(2);
        counts.Data!.OverdueNoGuest.Should().Be(0);
    }

    [Fact]
    public async Task QuaHan_DaKhaiBao_KhongNamTrongTapNhac()
    {
        var id = await ExportedAsync();
        await _rig.Request().Service.ConfirmAsync(new DeclarationProcessCommand { Ids = [id], RequestId = "o-1" });
        var overdue = await _rig.Request().Service.SearchOverdueAsync(new DeclarationOverdueSearchCommand { DeadlineState = 3 });
        overdue.Data!.Should().NotContain(x => x.Id == id);
    }

    [Fact]
    public async Task PhongDangOChuaCoHoSo_TheDem()
    {
        _rig.SeedStay(1, "103");
        (await _rig.Request().Service.GetOverdueCountsAsync()).Data!.RoomsWithoutRecord.Should().Be(1);
    }

    [Fact]
    public async Task TaiFile_HetHan_TuChoi_XoaFile()
    {
        var id = await ExportedAsync();
        var batchId = int.Parse(_rig.Column(id, "LastExportId"), System.Globalization.CultureInfo.InvariantCulture);
        _rig.Execute($"UPDATE \"StayDeclarationExport\" SET FileExpiresAt = '2026-01-01 00:00:00' WHERE Id = {batchId}");

        var result = await _rig.Request().Service.DownloadExportAsync(batchId);

        result.Message.Should().StartWith("FILE_EXPIRED");
        _rig.Files.Files.Should().BeEmpty();
    }

    [Fact]
    public async Task DanhSachKhachLuuTru_Xem_GhiMotDongNhatKy_KhongDuLieuCaNhan()
    {
        await SeedTwoGuestsAsync();
        var result = await _rig.Request().Service.SearchGuestListAsync(new DeclarationGuestListCommand { FromDate = new DateTime(2026, 11, 20), LogView = true });

        result.Data!.Should().HaveCount(2);
        result.Data!.Select(x => x.Sequence).Should().Equal(1, 2);
        result.Data!.Should().Contain(x => x.IdentificationText == "Căn cước công dân: 012345678901");
        _rig.LogLines().Should().ContainSingle(x => x.StartsWith("ViewGuestList"));
        _rig.LogLines().Should().NotContain(x => x.Contains("012345678901") || x.Contains("Nguyễn"));
    }
}
