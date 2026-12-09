using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Declaration;

/// <summary>
/// Test HÀNH VI của quy tắc thuần khai báo lưu trú (#37 — <see cref="DeclarationRules"/>): mục còn thiếu + miễn tuổi (R-07-01-13, 26), máy trạng thái K44 (R-07-01-19…22), hạn / quá hạn (R-07-04-4…11),
/// chuỗi số giấy tờ trong ô văn bản (R-07-03-20). Mỗi nhánh một ca để đột biến bỏ nhánh ⇒ đỏ (lessons #3, #29).
/// </summary>
public sealed class DeclarationRulesTests
{
    private static readonly DateTime Arrival = new(2026, 11, 20, 14, 0, 0);

    [Fact]
    public void MucThieu_KhachDu_Rong()
        => DeclarationRules.MissingCodes(new DeclarationGuestFacts(true, "012345678901", EIdentificationType.CitizenId, false, null, Arrival, true), 12).Should().BeNull();

    [Fact]
    public void MucThieu_DongThieuKhach_THIEU_KHACH()
        => DeclarationRules.MissingCodes(new DeclarationGuestFacts(false, null, null, false, null, Arrival, true), 12).Should().Be("THIEU_KHACH");

    [Fact]
    public void MucThieu_CoSoKhongLoai_ChiThieuLoai()
        => DeclarationRules.MissingCodes(new DeclarationGuestFacts(true, "B1234567", null, false, null, Arrival, true), 12).Should().Be("THIEU_LOAI_GIAY_TO");

    [Fact]
    public void MucThieu_KhongSo_QuocTichKhongTraDuoc_ThieuNgayDen_DuBaMa()
        => DeclarationRules.MissingCodes(new DeclarationGuestFacts(true, " ", EIdentificationType.Passport, false, null, null, false), 12)
            .Should().Be("THIEU_GIAY_TO;QUOC_TICH_KHONG_TRA_DUOC;THIEU_NGAY_DEN");

    [Theory]
    [InlineData(11, true)]    // dưới ngưỡng ⇒ miễn
    [InlineData(12, false)]   // bằng ngưỡng ⇒ không miễn
    public void MienTheoTuoi_SoVoiNguong(int age, bool exempt)
    {
        var birthday = Arrival.Date.AddYears(-age);
        var missing = DeclarationRules.MissingCodes(new DeclarationGuestFacts(true, null, null, true, birthday, Arrival, true), 12);
        (missing is null).Should().Be(exempt);
    }

    [Fact]
    public void MienTheoTuoi_KhongTick_HoacKhongNgaySinh_VanThieu()
    {
        DeclarationRules.MissingCodes(new DeclarationGuestFacts(true, null, null, false, Arrival.AddYears(-3), Arrival, true), 12).Should().Be("THIEU_GIAY_TO");
        DeclarationRules.MissingCodes(new DeclarationGuestFacts(true, null, null, true, null, Arrival, true), 12).Should().Be("THIEU_GIAY_TO");
    }

    [Fact]
    public void Tuoi_ChuaToiSinhNhat_TruMotNam()
        => DeclarationRules.AgeOn(new DateTime(2014, 12, 25), new DateTime(2026, 12, 24)).Should().Be(11);

    [Fact]
    public void K44_ChuaDu_DuDuLieu_SangSanSang()
        => DeclarationRules.Evaluate(EStayDeclarationStatus.Incomplete, true, 1, null, null).Should().Equal(new DeclarationStep(EStayDeclarationStatus.Incomplete, EStayDeclarationStatus.Ready));

    [Fact]
    public void K44_SanSang_ThieuLai_VeChuaDu()
        => DeclarationRules.Evaluate(EStayDeclarationStatus.Ready, false, 1, null, null).Should().Equal(new DeclarationStep(EStayDeclarationStatus.Ready, EStayDeclarationStatus.Incomplete));

    [Fact]
    public void K44_DaXuat_NoiDungDoi_VeSanSang_KhongDoi_Giu()
    {
        DeclarationRules.Evaluate(EStayDeclarationStatus.Exported, true, 2, 1, null).Should().Equal(new DeclarationStep(EStayDeclarationStatus.Exported, EStayDeclarationStatus.Ready));
        DeclarationRules.Evaluate(EStayDeclarationStatus.Exported, false, 1, 1, null).Should().BeEmpty();   // R-07-01-28: thiếu do cờ ⇒ giữ
    }

    [Fact]
    public void K44_DaKhaiBao_NoiDungDoi_HaiBuoc_ChuaDuRoiSanSang()
        => DeclarationRules.Evaluate(EStayDeclarationStatus.Declared, true, 3, 2, 2).Should().Equal(
            new DeclarationStep(EStayDeclarationStatus.Declared, EStayDeclarationStatus.Incomplete),
            new DeclarationStep(EStayDeclarationStatus.Incomplete, EStayDeclarationStatus.Ready));

    [Fact]
    public void K44_DaKhaiBao_KhongDoi_Giu()
        => DeclarationRules.Evaluate(EStayDeclarationStatus.Declared, true, 2, 2, 2).Should().BeEmpty();

    [Fact]
    public void K44_Loi_ThieuDuLieu_VeChuaDu_DuDuLieu_GiuLoi()
    {
        DeclarationRules.Evaluate(EStayDeclarationStatus.Error, false, 1, 1, null).Should().Equal(new DeclarationStep(EStayDeclarationStatus.Error, EStayDeclarationStatus.Incomplete));
        DeclarationRules.Evaluate(EStayDeclarationStatus.Error, true, 1, 1, null).Should().BeEmpty();
    }

    [Fact]
    public void Han_VietNam_TruocGioHan_TrongNgay_SauGioHan_SangHomSau()
    {
        var s = DeclarationSettingDefaults.Values;   // 23:00 · 08:00 · 12 giờ
        DeclarationRules.Deadline(new DateTime(2026, 11, 20, 22, 59, 0), 0, false, s).Should().Be(new DateTime(2026, 11, 20, 23, 0, 0));
        DeclarationRules.Deadline(new DateTime(2026, 11, 20, 23, 30, 0), 0, false, s).Should().Be(new DateTime(2026, 11, 21, 8, 0, 0));
    }

    [Fact]
    public void Han_NuocNgoai_CongGio_ChuaXacDinh_Null()
    {
        var s = DeclarationSettingDefaults.Values;
        DeclarationRules.Deadline(Arrival, 1, false, s).Should().Be(Arrival.AddHours(12));
        DeclarationRules.Deadline(Arrival, null, false, s).Should().BeNull();
    }

    [Fact]
    public void Han_DongThieuKhach_LaHanSomHon()
    {
        var s = DeclarationSettingDefaults.Values;
        DeclarationRules.Deadline(new DateTime(2026, 11, 20, 14, 0, 0), null, true, s).Should().Be(new DateTime(2026, 11, 20, 23, 0, 0));    // VN 23:00 < NN 02:00 hôm sau
        DeclarationRules.Deadline(new DateTime(2026, 11, 20, 23, 30, 0), null, true, s).Should().Be(new DateTime(2026, 11, 21, 8, 0, 0));  // VN 08:00 < NN 11:30
    }

    [Fact]
    public void TinhTrangHan_QuaHan_ConHan_ChuaXacDinh_DaKhaiBaoKhongBaoGioQuaHan()
    {
        var due = new DateTime(2026, 11, 20, 23, 0, 0);
        DeclarationRules.DeadlineState(EStayDeclarationStatus.Incomplete, due, false, due.AddMinutes(1)).Should().Be(0);
        DeclarationRules.DeadlineState(EStayDeclarationStatus.Incomplete, due, false, due).Should().Be(1);
        DeclarationRules.DeadlineState(EStayDeclarationStatus.Declared, due, false, due.AddDays(1)).Should().Be(1);
        DeclarationRules.DeadlineState(EStayDeclarationStatus.Ready, null, false, due).Should().Be(2);
    }

    [Fact]
    public void MienQuaHan_ChiKhiTick_ChiThieuGiayTo_VaDaCheckout()
    {
        DeclarationRules.IsOverdueExempt(true, "THIEU_GIAY_TO", EReservationRoomStatus.Checkout).Should().BeTrue();
        DeclarationRules.IsOverdueExempt(true, "THIEU_GIAY_TO", EReservationRoomStatus.Checkin).Should().BeFalse();
        DeclarationRules.IsOverdueExempt(true, "THIEU_GIAY_TO;THIEU_NGAY_DEN", EReservationRoomStatus.Checkout).Should().BeFalse();
        DeclarationRules.IsOverdueExempt(false, "THIEU_GIAY_TO", EReservationRoomStatus.Checkout).Should().BeFalse();
    }

    [Theory]
    [InlineData("Khách 012345678 yêu cầu", true)]
    [InlineData("CV-0123/PC06", false)]
    [InlineData("12345678", false)]
    [InlineData(null, false)]
    public void ChuoiSoGiayTo_TuChinChuSoLienTiep(string? text, bool expected) => DeclarationRules.ContainsIdNumber(text).Should().Be(expected);

    [Fact]
    public void KhoangNgay_BatBuoc_KhongDao_ToiDa31Ngay()
    {
        var d = new DateTime(2026, 11, 1);
        DeclarationRules.CheckRange(null, d, "X").Should().StartWith("RANGE_REQUIRED");
        DeclarationRules.CheckRange(d.AddDays(1), d, "X").Should().StartWith("RANGE_INVERTED");
        DeclarationRules.CheckRange(d, d.AddDays(30), "X").Should().BeNull();
        DeclarationRules.CheckRange(d, d.AddDays(31), "X").Should().Be("X");
    }

    [Fact]
    public void NoiDung_SoNguyenVan_KhongSoIdDocRevision()
    {
        var row = new StayDeclaration { FullName = "A", NationalityId = 1, IdentificationCard = "0123", IdentificationType = EIdentificationType.CitizenId, ArrivedAt = Arrival, IdDocRevision = 1 };
        DeclarationRules.ContentDiffers(row, "A", 1, "0123", EIdentificationType.CitizenId, Arrival).Should().BeFalse();
        DeclarationRules.ContentDiffers(row, "A", 1, "123", EIdentificationType.CitizenId, Arrival).Should().BeTrue();
        DeclarationRules.ContentDiffers(row, "A", 2, "0123", EIdentificationType.CitizenId, Arrival).Should().BeTrue();
    }
}
