using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Folio;

/// <summary>
/// HÀNH VI thông tin khách của bill (F-08-01; R-08-01-21…30) và cấu hình Folio (F-08-10; R-08-10-2…18): tạo / sửa / xoá khi sáu ô trống, ERR-STATE khi người khác đã sửa, nhật ký «đã đổi» KHÔNG chứa giá trị, Folio đóng sổ, trần MaxPage, y nguyên không đổi gì,
/// KHOÁ HÀNG ĐỘC QUYỀN dòng đích trong giao dịch (vòng sửa #31 minor 6). Đột biến đã chạy: bỏ khoá dòng thông tin khách · bỏ khoá dòng cấu hình · bỏ so ExpectedUpdatedDate · bỏ trần MaxPage · bỏ xoá khi sáu ô trống · nhật ký ghi giá trị.
/// </summary>
public sealed class FolioPageInfoSettingTests : IDisposable
{
    private readonly FolioRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private SaveFolioPageInfoCommand Info(string requestId, string? name, DateTime? expected = null, int? room = -1, int page = 1, string? email = null, string? tax = null) => new()
    {
        ReservationId = _rig.Reservation, FolioReservationRoomId = room == -1 ? _rig.Room : room, Page = page, ReceiverName = name, ReceiverEmail = email, ReceiverTaxCode = tax,
        ExpectedUpdatedDate = expected, RequestId = requestId,
    };

    [Fact]
    public async Task ThongTinKhach_TaoRoiSua_PhienBanDungDauSo_NhatKyChiGhiDaDoi()
    {
        var request = _rig.Request(FolioRig.Owner);

        var created = await request.Service.SavePageInfo(Info("pi-1", "Công ty Alpha", tax: "123"));
        created.Status.Should().BeTrue(created.Message + request.Errors);
        created.Data.Info!.TaxCodeWarning.Should().NotBeNull("mã số thuế không đủ 10 / 13 chữ số chỉ CẢNH BÁO mềm, vẫn lưu");
        created.Data.Info.Version.Should().NotBeNull();

        var updated = await request.Service.SavePageInfo(Info("pi-2", "Công ty Beta", created.Data.Info.Version, tax: "123"));
        updated.Status.Should().BeTrue(updated.Message + request.Errors);
        updated.Data.Changed.Should().BeTrue();

        _rig.Base.Count("SELECT COUNT(*) FROM \"FolioPageInfo\"").Should().Be(1);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE '%Tên người nhận: đã đổi%'").Should().Be(2);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE '%Alpha%' OR Action LIKE '%Beta%' OR Action LIKE '%123%'").Should().Be(0, "bản sao dữ liệu cá nhân: KHÔNG ghi giá trị (R-08-01-29)");
        request.Journal.Should().Contain(x => x.StartsWith($"pageinfo:{_rig.Reservation}:{_rig.Room}:1:X", StringComparison.Ordinal));
        var stored = _rig.Base.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE ResultJson LIKE '%Alpha%' OR ResultJson LIKE '%Beta%'");
        stored.Should().Be(0, "ResultJson KHÔNG chứa dữ liệu cá nhân");
    }

    [Fact]
    public async Task ThongTinKhach_ExpectedUpdatedDateLech_ErrState_KhongGhi_VaGuiLaiCungRequestIdPhatLaiCauCu()
    {
        var request = _rig.Request(FolioRig.Owner);
        var created = await request.Service.SavePageInfo(Info("pi-1", "A"));
        var staleNull = await request.Service.SavePageInfo(Info("pi-2", "B", expected: null));
        var staleOld = await request.Service.SavePageInfo(Info("pi-3", "C", expected: created.Data.Info!.Version!.Value.AddMinutes(-5)));
        var replay = await request.Service.SavePageInfo(Info("pi-1", "A"));

        staleNull.Status.Should().BeFalse();
        staleNull.Data.ResultCode.Should().Be("ERR-STATE");
        staleOld.Data.ResultCode.Should().Be("ERR-STATE");
        staleOld.Message.Should().Contain("người khác");
        replay.Status.Should().BeTrue();
        replay.Data.IsDuplicate.Should().BeTrue();
        _rig.Base.Rows("SELECT ReceiverName FROM \"FolioPageInfo\"").Should().Equal("A");
    }

    [Fact]
    public async Task ThongTinKhach_SauO_Trong_XoaDongDaCo_VaKhongTaoDongKhiChuaCo()
    {
        var request = _rig.Request(FolioRig.Owner);
        var none = await request.Service.SavePageInfo(Info("pi-0", null, page: 2));
        none.Status.Should().BeTrue();
        none.Data.Deleted.Should().BeTrue();
        _rig.Base.Count("SELECT COUNT(*) FROM \"FolioPageInfo\"").Should().Be(0);

        var created = await request.Service.SavePageInfo(Info("pi-1", "A"));
        var cleared = await request.Service.SavePageInfo(Info("pi-2", "   ", created.Data.Info!.Version));

        cleared.Status.Should().BeTrue(cleared.Message + request.Errors);
        cleared.Data.Deleted.Should().BeTrue();
        _rig.Base.Count("SELECT COUNT(*) FROM \"FolioPageInfo\"").Should().Be(0);
    }

    [Fact]
    public async Task ThongTinKhach_EmailSai_TrangNgoaiKhoang_FolioDaDong_BiChan()
    {
        var request = _rig.Request(FolioRig.Owner);
        var badEmail = await request.Service.SavePageInfo(Info("pi-1", "A", email: "khong-hop-le"));
        var page100 = await request.Service.SavePageInfo(Info("pi-2", "A", page: 100));
        var page7 = await request.Service.SavePageInfo(Info("pi-3", "A", page: 7));
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 4 WHERE Id = {_rig.Room}");
        var closed = await request.Service.SavePageInfo(Info("pi-4", "A"));

        badEmail.Status.Should().BeFalse();
        badEmail.Message.Should().Contain("Email");
        page100.Data.ResultCode.Should().Be("PAGE_INVALID");
        page7.Data.ResultCode.Should().Be("PAGE_INVALID");
        closed.Status.Should().BeFalse();
        closed.Data.ResultCode.Should().Be("ERR-STATE");
        _rig.Base.Count("SELECT COUNT(*) FROM \"FolioPageInfo\"").Should().Be(0);
    }

    [Fact]
    public async Task XoaThongTinKhachCuaDon_XoaMoiBill_LyDoBatBuoc_LanHaiBiChan()
    {
        var request = _rig.Request(FolioRig.Owner);
        await request.Service.SavePageInfo(Info("pi-1", "A"));
        await request.Service.SavePageInfo(Info("pi-2", "B", room: null));

        var noReason = await request.Service.ClearPageInfo(new ClearFolioPageInfoCommand { ReservationId = _rig.Reservation, Reason = "  " });
        var cleared = await request.Service.ClearPageInfo(new ClearFolioPageInfoCommand { ReservationId = _rig.Reservation, Reason = "Khách yêu cầu" });
        var again = await request.Service.ClearPageInfo(new ClearFolioPageInfoCommand { ReservationId = _rig.Reservation, Reason = "Lần hai" });

        noReason.Status.Should().BeFalse();
        cleared.Status.Should().BeTrue(cleared.Message + request.Errors);
        cleared.Data.Deleted.Should().Be(2);
        again.Status.Should().BeFalse();
        again.Message.Should().Contain("không có thông tin khách");
        _rig.Base.Count("SELECT COUNT(*) FROM \"FolioPageInfo\"").Should().Be(0);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'ClearPageInfo%'").Should().Be(1);
        request.Journal.Should().Contain($"reservation:{_rig.Reservation}:X:tx=True");
    }

    [Fact]
    public async Task CauHinh_TaoLanDau_KhongTaoKhiChiXem_YNguyenKhongDoiGi_ChoSuaThiKhoaDongTrongGiaoDich()
    {
        var request = _rig.Request(FolioRig.Owner);
        var view = await request.Service.GetSetting();
        view.Data.HasRow.Should().BeFalse();
        (view.Data.MaxPage, view.Data.MaxQuantity, view.Data.AllowManualHourPrice).Should().Be((6, 100m, false));
        _rig.Base.Count("SELECT COUNT(*) FROM \"FolioSetting\"").Should().Be(0);

        var created = await request.Service.SaveSetting(new SaveFolioSettingCommand { MaxPage = 8, MaxQuantity = 50.5m, AllowManualHourPrice = true, RequestId = "s-1" });
        created.Status.Should().BeTrue(created.Message + request.Errors);
        var same = await request.Service.SaveSetting(new SaveFolioSettingCommand { MaxPage = 8, MaxQuantity = 50.5m, AllowManualHourPrice = true, ExpectedUpdatedDate = created.Data.Setting!.Version, RequestId = "s-2" });

        same.Status.Should().BeTrue();
        same.Data.Changed.Should().BeFalse();
        _rig.Base.Count("SELECT COUNT(*) FROM \"FolioSetting\" WHERE UpdatedDate IS NULL").Should().Be(1, "y nguyên ⇒ KHÔNG đổi UpdatedDate (R-08-10-18)");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Số trang Folio tối đa: 6 → 8'").Should().Be(1);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'Số lượng tối đa: 100 → 50,5'").Should().Be(1);
        request.Journal.Should().Contain("setting:X:tx=True");
        var edited = await request.Service.SaveSetting(new SaveFolioSettingCommand { MaxPage = 9, MaxQuantity = 50.5m, AllowManualHourPrice = true, ExpectedUpdatedDate = created.Data.Setting.Version, RequestId = "s-3" });
        edited.Status.Should().BeTrue(edited.Message);
        edited.Data.Setting!.Version.Should().NotBe(created.Data.Setting.Version);
    }

    [Fact]
    public async Task CauHinh_GiaTriSai_ErrState_VaGiamMaxPageDuoiTrangDangDung_KhongLuuRequestId()
    {
        var request = _rig.Request(FolioRig.Owner);
        var created = await request.Service.SaveSetting(new SaveFolioSettingCommand { MaxPage = 8, MaxQuantity = 100m, AllowManualHourPrice = false, RequestId = "s-1" });
        await _rig.PostAsync(request, _rig.WaterService, 1m, "svc", page: 3);

        var tooLow = await request.Service.SaveSetting(new SaveFolioSettingCommand { MaxPage = 2, MaxQuantity = 100m, AllowManualHourPrice = false, ExpectedUpdatedDate = created.Data.Setting!.Version, RequestId = "s-2" });
        var stale = await request.Service.SaveSetting(new SaveFolioSettingCommand { MaxPage = 7, MaxQuantity = 100m, AllowManualHourPrice = false, ExpectedUpdatedDate = null, RequestId = "s-3" });
        var badPage = await request.Service.SaveSetting(new SaveFolioSettingCommand { MaxPage = 100, MaxQuantity = 100m, AllowManualHourPrice = false, RequestId = "s-4" });
        var badQuantity = await request.Service.SaveSetting(new SaveFolioSettingCommand { MaxPage = 8, MaxQuantity = 1.0005m, AllowManualHourPrice = false, RequestId = "s-5" });
        var ok = await request.Service.SaveSetting(new SaveFolioSettingCommand { MaxPage = 3, MaxQuantity = 100m, AllowManualHourPrice = false, ExpectedUpdatedDate = created.Data.Setting.Version, RequestId = "s-6" });

        tooLow.Status.Should().BeFalse();
        tooLow.Data.ResultCode.Should().Be("MAX_PAGE_IN_USE");
        tooLow.Message.Should().Contain("trang 3");
        stale.Data.ResultCode.Should().Be("ERR-STATE");
        badPage.Message.Should().Contain("1 đến 99");
        badQuantity.Message.Should().Contain("9.999,999");
        ok.Status.Should().BeTrue(ok.Message + request.Errors);
        _rig.Base.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId IN ('s-2','s-4','s-5')").Should().Be(0, "từ chối giá trị sai / MAX_PAGE_IN_USE KHÔNG lưu theo RequestId");
        _rig.Base.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId = 's-3'").Should().Be(1, "ERR-STATE lưu theo RequestId");
    }
}
