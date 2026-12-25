using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>
/// Danh sách và tìm kiếm (F-13-04 R-13-04-2…16): chỉ khách sạn đang mở, chip trạng thái theo bộ lọc trừ trạng thái, ba thẻ đếm không theo bộ lọc, tìm nhanh theo mã đặt phòng / số phòng / mã khiếu nại, Có đền bù / Đã huỷ / Không,
/// Người phụ trách «Chưa phân công», khoảng ngày; ô tìm đơn của hộp ghi; loại đang Sử dụng + loại đang được tham chiếu.
/// </summary>
public sealed class ComplaintReadTests : IDisposable
{
    private readonly ComplaintRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task DanhSach_ChiKhachSanDangMo_LocChuaXong_DongCoTenLoaiSoPhong()
    {
        var (open, _) = await _rig.CreateAsync("s1", reservationRoom: _rig.ReservationRoom);
        _rig.SeedComplaint(1, _rig.Reservation, _rig.Category2, status: 1);
        _rig.SeedComplaint(2, _rig.OtherReservation, _rig.OtherHotelCategory);

        var page = await _rig.Request().Service.SearchPagedAsync(new ComplaintSearchPagedCommand { Status = [EComplaintStatus.Open, EComplaintStatus.InProgress], PageIndex = 1, PageSize = 20 }, canViewDetail: true);

        page.Status.Should().BeTrue(page.Message);
        page.Data.Should().ContainSingle();
        var row = page.Data[0];
        row.Id.Should().Be(open);
        row.BookingReference.Should().Be("BK-1");
        row.RoomCode.Should().Be("305");
        row.CurrentRoomCode.Should().Be("305");
        row.ComplaintCategoryName.Should().Be("Ồn ào");
        row.CreatedUserName.Should().Be("Lễ tân 1");

        var all = await _rig.Request().Service.SearchPagedAsync(new ComplaintSearchPagedCommand { PageIndex = 1, PageSize = 20 }, canViewDetail: true);
        all.Data.Should().HaveCount(2, "khách sạn 2 không hiện (A-10)");
    }

    [Fact]
    public async Task ChipVaTheDem_ChipTheoBoLocTruTrangThai_TheDemKhongTheoBoLoc()
    {
        await _rig.CreateAsync("c1");
        _rig.SeedComplaint(1, _rig.Reservation, _rig.Category2, status: 2, assigned: ComplaintRig.Owner, severity: 2);
        _rig.SeedComplaint(1, _rig.Reservation, _rig.Category2, status: 1, severity: 2);

        var chips = await _rig.Request().Service.Count(new ComplaintSearchPagedCommand { Status = [EComplaintStatus.Resolved], Severity = EComplaintSeverity.High });
        chips.Status.Should().BeTrue(chips.Message);
        chips.Data.Single(x => x.Status == null).Count.Should().Be(2, "Count bỏ qua chip trạng thái nhưng giữ Mức độ");
        chips.Data.Single(x => x.Status == EComplaintStatus.InProgress).Count.Should().Be(1);
        chips.Data.Single(x => x.Status == EComplaintStatus.Open).Count.Should().Be(0);

        var summary = await _rig.Request().Service.Summary();
        summary.Data.OpenCount.Should().Be(2);
        summary.Data.HighCount.Should().Be(1);
        summary.Data.MineCount.Should().Be(1);
    }

    [Fact]
    public async Task TimNhanh_MaDatPhong_SoPhong_MaKhieuNai_MoTa()
    {
        var (withRoom, _) = await _rig.CreateAsync("t1", reservationRoom: _rig.ReservationRoom);
        var (other, _) = _rig.Folio.SeedOtherBooking(1, "ZZ-77");
        var plain = _rig.SeedComplaint(1, other, _rig.Category, description: "Điều hoà hỏng");

        (await Search("BK-1")).Should().Equal(withRoom);
        (await Search("305")).Should().Equal(withRoom);
        (await Search("hoà hỏng")).Should().Equal(plain);
        (await Search(plain.ToString())).Should().Contain(plain);

        var tooLong = await _rig.Request().Service.SearchPagedAsync(new ComplaintSearchPagedCommand { Keyword = new string('x', 101) }, canViewDetail: true);
        tooLong.Status.Should().BeFalse();
    }

    [Fact]
    public async Task LocCoDenBu_Co_DaHuy_Khong_NguoiPhuTrach_ChuaPhanCong_KhoangNgay()
    {
        var active = _rig.Folio.SeedTransaction(_rig.Reservation, _rig.ReservationRoom, _rig.CompensationService, -5_000m, bindingCode: "COMPENSATION");
        var cancelled = _rig.Folio.SeedTransaction(_rig.Reservation, _rig.ReservationRoom, _rig.CompensationService, -6_000m, page: 100, bindingCode: "COMPENSATION");
        _rig.Folio.SeedTransaction(_rig.Reservation, _rig.ReservationRoom, _rig.CompensationService, 6_000m, page: 100, referentId: cancelled, referentType: 1);
        var a = _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, transactionId: active, assigned: ComplaintRig.Owner, created: "2026-03-10 09:00:00");
        var c = _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, transactionId: cancelled, created: "2026-03-11 23:59:00");
        var n = _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, created: "2026-03-12 00:00:00");

        (await Filter(new() { Compensation = EComplaintCompensationFilter.Active })).Should().Equal(a);
        (await Filter(new() { Compensation = EComplaintCompensationFilter.Cancelled })).Should().Equal(c);
        (await Filter(new() { Compensation = EComplaintCompensationFilter.None })).Should().Equal(n);
        (await Filter(new() { AssignedUserId = 0 })).Should().BeEquivalentTo([c, n]);
        (await Filter(new() { AssignedUserId = ComplaintRig.Owner })).Should().Equal(a);
        (await Filter(new() { CreatedDateFrom = new DateOnly(2026, 3, 10), CreatedDateTo = new DateOnly(2026, 3, 11) })).Should().BeEquivalentTo([a, c], "gồm cả hai đầu mút theo ngày ghi nhận");

        var page = await _rig.Request().Service.SearchPagedAsync(new ComplaintSearchPagedCommand { Compensation = EComplaintCompensationFilter.Cancelled }, canViewDetail: true);
        page.Data.Single().CompensationCancelled.Should().BeTrue();
        page.Data.Single().CompensationAmount.Should().Be(6_000m);

        var badRange = await _rig.Request().Service.SearchPagedAsync(new ComplaintSearchPagedCommand { CreatedDateFrom = new DateOnly(2026, 3, 12), CreatedDateTo = new DateOnly(2026, 3, 11) }, canViewDetail: true);
        badRange.Message.Should().Be("Đến ngày phải không nhỏ hơn Từ ngày");
    }

    [Fact]
    public async Task TimDon_TuHaiKyTu_KhachSanDangMo_SoPhong()
    {
        var service = _rig.Request().Service;
        (await service.SearchReservations(new ComplaintReservationSearchCommand { Keyword = "B" })).Data.Items.Should().BeEmpty("dưới 2 ký tự không tìm");
        (await service.SearchReservations(new ComplaintReservationSearchCommand { Keyword = "BK" })).Data.Items.Select(x => x.Id).Should().Equal(_rig.Reservation);
        (await service.SearchReservations(new ComplaintReservationSearchCommand { Keyword = "305" })).Data.Items.Select(x => x.Id).Should().Equal(_rig.Reservation);
        (await service.GetReservation(_rig.OtherReservation)).Message.Should().Be("Không tìm thấy đơn trong khách sạn này");
        var mine = await service.GetReservation(_rig.Reservation);
        mine.Data.Rooms.Should().ContainSingle(x => x.ReservationRoomId == _rig.ReservationRoom && x.RoomCode == "305");
    }

    [Fact]
    public async Task LoaiKhieuNai_DangSuDung_CongLoaiNgungDangDuocThamChieu()
    {
        _rig.SeedComplaint(1, _rig.Reservation, _rig.InactiveCategory);
        var options = await _rig.Request().Service.CategoryOptions();
        options.Data.Select(x => x.Id).Should().BeEquivalentTo([_rig.Category, _rig.Category2, _rig.InactiveCategory]);
        options.Data.Single(x => x.Id == _rig.InactiveCategory).Status.Should().BeFalse();

        var users = await _rig.Request().Service.SearchAssignees("quan");
        users.Data.Select(x => x.Id).Should().Equal(ComplaintRig.Manager);
        (await _rig.Request().Service.SearchAssignees(null)).Data.Should().NotContain(x => x.Id == ComplaintRig.Locked);
    }

    private async Task<List<int>> Search(string keyword)
        => (await Filter(new ComplaintSearchPagedCommand { Keyword = keyword })).ToList();

    private async Task<List<int>> Filter(ComplaintSearchPagedCommand command)
    {
        command.PageIndex = 1;
        command.PageSize = 50;
        var page = await _rig.Request().Service.SearchPagedAsync(command, canViewDetail: true);
        page.Status.Should().BeTrue(page.Message);
        return page.Data.Select(x => x.Id).ToList();
    }
}
