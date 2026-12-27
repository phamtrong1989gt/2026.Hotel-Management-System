using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Đợt #114 (dev CHỐT 2026-12-05 — Reservation decisions #114 mục 7–8): LỌC TRONG CỘT của lưới «Phòng &amp; giá» — <c>ReservationRoomSearchCommand.RoomCode</c> (cột Phòng) và
/// <c>GuestName</c> (cột Khách, họ tên khách ĐANG Ở), cùng luật ô tìm R-06-01-5 (<see cref="ReservationRules.CheckKeyword"/>: cắt khoảng trắng, dưới 2 ký tự = không lọc, quá 100 ký tự ⇒
/// <see cref="ReservationRules.MsgSearchLong"/> gắn ĐÚNG trường), khớp KHÔNG DẤU như <c>Keyword</c>; áp CÙNG tham số cho SearchRooms + GetPriceGrid + GetRoomCounts (R-06-01-13).
/// </summary>
public sealed class ReservationRoomFilter114Tests : IDisposable
{
    private static readonly DateTime D = ReservationRig.Today;
    private readonly ReservationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    /// <summary>
    /// Đơn bốn phòng-đơn: A phòng 101 (loại chung, Booked, khách «Nguyễn Văn Hùng») · B phòng 102 (loại chung, Checkin, khách «Trần Thị Lan» + khách ĐÃ RỜI «Hùng Đã Rời»)
    /// · C phòng 301 (loại VIP, Booked, khách «Lê Hùng») · D chưa xếp phòng (loại VIP, Booked, chưa khách).
    /// </summary>
    private (int Reservation, int A, int B, int C, int Dx, int Vip, ReservationRequest R) Seed()
    {
        var vip = _rig.Base.SeedRoomType(1, "VIP", "Loai VIP");
        var room301 = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, vip, "301");
        var (reservation, a) = _rig.SeedBooking("BK-2026-00114", roomId: _rig.Room101, checkIn: D.AddHours(14), days: 2);
        var b = _rig.SeedRoom(reservation, status: (int)EReservationRoomStatus.Checkin, roomId: _rig.Room102, checkIn: D.AddHours(14), days: 2);
        var c = _rig.SeedRoom(reservation, roomId: room301, checkIn: D.AddHours(14), days: 2, typeId: vip);
        var d = _rig.SeedRoom(reservation, checkIn: D.AddHours(14), days: 2, typeId: vip);
        _rig.SeedGuest(a, 901);
        _rig.SeedGuest(b, 902);
        _rig.SeedGuest(b, 903, left: D.AddHours(9));
        _rig.SeedGuest(c, 904);
        var r = _rig.Request();
        r.Customers.Add(1, 901, "Nguyễn Văn Hùng");
        r.Customers.Add(1, 902, "Trần Thị Lan");
        r.Customers.Add(1, 903, "Hùng Đã Rời");
        r.Customers.Add(1, 904, "Lê Hùng");
        return (reservation, a, b, c, d, vip, r);
    }

    /// <summary>Id phòng-đơn của SearchRooms, GetPriceGrid và tổng GetRoomCounts với CÙNG lệnh — ba lời gọi phải ra cùng tập (R-06-01-13).</summary>
    private static async Task<int[]> SameSetAsync(ReservationRequest r, ReservationRoomSearchCommand command)
    {
        var rooms = await r.Service.SearchRooms(command);
        rooms.Status.Should().BeTrue(rooms.Message);
        var grid = await r.Service.GetPriceGrid(command);
        grid.Status.Should().BeTrue(grid.Message);
        var counts = await r.Service.GetRoomCounts(command);
        counts.Status.Should().BeTrue(counts.Message);
        var ids = rooms.Data.Select(x => x.Id).OrderBy(x => x).ToArray();
        grid.Data.Rows.Select(x => x.ReservationRoomId).OrderBy(x => x).Should().Equal(ids, "lưới giá CÙNG tập với SearchRooms");
        counts.Data.Total.Should().Be(ids.Length, "số đếm CÙNG bộ lọc");
        return ids;
    }

    [Fact]
    public async Task LocPhong_ChuaChuoi_CatKhoangTrang_Duoi2KyTuKhongLoc_PhongChuaXepKhongKhop()
    {
        var (reservation, a, b, c, d, _, r) = Seed();

        (await SameSetAsync(r, new ReservationRoomSearchCommand { ReservationId = reservation, RoomCode = "10" })).Should().Equal(a, b);
        (await SameSetAsync(r, new ReservationRoomSearchCommand { ReservationId = reservation, RoomCode = "  102 " })).Should().Equal(b);
        (await SameSetAsync(r, new ReservationRoomSearchCommand { ReservationId = reservation, RoomCode = "1" })).Should().Equal([a, b, c, d], "1 ký tự sau khi cắt ⇒ không lọc (R-06-01-5)");
        (await SameSetAsync(r, new ReservationRoomSearchCommand { ReservationId = reservation, RoomCode = "999" })).Should().BeEmpty();
    }

    [Fact]
    public async Task LocKhach_KhongDau_KhongPhanBietHoaThuong_ChiKhachDangO()
    {
        var (reservation, a, b, c, _, _, r) = Seed();

        (await SameSetAsync(r, new ReservationRoomSearchCommand { ReservationId = reservation, GuestName = "hung" })).Should().Equal([a, c], "«hung» khớp «Hùng» không dấu; khách ĐÃ RỜI của B («Hùng Đã Rời») không tính");
        (await SameSetAsync(r, new ReservationRoomSearchCommand { ReservationId = reservation, GuestName = " TRAN THI " })).Should().Equal(b);
        (await SameSetAsync(r, new ReservationRoomSearchCommand { ReservationId = reservation, GuestName = "Nguyễn Văn" })).Should().Equal([a], "có dấu vẫn khớp");
        (await SameSetAsync(r, new ReservationRoomSearchCommand { ReservationId = reservation, GuestName = "da roi" })).Should().BeEmpty("chỉ khách đang ở (CheckOutTime null)");
    }

    [Fact]
    public async Task KetHop_LoaiPhong_TrangThai_Phong_Khach_LaPhepVA()
    {
        var (reservation, a, b, c, d, vip, r) = Seed();

        (await SameSetAsync(r, new ReservationRoomSearchCommand { ReservationId = reservation, RoomTypeId = vip })).Should().Equal(c, d);
        (await SameSetAsync(r, new ReservationRoomSearchCommand { ReservationId = reservation, RoomTypeId = vip, GuestName = "hung" })).Should().Equal(c);
        (await SameSetAsync(r, new ReservationRoomSearchCommand { ReservationId = reservation, RoomTypeId = _rig.Type, Status = EReservationRoomStatus.Booked, GuestName = "hung" })).Should().Equal(a);
        (await SameSetAsync(r, new ReservationRoomSearchCommand { ReservationId = reservation, Status = EReservationRoomStatus.Checkin, RoomCode = "10" })).Should().Equal(b);
        (await SameSetAsync(r, new ReservationRoomSearchCommand { ReservationId = reservation, RoomCode = "301", GuestName = "lan" })).Should().BeEmpty("hai cột cùng lọc ⇒ phép VÀ");
        (await SameSetAsync(r, new ReservationRoomSearchCommand { ReservationId = reservation, Keyword = "hung", RoomCode = "10" })).Should().Equal([a], "Keyword (ô tìm cũ — giữ cho nơi khác) vẫn áp cùng ô lọc cột");
    }

    [Fact]
    public async Task RoomTypes114b_GetRoomCounts_MoiLoaiCuaDon_KhongTrung_KhongPhuThuocTrang()
    {
        var (reservation, _, _, _, _, vip, r) = Seed();

        // hộp chi tiết gọi CHỈ reservationId ⇒ mọi loại phòng của đơn (bốn phòng-đơn, hai loại), dù lưới đang ở trang 1 cỡ 1
        var all = await r.Service.GetRoomCounts(new ReservationRoomSearchCommand { ReservationId = reservation, PageIndex = 1, PageSize = 1 });
        all.Status.Should().BeTrue(all.Message);
        all.Data.RoomTypes.Select(x => x.Id).Should().BeEquivalentTo([_rig.Type, vip], "hai loại, không trùng (A + B cùng loại chung, C + D cùng VIP)");
        all.Data.RoomTypes.Should().OnlyContain(x => !string.IsNullOrWhiteSpace(x.Name), "tên loại từ dòng phòng");
        all.Data.RoomTypes.Single(x => x.Id == vip).Name.Should().Be("Loai VIP");

        // tài liệu: tập = các phòng-đơn KHỚP lệnh (lọc loại ⇒ chỉ loại đó)
        var onlyVip = await r.Service.GetRoomCounts(new ReservationRoomSearchCommand { ReservationId = reservation, RoomTypeId = vip });
        onlyVip.Data.RoomTypes.Select(x => x.Id).Should().Equal([vip]);
    }

    [Theory]
    [InlineData(nameof(ReservationRoomSearchCommand.RoomCode))]
    [InlineData(nameof(ReservationRoomSearchCommand.GuestName))]
    public async Task Qua100KyTu_LoiDungTruong_CungCauLoi_ChoCaBaLoiGoi_VaXuat(string field)
    {
        var (reservation, _, _, _, _, _, r) = Seed();
        var tooLong = " " + new string('x', 101) + " ";
        ReservationRoomSearchCommand Command() => field == nameof(ReservationRoomSearchCommand.RoomCode)
            ? new ReservationRoomExportCommand { ReservationId = reservation, RoomCode = tooLong }
            : new ReservationRoomExportCommand { ReservationId = reservation, GuestName = tooLong };

        var rooms = await r.Service.SearchRooms(Command());
        var grid = await r.Service.GetPriceGrid(Command());
        var counts = await r.Service.GetRoomCounts(Command());
        var export = await r.Service.ExportRooms((ReservationRoomExportCommand)Command());
        foreach (var (status, message, f) in new[] { (rooms.Status, rooms.Message, rooms.Field), (grid.Status, grid.Message, grid.Field), (counts.Status, counts.Message, counts.Field), (export.Status, export.Message, export.Field) })
        {
            status.Should().BeFalse();
            message.Should().Be(ReservationRules.MsgSearchLong);
            f.Should().Be(field, "lỗi đỏ đúng ô lọc cột");
        }

        var exactly100 = new string('x', 100);
        (await r.Service.SearchRooms(new ReservationRoomSearchCommand { ReservationId = reservation, RoomCode = exactly100, GuestName = " " + exactly100 + " " })).Status.Should().BeTrue("100 ký tự sau khi cắt vẫn hợp lệ");
    }

    /// <summary>Id phòng-đơn trong tệp xuất (đối số của IExportService.ExportRowsAsync) — kèm khẳng định: = CÙNG tập lưới (SearchRooms / GetPriceGrid / GetRoomCounts) với cùng lệnh.</summary>
    private static async Task<int[]> ExportedIdsAsync(ReservationRequest r, ReservationRoomExportCommand command)
    {
        r.Export.Invocations.Clear();
        var result = await r.Service.ExportRooms(command);
        result.Status.Should().BeTrue(result.Message);
        var rows = (IReadOnlyList<App.Modules.PMS.Application.DTO.ReservationRoomExportRowDTO>)r.Export.Invocations.Single(x => x.Method.Name == "ExportRowsAsync").Arguments[0]!;
        var ids = rows.Select(x => x.Id).OrderBy(x => x).ToArray();
        ids.Should().Equal(await SameSetAsync(r, command), "tệp xuất = đúng tập lưới đang lọc");
        return ids;
    }

    /// <summary>
    /// #116 W1 (review lần 6; R-06-01-19 «xuất theo bộ lọc đang chọn»): ExportRooms áp ĐÚNG bộ lọc của lưới — RoomCode / GuestName / RoomTypeId / trạng thái (một mình và kết hợp) —
    /// các dòng của tệp (đối số của IExportService.ExportRowsAsync) = CÙNG tập SearchRooms / GetPriceGrid / GetRoomCounts với cùng lệnh; không lọc ⇒ mọi phòng-đơn của đơn.
    /// FE gửi bộ lọc qua <c>roomListFilter</c> (reservation-detail-116.test.mjs).
    /// </summary>
    [Fact]
    public async Task Xuat116_ApRoomCode_GuestName_RoomTypeId_TrangThai_CungTapVoiLuoi()
    {
        var (reservation, a, b, c, d, vip, r) = Seed();
        Task<int[]> Exported(ReservationRoomExportCommand command) => ExportedIdsAsync(r, command);

        (await Exported(new ReservationRoomExportCommand { ReservationId = reservation, RoomCode = " 10 " })).Should().Equal(a, b);
        (await Exported(new ReservationRoomExportCommand { ReservationId = reservation, GuestName = "hung" })).Should().Equal([a, c], "khách ĐÃ RỜI không tính");
        (await Exported(new ReservationRoomExportCommand { ReservationId = reservation, RoomTypeId = vip })).Should().Equal(c, d);
        (await Exported(new ReservationRoomExportCommand { ReservationId = reservation, Status = EReservationRoomStatus.Checkin })).Should().Equal(b);
        (await Exported(new ReservationRoomExportCommand { ReservationId = reservation, RoomTypeId = vip, Status = EReservationRoomStatus.Booked, GuestName = "hung" })).Should().Equal(c);
        (await Exported(new ReservationRoomExportCommand { ReservationId = reservation, RoomCode = "301", GuestName = "lan" })).Should().BeEmpty("hai cột cùng lọc ⇒ phép VÀ");
        (await Exported(new ReservationRoomExportCommand { ReservationId = reservation })).Should().Equal([a, b, c, d], "không lọc ⇒ mọi phòng của đơn của đơn");
    }

    /// <summary>
    /// #117 N3 (review lần 7) — dữ liệu cho hai ca xuất áp CHIP: <see cref="Seed"/> + E (phòng 302, đã xếp, CHƯA khách) + F (chưa xếp phòng, ĐÃ có khách). Hai chip cho HAI tập KHÁC NHAU
    /// (bỏ / đổi chỗ một chip ⇒ đỏ): chưa xếp = {D, F}, chưa khách = {D, E}, cả hai = {D}.
    /// </summary>
    private (int Reservation, int A, int B, int C, int Dx, int E, int F, int Vip, ReservationRequest R) SeedChips()
    {
        var (reservation, a, b, c, d, vip, r) = Seed();
        var room302 = _rig.Base.SeedRoom(1, _rig.Zone, _rig.Floor, vip, "302");
        var e = _rig.SeedRoom(reservation, roomId: room302, checkIn: D.AddHours(14), days: 2, typeId: vip);
        var f = _rig.SeedRoom(reservation, checkIn: D.AddHours(14), days: 2, typeId: vip);
        _rig.SeedGuest(f, 905);
        r.Customers.Add(1, 905, "Phạm Văn Chưa Xếp");
        return (reservation, a, b, c, d, e, f, vip, r);
    }

    /// <summary>#117 N3 (R-06-01-19; FE gửi chip `unassigned` qua <c>roomListFilter</c>): xuất áp <c>Unassigned</c> = phòng-đơn chưa gán phòng — kể cả đã có khách (F), loại E (đã xếp) — và CÙNG tập lưới.</summary>
    [Fact]
    public async Task Xuat117_ApChipChuaXepPhong_Unassigned_CungTapVoiLuoi()
    {
        var (reservation, a, b, c, d, e, f, vip, r) = SeedChips();

        (await ExportedIdsAsync(r, new ReservationRoomExportCommand { ReservationId = reservation })).Should().Equal([a, b, c, d, e, f], "không chip ⇒ mọi phòng của đơn của đơn");
        (await ExportedIdsAsync(r, new ReservationRoomExportCommand { ReservationId = reservation, Unassigned = true })).Should().Equal([d, f], "chip «Chưa xếp phòng»: chưa gán phòng, dù đã có khách (F); phòng đã xếp (A, B, C, E) bị loại");
        (await ExportedIdsAsync(r, new ReservationRoomExportCommand { ReservationId = reservation, Unassigned = true, RoomTypeId = vip })).Should().Equal([d, f], "chip + loại phòng ⇒ phép VÀ");
        (await ExportedIdsAsync(r, new ReservationRoomExportCommand { ReservationId = reservation, Unassigned = true, RoomTypeId = _rig.Type })).Should().BeEmpty("chưa xếp nhưng không thuộc loại chung");
        (await ExportedIdsAsync(r, new ReservationRoomExportCommand { ReservationId = reservation, Unassigned = true, GuestName = "chua xep" })).Should().Equal([f], "chip + ô lọc Khách (không dấu) ⇒ phép VÀ");
        (await ExportedIdsAsync(r, new ReservationRoomExportCommand { ReservationId = reservation, Unassigned = false })).Should().Equal([a, b, c, d, e, f], "chip tắt (false) ⇒ không lọc — FE chỉ gửi true");
    }

    /// <summary>#117 N3 (R-06-01-19; FE gửi chip `noGuest`): xuất áp <c>NoGuest</c> = phòng-đơn chưa có khách ĐANG Ở — kể cả đã xếp phòng (E), loại F (có khách) — và CÙNG tập lưới; cả hai chip ⇒ phép VÀ.</summary>
    [Fact]
    public async Task Xuat117_ApChipChuaCoKhach_NoGuest_CungTapVoiLuoi()
    {
        var (reservation, _, _, _, d, e, _, _, r) = SeedChips();

        (await ExportedIdsAsync(r, new ReservationRoomExportCommand { ReservationId = reservation, NoGuest = true })).Should().Equal([d, e], "chip «Chưa có khách»: chưa khách đang ở, dù đã xếp phòng (E); có khách (A, B, C, F) bị loại — B còn khách «Hùng Đã Rời» đã rời nhưng có khách đang ở");
        (await ExportedIdsAsync(r, new ReservationRoomExportCommand { ReservationId = reservation, NoGuest = true, Unassigned = true })).Should().Equal([d], "hai chip cùng bật ⇒ phép VÀ (chỉ D vừa chưa xếp vừa chưa khách)");
        (await ExportedIdsAsync(r, new ReservationRoomExportCommand { ReservationId = reservation, NoGuest = true, Status = EReservationRoomStatus.Booked, RoomCode = "302" })).Should().Equal([e], "chip + trạng thái + ô lọc Phòng ⇒ phép VÀ");
        (await ExportedIdsAsync(r, new ReservationRoomExportCommand { ReservationId = reservation, NoGuest = true, Status = EReservationRoomStatus.Checkin })).Should().BeEmpty("phòng của đơn đang ở (B) có khách");
        (await ExportedIdsAsync(r, new ReservationRoomExportCommand { ReservationId = reservation, NoGuest = false })).Should().HaveCount(6, "chip tắt (false) ⇒ không lọc");
    }
}
