using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Caching.Memory;
using PTCore.Application;

namespace App.Tests.PMS.Modules.RoomBlock;

/// <summary>
/// ĐỌC khoá phòng (R-02-06-22 / 23 / 28): danh sách của MỘT phòng (mới nhất trước, phân trang ở máy chủ, lọc Loại / Trạng thái), hàng chip Tất cả · Đang hiệu lực · Đã đóng (bỏ lọc State), BA cột tính ra trong DTO,
/// ngày hệ thống, «Xuất đã chọn» điền cột tính ra qua <c>IExportRowsEnricher</c> (lessons #11), cô lập khách sạn (403) và đếm tham chiếu DC-12 của phòng vẫn tính khoá.
/// </summary>
public sealed class RoomBlockReadTests : IDisposable
{
    private static readonly DateTime Today = RoomBlockRig.Today;

    private readonly RoomBlockRig _rig = new();

    /// <summary>Hàm làm gì: dọn giàn test. Trả về: không.</summary>
    public void Dispose() => _rig.Dispose();

    /// <summary>Hàm làm gì: gieo ba khoá của một phòng (quá hạn dự kiến · đã đóng · OutOfService đang hiệu lực) + một khoá của phòng khác. Trả về: (phòng, Id ba khoá).</summary>
    private (int Room, int Overdue, int Closed, int Service) SeedThree()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var other = _rig.SeedSiblingRoom(1, room, "102");
        var overdue = _rig.SeedBlock(1, room, 0, new DateTime(2026, 11, 10), new DateTime(2026, 11, 20));
        var closed = _rig.SeedBlock(1, room, 1, new DateTime(2026, 11, 1), actual: new DateTime(2026, 11, 5));
        var service = _rig.SeedBlock(1, room, 1, Today);
        _rig.SeedBlock(1, other, 0, Today, Today);
        return (room, overdue, closed, service);
    }

    [Fact]
    public async Task DanhSach_MoiNhatTruoc_ChiPhongDangMo_BaCotTinhRa()
    {
        var (room, overdue, closed, service) = SeedThree();

        var request = _rig.Request(RoomBlockRig.Dept1);
        var result = await request.Service.SearchPagedAsync(new RoomBlockSearchPagedCommand { RoomId = room });

        result.Status.Should().BeTrue(result.Message + request.Errors);
        result.Data!.Select(x => x.Id).Should().Equal([service, overdue, closed], "StartDate giảm dần rồi Id giảm dần (R-02-06-28); không lẫn khoá của phòng khác");
        var dto = result.Data.ToDictionary(x => x.Id);
        (dto[overdue].State, dto[overdue].IsOverdue, dto[overdue].EffectiveFrom, dto[overdue].EffectiveTo).Should().Be((ERoomBlockState.Open, true, new DateTime(2026, 11, 10), (DateTime?)null), "quá hạn dự kiến: khoá vẫn hiệu lực tới khi đóng ⇒ EffectiveTo trống");
        (dto[closed].State, dto[closed].IsOverdue, dto[closed].EffectiveTo).Should().Be((ERoomBlockState.Closed, false, (DateTime?)new DateTime(2026, 11, 5)), "đã đóng ⇒ EffectiveTo = ngày ActualEndDate");
        (dto[service].State, dto[service].IsOverdue, dto[service].EffectiveFrom, dto[service].EffectiveTo).Should().Be((ERoomBlockState.Open, false, Today, (DateTime?)null));
    }

    [Fact]
    public async Task DanhSach_LocLoaiVaTrangThai_PhanTrangOMayChu()
    {
        var (room, overdue, closed, service) = SeedThree();

        async Task<int[]> Ids(RoomBlockSearchPagedCommand c) => (await _rig.Request(RoomBlockRig.Dept1).Service.SearchPagedAsync(c)).Data!.Select(x => x.Id).ToArray();

        (await Ids(new RoomBlockSearchPagedCommand { RoomId = room, State = ERoomBlockState.Open })).Should().Equal(service, overdue);
        (await Ids(new RoomBlockSearchPagedCommand { RoomId = room, State = ERoomBlockState.Closed })).Should().Equal(closed);
        (await Ids(new RoomBlockSearchPagedCommand { RoomId = room, Type = ERoomBlockType.OutOfService })).Should().Equal(service, closed);
        (await Ids(new RoomBlockSearchPagedCommand { RoomId = room, Type = ERoomBlockType.OutOfService, State = ERoomBlockState.Open })).Should().Equal(service);

        var page = await _rig.Request(RoomBlockRig.Dept1).Service.SearchPagedAsync(new RoomBlockSearchPagedCommand { RoomId = room, PageIndex = 2, PageSize = 2 });
        page.Data!.Select(x => x.Id).Should().Equal([closed], "trang 2 / cỡ 2 ⇒ khoá thứ ba");
        page.Total.Should().Be(3, "phân trang + đếm ở máy chủ");
    }

    [Fact]
    public async Task HangChip_TatCaDangHieuLucDaDong_BoLocState_TheoLocLoai()
    {
        var (room, _, _, _) = SeedThree();

        var all = await _rig.Request(RoomBlockRig.Dept1).Service.Count(new RoomBlockCountCommand { RoomId = room, State = ERoomBlockState.Closed });
        all.Data!.Select(c => (c.Status, c.Count)).Should().Equal([((ERoomBlockState?)null, 3), (ERoomBlockState.Open, 2), (ERoomBlockState.Closed, 1)], "«Tất cả» đứng đầu; lọc State đang bật BỊ BỎ khi đếm chip");

        var service = await _rig.Request(RoomBlockRig.Dept1).Service.Count(new RoomBlockCountCommand { RoomId = room, Type = ERoomBlockType.OutOfService });
        service.Data!.Select(c => (c.Status, c.Count)).Should().Equal([((ERoomBlockState?)null, 2), (ERoomBlockState.Open, 1), (ERoomBlockState.Closed, 1)]);
    }

    [Fact]
    public async Task DanhSach_ThieuPhong_LoiDuoiORoomId_PhongKhachSanKhac403_KhongTonTai()
    {
        var (zone, floor, type) = _rig.Base.SeedBasics(2, "B");
        var foreign = _rig.Base.SeedRoom(2, zone, floor, type, "201");
        var mine = _rig.SeedRoom(1, "A", "101");

        var none = await _rig.Request(RoomBlockRig.Dept1).Service.SearchPagedAsync(new RoomBlockSearchPagedCommand());
        (none.Status, none.Field).Should().Be((false, "RoomId"));
        var countNone = await _rig.Request(RoomBlockRig.Dept1).Service.Count(new RoomBlockCountCommand());
        (countNone.Status, countNone.Field).Should().Be((false, "RoomId"));

        var cross = _rig.Request(RoomBlockRig.Dept1);
        (await cross.Service.SearchPagedAsync(new RoomBlockSearchPagedCommand { RoomId = foreign })).Status.Should().BeFalse();
        cross.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>("danh sách khoá của phòng khách sạn khác ⇒ 403");
        var crossCount = _rig.Request(RoomBlockRig.Dept1);
        (await crossCount.Service.Count(new RoomBlockCountCommand { RoomId = foreign })).Status.Should().BeFalse();
        crossCount.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>();

        var missing = await _rig.Request(RoomBlockRig.Dept1).Service.SearchPagedAsync(new RoomBlockSearchPagedCommand { RoomId = mine + 9999 });
        (missing.Status, missing.Field, missing.Message).Should().Be((false, "RoomId", "Dữ liệu không tồn tại"));
    }

    [Fact]
    public async Task NgayHeThong_DocTuTimeSystem_KhachSanChuaCoThiBaoLoi()
    {
        _rig.Base.SeedBasics(2, "B");

        var mine = await _rig.Request(RoomBlockRig.Dept1).Service.GetSystemDate();
        (mine.Status, mine.Data!.Date).Should().Be((true, Today));
        var empty = await _rig.Request(RoomBlockRig.Dept2).Service.GetSystemDate();
        (empty.Status, empty.Message).Should().Be((false, "Khách sạn chưa có ngày hệ thống"));
    }

    [Fact]
    public async Task XuatDaChon_DichVuLaIExportRowsEnricher_DienBaCotTinhRa()
    {
        var service = _rig.Request(RoomBlockRig.Dept1).Service;
        service.Should().BeAssignableTo<IExportRowsEnricher<RoomBlockDTO>>("lessons #11: export.json có cột «Người tạo» / Trạng thái tra cứu");

        var rows = new List<RoomBlockDTO>
        {
            new() { Id = 1, StartDate = new DateTime(2026, 11, 10), PlannedEndDate = new DateTime(2026, 11, 20) },
            new() { Id = 2, StartDate = new DateTime(2026, 11, 1), ActualEndDate = new DateTime(2026, 11, 5) },
        };
        await service.EnrichExportRowsAsync(rows);

        (rows[0].IsOverdue, rows[0].State, rows[0].EffectiveTo).Should().Be((true, ERoomBlockState.Open, (DateTime?)null));
        (rows[1].IsOverdue, rows[1].State, rows[1].EffectiveTo).Should().Be((false, ERoomBlockState.Closed, (DateTime?)new DateTime(2026, 11, 5)));
    }

    [Fact]
    public async Task DemThamChieuDc12_PhongVanTinhKhoa_SauKhiKhoaQuaDichVu()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var created = await _rig.Request(RoomBlockRig.Dept1).Service.CreateRoomBlock(new CreateRoomBlockCommand { RoomId = room, Type = ERoomBlockType.OutOfService, Reason = "Dong cua", StartDate = Today, RequestId = "REQ-1" });
        created.Status.Should().BeTrue(created.Message);

        var request = _rig.Request(RoomBlockRig.Dept1);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var counter = new RoomReferenceCounter(
            new ReservationRoomRepository(request.Db, cache, request.Hotel), new ReservationRoomPriceRepository(request.Db, cache, request.Hotel), new RoomMoveHistoryRepository(request.Db, cache, request.Hotel),
            new StayDeclarationRepository(request.Db, cache, request.Hotel), new RoomBlockRepository(request.Db, cache, request.Hotel), new TransactionRepository(request.Db, cache, request.Hotel), new ComplaintRepository(request.Db, cache, request.Hotel),
            new BatchOperationItemRepository(request.Db, cache));
        var counts = await counter.CountAsync([room]);

        counts.Total(room).Should().Be(1, "DC-12 (R-02-05-14): khoá phòng vẫn là một bảng tham chiếu của Room");
    }


    [Fact]
    public async Task DanhSach_CoTrangQuaMucBiKep_SapTheoCotChoPhep_CotLaBiTuChoiVeMacDinh()
    {
        var room = _rig.SeedRoom(1, "A", "101");
        var origin = new DateTime(2025, 1, 1);
        for (var i = 0; i < 105; i++)
            _rig.SeedBlock(1, room, 1, origin.AddDays(i), actual: origin.AddDays(i), reason: "R" + (100 + i));   // Reason tăng cùng StartDate ⇒ sắp theo Reason KHÁC mặc định (StartDate giảm dần)

        async Task<List<RoomBlockDTO>> Page(int pageSize, string sortBy = "", string sortType = "") => (await _rig.Request(RoomBlockRig.Dept1).Service.SearchPagedAsync(
            new RoomBlockSearchPagedCommand { RoomId = room, PageIndex = 1, PageSize = pageSize, SortBy = sortBy, SortType = sortType })).Data!;

        (await Page(500)).Should().HaveCount(100, "cỡ trang > 100 bị kẹp về 100 (R-02-06-28 / ListStandard)");
        (await Page(0)).Should().HaveCount(50, "không gửi cỡ trang ⇒ mặc định 50");
        (await Page(10)).First().StartDate.Should().Be(origin.AddDays(104), "mặc định: mới nhất trước");
        (await Page(10, "StartDate", "asc")).First().StartDate.Should().Be(origin, "sắp theo cột CHO PHÉP, tăng dần");
        (await Page(10, "Reason", "asc")).First().StartDate.Should().Be(origin.AddDays(104), "cột không thuộc danh sách sắp được phép (Reason) ⇒ bỏ, dùng thứ tự mặc định");
        (await Page(10, "Id; DROP TABLE RoomBlock", "asc")).First().StartDate.Should().Be(origin.AddDays(104), "cột lạ bị từ chối");
        _rig.BlockCount(room).Should().Be(105);
    }

    [Fact]
    public async Task NgayHeThong_TraSoNgayTre_DongHoTruNgayHeThong()
    {
        var data = (await _rig.Request(RoomBlockRig.Dept1).Service.GetSystemDate()).Data!;

        data.LagDays.Should().Be((PTCore.Common.AppClock.Now.Date - Today).Days).And.NotBe(0);
    }
}
