using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;
using D = App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Hàm THUẦN <see cref="ReservationStockTimeline.SupplyCut"/> (đề bài «tồn phòng» 2026-12-26; F-02-05 R-02-05-10 / R-02-05-14, F-02-06 R-02-06-13, F-06-03 R-06-03-18 mục d): sau khi bớt phòng (ngừng / xoá / đổi loại) hoặc khoá thêm,
/// loại phòng nào THIẾU chỗ cho đơn đã đặt và tệ hơn trước thay đổi. Test HÀNH VI — đỏ khi phá phép tính (đếm sai phòng-đơn đi theo phòng, bỏ mốc <c>To</c>, bỏ phép «tệ hơn», tính thuê giờ, bỏ Checkin quá hạn…).
/// Ngày hệ thống = <see cref="Day0"/>, giờ nghiệp vụ 08:00 ngày đó; giờ chuẩn 14:00 / 12:00, không đệm; loại A có Id 1.
/// </summary>
public sealed class ReservationStockSupplyCutTests
{
    private static readonly DateTime Day0 = new(2026, 12, 26);
    private static readonly DateTime Now = Day0.AddHours(8);
    private static readonly ReservationStockSettings Std = new(new TimeOnly(14, 0), new TimeOnly(12, 0), 0);
    private const int A = 1;
    private const int B = 2;

    private static D.RoomType RT(int id, string name, int order = 0) => new() { Id = id, Name = name, Order = order, GuestNumber = 2, Status = true };

    private static List<D.Room> RoomsOf(int typeId, int firstId, int count) => [.. Enumerable.Range(0, count).Select(i => new D.Room { Id = firstId + i, RoomTypeId = typeId, Status = true })];

    /// <summary>Phòng-đơn thuê ngày [ngày nhận 14:00, ngày trả 12:00), chưa xếp phòng (<paramref name="roomId"/> null) hoặc đã xếp.</summary>
    private static ReservationRoom Stay(int id, int typeId, int night, int nights = 1, int? roomId = null, EReservationRoomStatus status = EReservationRoomStatus.Booked, ERentalType rental = ERentalType.Day)
        => new() { Id = id, RoomTypeId = typeId, RoomId = roomId, Status = status, RentalType = rental, CheckInTime = Day0.AddDays(night).AddHours(14), CheckOutTime = Day0.AddDays(night + nights).AddHours(12) };

    private static ReservationSupplyChange Remove(params int[] ids) => new(ids, [], []);

    private static ReservationSupplyChange Retype(params int[] ids) => new([], ids, []);

    private static ReservationSupplyChange Block(int roomId, int fromDay, int toDay) => new([], [], [new D.RoomBlock { RoomId = roomId, StartDate = Day0.AddDays(fromDay), PlannedEndDate = Day0.AddDays(toDay) }]);

    private static List<ReservationSupplyShortage> Cut(IEnumerable<D.RoomType> types, IEnumerable<D.Room> rooms, IEnumerable<D.RoomBlock> blocks, IEnumerable<ReservationRoom> held, ReservationSupplyChange change)
        => ReservationStockTimeline.SupplyCut(types, rooms, blocks, held, change, Now, Std);

    // ───────────────────────── Thiếu / đủ / số lượng ─────────────────────────

    [Fact]
    public void Bot1TrongNam_NamDonChuaXepCungDem_Thieu1_DungMocNhan()
    {
        var held = Enumerable.Range(1, 5).Select(i => Stay(i, A, night: 2));   // 5 đơn chưa xếp, đêm 28/12 14:00 → 29/12 12:00

        var result = Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [], held, Remove(105));

        result.Should().ContainSingle().Which.Should().Be(new ReservationSupplyShortage(A, "Deluxe", Day0.AddDays(2).AddHours(14), 1), "chỉ thiếu từ GIỜ NHẬN của đêm có nhu cầu, không phải từ hôm nay");
    }

    [Fact]
    public void Bot1TrongNam_ConDuMotPhong_KhongThieu()
        => Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [], Enumerable.Range(1, 4).Select(i => Stay(i, A, night: 2)), Remove(105)).Should().BeEmpty("4 đơn / 4 phòng còn lại ⇒ tồn = 0, chưa âm");

    [Fact]
    public void Bot2TrongNam_NamDon_ShortBy2()
        => Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [], Enumerable.Range(1, 5).Select(i => Stay(i, A, night: 2)), Remove(104, 105))
            .Should().ContainSingle().Which.ShortBy.Should().Be(2);

    [Fact]
    public void KhongCoThayDoiTrongTapBan_PhongNgoaiTapBan_BoQua_KhongAnhHuong()
    {
        var held = Enumerable.Range(1, 5).Select(i => Stay(i, A, night: 2));

        Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [], held, Remove(999)).Should().BeEmpty("phòng 999 không thuộc tập bán (đã Ngừng / khu vực khác) ⇒ bớt nó không đổi tồn");
        Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [], held, new ReservationSupplyChange([], [], [new D.RoomBlock { RoomId = 999, StartDate = Day0.AddDays(2), PlannedEndDate = Day0.AddDays(2) }]))
            .Should().BeEmpty("khoá phòng ngoài tập bán không ảnh hưởng tồn");
    }

    // ───────────────────────── Phòng đã xếp: ngừng ⇒ rơi về loại đã đặt; đổi loại ⇒ đi theo phòng ─────────────────────────

    [Fact]
    public void PhongCoDonDaXep_NgungSuDung_DonRoiVeLoaiDaDat_ThieuChoLoaiDo()
    {
        var held = Enumerable.Range(0, 5).Select(i => Stay(i + 1, A, night: 2, roomId: 101 + i));   // mỗi phòng một đơn đã xếp, đặt loại A

        var result = Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [], held, Remove(105));

        result.Should().ContainSingle().Which.Should().Be(new ReservationSupplyShortage(A, "Deluxe", Day0.AddDays(2).AddHours(14), 1),
            "phòng 105 rời tập bán nhưng đơn xếp vào nó vẫn cần một phòng loại A (rơi về loại đã đặt)");
    }

    [Fact]
    public void PhongCoDonDaXep_DoiLoai_DonDiTheoPhong_LoaiCuKhongThieu()
    {
        var held = Enumerable.Range(0, 5).Select(i => Stay(i + 1, A, night: 2, roomId: 101 + i));

        Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [], held, Retype(105)).Should().BeEmpty("đơn xếp vào phòng 105 đi theo phòng sang loại khác ⇒ loại cũ bớt cả phòng lẫn đơn ⇒ vẫn đủ");
        Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [], Enumerable.Range(1, 5).Select(i => Stay(i, A, night: 2)), Retype(105))
            .Should().ContainSingle("đơn CHƯA xếp không đi theo phòng nào ⇒ bớt một phòng là thiếu một đơn").Which.ShortBy.Should().Be(1);
    }

    [Fact]
    public void PhongLoaiA_CoDonDatLoaiB_NgungSuDung_DonRoiVeLoaiB_ThieuOLoaiB_DoiLoaiThiKhong()
    {
        // Loại B: 2 phòng 201 / 202, hai đơn chưa xếp đêm 28/12 ⇒ kín. Đơn thứ ba ĐẶT loại B nhưng xếp ở phòng 101 (loại A) ⇒ đang tính vào loại A (loại của phòng đã xếp).
        var types = new[] { RT(A, "Deluxe"), RT(B, "Suite", 1) };
        var rooms = RoomsOf(A, 101, 1).Concat(RoomsOf(B, 201, 2)).ToList();
        var held = new[] { Stay(1, B, night: 2), Stay(2, B, night: 2), Stay(3, B, night: 2, roomId: 101) };

        Cut(types, rooms, [], held, Remove(101)).Should().ContainSingle().Which.Should().Be(new ReservationSupplyShortage(B, "Suite", Day0.AddDays(2).AddHours(14), 1),
            "bớt phòng 101 ⇒ đơn 3 rơi về loại ĐÃ ĐẶT (B): 3 đơn / 2 phòng ⇒ chính loại B thiếu, dù phòng bị bớt là loại A");
        Cut(types, rooms, [], held, Retype(101)).Should().BeEmpty("đổi loại ⇒ đơn 3 đi theo phòng, không rơi về loại B");
    }

    // ───────────────────────── Khoá phòng mới ─────────────────────────

    [Fact]
    public void KhoaThem_TrongKhoangCoNhuCau_Thieu_NgoaiKhoang_KhongThieu()
    {
        var held = Enumerable.Range(1, 5).Select(i => Stay(i, A, night: 2));   // 28/12 14:00 → 29/12 12:00

        Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [], held, Block(101, 2, 2)).Should().ContainSingle().Which.Should().Be(new ReservationSupplyShortage(A, "Deluxe", Day0.AddDays(2).AddHours(14), 1));
        Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [], held, Block(101, 10, 12)).Should().BeEmpty("khoá rơi vào những đêm không có nhu cầu ⇒ không thiếu cho đơn nào");
        Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [], held, Block(101, 3, 4)).Should().BeEmpty("khoá bắt đầu ngày 29/12 — sau khi đơn trả phòng (29/12 12:00 < 14:00 giờ nhận chuẩn của khoá)");
    }

    [Fact]
    public void KhoaThemOutOfService_KhongCoNgayCuoi_KeoDaiToiVoHan_ThieuTuDemCoNhuCau()
    {
        var held = Enumerable.Range(1, 5).Select(i => Stay(i, A, night: 40));
        var change = new ReservationSupplyChange([], [], [new D.RoomBlock { RoomId = 101, StartDate = Day0 }]);   // OutOfService: không biết ngày cuối

        Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [], held, change).Should().ContainSingle().Which.FirstShortAt.Should().Be(Day0.AddDays(40).AddHours(14));
    }

    [Fact]
    public void PhongDaBiKhoaSan_RoiBotHoacKhoaThemChongLen_KhongTeHon_KhongTinh()
    {
        var held = Enumerable.Range(1, 4).Select(i => Stay(i, A, night: 2));   // 4 đơn / 5 phòng, phòng 105 đã khoá ba ngày ⇒ tồn đêm đó = 0
        var existing = new D.RoomBlock { Id = 1, RoomId = 105, StartDate = Day0, PlannedEndDate = Day0.AddDays(5) };

        Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [existing], held, Remove(105)).Should().BeEmpty("phòng đã khoá sẵn đúng lúc có nhu cầu: bớt nó không làm tồn tệ hơn");
        Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [existing], held, Block(105, 2, 2)).Should().BeEmpty("khoá thêm chồng lên khoá cũ của CÙNG phòng chỉ trừ MỘT lần");
    }

    // ───────────────────────── «Tệ hơn» và các mốc ─────────────────────────

    [Fact]
    public void ChoDaThieuSanOMocKhac_KhongBaoCao_ShortByChiTinhMocBiTeHon()
    {
        // Loại A 3 phòng; phòng 101 bị khoá đêm 27/12 (ngày 1) nên đêm đó 4 đơn / 2 phòng bán được = −2 từ trước; đêm 31/12 (ngày 5) 3 đơn / 3 phòng = 0.
        var rooms = RoomsOf(A, 101, 3);
        var blocks = new[] { new D.RoomBlock { Id = 1, RoomId = 101, StartDate = Day0.AddDays(1), PlannedEndDate = Day0.AddDays(1) } };
        var held = Enumerable.Range(1, 4).Select(i => Stay(i, A, night: 1)).Concat(Enumerable.Range(11, 3).Select(i => Stay(i, A, night: 5)));

        var result = Cut([RT(A, "Deluxe")], rooms, blocks, held, Remove(101));

        // đêm 27/12: trước = 3 − 1 (khoá) − 4 = −2; sau = 2 − 4 = −2 ⇒ KHÔNG tệ hơn. Đêm 31/12: trước 0, sau −1 ⇒ thiếu.
        result.Should().ContainSingle().Which.Should().Be(new ReservationSupplyShortage(A, "Deluxe", Day0.AddDays(5).AddHours(14), 1), "chỗ đã thiếu sẵn ở đêm khác (−2) không được tính vào ShortBy và không làm FirstShortAt lùi về đó");
    }

    [Fact]
    public void MocTo_KhoaCuCuaPhongBiBotHetHanDungLucDayNhuCau_ThieuTuMocDo()
    {
        // 3 phòng, phòng 103 khoá tới hết 27/12 (12:00 ngày 28/12); 3 đơn giữ chỗ từ 27/12 14:00. Trước: 28/12 12:00 phòng 103 mở lại ⇒ tồn 0; bớt 103 ⇒ −1 từ đúng mốc đó.
        var rooms = RoomsOf(A, 101, 3);
        var blocks = new[] { new D.RoomBlock { Id = 1, RoomId = 103, StartDate = Day0, PlannedEndDate = Day0.AddDays(1) } };
        var held = Enumerable.Range(1, 3).Select(i => Stay(i, A, night: 1, nights: 3));

        var result = Cut([RT(A, "Deluxe")], rooms, blocks, held, Remove(103));

        result.Should().ContainSingle().Which.FirstShortAt.Should().Be(Day0.AddDays(2).AddHours(12), "mốc thiếu là lúc khoá cũ HẾT HẠN (tồn trước = 0, sau = −1), không phải lúc đơn nhận phòng (khi đó tồn trước đã là −1)");
    }

    [Fact]
    public void CheckinQuaHan_VanGiuPhongToiHetNgayHeThong_BoPhongKhacLaThieu()
    {
        // Phòng 101 có khách Checkin quá hạn (trả 24/12 12:00, giờ nghiệp vụ 26/12 08:00) ⇒ giữ tới 27/12 0:00. Một đơn Booked chưa xếp nhận 26/12 14:00 cần phòng thứ hai.
        var rooms = RoomsOf(A, 101, 2);
        var overdue = Stay(1, A, night: -4, nights: 2, roomId: 101, status: EReservationRoomStatus.Checkin);
        var booked = Stay(2, A, night: 0);

        var result = Cut([RT(A, "Deluxe")], rooms, [], [overdue, booked], Remove(102));

        result.Should().ContainSingle().Which.Should().Be(new ReservationSupplyShortage(A, "Deluxe", Day0.AddHours(14), 1), "Checkin quá hạn vẫn chiếm một phòng tới hết ngày hệ thống");
    }

    [Fact]
    public void ThueGio_KhongChiemTon_BotPhongKhongThieu()
    {
        var hourly = Enumerable.Range(1, 5).Select(i => Stay(i, A, night: 2, rental: ERentalType.Hour));

        Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [], hourly, Remove(105)).Should().BeEmpty("thuê giờ không chiếm Tồn (#95.1)");
    }

    [Fact]
    public void TrangThaiKhongGiuPhong_HuyVaCheckout_KhongTinh()
    {
        var closed = Enumerable.Range(1, 5).Select(i => Stay(i, A, night: 2, status: i % 2 == 0 ? EReservationRoomStatus.Cancel : EReservationRoomStatus.Checkout));

        Cut([RT(A, "Deluxe")], RoomsOf(A, 101, 5), [], closed, Remove(105)).Should().BeEmpty();
    }

    // ───────────────────────── Nhiều loại ─────────────────────────

    [Fact]
    public void ChiLoaiBiAnhHuongMoiBaoThieu_LoaiKhacDaThieuSanKhongBi_ThuTuTheoOrderRoiTen()
    {
        var types = new[] { RT(B, "Zeta", order: 1), RT(A, "Alpha", order: 2), RT(3, "Beta", order: 1) };
        var rooms = RoomsOf(A, 101, 2).Concat(RoomsOf(B, 201, 2)).Concat(RoomsOf(3, 301, 2)).ToList();
        var held = new[] { Stay(1, A, 2), Stay(2, A, 2), Stay(3, B, 2), Stay(4, B, 2), Stay(5, B, 2), Stay(6, 3, 2), Stay(7, 3, 2) };   // loại B (2 phòng) đã vượt 1 đơn từ trước

        var result = Cut(types, rooms, [], held, Remove(101, 301));

        result.Select(x => x.RoomTypeName).Should().Equal(["Beta", "Alpha"], "chỉ loại A và 3 bị bớt phòng; B thiếu sẵn nhưng không bị bớt ⇒ không báo; sắp theo Order rồi Name");
        result.Select(x => x.ShortBy).Should().Equal([1, 1]);
    }

    [Fact]
    public void LoaiDaNgung_VanDuocXet()
    {
        var stopped = RT(A, "Cu");
        stopped.Status = false;

        Cut([stopped], RoomsOf(A, 101, 2), [], [Stay(1, A, 2), Stay(2, A, 2)], Remove(101)).Should().ContainSingle().Which.RoomTypeName.Should().Be("Cu");
    }

    [Fact]
    public void KhongDocDongHo_KetQuaChiPhuThuocGioNghiepVuTruyenVao()
    {
        var held = Enumerable.Range(1, 5).Select(i => Stay(i, A, night: 2));
        var rooms = RoomsOf(A, 101, 5);

        var early = ReservationStockTimeline.SupplyCut([RT(A, "Deluxe")], rooms, [], held, Remove(105), Now, Std);
        var late = ReservationStockTimeline.SupplyCut([RT(A, "Deluxe")], rooms, [], held, Remove(105), Day0.AddDays(2).AddHours(15), Std);

        early.Single().FirstShortAt.Should().Be(Day0.AddDays(2).AddHours(14));
        late.Single().FirstShortAt.Should().Be(Day0.AddDays(2).AddHours(15), "đã quá giờ nhận ⇒ thiếu từ NGAY giờ nghiệp vụ hiện tại (mốc xét đầu tiên)");
    }
}
