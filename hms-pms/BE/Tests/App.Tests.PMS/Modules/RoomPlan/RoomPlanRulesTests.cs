using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using BlockEntity = App.Modules.PMS.Domain.RoomBlock;
using RoomEntity = App.Modules.PMS.Domain.Room;

namespace App.Tests.PMS.Modules.RoomPlan;

/// <summary>
/// Luật THUẦN của Sơ đồ phòng (F-05-01 R-05-01-4…13, 18, 23, 26, 28, 33, 34; F-05-02 R-05-02-17…21; F-05-04 R-05-04-18; NA-35 R-05-02-36). Mỗi nhánh một ca; ca cạnh biên: thuê giờ trong ngày, khoá chưa bắt đầu,
/// khoá rỗng, khoá quá hạn, Booked đến sau D, tổng 0 (lessons #3: đột biến đổi điều kiện ⇒ ca tương ứng đỏ).
/// </summary>
public sealed class RoomPlanRulesTests
{
    private static readonly DateTime D = new(2026, 11, 21);
    private static int _id = 100;

    private static RoomEntity Room(EHousekeepingStatus hk = EHousekeepingStatus.Clean) => new() { Id = 1, Code = "101", HousekeepingStatus = hk, Status = true };

    private static ReservationRoom Stay(EReservationRoomStatus status, DateTime checkIn, DateTime checkOut, ERentalType rental = ERentalType.Day)
        => new() { Id = ++_id, ReservationId = _id, RoomId = 1, Status = status, RentalType = rental, CheckInTime = checkIn, CheckOutTime = checkOut };

    private static BlockEntity Block(DateTime start, DateTime? planned, DateTime? actual = null, ERoomBlockType type = ERoomBlockType.OutOfOrder)
        => new() { Id = ++_id, RoomId = 1, Type = type, Reason = "Hỏng", StartDate = start, PlannedEndDate = planned, ActualEndDate = actual };

    private static RoomPlanRoomState Eval(RoomEntity room, IReadOnlyCollection<BlockEntity>? blocks = null, params ReservationRoom[] stays)
        => RoomPlanRules.Evaluate(room, blocks ?? [], stays, D);

    [Theory]
    [InlineData(EHousekeepingStatus.Dirty, ERoomPlanDisplayStatus.Dirty)]
    [InlineData(EHousekeepingStatus.Cleaning, ERoomPlanDisplayStatus.Cleaning)]
    [InlineData(EHousekeepingStatus.Clean, ERoomPlanDisplayStatus.Clean)]
    [InlineData(EHousekeepingStatus.Inspected, ERoomPlanDisplayStatus.Inspected)]
    [InlineData(EHousekeepingStatus.DoNotDisturb, ERoomPlanDisplayStatus.DoNotDisturb)]
    public void PhongTrong_HienThiTheoBuongPhong(EHousekeepingStatus hk, ERoomPlanDisplayStatus expected)
    {
        var state = Eval(Room(hk));
        state.Status.Should().Be(ERoomPlanStatus.Vacant, "R-05-01-10");
        state.DisplayStatus.Should().Be(expected, "R-05-01-13");
    }

    [Fact]
    public void KhoaHieuLuc_LanTrenDangO_ConKhachTraNgay()
    {
        var stay = Stay(EReservationRoomStatus.Checkin, D.AddDays(-1).AddHours(14), D.AddDays(2).AddHours(12));
        var state = Eval(Room(EHousekeepingStatus.Dirty), [Block(D, D.AddDays(3))], stay);
        state.Status.Should().Be(ERoomPlanStatus.OutOfOrder, "khoá hiệu lực lấn lên trên (R-05-01-4, 5)");
        state.DisplayStatus.Should().Be(ERoomPlanDisplayStatus.OutOfOrder);
        state.StillOccupiedUntil.Should().Be(stay.CheckOutTime, "R-05-01-34");
        state.UrgentClean.Should().BeFalse();
    }

    [Fact]
    public void KhoaChuaBatDau_KhongHong_NhungBookedGiaoKhoa_CanXepLai()
    {
        var booked = Stay(EReservationRoomStatus.Booked, D.AddDays(2).AddHours(14), D.AddDays(4).AddHours(12));
        var state = Eval(Room(), [Block(D.AddDays(3), D.AddDays(5))], booked);
        state.Status.Should().Be(ERoomPlanStatus.Vacant, "khoá chưa bắt đầu không làm phòng Hỏng ở D (R-05-01-6); Booked đến sau D không là Đã đặt (R-05-01-9)");
        state.NeedsReassign.Should().BeTrue("R-05-01-33: [nhận, trả) giao khoảng hiệu lực nửa mở");
        state.Block.Should().BeNull();
    }

    [Fact]
    public void KhoaHieuLucRong_KhongHong_KhongCanXepLai()
    {
        var booked = Stay(EReservationRoomStatus.Booked, D.AddHours(14), D.AddDays(2).AddHours(12));
        var empty = Block(D, D.AddDays(3), actual: D);   // EffectiveTo = ngày đóng = EffectiveFrom ⇒ rỗng
        var state = Eval(Room(), [empty], booked);
        state.Status.Should().Be(ERoomPlanStatus.Reserved, "khoá rỗng không tô, không chặn (R-05-01-6)");
        state.NeedsReassign.Should().BeFalse();
    }

    [Fact]
    public void KhoaKhacNgayCuoiTiepGiap_KhongGiaoNuaMo()
    {
        var booked = Stay(EReservationRoomStatus.Booked, D.AddDays(3).AddHours(14), D.AddDays(5).AddHours(12));
        var state = Eval(Room(), [Block(D, D.AddDays(2))], booked);   // EffectiveTo = D+3 (nửa mở) — phòng-đơn nhận D+3
        state.NeedsReassign.Should().BeFalse("khoảng nửa mở: EffectiveTo = ngày nhận ⇒ không giao");
    }

    [Fact]
    public void KhoaQuaHan_VanHong_CoNhanQuaHan()
    {
        var state = Eval(Room(), [Block(D.AddDays(-5), D.AddDays(-2))]);
        state.Status.Should().Be(ERoomPlanStatus.OutOfOrder, "IsOverdue vẫn là Hỏng (R-05-01-6)");
        state.BlockOverdue.Should().BeTrue("R-05-01-32");
    }

    [Fact]
    public void SapTra_UuTienHonDangO_CoBookedDenCungNgay_CanDonGap()
    {
        var due = Stay(EReservationRoomStatus.Checkin, D.AddDays(-2).AddHours(14), D.AddHours(12));
        var arriving = Stay(EReservationRoomStatus.Booked, D.AddHours(14), D.AddDays(1).AddHours(12));
        var state = Eval(Room(EHousekeepingStatus.Clean), null, due, arriving);
        state.Status.Should().Be(ERoomPlanStatus.DueOut, "R-05-01-7");
        state.Deciding.Should().HaveCount(2, "R-05-02-25 (c): cả hai phòng-đơn khi vừa Sắp trả vừa có Booked đến cùng ngày");
        state.ArrivalToday.Should().BeTrue("R-05-02-21");
        state.UrgentClean.Should().BeTrue("R-05-02-19: Booked nhận D ∧ Sắp trả");
    }

    [Fact]
    public void DangO_NgayTraSauD()
    {
        var state = Eval(Room(), null, Stay(EReservationRoomStatus.Checkin, D.AddDays(-1).AddHours(14), D.AddDays(1).AddHours(12)));
        state.Status.Should().Be(ERoomPlanStatus.Occupied, "R-05-01-8");
        state.DisplayStatus.Should().Be(ERoomPlanDisplayStatus.Occupied);
    }

    [Fact]
    public void ThueGioTrongNgay_Checkin_LaSapTra_KhongPhaiDangO()
    {
        var state = Eval(Room(), null, Stay(EReservationRoomStatus.Checkin, D.AddHours(9), D.AddHours(11), ERentalType.Hour));
        state.Status.Should().Be(ERoomPlanStatus.DueOut, "R-05-01-7: thuê giờ cùng ngày chỉ làm Sắp trả ở ngày nhận");
    }

    [Fact]
    public void ThueGioBooked_NhanD_KhongGiaoDem_VanDaDat()
    {
        var state = Eval(Room(), null, Stay(EReservationRoomStatus.Booked, D.AddHours(9), D.AddHours(11), ERentalType.Hour));
        state.Status.Should().Be(ERoomPlanStatus.Reserved, "R-05-01-9: Booked thuê giờ có ngày nhận = D");
    }

    [Fact]
    public void BookedNhanSauD_KhongPhaiDaDat_BookedGiuDemD_LaDaDat()
    {
        Eval(Room(), null, Stay(EReservationRoomStatus.Booked, D.AddDays(1).AddHours(14), D.AddDays(3).AddHours(12))).Status
            .Should().Be(ERoomPlanStatus.Vacant, "R-05-01-9: chỉ Booked nhận sau D ⇒ không Đã đặt");
        Eval(Room(), null, Stay(EReservationRoomStatus.Booked, D.AddDays(-1).AddHours(14), D.AddDays(1).AddHours(12))).Status
            .Should().Be(ERoomPlanStatus.Reserved, "Booked giữ đêm D (đến muộn) ⇒ Đã đặt");
    }

    [Fact]
    public void ODem_BonOCongBangTong_BanChiDemPhongKhongHong()
    {
        var rooms = new[]
        {
            Eval(Room(EHousekeepingStatus.Dirty)),
            Eval(Room(EHousekeepingStatus.Dirty), [Block(D, D.AddDays(1))]),
            Eval(Room(EHousekeepingStatus.Dirty), null, Stay(EReservationRoomStatus.Checkin, D.AddDays(-1).AddHours(14), D.AddDays(2).AddHours(12))),
            Eval(Room(), null, Stay(EReservationRoomStatus.Booked, D.AddHours(14), D.AddDays(1).AddHours(12))),
            Eval(Room(), null, Stay(EReservationRoomStatus.Checkin, D.AddDays(-1).AddHours(14), D.AddHours(12))),
        };
        var counts = RoomPlanRules.Count(rooms);
        counts.Total.Should().Be(4, "Tổng = không Hỏng (R-05-01-11)");
        counts.OutOfOrder.Should().Be(1);
        (counts.Vacant + counts.Occupied + counts.Reserved + counts.DueOut).Should().Be(counts.Total);
        counts.Vacant.Should().Be(1);
        counts.Dirty.Should().Be(2, "Bẩn chỉ đếm phòng KHÔNG Hỏng, tính chéo với Đang ở (R-05-01-12)");
    }

    [Fact]
    public void ChinTrangThaiHienThi_LuonDuChinDong_HongChiVaoDongHong_BuongPhongChiGomPhongTrong()
    {
        var rooms = new[]
        {
            Eval(Room(EHousekeepingStatus.Dirty), [Block(D, D.AddDays(1))]),                                                                            // Hỏng (Bẩn không tính — R-05-02-9)
            Eval(Room(EHousekeepingStatus.Dirty), null, Stay(EReservationRoomStatus.Checkin, D.AddDays(-1).AddHours(14), D.AddHours(12))),              // Sắp trả (Bẩn tính chéo ở ô Bẩn, KHÔNG vào dòng Bẩn)
            Eval(Room(EHousekeepingStatus.Clean), null, Stay(EReservationRoomStatus.Checkin, D.AddDays(-1).AddHours(14), D.AddDays(2).AddHours(12))),   // Đang ở
            Eval(Room(), null, Stay(EReservationRoomStatus.Booked, D.AddHours(14), D.AddDays(1).AddHours(12))),                                         // Đã đặt
            Eval(Room(EHousekeepingStatus.Dirty)), Eval(Room(EHousekeepingStatus.Dirty)), Eval(Room(EHousekeepingStatus.Cleaning)),
            Eval(Room(EHousekeepingStatus.Clean)), Eval(Room(EHousekeepingStatus.Inspected)), Eval(Room(EHousekeepingStatus.DoNotDisturb)),
        };
        var totals = RoomPlanRules.CountByDisplay(rooms);
        totals.Select(x => x.DisplayStatus).Should().Equal(Enum.GetValues<ERoomPlanDisplayStatus>().OrderBy(x => (byte)x), "R-05-01-45: đủ chín dòng theo thứ tự enum, 0 phòng vẫn có dòng");
        int Of(ERoomPlanDisplayStatus status) => totals.Single(x => x.DisplayStatus == status).Count;
        Of(ERoomPlanDisplayStatus.OutOfOrder).Should().Be(1);
        Of(ERoomPlanDisplayStatus.DueOut).Should().Be(1);
        Of(ERoomPlanDisplayStatus.Occupied).Should().Be(1);
        Of(ERoomPlanDisplayStatus.Reserved).Should().Be(1);
        Of(ERoomPlanDisplayStatus.Dirty).Should().Be(2, "chỉ phòng TRỐNG và Bẩn — phòng Hỏng / Sắp trả đang Bẩn không vào dòng này");
        Of(ERoomPlanDisplayStatus.Cleaning).Should().Be(1);
        Of(ERoomPlanDisplayStatus.Clean).Should().Be(1);
        Of(ERoomPlanDisplayStatus.Inspected).Should().Be(1);
        Of(ERoomPlanDisplayStatus.DoNotDisturb).Should().Be(1);
        totals.Sum(x => x.Count).Should().Be(rooms.Length, "mỗi phòng đúng MỘT trạng thái hiển thị");

        var counts = RoomPlanRules.Count(rooms);
        Of(ERoomPlanDisplayStatus.OutOfOrder).Should().Be(counts.OutOfOrder, "cùng một cách đếm Hỏng với ô Hỏng");
        (totals.Sum(x => x.Count) - Of(ERoomPlanDisplayStatus.OutOfOrder)).Should().Be(counts.Total, "chín dòng trừ Hỏng = Tổng (R-05-02-8)");
        counts.Dirty.Should().Be(3, "ô Bẩn tính chéo: ba phòng KHÔNG Hỏng có buồng phòng Dirty (Sắp trả + hai phòng trống) — khác dòng Bẩn của chín trạng thái");
    }

    [Fact]
    public void HopChon_NenHop_BuongPhongGiao_CanDonGap()
    {
        var dirtyVacant = Eval(Room(EHousekeepingStatus.Dirty));
        var dirtyBroken = Eval(Room(EHousekeepingStatus.Dirty), [Block(D, D.AddDays(1))]);
        RoomPlanRules.Matches(dirtyVacant, null, [], false).Should().BeTrue("null = cả năm ô nền");
        RoomPlanRules.Matches(dirtyVacant, [], [], false).Should().BeTrue("RỖNG = cả năm ô nền (binder dấu phẩy trả [] khi vắng khoá — A-131(1); FE không gọi khi tắt cả năm)");
        RoomPlanRules.Matches(dirtyBroken, [], [], false).Should().BeTrue("rỗng gồm cả Hỏng");
        RoomPlanRules.Matches(dirtyVacant, [ERoomPlanStatus.Occupied], [], false).Should().BeFalse();
        RoomPlanRules.Matches(dirtyVacant, null, [EHousekeepingStatus.Dirty], false).Should().BeTrue();
        RoomPlanRules.Matches(dirtyBroken, null, [EHousekeepingStatus.Dirty], false).Should().BeFalse("ô buồng phòng chỉ gồm phòng không Hỏng");
        RoomPlanRules.Matches(dirtyVacant, null, [], true).Should().BeFalse("Cần dọn gấp cần Booked nhận D");
    }

    [Theory]
    [InlineData(10, 0, RoomPlanRules.CodeRangeInvalid)]
    [InlineData(31, 367, RoomPlanRules.CodeDateOutOfRange)]
    [InlineData(31, -367, RoomPlanRules.CodeDateOutOfRange)]
    public void KhoangXem_SaiThiTuChoi(int days, int shift, string code)
        => RoomPlanRules.CheckRange(D.AddDays(shift), days, D)!.Value.Code.Should().Be(code, "R-05-01-18");

    [Theory]
    [InlineData(7, 366)]
    [InlineData(15, -366)]
    [InlineData(31, -5)]
    public void KhoangXem_HopLe(int days, int shift) => RoomPlanRules.CheckRange(D.AddDays(shift), days, D).Should().BeNull();

    [Fact]
    public void PhanTramCongSuat_MotChuSo_TongKhongHoacNgayQua_LaTrong()
    {
        RoomPlanRules.Percent(1, 3, D, D).Should().Be(33.3m);
        RoomPlanRules.Percent(5, 4, D, D).Should().Be(125.0m, "có thể vượt 100 (R-05-01-23)");
        RoomPlanRules.Percent(0, 0, D, D).Should().BeNull("Tổng 0 ⇒ «-»");
        RoomPlanRules.Percent(1, 2, D.AddDays(-1), D).Should().BeNull("ngày trước D ⇒ «-»");
    }

    [Fact]
    public void MauThanhDon_VaBangTamMau()
    {
        RoomPlanRules.NormalizeColor("#1976D2").Should().Be("#1976D2");
        RoomPlanRules.NormalizeColor("red").Should().BeNull("sai dạng ⇒ màu đen, không lỗi (R-05-01-28)");
        RoomPlanRules.NormalizeColor(null).Should().BeNull();
        RoomPlanRules.IsPaletteColor("#d32f2f").Should().BeTrue("so không phân biệt hoa thường");
        RoomPlanRules.IsPaletteColor("#123456").Should().BeFalse("R-05-04-18: chỉ tám màu");
        RoomPlanRules.IsPaletteColor(null).Should().BeTrue("không chọn màu = để trống");
        RoomPlanRules.Palette.Should().HaveCount(8);
    }

    [Fact]
    public void Na35_ThongDiepDungKhuon()
        => RoomPlanBlockOverdueNightAuditCheck.Message(2, D, "101", D.AddDays(-5), D.AddDays(-2), 2).Should().Be(
            "Còn 2 khoá phòng quá hạn dự kiến chưa đóng; công suất ngày 21/11/2026 tính thiếu 2 phòng. Phòng 101, khoá từ 16/11/2026, dự kiến mở lại 19/11/2026, quá 2 ngày. Hãy đóng hoặc gia hạn khoá trước khi đóng ngày.");
}
