using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Declaration;

/// <summary>
/// NA-31 tính theo TỪNG KHÁCH (R-07-04-18, 19, 23; dev yêu cầu 2026-12-29): khách thêm sau vào phòng đã có hồ sơ và khách đã trả phòng đều được thấy; nút «Làm mới N phòng còn thiếu hồ sơ» của màn Khai báo lưu trú đếm cùng tập;
/// làm mới xong thì cả hai về 0. Giàn: ngày hệ thống 20/11/2026, phòng nhận 14:00, giờ kiểm = cuối ngày 20/11.
/// </summary>
public sealed class DeclarationMissingRecordTests : IDisposable
{
    private const string Tail = " chưa có hồ sơ khai báo lưu trú. Hồ sơ có thể chưa được tạo: mở Khai báo lưu trú, bấm Làm mới dữ liệu rồi kiểm tra lại.";
    private const byte Checkout = (byte)EReservationRoomStatus.Checkout;

    private static readonly DateTime _day = new(2026, 11, 20);
    private readonly DeclarationRig _rig = new();
    private int _person;

    /// <summary>Hàm làm gì: dọn giàn. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private int Stay(string room, byte status = 3, DateTime? checkIn = null, int hotel = 1) => _rig.SeedStay(hotel, room, status, checkIn).Stay;

    private int Person(bool anonymized = false, int hotel = 1) => _rig.SeedCustomer(hotel, $"Khách {++_person}", anonymized: anonymized);

    private int Guest(int stay, int? customer = null) => _rig.SeedGuest(1, stay, customer ?? Person());

    /// <summary>Làm mới đúng khoảng ngày của nút ở đầu màn (<c>refreshRangeFor</c> ở declaration.util.ts): từ ngày nhận phòng sớm nhất còn thiếu, không quá 31 ngày, đến ngày hệ thống.</summary>
    private async Task RefreshAsync()
    {
        var floor = _day.AddDays(1 - DeclarationRules.MaxRangeDays);
        var from = (await ReadAsync()).Earliest?.Date ?? floor;
        (await _rig.Request().Service.RefreshAsync(new DeclarationRefreshCommand { ArrivalDateFrom = from > floor ? from : floor, ArrivalDateTo = _day })).Status.Should().BeTrue();
    }

    /// <summary>Câu của NA-31 (trống = Đạt), kèm hai số của thẻ đếm — luôn đọc cả hai để không nơi nào lệch nơi nào.</summary>
    private async Task<(string? Message, int Rooms, DateTime? Earliest)> ReadAsync()
    {
        var request = _rig.Request();
        var result = await request.Missing.RunAsync(new NightAuditCheckContext { HotelId = 1, Now = _day.AddDays(1).AddHours(10), BusinessDate = _day }, CancellationToken.None);
        var counts = (await request.Service.GetOverdueCountsAsync()).Data!;
        if (result.Issues.Count > 0)
        {
            var issue = result.Issues.Should().ContainSingle().Subject;
            (issue.IssueCode, issue.Level, issue.FixLink).Should().Be(("KHAI_BAO_THIEU_HO_SO", NightAuditIssueLevel.Warning, "/main/declaration/overdue"));
        }

        return (result.Issues.SingleOrDefault()?.Message, counts.RoomsWithoutRecord, counts.EarliestMissingCheckIn);
    }

    [Fact]
    public async Task KhachThemSau_VaoPhongDaCoHoSo_VanBao_LamMoiXongThiDat()
    {
        var stay = Stay("101");
        Guest(stay);
        await RefreshAsync();
        (await ReadAsync()).Should().Be((null, 0, null));

        Guest(stay);
        (await ReadAsync()).Should().Be(("Còn 1 khách của 1 phòng" + Tail, 1, _day.AddHours(14)));

        await RefreshAsync();
        (await ReadAsync()).Should().Be((null, 0, null));
        _rig.Declarations().Should().HaveCount(2);
    }

    [Fact]
    public async Task KhachDaTraPhong_ChuaAiLamMoi_VanBao_LamMoiXongThiDat()
    {
        Guest(Stay("101", Checkout, _day.AddDays(-2).AddHours(14)));

        (await ReadAsync()).Should().Be(("Còn 1 khách của 1 phòng" + Tail, 1, _day.AddDays(-2).AddHours(14)));

        await RefreshAsync();
        (await ReadAsync()).Message.Should().BeNull();
    }

    [Fact]
    public async Task NhieuKhachNhieuPhong_VaPhongChuaNhapKhach_CauNeuDuBaSo_GioSomNhatCuaCaHaiNhom()
    {
        var family = Stay("101");
        Guest(family);
        Guest(family);
        Guest(Stay("102", checkIn: _day.AddHours(9)));
        (await ReadAsync()).Should().Be(("Còn 3 khách của 2 phòng" + Tail, 2, _day.AddHours(9)));

        Stay("103", checkIn: _day.AddHours(8));
        _rig.Execute("UPDATE \"ReservationRoom\" SET CheckInTime = '2026-11-20 20:00:00'");   // giờ sớm nhất lấy theo giờ nhận THỰC TẾ
        (await ReadAsync()).Should().Be(("Còn 3 khách của 2 phòng và 1 phòng đang ở (chưa nhập khách)" + Tail, 3, _day.AddHours(8)));

        await RefreshAsync();
        (await ReadAsync()).Message.Should().BeNull();
    }

    /// <summary>Phòng đã trả: xét đúng khoảng 31 ngày mà nút «Làm mới» phủ tới (R-07-04-20) — báo việc bấm nút không làm hết được thì cảnh báo không bao giờ tắt.</summary>
    [Fact]
    public async Task PhongDaTra_ChiXet31NgayGanNhat()
    {
        Guest(Stay("101", Checkout, _day.AddDays(-33).AddHours(23).AddMinutes(59)));   // trả 23:59 của ngày D − 31
        (await ReadAsync()).Message.Should().BeNull();

        Guest(Stay("102", Checkout, _day.AddDays(-32)));                                // trả 00:00 của ngày D − 30
        (await ReadAsync()).Message.Should().Be("Còn 1 khách của 1 phòng" + Tail);

        await RefreshAsync();
        (await ReadAsync()).Message.Should().BeNull();
    }

    /// <summary>Ngày hệ thống bị lùi về trước ngày nhận của phòng đã trả: nút «Làm mới» không phủ tới phòng đó, nên chưa báo.</summary>
    [Fact]
    public async Task PhongDaTra_NhanSauNgayHeThong_ChuaBao()
    {
        Guest(Stay("101", Checkout, _day.AddDays(1)));
        (await ReadAsync()).Should().Be((null, 0, null));

        Guest(Stay("102", Checkout, _day.AddDays(1).AddMinutes(-1)));
        (await ReadAsync()).Message.Should().Be("Còn 1 khách của 1 phòng" + Tail);
    }

    [Fact]
    public async Task PhongDaTra_KhongCoKhach_KhongBao()
    {
        Stay("101", Checkout);

        (await ReadAsync()).Should().Be((null, 0, null));
    }

    [Theory]
    [InlineData(EReservationRoomStatus.Booked)]
    [InlineData(EReservationRoomStatus.Cancel)]
    [InlineData(EReservationRoomStatus.NoShow)]
    public async Task PhongKhongLuuTru_KhongXet(EReservationRoomStatus status)
    {
        Guest(Stay("101", (byte)status));
        Stay("102", (byte)status);

        (await ReadAsync()).Message.Should().BeNull();
    }

    /// <summary>Khách đã ẩn danh: «Làm mới» không lập hồ sơ cho người này (R-07-01-6) nên không báo; trước 2026-12-29 phòng như vậy bị báo mãi.</summary>
    [Fact]
    public async Task KhachDaAnDanh_KhongBao_VaLamMoiKhongLapHoSo()
    {
        Guest(Stay("101"), Person(anonymized: true));

        (await ReadAsync()).Message.Should().BeNull();
        await RefreshAsync();
        _rig.Declarations().Should().BeEmpty();
    }

    /// <summary>Người gỡ khỏi phòng TRƯỚC khi nhận phòng không lưu trú (R-07-01-53): phòng còn lại là phòng chưa nhập khách. Người đã ở rồi mới rời thì vẫn phải có hồ sơ.</summary>
    [Fact]
    public async Task KhachGoTruocKhiNhanPhong_KhongTinh_KhachDaORoiRoi_VanTinh()
    {
        var line = Guest(Stay("101"));
        await RefreshAsync();   // hồ sơ lỡ lập cho người này không thay được dòng thiếu khách của phòng
        _rig.Execute($"UPDATE \"ReservationRoomCustomer\" SET CheckInTime = '2026-11-20 13:00:00', CheckOutTime = '2026-11-20 13:50:00', CreatedDate = '2026-11-18 09:00:00' WHERE Id = {line}");
        (await ReadAsync()).Message.Should().Be("Còn 1 phòng đang ở (chưa nhập khách)" + Tail);

        _rig.Execute($"UPDATE \"ReservationRoomCustomer\" SET CheckOutTime = '2026-11-20 18:00:00' WHERE Id = {line}");
        _rig.Execute("DELETE FROM \"StayDeclaration\"");
        (await ReadAsync()).Message.Should().Be("Còn 1 khách của 1 phòng" + Tail);

        await RefreshAsync();
        (await ReadAsync()).Message.Should().BeNull();
    }

    /// <summary>Hồ sơ hết hiệu lực không tính là «đã có» (lần Làm mới sau dựng lại); hồ sơ đóng băng (đã dọn, đang chờ xoá — R-07-01-36) thì tính. Cùng luật cho hồ sơ của khách và «dòng thiếu khách».</summary>
    [Theory]
    [InlineData("IsObsolete = 1", true)]
    [InlineData("IsObsolete = 1, IsPersonalDataCleared = 1", false)]
    [InlineData("IsObsolete = 1, ErasureRequestedAt = '2026-11-20 15:00:00'", false)]
    [InlineData("Status = 3", false)]
    public async Task HoSoHetHieuLuc_KhongTinhLaDaCo_HoSoDongBangThiTinh(string change, bool missing)
    {
        Guest(Stay("101"));
        Stay("102");
        await RefreshAsync();
        _rig.Declarations().Should().HaveCount(2);

        _rig.Execute($"UPDATE \"StayDeclaration\" SET {change}");
        var expected = missing ? "Còn 1 khách của 1 phòng và 1 phòng đang ở (chưa nhập khách)" + Tail : null;
        (await ReadAsync()).Message.Should().Be(expected);

        await RefreshAsync();
        (await ReadAsync()).Message.Should().BeNull();
    }

    /// <summary>«Gỡ rồi gán lại» = hai dòng của một khách, vẫn một hồ sơ; một người có mặt ở hai phòng = hai hồ sơ.</summary>
    [Fact]
    public async Task DemTheoHoSoSeLap_HaiDongMotKhachLaMot_MotNguoiHaiPhongLaHai()
    {
        var person = Person();
        var first = Stay("101");
        var line = Guest(first, person);
        _rig.Execute($"UPDATE \"ReservationRoomCustomer\" SET CheckOutTime = '2026-11-20 18:00:00' WHERE Id = {line}");
        Guest(first, person);
        (await ReadAsync()).Message.Should().Be("Còn 1 khách của 1 phòng" + Tail);

        Guest(Stay("102"), person);
        (await ReadAsync()).Message.Should().Be("Còn 2 khách của 2 phòng" + Tail);

        await RefreshAsync();
        _rig.Declarations().Should().HaveCount(2);
    }

    [Fact]
    public async Task KhachSanKhac_KhongTinh()
    {
        _rig.SeedGuest(2, Stay("201", hotel: 2), Person(hotel: 2));
        Stay("202", hotel: 2);

        (await ReadAsync()).Should().Be((null, 0, null));
    }

    /// <summary>Phòng vừa nhận dưới 15 phút chưa xét, kể cả khi đã có khách (R-07-04-24); mốc tính từ giờ nhận THỰC TẾ, trống thì giờ nhận.</summary>
    [Fact]
    public async Task PhongVuaNhan_ChuaXet()
    {
        var stay = Stay("101", checkIn: _day.AddHours(23).AddMinutes(50));
        Guest(stay);
        Stay("102", checkIn: _day.AddHours(23).AddMinutes(50));
        _rig.Execute("UPDATE \"ReservationRoom\" SET CheckInTime = '2026-11-20 14:00:00'");
        (await ReadAsync()).Message.Should().BeNull();

        _rig.Execute("UPDATE \"ReservationRoom\" SET ActualCheckInTime = NULL");
        (await ReadAsync()).Should().Be(("Còn 1 khách của 1 phòng và 1 phòng đang ở (chưa nhập khách)" + Tail, 2, _day.AddHours(14)));
    }
}
