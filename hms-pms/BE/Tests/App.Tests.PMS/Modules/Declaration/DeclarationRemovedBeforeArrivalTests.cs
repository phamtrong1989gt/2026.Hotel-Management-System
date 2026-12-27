using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Declaration;

/// <summary>
/// Khách đã được GỠ khỏi phòng-đơn TRƯỚC khi phòng nhận phòng là người chưa từng lưu trú (R-07-01-53, R-07-07-36; Declaration decisions #31 — review độc lập 2026-12-25 mục G-1).
/// Trước bản sửa: gỡ khách chỉ đặt giờ rời (dòng còn nguyên) nên bước làm mới vẫn lập hồ sơ «Sẵn sàng» cho người không hề đến, «Xuất tất cả» đưa người đó vào tệp nộp công an và
/// Danh sách khách lưu trú giao công an cũng có tên. Luật suy từ giờ vào / giờ rời / giờ lập dòng / giờ nhận thực tế và THẬN TRỌNG: nghi ngờ thì giữ khách.
/// Dữ liệu gieo đúng hình dạng mà module Đặt phòng ghi (đối chiếu <c>ReservationService.Guests.cs</c> — gỡ khách: giờ rời = max(giờ hiện tại theo ngày hệ thống, giờ vào của dòng);
/// <c>ReservationService.CheckIn.cs</c> — nhận phòng chỉ đóng dấu giờ vào = giờ nhận thực tế cho dòng CHƯA có giờ rời):
/// (1) phòng nhận MUỘN hơn dự kiến — dòng vào 13:00 (dự kiến), gỡ 13:50, phòng nhận 14:00; (2) phòng nhận SỚM — dòng vào 14:00 (dự kiến), gỡ 13:00 ⇒ giờ rời kẹp về 14:00, phòng nhận 13:05.
/// Rig: phòng-đơn nhận phòng thực 20/11/2026 14:00; khách gieo mặc định có giờ vào 14:00, lập 14:00, chưa rời (khách có mặt lúc nhận phòng).
/// Đột biến chạy trên BẢN SAO ngoài cây git — xem dòng FIX 2026-12-25 ở <c>_session/history.md</c>.
/// </summary>
public sealed class DeclarationRemovedBeforeArrivalTests : IDisposable
{
    private const string AtBooking = "2026-11-18 09:00:00";   // dòng khách lập lúc đặt phòng, hai ngày trước khi phòng nhận
    private readonly DeclarationRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    private static DeclarationRefreshCommand Range() => new() { ArrivalDateFrom = new DateTime(2026, 11, 19), ArrivalDateTo = new DateTime(2026, 11, 21) };

    private void Line(int line, string enteredAt, string? leftAt, string createdAt)
        => _rig.Execute($"UPDATE \"ReservationRoomCustomer\" SET CheckInTime = '{enteredAt}', CheckOutTime = {(leftAt is null ? "NULL" : $"'{leftAt}'")}, CreatedDate = '{createdAt}' WHERE Id = {line}");

    /// <summary>Dạng (1) — phòng nhận MUỘN (dự kiến 13:00, thực 14:00): khách gán lúc đặt phòng bị gỡ tại quầy lúc 13:50, mười phút trước khi bấm Check-in.</summary>
    private void RemoveBeforeLateCheckIn(int line) => Line(line, "2026-11-20 13:00:00", "2026-11-20 13:50:00", AtBooking);

    /// <summary>Dạng (2) — phòng nhận SỚM (dự kiến 14:00, thực 13:05): khách gán lúc đặt phòng bị gỡ lúc 13:00 ⇒ giờ rời bị kẹp về giờ vào 14:00, MUỘN hơn giờ nhận thực tế.</summary>
    private void RemoveBeforeEarlyCheckIn(int line, int stay)
    {
        Line(line, "2026-11-20 14:00:00", "2026-11-20 14:00:00", AtBooking);
        _rig.Execute($"UPDATE \"ReservationRoom\" SET ActualCheckInTime = '2026-11-20 13:05:00' WHERE Id = {stay}");
    }

    private long Rows(int stay, int customer) => _rig.Base.Count($"SELECT COUNT(*) FROM \"StayDeclaration\" WHERE ReservationRoomId = {stay} AND CustomerId = {customer}");

    // ─────────────── Luật thuần ───────────────

    [Fact]
    public void LuatThuan_HaiDang_KhachChuaDen_BiBo()
    {
        var arrived = new DateTime(2026, 11, 20, 14, 0, 0);
        var booked = new DateTime(2026, 11, 18, 9, 0, 0);
        DeclarationRules.LeftBeforeArrival(arrived.AddHours(-1), arrived.AddMinutes(-10), booked, arrived).Should().BeTrue("(1) gỡ trước khi phòng nhận phòng");
        DeclarationRules.LeftBeforeArrival(arrived.AddHours(-1), arrived, booked, arrived).Should().BeTrue("(1) giờ rời đúng bằng giờ phòng nhận");
        DeclarationRules.LeftBeforeArrival(arrived.AddHours(-1), arrived.AddSeconds(40), booked, arrived).Should().BeTrue("(1) giờ rời còn giây (gỡ qua API), giờ nhận nhập tay cắt về đầu phút ⇒ so tới phút");
        DeclarationRules.LeftBeforeArrival(arrived.AddHours(1), arrived.AddHours(1), booked, arrived).Should().BeTrue("(2) phòng nhận sớm: dòng không dài phút nào, giờ rời bị kẹp về giờ vào dự kiến");
    }

    [Fact]
    public void LuatThuan_NghiNgoThiGiuKhach()
    {
        var arrived = new DateTime(2026, 11, 20, 14, 0, 0);
        var booked = new DateTime(2026, 11, 18, 9, 0, 0);
        DeclarationRules.LeftBeforeArrival(arrived, null, booked, arrived).Should().BeFalse("khách đang ở (chưa có giờ rời)");
        DeclarationRules.LeftBeforeArrival(arrived, arrived.AddHours(4), booked, arrived).Should().BeFalse("có mặt lúc nhận phòng, ở bốn tiếng rồi rời");
        DeclarationRules.LeftBeforeArrival(arrived, arrived, booked, arrived).Should().BeFalse("có mặt lúc nhận phòng (giờ vào = giờ nhận), gỡ sau nửa đêm khi ngày hệ thống còn trễ ⇒ giờ rời bị kẹp về giờ vào; khách ĐÃ ở");
        DeclarationRules.LeftBeforeArrival(arrived.AddHours(-1), arrived.AddMinutes(1), booked, arrived).Should().BeFalse("giờ rời sau giờ phòng nhận một phút");
        DeclarationRules.LeftBeforeArrival(arrived.AddHours(6), arrived.AddHours(6), arrived.AddHours(6), arrived).Should().BeFalse("khách vào thêm buổi tối (dòng lập SAU khi phòng nhận), giờ rời bị kẹp về giờ vào; khách ĐÃ ở");
        DeclarationRules.LeftBeforeArrival(arrived.AddHours(-12), arrived.AddHours(-11), arrived.AddHours(12), arrived).Should().BeFalse("khách vào thêm sau nửa đêm lúc ngày hệ thống trễ (giờ vào 02:00 «của hôm qua»): dòng lập sau khi phòng nhận");
        DeclarationRules.LeftBeforeArrival(arrived.AddHours(1), arrived.AddHours(2), booked, arrived).Should().BeFalse("phòng nhận sớm nhưng dòng có độ dài (giờ rời sau giờ vào)");
        DeclarationRules.LeftBeforeArrival(arrived.AddHours(-1), arrived.AddMinutes(-10), booked, null).Should().BeFalse("phòng của đơn chưa có giờ nhận thực tế ⇒ không bỏ ai");
        DeclarationRules.LeftBeforeArrival(arrived.AddHours(-1), arrived.AddMinutes(-10), arrived, arrived).Should().BeFalse("dòng lập đúng lúc phòng nhận ⇒ không coi là lập trước");
    }

    // ─────────────── Làm mới hồ sơ ───────────────

    [Fact]
    public async Task LamMoi_KhachDaGoTruocKhiNhanPhong_KhongLapHoSo_KhachDenThatVanCo()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var removed = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        var arrived = _rig.SeedCustomer(1, "Lê Văn Bình", card: "098765432109");
        RemoveBeforeLateCheckIn(_rig.SeedGuest(1, stay, removed));
        _rig.SeedGuest(1, stay, arrived);

        (await _rig.Request().Service.RefreshAsync(Range())).Status.Should().BeTrue();

        Rows(stay, removed).Should().Be(0, "người không hề đến KHÔNG có hồ sơ khai báo");
        _rig.Declarations().Should().ContainSingle("chỉ khách đến thật; không có dòng thiếu khách vì phòng đã có khách");
        _rig.Column(_rig.DeclarationId(stay, arrived), "Status").Should().Be("1");
    }

    [Fact]
    public async Task LamMoi_PhongNhanSomHonDuKien_KhachGoTruocDo_KhongLapHoSo()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var removed = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        var arrived = _rig.SeedCustomer(1, "Lê Văn Bình", card: "098765432109");
        RemoveBeforeEarlyCheckIn(_rig.SeedGuest(1, stay, removed), stay);
        Line(_rig.SeedGuest(1, stay, arrived), "2026-11-20 13:05:00", null, AtBooking);   // khách có mặt lúc nhận phòng được đóng dấu giờ nhận thực tế

        (await _rig.Request().Service.RefreshAsync(Range())).Status.Should().BeTrue();

        Rows(stay, removed).Should().Be(0, "giờ rời bị kẹp về giờ vào dự kiến 14:00 (muộn hơn giờ nhận thực 13:05) vẫn là người không đến");
        _rig.Declarations().Should().ContainSingle();
        _rig.Column(_rig.DeclarationId(stay, arrived), "Status").Should().Be("1");
    }

    [Fact]
    public async Task LamMoi_HoSoDaLoLap_HetHieuLuc_GiuTrangThai_GhiLichSu_KhongVaoTepXuat()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var removed = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        var arrived = _rig.SeedCustomer(1, "Lê Văn Bình", card: "098765432109");
        var line = _rig.SeedGuest(1, stay, removed);
        _rig.SeedGuest(1, stay, arrived);
        await _rig.Request().Service.RefreshAsync(Range());   // dựng lại dữ liệu của bản CŨ: cả hai đều có hồ sơ Sẵn sàng
        var stale = _rig.DeclarationId(stay, removed);
        _rig.Column(stale, "Status").Should().Be("1");
        RemoveBeforeLateCheckIn(line);

        var result = await _rig.Request().Service.RefreshAsync(Range());

        result.Status.Should().BeTrue();
        result.Data!.Obsoleted.Should().Be(1, "hồ sơ hết hiệu lực được đếm vào kết quả Làm mới");
        _rig.Column(stale, "IsObsolete").Should().Be("1", "hồ sơ đã lỡ lập cho người không đến hết hiệu lực");
        _rig.Column(stale, "Status").Should().Be("1", "giữ Status như rời tập (R-07-01-4)");
        _rig.History(stale).Should().Contain("->1:OBSOLETE:");
        _rig.Column(_rig.DeclarationId(stay, arrived), "IsObsolete").Should().Be("0");

        var export = await _rig.Request().Service.ExportAsync(new DeclarationExportCommand { SelectAllByFilter = true, RequestId = "all-1" });
        export.Status.Should().BeTrue(export.Message);
        _rig.Column(stale, "Status").Should().Be("1", "«Xuất tất cả» KHÔNG đưa người không đến vào tệp nộp");
        _rig.Column(_rig.DeclarationId(stay, arrived), "Status").Should().Be("2");

        var history = _rig.Count("StayDeclarationHistory");
        (await _rig.Request().Service.RefreshAsync(Range())).Data!.Obsoleted.Should().Be(0);
        _rig.Count("StayDeclarationHistory").Should().Be(history, "làm mới lần nữa không ghi thêm dòng hết hiệu lực");
    }

    [Fact]
    public async Task LamMoi_HoSoDaKhaiBao_HoacDongBang_CuaKhachDaGo_GiuNguyen()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var declaredGuest = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        var frozenGuest = _rig.SeedCustomer(1, "Phạm Văn Dũng", card: "022222222222");
        var declaredLine = _rig.SeedGuest(1, stay, declaredGuest);
        var frozenLine = _rig.SeedGuest(1, stay, frozenGuest);
        _rig.SeedGuest(1, stay, _rig.SeedCustomer(1, "Lê Văn Bình", card: "098765432109"));
        await _rig.Request().Service.RefreshAsync(Range());
        var declared = _rig.DeclarationId(stay, declaredGuest);
        var frozen = _rig.DeclarationId(stay, frozenGuest);
        _rig.Execute($"UPDATE \"StayDeclaration\" SET Status = 3, ExportedContentVersion = 1, DeclaredContentVersion = 1 WHERE Id = {declared}");
        _rig.Execute($"UPDATE \"StayDeclaration\" SET ErasureRequestedAt = '2026-11-20 16:00:00' WHERE Id = {frozen}");
        RemoveBeforeLateCheckIn(declaredLine);
        RemoveBeforeLateCheckIn(frozenLine);

        var result = await _rig.Request().Service.RefreshAsync(Range());

        result.Data!.Obsoleted.Should().Be(0);
        _rig.Column(declared, "IsObsolete").Should().Be("0", "hồ sơ Đã khai báo giữ nguyên (R-07-01-49)");
        _rig.Column(declared, "Status").Should().Be("3");
        _rig.Column(frozen, "IsObsolete").Should().Be("0", "hồ sơ đóng băng (có yêu cầu xoá) không bị làm mới đụng tới (R-07-01-36)");
    }

    [Fact]
    public async Task LamMoi_GoRoiGanLai_VanLapHoSo_HoSoHetHieuLucSongLai()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var guest = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        var first = _rig.SeedGuest(1, stay, guest);
        _rig.SeedGuest(1, stay, _rig.SeedCustomer(1, "Lê Văn Bình", card: "098765432109"));
        await _rig.Request().Service.RefreshAsync(Range());
        var id = _rig.DeclarationId(stay, guest);
        RemoveBeforeLateCheckIn(first);
        await _rig.Request().Service.RefreshAsync(Range());
        _rig.Column(id, "IsObsolete").Should().Be("1");

        _rig.SeedGuest(1, stay, guest);   // gán lại cùng khách: dòng mới chưa rời
        await _rig.Request().Service.RefreshAsync(Range());

        Rows(stay, guest).Should().Be(1, "không lập hồ sơ thứ hai cho cùng khách");
        _rig.Column(id, "IsObsolete").Should().Be("0", "chỉ cần MỘT dòng còn hiệu lực là khách được tính");
    }

    [Fact]
    public async Task LamMoi_PhongNhanSom_GoRoiGanLai_DongCuCoGioVaoLonHon_VanLapHoSo()
    {
        // Dòng cũ (đã gỡ) có giờ vào 14:00 LỚN hơn dòng gán lại (đóng dấu giờ nhận thực 13:05): gom theo khách TRƯỚC rồi mới lọc thì chọn nhầm dòng cũ và bỏ mất khách đang ở.
        var (_, stay) = _rig.SeedStay(1, "101");
        var guest = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        RemoveBeforeEarlyCheckIn(_rig.SeedGuest(1, stay, guest), stay);
        Line(_rig.SeedGuest(1, stay, guest), "2026-11-20 13:05:00", null, "2026-11-20 13:02:00");

        await _rig.Request().Service.RefreshAsync(Range());

        Rows(stay, guest).Should().Be(1);
        _rig.Column(_rig.DeclarationId(stay, guest), "IsObsolete").Should().Be("0");
        _rig.Column(_rig.DeclarationId(stay, guest), "Status").Should().Be("1");
    }

    [Theory]
    [InlineData("2026-11-20 14:00:00", "2026-11-20 18:00:00", AtBooking, "có mặt lúc nhận phòng, ở bốn tiếng rồi rời")]
    [InlineData("2026-11-20 14:00:00", "2026-11-20 14:00:00", AtBooking, "có mặt lúc nhận phòng, gỡ sau nửa đêm khi ngày hệ thống trễ ⇒ giờ rời bị kẹp về giờ vào")]
    [InlineData("2026-11-20 20:00:00", "2026-11-20 20:00:00", "2026-11-20 20:00:00", "vào thêm buổi tối, gỡ sau nửa đêm khi ngày hệ thống trễ ⇒ dòng không dài phút nào")]
    [InlineData("2026-11-20 01:30:00", "2026-11-20 02:00:00", "2026-11-21 01:30:00", "vào thêm sau nửa đêm lúc ngày hệ thống trễ: giờ vào / rời «của hôm qua», trước giờ phòng nhận")]
    public async Task LamMoi_KhachDaOThat_KhongBiBo(string enteredAt, string leftAt, string createdAt, string why)
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var real = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        Line(_rig.SeedGuest(1, stay, real), enteredAt, leftAt, createdAt);
        _rig.SeedGuest(1, stay, _rig.SeedCustomer(1, "Lê Văn Bình", card: "098765432109"));

        await _rig.Request().Service.RefreshAsync(Range());

        Rows(stay, real).Should().Be(1, why);
        _rig.Column(_rig.DeclarationId(stay, real), "IsObsolete").Should().Be("0", why);
        _rig.Column(_rig.DeclarationId(stay, real), "DepartedOn").Should().StartWith("2026-11-20");
    }

    [Fact]
    public async Task LamMoi_PhongChuaCoGioNhanThucTe_KhongBoAi()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var guest = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        RemoveBeforeLateCheckIn(_rig.SeedGuest(1, stay, guest));
        _rig.Execute($"UPDATE \"ReservationRoom\" SET ActualCheckInTime = NULL WHERE Id = {stay}");   // dữ liệu cũ: chỉ có giờ nhận DỰ KIẾN

        await _rig.Request().Service.RefreshAsync(Range());

        Rows(stay, guest).Should().Be(1, "không có giờ nhận thực tế thì không đủ căn cứ ⇒ giữ khách (không so với giờ nhận dự kiến)");
    }

    [Fact]
    public async Task LamMoi_MoiKhachDeuGoTruocKhiNhanPhong_PhongCoiNhuChuaCoKhach()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var removed = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        RemoveBeforeLateCheckIn(_rig.SeedGuest(1, stay, removed));

        await _rig.Request().Service.RefreshAsync(Range());

        Rows(stay, removed).Should().Be(0);
        _rig.Column(_rig.DeclarationId(stay, null), "MissingCodes").Should().Be("THIEU_KHACH", "phòng đang ở mà không còn khách nào đã lưu trú ⇒ một dòng thiếu khách (R-07-01-8)");
    }

    [Fact]
    public async Task LamMoi_KhachChuaTungLuuTruDangBiKhoa_KhongLamCaNhomBan()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var removed = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        var arrived = _rig.SeedCustomer(1, "Lê Văn Bình", card: "098765432109");
        RemoveBeforeLateCheckIn(_rig.SeedGuest(1, stay, removed));
        _rig.SeedGuest(1, stay, arrived);

        var request = _rig.Request();
        (await request.Service.RefreshAsync(Range())).Status.Should().BeTrue();

        _rig.LockJournal.Where(x => x.StartsWith("cust:", StringComparison.Ordinal)).Should().Equal([$"cust:{arrived}:tx=True"],
            "khách chưa từng lưu trú không bị khoá / đọc: đang ẩn danh hoá người đó không được làm cả nhóm phòng ERR-BUSY");
    }

    // ─────────────── Danh sách khách lưu trú giao công an ───────────────

    [Fact]
    public async Task DanhSachGiaoCongAn_KhongCoKhachDaGoTruocKhiNhanPhong_GoRoiGanLaiHienMotDong()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var removed = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        var arrived = _rig.SeedCustomer(1, "Lê Văn Bình", card: "098765432109");
        var back = _rig.SeedCustomer(1, "Trần Thị Chi", card: "011111111111");
        RemoveBeforeLateCheckIn(_rig.SeedGuest(1, stay, removed));
        _rig.SeedGuest(1, stay, arrived);
        RemoveBeforeLateCheckIn(_rig.SeedGuest(1, stay, back));
        _rig.SeedGuest(1, stay, back);

        var result = await _rig.Request().Service.SearchGuestListAsync(new DeclarationGuestListCommand { FromDate = new DateTime(2026, 11, 20), LogView = true });

        result.Status.Should().BeTrue(result.Message);
        result.Data!.Select(x => x.FullName).Should().BeEquivalentTo(["Lê Văn Bình", "Trần Thị Chi"], "người không hề đến KHÔNG vào danh sách giao công an; khách gỡ rồi gán lại hiện một dòng");
        result.Data!.Select(x => x.Sequence).Should().Equal(1, 2);
    }

    [Fact]
    public async Task DanhSachGiaoCongAn_PhongNhanSomHonDuKien_KhachGoTruocDo_KhongHien()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var removed = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        RemoveBeforeEarlyCheckIn(_rig.SeedGuest(1, stay, removed), stay);
        _rig.SeedGuest(1, stay, _rig.SeedCustomer(1, "Lê Văn Bình", card: "098765432109"));

        var result = await _rig.Request().Service.SearchGuestListAsync(new DeclarationGuestListCommand { FromDate = new DateTime(2026, 11, 20), LogView = true });

        result.Data!.Should().ContainSingle().Which.FullName.Should().Be("Lê Văn Bình");
    }

    [Theory]
    [InlineData("2026-11-20 14:00:00", "2026-11-20 18:00:00", AtBooking)]
    [InlineData("2026-11-20 14:00:00", "2026-11-20 14:00:00", AtBooking)]
    [InlineData("2026-11-20 20:00:00", "2026-11-20 20:00:00", "2026-11-20 20:00:00")]
    public async Task DanhSachGiaoCongAn_KhachDaOThat_VanHien(string enteredAt, string leftAt, string createdAt)
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var real = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        Line(_rig.SeedGuest(1, stay, real), enteredAt, leftAt, createdAt);

        var result = await _rig.Request().Service.SearchGuestListAsync(new DeclarationGuestListCommand { FromDate = new DateTime(2026, 11, 20), LogView = true });

        result.Data!.Should().ContainSingle().Which.FullName.Should().Be("Nguyễn Văn An");
    }

    [Fact]
    public async Task DanhSachGiaoCongAn_OHaiLan_HienLanGanMoiNhat()
    {
        // Ở, rời, rồi quay lại cùng phòng-đơn: hai dòng đều là lưu trú thật ⇒ một dòng trên danh sách, theo lần gán MỚI NHẤT (khách đang ở ⇒ ngày đi là dự kiến), cùng thứ tự với bước làm mới.
        var (_, stay) = _rig.SeedStay(1, "101");
        var guest = _rig.SeedCustomer(1, "Nguyễn Văn An", card: "012345678901");
        Line(_rig.SeedGuest(1, stay, guest), "2026-11-20 14:00:00", "2026-11-20 18:00:00", AtBooking);
        Line(_rig.SeedGuest(1, stay, guest), "2026-11-20 21:00:00", null, "2026-11-20 21:00:00");

        var result = await _rig.Request().Service.SearchGuestListAsync(new DeclarationGuestListCommand { FromDate = new DateTime(2026, 11, 20), LogView = true });

        result.Data!.Should().ContainSingle().Which.DepartureIsPlanned.Should().BeTrue("lần gán mới nhất chưa rời");
    }
}
