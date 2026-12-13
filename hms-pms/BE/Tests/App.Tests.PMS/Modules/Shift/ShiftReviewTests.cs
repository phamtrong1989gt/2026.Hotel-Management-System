using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>
/// Các điểm của review độc lập #26 (A-108): đếm mù KHÔNG lọt qua báo cáo / bảng giao dịch (chủ ca của ca chưa đóng), khách sạn khác không đọc / duyệt được, chỉ mục duy nhất của Mở ca vỡ ⇒ ERR-STATE,
/// miễn đếm lại CHẶT, <c>ResultJson</c> không mang tên người dùng, đếm người dùng bằng truy vấn DISTINCT, phân trang giao dịch ở CSDL.
/// </summary>
public sealed class ShiftReviewTests : IDisposable
{
    private readonly ShiftRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<int> SeedRichShiftAsync()
    {
        var shiftId = await _rig.OpenAsync(ShiftRig.Owner, 1_000_000m);
        var edit = await _rig.Request().Service.EditOpening(new EditShiftOpeningCommand { NewOpeningCash = 1_100_000m, EditReason = "Nhầm tờ", RequestId = "edit-1" });
        edit.Status.Should().BeTrue(edit.Message);
        _rig.Transaction(shiftId, -300_000m);
        _rig.Transaction(shiftId, 50_000m);
        _rig.Transaction(shiftId, -200_000m, isCash: false, serviceId: 2, serviceName: "Thẻ");
        _rig.Transaction(shiftId, -80_000m, hasRealCash: false);
        return shiftId;
    }

    [Fact]
    public async Task BaoCao_ChuCaCuaCaChuaDong_ChiKhoiPhiTien_QuanLyThayDu_CaDaDongThiChuCaThayDu()
    {
        var shiftId = await SeedRichShiftAsync();

        var owner = (await _rig.Request(ShiftRig.Owner).Service.GetById(shiftId)).Data;
        owner.NumbersHidden.Should().BeTrue();
        owner.IsDraft.Should().BeTrue();
        (owner.Methods, owner.Days, owner.Settles, owner.OpeningEdits, owner.Drops, owner.Payouts, owner.DayCuts).Should().Match<(List<App.Modules.PMS.Application.DTO.ShiftMethodRowDTO>, List<App.Modules.PMS.Application.DTO.ShiftDayRowDTO>, List<App.Modules.PMS.Application.DTO.ShiftSettleRowDTO>, List<App.Modules.PMS.Application.DTO.ShiftOpeningEditDTO>, List<App.Modules.PMS.Application.DTO.ShiftCashMovementDTO>, List<App.Modules.PMS.Application.DTO.ShiftCashMovementDTO>, List<App.Modules.PMS.Application.DTO.ShiftDayCutDTO>)>(
            t => t.Item1.Count == 0 && t.Item2.Count == 0 && t.Item3.Count == 0 && t.Item4.Count == 0 && t.Item5.Count == 0 && t.Item6.Count == 0 && t.Item7.Count == 0, "khối 3, 4, 5a, 5b, 5c, mốc đóng ngày: không trả");
        (owner.Reversals.RealCount, owner.Reversals.RealTotal, owner.Reversals.Settles.Count).Should().Be((0, 0m, 0), "khối 5d cũng ẩn");
        (owner.TotalCashIn, owner.TotalCashOut, owner.TotalDrop, owner.TotalPayout, owner.ExpectedCash, owner.FirstCountedCash).Should().Be((null, null, null, null, null, null));

        var manager = (await _rig.Request(ShiftRig.Manager).Service.GetById(shiftId)).Data;
        manager.NumbersHidden.Should().BeFalse();
        manager.Methods.Should().HaveCount(2);
        manager.Days.Should().NotBeEmpty();
        manager.Settles.Should().ContainSingle();
        manager.OpeningEdits.Should().ContainSingle().Which.OldOpeningCash.Should().Be(1_000_000m);
        (manager.TotalCashIn, manager.TotalCashOut, manager.ExpectedCash).Should().Be((300_000m, 50_000m, 1_350_000m));

        await _rig.Request().Service.ViewDifference(new ShiftViewDifferenceCommand { CountedCash = 1_350_000m, RequestId = "v1" });
        var close = await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 1_350_000m, ExpectedCashSeen = 1_350_000m, RequestId = "c1" });
        close.Status.Should().BeTrue(close.Message);
        var closed = (await _rig.Request(ShiftRig.Owner).Service.GetById(shiftId)).Data;
        closed.NumbersHidden.Should().BeFalse("ca đã đóng: chủ ca thấy đủ (R-10-02-41)");
        closed.Methods.Should().HaveCount(2);
        closed.ExpectedCash.Should().Be(1_350_000m);
    }

    [Fact]
    public async Task BaoCao_KhoiSuaTienDauCa_ChiTran200LanMoiNhat_SapTangDan_KemTongSoThat_VaTienDauCaLucMoLayLanSuaDauTien()
    {
        var shiftId = await _rig.OpenAsync(ShiftRig.Owner, 1_000m);
        var start = new DateTime(2026, 1, 1);
        for (var i = 1; i <= ShiftService.MaxOpeningEdits + 5; i++)
            _rig.Base.SeedRaw("ShiftOpeningEdit", ("HotelId", 1), ("ShiftId", shiftId), ("OldOpeningCash", (1_000 + i - 1).ToString()), ("NewOpeningCash", (1_000 + i).ToString()),
                ("EditReason", "lần " + i), ("CreatedDate", start.AddMinutes(i).ToString("yyyy-MM-dd HH:mm:ss")), ("CreatedUser", ShiftRig.Owner));

        var report = (await _rig.Request(ShiftRig.Manager).Service.GetById(shiftId)).Data;

        report.OpeningEditCount.Should().Be(205, "tổng số lần sửa THẬT");
        report.OpeningEdits.Should().HaveCount(200, "trần R88");
        report.OpeningEdits.Select(x => x.CreatedDate).Should().BeInAscendingOrder("sắp tăng dần theo giờ (R-10-05-23)");
        report.OpeningEdits[0].EditReason.Should().Be("lần 6", "200 lần MỚI NHẤT: bỏ 5 lần cũ nhất");
        report.OpeningEdits[^1].EditReason.Should().Be("lần 205");
        report.OpeningCashAtOpen.Should().Be(1_000m, "số cũ của lần sửa ĐẦU TIÊN dù đã bị cắt khỏi danh sách");
    }

    [Fact]
    public async Task BangGiaoDich_ChuCaCuaCaChuaDongBiTuChoi_QuanLyThay_PhanTrangODauCSDL_CaDaDongChuCaThay()
    {
        var shiftId = await SeedRichShiftAsync();

        var denied = await _rig.Request(ShiftRig.Owner).Service.SearchTransactionsAsync(new ShiftTransactionSearchPagedCommand { ShiftId = shiftId, PageIndex = 1, PageSize = 2 });
        denied.Status.Should().BeFalse();
        denied.Message.Should().Be(ShiftRules.MsgTransactionsHidden);
        (denied.Data?.Count ?? 0).Should().Be(0, "không trả dòng nào có số tiền");

        var first = await _rig.Request(ShiftRig.Manager).Service.SearchTransactionsAsync(new ShiftTransactionSearchPagedCommand { ShiftId = shiftId, PageIndex = 1, PageSize = 2 });
        var second = await _rig.Request(ShiftRig.Manager).Service.SearchTransactionsAsync(new ShiftTransactionSearchPagedCommand { ShiftId = shiftId, PageIndex = 2, PageSize = 2 });
        first.Status.Should().BeTrue();
        first.Data.Should().HaveCount(2);
        first.Total.Should().Be(4);
        second.Data.Should().HaveCount(2);
        first.Data.Select(x => x.Id).Concat(second.Data.Select(x => x.Id)).Should().OnlyHaveUniqueItems().And.BeInAscendingOrder("sắp theo giờ ghi rồi Id");

        await _rig.Request().Service.ViewDifference(new ShiftViewDifferenceCommand { CountedCash = 1_350_000m, RequestId = "v1" });
        await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 1_350_000m, ExpectedCashSeen = 1_350_000m, RequestId = "c1" });
        (await _rig.Request(ShiftRig.Owner).Service.SearchTransactionsAsync(new ShiftTransactionSearchPagedCommand { ShiftId = shiftId, PageIndex = 1, PageSize = 50 })).Data.Should().HaveCount(4);
    }

    private async Task<(int ShiftId, int RequestId)> PendingAsync()
    {
        _rig.SetSetting(1, threshold: 10m);
        var shiftId = await _rig.OpenAsync(ShiftRig.Owner, 100m);
        await _rig.Request().Service.ViewDifference(new ShiftViewDifferenceCommand { CountedCash = 40m, RequestId = "pv" });
        var close = await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 40m, ExpectedCashSeen = 100m, DifferenceReason = "Mất", RequestId = "pc" });
        return (shiftId, close.Data.CloseRequestId!.Value);
    }

    [Fact]
    public async Task KhachSanKhac_KhongDocKhongDuyetKhongTuChoiDuocCaHayYeuCauCuaKhachSanNay()
    {
        var (shiftId, requestId) = await PendingAsync();
        var other = ShiftRig.Dept2;

        (await _rig.Request(ShiftRig.Manager, other).Service.GetById(shiftId)).Status.Should().BeFalse();
        (await _rig.Request(ShiftRig.Manager, other).Service.GetCloseRequestById(requestId)).Status.Should().BeFalse();
        var approve = await _rig.Request(ShiftRig.Manager, other).Service.Approve(new DecideShiftCloseRequestCommand { CloseRequestId = requestId, DecisionNote = "x", RequestId = "x1" });
        var reject = await _rig.Request(ShiftRig.Manager, other).Service.Reject(new DecideShiftCloseRequestCommand { CloseRequestId = requestId, DecisionNote = "x", RequestId = "x2" });
        (approve.Status, approve.Field).Should().Be((false, "CloseRequestId"));
        (reject.Status, reject.Field).Should().Be((false, "CloseRequestId"));
        _rig.Base.Rows("SELECT Status FROM \"ShiftCloseRequest\"").Should().Equal("0");
        _rig.Base.Rows($"SELECT Status FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("2");
        _rig.Base.Rows("SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId IN ('x1', 'x2')").Should().Equal("0");
    }

    [Fact]
    public async Task MoCa_ChiMucDuyNhatVo_HaiLenhCungLuc_LenhThuaNhanErrStateVaLuuRequestId()
    {
        var request = _rig.Request();
        var fired = false;
        request.Db.SavingChanges += (_, _) =>
        {
            if (fired) return;
            fired = true;   // «lệnh kia» chen vào ngay trước lần INSERT: mô phỏng đua của hai RequestId khác nhau (R-10-01-7)
            _rig.Base.SeedRaw("Shift", ("HotelId", 1), ("UserId", ShiftRig.Owner), ("Status", 0), ("OpenedAt", "2026-11-29 08:00:00"), ("OpeningCash", "5.0"), ("CreatedUser", ShiftRig.Owner));
        };

        var response = await request.Service.Open(_rig.OpenCommand(1_000m, "race-2"));

        fired.Should().BeTrue();
        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("ERR-STATE");
        // Ở SQLite thử, dòng «lệnh kia» chen vào nằm CHUNG giao dịch nên cùng bị lùi (ngoài đời nó đã commit ở giao dịch khác ⇒ thông điệp nêu giờ mở ca): kiểm mã nguyên nhân đã lưu.
        _rig.Shifts().Should().BeLessThan(2, "không bao giờ có ca thứ hai");
        _rig.Base.Rows("SELECT ResultCode, ReasonCode FROM \"CommandRequest\" WHERE RequestId = 'race-2'").Should().Equal("ERR-STATE|ALREADY_OPEN");
    }

    [Fact]
    public async Task MienDemLai_ChiKhiSoDemMoiBangSoDaDemOLanBiTuChoi_KhacSoThiTinhMotLanDemLai()
    {
        var shiftId = await _rig.OpenAsync(ShiftRig.Owner, 1_000m);
        _rig.Transaction(shiftId, -100m);
        await _rig.Request().Service.ViewDifference(new ShiftViewDifferenceCommand { CountedCash = 1_000m, RequestId = "v1" });
        _rig.Transaction(shiftId, -10m);   // kỳ vọng đổi ⇒ lệnh Đóng bị ERR-STATE
        var stale = await _rig.Request().Service.Close(new CloseShiftCommand { CountedCash = 1_000m, ExpectedCashSeen = 1_100m, DifferenceReason = "x", RequestId = "c-stale" });
        stale.Data.ResultCode.Should().Be("ERR-STATE");

        var different = await _rig.Request().Service.ViewDifference(new ShiftViewDifferenceCommand { CountedCash = 1_050m, RejectedCloseRequestId = "c-stale", RequestId = "v2" });
        different.Status.Should().BeTrue();
        _rig.Base.Rows($"SELECT RecountCount FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("1");   // số đếm KHÁC ⇒ tính một lần đếm lại (A-108 điểm 2)
        _rig.Base.Rows("SELECT IsUsed FROM \"CommandRequest\" WHERE RequestId = 'c-stale'").Should().Equal("0");   // lượt miễn chưa bị dùng

        var same = await _rig.Request().Service.ViewDifference(new ShiftViewDifferenceCommand { CountedCash = 1_000m, RejectedCloseRequestId = "c-stale", RequestId = "v3" });
        same.Status.Should().BeTrue();
        _rig.Base.Rows($"SELECT RecountCount FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("1");   // số đếm BẰNG số bị từ chối ⇒ miễn
        _rig.Base.Rows("SELECT IsUsed FROM \"CommandRequest\" WHERE RequestId = 'c-stale'").Should().Equal("1");

        var reuse = await _rig.Request().Service.ViewDifference(new ShiftViewDifferenceCommand { CountedCash = 1_000m, RejectedCloseRequestId = "c-stale", RequestId = "v4" });
        reuse.Status.Should().BeTrue();
        _rig.Base.Rows($"SELECT RecountCount FROM \"Shift\" WHERE Id = {shiftId}").Should().Equal("2");   // lượt miễn dùng MỘT lần
    }

    [Fact]
    public async Task LuuThamSo_ResultJsonKhongMangTenNguoiDung_PhatLaiDungLaiTuId()
    {
        var first = await _rig.Request(ShiftRig.Owner, ShiftRig.Dept1, namedUsers: true).Service.SaveSetting(new SaveShiftSettingCommand
        {
            DifferenceThreshold = 100m, SharedCashDrawer = false, RequestId = "s1",
        });

        first.Status.Should().BeTrue();
        first.Data.Setting!.UpdatedUserObject.Should().NotBeNull("bản trả ra có tên");
        var json = _rig.Base.Rows("SELECT ResultJson FROM \"CommandRequest\" WHERE RequestId = 's1'").Single();
        json.Should().NotContain(NamingUserMappingService.Name, "tên người dùng không vào ResultJson (A-108 điểm 3)").And.NotContain("UserObject\":{");

        var replay = await _rig.Request(ShiftRig.Owner, ShiftRig.Dept1, namedUsers: true).Service.SaveSetting(new SaveShiftSettingCommand
        {
            DifferenceThreshold = 100m, SharedCashDrawer = false, RequestId = "s1",
        });
        replay.Data.IsDuplicate.Should().BeTrue();
        replay.Data.Setting!.UpdatedUserObject.Should().NotBeNull("phát lại dựng lại tên từ id");
    }

    [Fact]
    public async Task GetSetting_DemNguoiKhacNhauBangDistinct_MotNguoiNhieuCaChiTinhMot()
    {
        _rig.SetSetting(1, shared: false);   // mỗi người một két: hai người cùng mở ca (CF-44 mặc định BẬT — decisions Shift #49)
        await _rig.OpenAsync(ShiftRig.Owner, 100m);
        await _rig.Request(ShiftRig.Owner).Service.Close(new CloseShiftCommand { CountedCash = 100m, ExpectedCashSeen = 100m, RequestId = "c1" });
        await _rig.Request(ShiftRig.Owner).Service.Open(_rig.OpenCommand(100m, "o2"));
        await _rig.OpenAsync(ShiftRig.OtherOwner, 50m);
        await _rig.OpenAsync(ShiftRig.Owner, 70m, ShiftRig.Dept2);   // khách sạn khác không tính

        var setting = await _rig.Request().Service.GetSetting();

        setting.Data.KnownUserCount.Should().Be(2);
    }
}
