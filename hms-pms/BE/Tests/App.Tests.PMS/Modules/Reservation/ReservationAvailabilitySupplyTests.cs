using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using D = App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// (1) <see cref="IReservationAvailability.CheckSupplyCutAsync"/> chạy trên DỮ LIỆU THẬT của giàn đặt phòng (SQLite, cận trên <see cref="DateTime.MaxValue"/>): loại thiếu, loại Ngừng vẫn xét, khoá giả, chỉ khách sạn đang mở,
/// chưa có ngày hệ thống ⇒ NÉM (fail-closed). (2) A2-3 (review 2026-12-25; R-06-03-8): <c>FindBlockAsync</c> / <c>FindBlockedRoomIdsAsync</c> so khoá với khoảng NGÀY của lưu trú — khoá bắt đầu đúng ngày trả không chặn.
/// Ngày hệ thống = <see cref="ReservationRig.Today"/> (21/11/2026), giờ nghiệp vụ 08:00 ngày đó; hai phòng 101 / 102 cùng loại.
/// </summary>
public sealed class ReservationAvailabilitySupplyTests : IDisposable
{
    private static readonly DateTime D = ReservationRig.Today;
    private static readonly ReservationStockSettings Std = new(new TimeOnly(14, 0), new TimeOnly(12, 0), 0);

    private readonly ReservationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private IReservationAvailability Availability(int department = ReservationRig.Dept1) => _rig.Request(department, clock: () => D.AddHours(8)).Availability;

    private int SeedBlock(int roomId, DateTime start, DateTime? planned, DateTime? actual = null, int hotelId = 1)
        => _rig.Base.SeedRaw("RoomBlock", ("HotelId", hotelId), ("RoomId", roomId), ("Type", 0), ("Reason", "Hong dieu hoa"), ("StartDate", ReservationRig.Text(start)),
            ("PlannedEndDate", planned is null ? null : ReservationRig.Text(planned.Value)), ("ActualEndDate", actual is null ? null : ReservationRig.Text(actual.Value)), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));

    // ───────────────────────── CheckSupplyCutAsync ─────────────────────────

    [Fact]
    public async Task CheckSupplyCut_HaiDonChuaXep_BotMotPhong_ThieuMot_DungLoaiVaMocNhan()
    {
        _rig.SeedBooking("BK-1", null, checkIn: D.AddDays(2).AddHours(14), days: 1);
        _rig.SeedBooking("BK-2", null, checkIn: D.AddDays(2).AddHours(14), days: 1);

        var result = await Availability().CheckSupplyCutAsync(new ReservationSupplyChange([_rig.Room101], [], []), Std);

        result.Should().ContainSingle().Which.Should().Be(new ReservationSupplyShortage(_rig.Type, "Loai 1", D.AddDays(2).AddHours(14), 1));
    }

    [Fact]
    public async Task CheckSupplyCut_ConDu_KhongThieu_VaKhoaGiaTrongKhoangCoNhuCauLaThieu()
    {
        _rig.SeedBooking("BK-1", null, checkIn: D.AddDays(2).AddHours(14), days: 1);
        var availability = Availability();

        (await availability.CheckSupplyCutAsync(new ReservationSupplyChange([_rig.Room101], [], []), Std)).Should().BeEmpty("1 đơn / 1 phòng còn lại");

        _rig.SeedBooking("BK-2", null, checkIn: D.AddDays(2).AddHours(14), days: 1);
        var block = new D.RoomBlock { RoomId = _rig.Room101, StartDate = D.AddDays(2), PlannedEndDate = D.AddDays(2) };
        var blocked = await availability.CheckSupplyCutAsync(new ReservationSupplyChange([], [], [block]), Std);
        blocked.Should().ContainSingle().Which.ShortBy.Should().Be(1, "2 đơn / 2 phòng, khoá thêm một phòng đúng đêm đó");
        (await availability.CheckSupplyCutAsync(new ReservationSupplyChange([], [], [new D.RoomBlock { RoomId = _rig.Room101, StartDate = D.AddDays(20), PlannedEndDate = D.AddDays(21) }]), Std))
            .Should().BeEmpty("khoá rơi vào những đêm không có nhu cầu");
    }

    [Fact]
    public async Task CheckSupplyCut_LoaiDaNgungVanXet_PhongDaNgungKhongThuocTapBan()
    {
        _rig.SeedBooking("BK-1", null, checkIn: D.AddDays(2).AddHours(14), days: 1);
        _rig.SeedBooking("BK-2", null, checkIn: D.AddDays(2).AddHours(14), days: 1);
        _rig.Base.Execute($"UPDATE \"RoomType\" SET Status = 0 WHERE Id = {_rig.Type}");   // loại đã Ngừng nhưng đơn cũ vẫn giữ chỗ (A-146 mục 7)

        (await Availability().CheckSupplyCutAsync(new ReservationSupplyChange([_rig.Room101], [], []), Std)).Should().ContainSingle().Which.RoomTypeName.Should().Be("Loai 1");

        _rig.Base.Execute($"UPDATE \"Room\" SET Status = 0 WHERE Id = {_rig.Room102}");   // 102 đã Ngừng ⇒ không còn trong tập bán: chỉ còn 101 ⇒ bớt 102 không đổi gì, bớt 101 thiếu 2
        (await Availability().CheckSupplyCutAsync(new ReservationSupplyChange([_rig.Room102], [], []), Std)).Should().BeEmpty("phòng đã Ngừng sử dụng ngoài tập bán ⇒ bớt nó không ảnh hưởng tồn");
        (await Availability().CheckSupplyCutAsync(new ReservationSupplyChange([_rig.Room101], [], []), Std)).Should().ContainSingle().Which.ShortBy.Should().Be(2);
    }

    [Fact]
    public async Task CheckSupplyCut_ChiDocDuLieuKhachSanDangMo()
    {
        // Khách sạn 2 có ngày hệ thống + đơn riêng; thay đổi của khách sạn 1 không bị lẫn dữ liệu đó.
        _rig.Base.SeedRaw("TimeSystem", ("HotelId", 2), ("Date", ReservationRig.Text(D)));
        _rig.SeedBooking("BK-H2-1", null, hotelId: 2, partnerId: _rig.OtherPartner, typeId: _rig.Type2, checkIn: D.AddDays(2).AddHours(14), days: 1);
        _rig.SeedBooking("BK-H1", null, checkIn: D.AddDays(2).AddHours(14), days: 1);

        (await Availability().CheckSupplyCutAsync(new ReservationSupplyChange([_rig.Room101], [], []), Std)).Should().BeEmpty("1 đơn của khách sạn 1 / 1 phòng còn lại; đơn khách sạn 2 không tính");
        (await Availability(ReservationRig.Dept2).CheckSupplyCutAsync(new ReservationSupplyChange([_rig.OtherRoom], [], []), Std)).Should().ContainSingle().Which.RoomTypeId.Should().Be(_rig.Type2);
    }

    [Fact]
    public async Task CheckSupplyCut_ChuaCoNgayHeThong_Nem_FailClosed()
    {
        var act = async () => await Availability(ReservationRig.Dept2).CheckSupplyCutAsync(new ReservationSupplyChange([_rig.OtherRoom], [], []), Std);

        await act.Should().ThrowAsync<InvalidOperationException>("không có ngày hệ thống ⇒ không kiểm tra được tồn ⇒ cổng coi MỌI phòng là Chặn «Không kiểm tra được…»");
    }

    // ───────────────────────── A2-3: khoá so theo NGÀY ─────────────────────────

    [Fact]
    public void StayDays_NgayNhanVaNgayTra_NhanTraCungNgayChiemNgayNhan()
    {
        ReservationStockMath.StayDays(D.AddHours(14), D.AddDays(2).AddHours(12)).Should().Be((D, D.AddDays(2)));
        ReservationStockMath.StayDays(D.AddHours(14), D.AddHours(18)).Should().Be((D, D.AddDays(1)), "nhận và trả cùng ngày ⇒ chiếm đúng ngày nhận");
        ReservationStockMath.StayDays(D.AddHours(14), D.AddHours(9)).Should().Be((D, D.AddDays(1)), "giờ trả sớm hơn giờ nhận (ngày trả = ngày nhận) cũng chiếm ngày nhận");
    }

    [Fact]
    public async Task FindBlock_KhoaBatDauDungNgayTra_KhongChan_BatDauTruocNgayTra_Chan()
    {
        var checkIn = D.AddDays(1).AddHours(14);
        var checkOut = D.AddDays(3).AddHours(12);   // trả 24/11 12:00
        SeedBlock(_rig.Room101, D.AddDays(3), D.AddDays(5));   // khoá BẮT ĐẦU đúng ngày trả (24/11): so theo giờ thì 24/11 00:00 < 24/11 12:00 ⇒ chặn oan
        SeedBlock(_rig.Room102, D.AddDays(2), D.AddDays(5));   // khoá bắt đầu 23/11, TRƯỚC ngày trả ⇒ chặn
        var availability = Availability();

        (await availability.FindBlockAsync(_rig.Room101, checkIn, checkOut, D)).Should().BeNull("khoá bắt đầu đúng ngày trả không chặn lưu trú đó (R-06-03-8, A2-3)");
        (await availability.FindBlockAsync(_rig.Room102, checkIn, checkOut, D)).Should().NotBeNull("khoá bắt đầu trước ngày trả ⇒ chặn");
        (await availability.FindBlockedRoomIdsAsync([_rig.Room101, _rig.Room102], checkIn, checkOut, D)).Should().BeEquivalentTo([_rig.Room102], "cùng định nghĩa ở hàm gom");
    }

    [Fact]
    public async Task FindBlock_NhanVaTraCungNgay_ChanKhiKhoaPhuNgayNhan_KhongChanKhiKhoaBatDauNgayHomSau()
    {
        var checkIn = D.AddDays(2).AddHours(14);
        var checkOut = D.AddDays(2).AddHours(18);
        SeedBlock(_rig.Room101, D.AddDays(2), D.AddDays(2));   // khoá ngày nhận
        SeedBlock(_rig.Room102, D.AddDays(3), D.AddDays(4));   // khoá bắt đầu ngày hôm sau
        var availability = Availability();

        (await availability.FindBlockAsync(_rig.Room101, checkIn, checkOut, D)).Should().NotBeNull("lưu trú nhận và trả cùng ngày chiếm ngày nhận ⇒ khoá của ngày đó chặn");
        (await availability.FindBlockAsync(_rig.Room102, checkIn, checkOut, D)).Should().BeNull("khoá bắt đầu ngày sau ngày nhận (= ngày trả hiệu lực) không chặn");
    }

    [Fact]
    public async Task FindBlock_KhoaDaHetHanDungNgayNhan_KhongChan_KhoaConHieuLucNgayNhan_Chan()
    {
        SeedBlock(_rig.Room101, D, D.AddDays(1));   // hiệu lực [21/11, 23/11) — hết trước ngày nhận 23/11
        SeedBlock(_rig.Room102, D, D.AddDays(2));   // hiệu lực [21/11, 24/11) — còn đêm 23/11
        var availability = Availability();
        var checkIn = D.AddDays(2).AddHours(14);
        var checkOut = D.AddDays(3).AddHours(12);

        (await availability.FindBlockAsync(_rig.Room101, checkIn, checkOut, D)).Should().BeNull();
        (await availability.FindBlockAsync(_rig.Room102, checkIn, checkOut, D)).Should().NotBeNull();
    }
}
