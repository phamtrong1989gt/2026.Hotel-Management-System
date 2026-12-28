using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Hộp vệ tinh nhóm B (dev chốt 2026-12-03, `ui-review-ve-tinh-B.md` mục 6.4 — CHỈ THÊM): xem trước thao tác nhạy cảm (GAP-3 / GAP-4; CÙNG hàm lập kế hoạch giá với lệnh ghi),
/// tóm tắt ứng viên trùng hồ sơ (GAP-1), ô chọn khách có số giấy tờ (GAP-1b). Đột biến chạy trên bản sao: bỏ lọc đêm giá tay ở PlanRepriceAsync ⇒ <c>XemTruoc_DoiNhom_*</c> đỏ;
/// bỏ chặn Checkout ở xem trước ⇒ <c>XemTruoc_DoiDoiTac_DonCoPhongCheckout_*</c> đỏ; bỏ <c>Candidates</c> ⇒ <c>ThemKhachMoi_Duplicate_*</c> đỏ.
/// </summary>
public sealed class ReservationSatelliteBTests : IDisposable
{
    private const string Today = "2026-11-21";
    private static readonly DateTime D = ReservationRig.Today;
    private readonly ReservationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private decimal PriceOf(int room, DateTime night)
        => _rig.Base.Count($"SELECT CAST(Price AS INTEGER) FROM \"ReservationRoomPrice\" WHERE ReservationRoomId = {room} AND IsEffective = 1 AND Date = '{ReservationRig.Text(night.Date)}'");

    /// <summary>Đơn Booked, phòng-đơn 3 đêm D…D+2 giá 400.000, đêm D+1 giá tay 350.000; nhóm mới «Doanh nghiệp».</summary>
    private (int Reservation, int Room, int Group) SeedRegroup()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001", checkIn: D.AddHours(14), days: 3);
        for (var i = 0; i < 3; i++)
            _rig.SeedPrice(room, D.AddDays(i), 400_000);
        _rig.Base.Execute($"UPDATE \"ReservationRoomPrice\" SET IsManual = 1, IsNET = 1, Price = 350000 WHERE ReservationRoomId = {room} AND Date = '{ReservationRig.Text(D.AddDays(1))}'");
        var group = _rig.Base.SeedRaw("PartnerGroup", ("HotelId", 1), ("Code", "DN"), ("Name", "Doanh nghiệp"), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
        return (reservation, room, group);
    }

    [Fact]
    public async Task XemTruoc_DoiDoiTacSangNhomKhac_TinhLaiDemBangGia_GiuDemGiaTay_KhongGhi_KhopLenhGhi()
    {
        var (reservation, room, group) = SeedRegroup();
        var partner = SeedPartner("DN1", group);
        var r = _rig.Request();
        r.DayPrices.Price = 650_000;

        var preview = await r.Service.PreviewChange(new ReservationChangePreviewQuery { Mode = "Partner", ReservationId = reservation, PartnerId = partner, PartnerGroupId = group });

        preview.Status.Should().BeTrue(r.Errors + preview.Message);
        var p = preview.Data;
        p.BlockCode.Should().BeNull();
        p.SystemDate.Should().Be(Today);
        p.NewPartnerGroupName.Should().Be("Doanh nghiệp");
        p.PartnerOutsideGroup.Should().BeFalse("đối tác mới thuộc đúng nhóm đã chọn");
        p.AffectedRooms.Should().Be(1);
        p.RecalculatedNights.Should().Be(2);
        p.Changed.Select(x => (x.Date, x.OldPrice, x.NewPrice)).Should().Equal((D, 400_000m, (decimal?)650_000m), (D.AddDays(2), 400_000m, (decimal?)650_000m));
        p.Kept.Should().ContainSingle().Which.Reason.Should().Be("Manual");
        p.OldTotal.Should().Be(1_150_000);
        p.NewTotal.Should().Be(1_650_000);
        PriceOf(room, D).Should().Be(400_000, "xem trước KHÔNG ghi");

        var written = await r.Service.ChangePartner(Partner(reservation, partner, group, "pg-1"), true);
        written.Status.Should().BeTrue(r.Errors + written.Message);
        foreach (var night in p.Changed)
            PriceOf(room, night.Date).Should().Be(night.NewPrice!.Value, "xem trước và lệnh ghi dùng CÙNG hàm lập kế hoạch");
        PriceOf(room, D.AddDays(1)).Should().Be(350_000);
    }

    [Fact]
    public async Task XemTruoc_DoiDoiTacSangNhomKhac_ThieuGia_LietKeDem_KhongChan()
    {
        var (reservation, _, group) = SeedRegroup();
        var partner = SeedPartner("DN1", group);
        var r = _rig.Request();
        r.DayPrices.Missing.Add(D.AddDays(2));

        var p = (await r.Service.PreviewChange(new ReservationChangePreviewQuery { Mode = "Partner", ReservationId = reservation, PartnerId = partner, PartnerGroupId = group })).Data;

        p.MissingDates.Should().Equal(D.AddDays(2));
        p.MissingMessage.Should().Contain("Chưa có giá");
        p.BlockCode.Should().BeNull("thiếu giá chỉ báo trước — lệnh ghi mới chặn (THIEU_GIA)");
    }

    [Fact]
    public async Task XemTruoc_DoiDoiTac_DonCoPhongCheckout_ChanNgayKhiMo_KhongCanDoiTac()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        _rig.SeedRoom(reservation, status: 4);

        var p = (await _rig.Request().Service.PreviewChange(new ReservationChangePreviewQuery { Mode = "Partner", ReservationId = reservation })).Data;

        p.BlockCode.Should().Be("PARTNER_LOCKED");
        p.BlockMessage.Should().Contain("Checked out");
    }

    [Fact]
    public async Task XemTruoc_ThaoTacSai_DonKhachSanKhac_BiTuChoi()
    {
        var (reservation, _) = _rig.SeedBooking("BK-2026-00001");
        var (theirs, _) = _rig.SeedBooking("BK-2026-00002", hotelId: 2, partnerId: _rig.OtherPartner, typeId: _rig.Type2);
        var r = _rig.Request();

        (await r.Service.PreviewChange(new ReservationChangePreviewQuery { Mode = "x", ReservationId = reservation })).Status.Should().BeFalse();
        (await r.Service.PreviewChange(new ReservationChangePreviewQuery { Mode = "PriceGroup", ReservationId = reservation })).Status.Should().BeFalse("đổi nhóm riêng đã bỏ (A-243)");
        (await r.Service.PreviewChange(new ReservationChangePreviewQuery { Mode = "Partner", ReservationId = theirs })).Status.Should().BeFalse();
    }

    [Fact]
    public async Task XemTruoc_DoiLoaiPhong_PhongDonKhongConBooked_Chan()
    {
        var (reservation, room) = _rig.SeedBooking("BK-2026-00001");
        _rig.Base.Execute($"UPDATE \"ReservationRoom\" SET Status = 3 WHERE Id = {room}");

        var p = (await _rig.Request().Service.PreviewChange(new ReservationChangePreviewQuery { Mode = "RoomType", ReservationId = reservation, ReservationRoomId = room, RoomTypeId = _rig.Type })).Data;

        p.BlockMessage.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ThemKhachMoi_Duplicate_TraTomTatUngVien_HoTenSoGiayTo()
    {
        var (_, room) = _rig.SeedBooking("BK-2026-00001", roomId: _rig.Room101);
        var r = _rig.Request();
        r.Customers.Add(1, 901, "Nguyễn Văn A", "079123456701");
        r.Customers.Add(1, 902, "Nguyễn Văn A", "079123456702");
        r.CustomerCommands.NextOutcome = ECustomerCommandOutcome.Duplicate;

        var result = await r.Service.AddNewGuest(new AddNewGuestCommand
        {
            ReservationRoomId = room, FullName = "Nguyễn Văn A", Sex = ESex.Male, NationalityId = 1, ExpectedStatus = EReservationRoomStatus.Booked, RequestId = "n-1",
        });

        result.Status.Should().BeTrue(r.Errors + result.Message);
        result.Data.Candidates.Select(x => (x.Id, x.FullName, x.IdentificationCard)).Should().Equal((901, "Nguyễn Văn A", "••••••••6701"), (902, "Nguyễn Văn A", "••••••••6702"));
    }

    [Fact]
    public async Task ChonKhachCoSan_CoSoGiayTo_NhanGhep_KhoaNgan_KhongLietKe()
    {
        var r = _rig.Request();
        r.Customers.Add(1, 500, "Trần Thị B", "079123456789");

        (await r.Service.SearchGuestCustomers(new ReservationLookupCommand { Key = "T" })).Data.Should().BeEmpty("A-109: chưa gõ đủ 2 ký tự ⇒ không liệt kê");
        var row = (await r.Service.SearchGuestCustomers(new ReservationLookupCommand { Key = "Trần" })).Data.Should().ContainSingle().Subject;
        row.IdentificationCard.Should().Be("••••••••6789");
        row.Label.Should().Be("Trần Thị B · ••••••••6789");
    }

    // ═════════════ dev chốt 2026-12-04 (decisions #100): hộp «Đổi đối tác» GỘP đổi nhóm — Nhóm đối tác → Đối tác thuộc nhóm ═════════════

    private int SeedPartner(string code, int group)
        => _rig.Base.SeedRaw("Partner", ("HotelId", 1), ("PartnerGroupId", group), ("Code", code), ("Name", "Đối tác " + code), ("IsDefault", 0), ("Status", 1), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));

    private static ChangeReservationPartnerCommand Partner(int reservation, int partner, int? group, string requestId) => new()
    {
        ReservationId = reservation, PartnerId = partner, PartnerGroupId = group, Reason = "đổi hợp đồng", ExpectedStatus = EReservationRoomStatus.Booked, ExpectedDate = Today, RequestId = requestId,
    };

    private long ReservationRow(int reservation, string column) => _rig.Base.Count($"SELECT {column} FROM \"Reservation\" WHERE Id = {reservation}");

    [Fact]
    public async Task DoiDoiTacGop_DoiCaNhom_TinhLaiDemBangGia_GiuGiaTay_NhatKyDoiTacNhomVaSoDem()
    {
        var (reservation, room, group) = SeedRegroup();
        var partner = SeedPartner("DN1", group);
        var r = _rig.Request();
        r.DayPrices.Price = 650_000;

        var result = await r.Service.ChangePartner(Partner(reservation, partner, group, "cpg-1"), true);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        ReservationRow(reservation, "PartnerId").Should().Be(partner);
        ReservationRow(reservation, "PartnerGroupId").Should().Be(group);
        PriceOf(room, D).Should().Be(650_000);
        PriceOf(room, D.AddDays(2)).Should().Be(650_000);
        PriceOf(room, D.AddDays(1)).Should().Be(350_000, "đêm giá tay giữ nguyên (R-06-04-16)");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'ChangePartner:%Đối tác:%'").Should().Be(1);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'ChangePartner:%Nhóm đối tác:%tính lại 2 đêm, lý do%'").Should().Be(1, "nhật ký nhóm cũ → mới kèm số đêm tính lại + lý do");
    }

    [Fact]
    public async Task DoiDoiTacGop_ChiDoiDoiTacCungNhom_KhongTinhLaiGia_KhongCanQuyenDoiNhom()
    {
        var (reservation, room, _) = SeedRegroup();
        var partner = SeedPartner("KL2", _rig.Group);
        var r = _rig.Request();
        r.DayPrices.Price = 650_000;

        var result = await r.Service.ChangePartner(Partner(reservation, partner, _rig.Group, "cpg-2"), false);

        result.Status.Should().BeTrue(r.Errors + result.Message);
        ReservationRow(reservation, "PartnerId").Should().Be(partner);
        ReservationRow(reservation, "PartnerGroupId").Should().Be(_rig.Group);
        PriceOf(room, D).Should().Be(400_000, "cùng nhóm ⇒ KHÔNG tính lại giá");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE '%PartnerGroupId:%'").Should().Be(0);
    }

    [Fact]
    public async Task DoiDoiTacGop_DoiTacKhongThuocNhomDaChon_PARTNER_NOT_IN_GROUP_KhongGhi()
    {
        var (reservation, room, group) = SeedRegroup();
        var partner = SeedPartner("DN1", group);
        var r = _rig.Request();

        var result = await r.Service.ChangePartner(Partner(reservation, partner, _rig.Group, "cpg-3"), true);

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("PARTNER_NOT_IN_GROUP");
        ReservationRow(reservation, "PartnerId").Should().Be(_rig.Partner);
        PriceOf(room, D).Should().Be(400_000);
        var preview = (await r.Service.PreviewChange(new ReservationChangePreviewQuery { Mode = "Partner", ReservationId = reservation, PartnerId = partner, PartnerGroupId = _rig.Group })).Data;
        preview.PartnerOutsideGroup.Should().BeTrue("xem trước báo đối tác ngoài nhóm đã chọn");
        preview.RecalculatedNights.Should().Be(0);
    }

    [Fact]
    public async Task DoiDoiTacGop_NhomDoiMaThieuQuyenDoiNhom_NOT_ALLOWED_TruocMoiLanGhi()
    {
        var (reservation, room, group) = SeedRegroup();
        var partner = SeedPartner("DN1", group);
        var r = _rig.Request();
        r.DayPrices.Price = 650_000;

        var result = await r.Service.ChangePartner(Partner(reservation, partner, group, "cpg-4"), false);

        result.Status.Should().BeFalse();
        result.Data.ResultCode.Should().Be("NOT_ALLOWED");
        ReservationRow(reservation, "PartnerId").Should().Be(_rig.Partner);
        ReservationRow(reservation, "PartnerGroupId").Should().Be(_rig.Group);
        PriceOf(room, D).Should().Be(400_000);
        _rig.Base.Count("SELECT COUNT(*) FROM \"Log\" WHERE Action LIKE 'ChangePartner:%'").Should().Be(0);
    }

    [Fact]
    public async Task DoiDoiTacGop_DonCoPhongCheckout_Chan_DuDoiNhom()
    {
        var (reservation, _, group) = SeedRegroup();
        _rig.SeedRoom(reservation, status: 4);
        var partner = SeedPartner("DN1", group);

        var result = await _rig.Request().Service.ChangePartner(Partner(reservation, partner, group, "cpg-5"), true);

        result.Data.ResultCode.Should().Be("PARTNER_LOCKED");
    }
}
