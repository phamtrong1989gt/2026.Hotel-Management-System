using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Room;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using PTCore.AspNetCore;
using PTCore.Common;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>
/// «Bộ lọc nâng cao» của danh sách khiếu nại (F-13-04 R-13-04-22): trường lọc được; «Người phụ trách = Chưa phân công» khớp cột để trống; cây điều kiện (kể cả nhóm HOẶC)
/// được VÀ với phạm vi khách sạn, chip trạng thái và ô lọc cột; bộ lọc sai ⇒ không trả dòng nào + lõi ghi lỗi (tầng web đổi thành HTTP 400); mô tả chỉ có ở dòng danh sách của người giữ quyền Detail (R-13-04-17).
/// </summary>
public sealed class ComplaintAdvancedFilterTests : IDisposable
{
    private readonly ComplaintRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public void TruongNangCao_DungBonTruong_KhongCoNoiDungCachXuLyNgayXuLyTrangThaiDenBuTuKhoaId()
        => SearchFilterBuilder.FieldsOf<App.Modules.PMS.Domain.Complaint, ComplaintSearchPagedCommand>().Select(x => x.Name.ToLowerInvariant()).Should()
            .BeEquivalentTo(["severity", "complaintcategoryid", "assigneduserid", "createddate"]);

    [Theory]
    [InlineData("eq", "0", "none")]
    [InlineData("neq", "0", "assigned")]
    [InlineData("eq", "OWNER", "owner")]
    [InlineData("in", "[0]", "none")]
    [InlineData("in", "[0,OWNER]", "none,owner")]
    [InlineData("empty", "null", "none")]
    [InlineData("notEmpty", "null", "assigned")]
    public async Task NguoiPhuTrach_ChuaPhanCong_KhopCotDeTrong_KhongRaRongLangLe(string operation, string value, string expected)
    {
        var owner = _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, assigned: ComplaintRig.Owner);
        var manager = _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, assigned: ComplaintRig.Manager);
        var none = _rig.SeedComplaint(1, _rig.Reservation, _rig.Category);
        var json = value.Replace("OWNER", ComplaintRig.Owner.ToString());

        var ids = await Rows(new() { Filter = And(Leaf("assignedUserId", operation, json)) });

        var wanted = expected switch
        {
            "none" => new[] { none },
            "owner" => [owner],
            "none,owner" => [none, owner],
            _ => [owner, manager],
        };
        ids.Should().BeEquivalentTo(wanted);
    }

    [Fact]
    public async Task MucDo_Loai_NgayGhiNhan_LocDuocQuaBoLocNangCao()
    {
        var noisy = _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, description: "Phòng bên ồn", severity: 2);
        var other = _rig.SeedComplaint(1, _rig.Reservation, _rig.Category2, description: "Nước yếu");

        (await Rows(new() { Filter = And(Leaf("severity", "eq", "2")) })).Should().Equal(noisy);
        (await Rows(new() { Filter = And(Leaf("complaintCategoryId", "eq", _rig.Category2.ToString())) })).Should().Equal(other);
        (await Rows(new() { Filter = And(Leaf("createdDate", "lt", "\"2026-01-01\"")) })).Should().BeEmpty();
    }

    [Fact]
    public async Task NhomHoac_KhongNoiDuocKhachSanChipTrangThaiVaOLocCot()
    {
        var mine = _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, description: "A", severity: 2);
        _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, status: 1, description: "A đã xong", severity: 2);
        _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, description: "A nhẹ", severity: 0);
        var foreign = _rig.SeedComplaint(2, _rig.OtherReservation, _rig.OtherHotelCategory, description: "A", severity: 2);
        var any = Or(Leaf("severity", "in", "[0,1,2]"), Leaf("assignedUserId", "empty", "null"));

        var command = new ComplaintSearchPagedCommand { Status = [EComplaintStatus.Open, EComplaintStatus.InProgress], Severity = EComplaintSeverity.High, Filter = any };
        (await Rows(command)).Should().Equal([mine], "cây HOẶC khớp mọi dòng nhưng chip, ô lọc cột và khách sạn vẫn giữ");
        command.Severity.Should().Be(EComplaintSeverity.High, "ô lọc cột được trả lại sau khi dựng cây điều kiện");

        var all = await Rows(new() { Filter = any });
        all.Should().HaveCount(3).And.NotContain(foreign);

        var other = await _rig.Request(departmentId: RoomServiceRig.Dept2).Service.SearchPagedAsync(new ComplaintSearchPagedCommand { Filter = any, PageIndex = 1, PageSize = 20 }, canViewDetail: true);
        other.Data.Select(x => x.Id).Should().Equal(foreign);

        var chips = await _rig.Request().Service.Count(new ComplaintSearchPagedCommand { Filter = And(Leaf("severity", "eq", "2")) });
        chips.Data.Single(x => x.Status == null).Count.Should().Be(2, "chip đếm theo cùng điều kiện nâng cao, chỉ khách sạn đang mở");
    }

    [Fact]
    public async Task TuKhoa_VaBoLocNangCao_LaPhepVa()
    {
        var hit = _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, description: "Điều hoà", severity: 2);
        _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, description: "Điều hoà", severity: 0);
        _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, description: "Khác", severity: 2);

        (await Rows(new() { Keyword = "hoà", Filter = And(Leaf("severity", "eq", "2")) })).Should().Equal(hit);
    }

    [Fact]
    public async Task LocCoDenBu_CungBoLocNangCao()
    {
        var active = _rig.Folio.SeedTransaction(_rig.Reservation, _rig.ReservationRoom, _rig.CompensationService, -5_000m, bindingCode: "COMPENSATION");
        var id = _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, transactionId: active, severity: 2);

        (await Rows(new() { Compensation = EComplaintCompensationFilter.Active, Filter = And(Leaf("severity", "eq", "2")) })).Should().Equal(id);
        (await Rows(new() { Compensation = EComplaintCompensationFilter.Active, Filter = And(Leaf("severity", "eq", "0")) })).Should().BeEmpty();
    }

    [Fact]
    public async Task BoLocSai_KhongTraDong_LoiGhiVaoLenh_KeCaKhiThamSoKhacBiTuChoi()
    {
        _rig.SeedComplaint(1, _rig.Reservation, _rig.Category);

        var command = new ComplaintSearchPagedCommand { Filter = And(Leaf("createdUser", "eq", "1")), PageIndex = 1, PageSize = 20 };
        var page = await _rig.Request().Service.SearchPagedAsync(command, canViewDetail: true);
        page.Data.Should().BeEmpty("trường không khai ⇒ điều kiện luôn sai, không bỏ qua im lặng");
        command.SearchState().Error.Should().NotBeNull();

        var badRange = new ComplaintSearchPagedCommand { CreatedDateFrom = new DateOnly(2026, 3, 2), CreatedDateTo = new DateOnly(2026, 3, 1), Filter = And(Leaf("severity", "eq", "1")) };
        (await _rig.Request().Service.SearchPagedAsync(badRange, canViewDetail: true)).Message.Should().Be(ComplaintRules.MsgDateRange);
        badRange.SearchState().Applied.Should().BeTrue("bộ lọc được xử lý trước nhánh trả lỗi ⇒ tầng web giữ câu lỗi của dịch vụ");
    }

    /// <summary>R-13-04-22: nội dung, cách xử lý, ngày xử lý xong KHÔNG lọc nâng cao được (dò nội dung nội bộ) — xử như trường lạ: không dòng nào + tầng web trả HTTP 400.</summary>
    [Theory]
    [InlineData("description", "contains", "\"ồn\"")]
    [InlineData("resolvedNote", "contains", "\"xử lý\"")]
    [InlineData("resolvedDate", "eq", "\"2026-01-01\"")]
    public async Task TruongDaBo_BiTuChoiNhuTruongLa_Http400(string field, string operation, string value)
    {
        _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, status: 1, description: "Phòng bên ồn");
        var command = new ComplaintSearchPagedCommand { Filter = And(Leaf(field, operation, value)), PageIndex = 1, PageSize = 20 };
        var action = new ActionContext(new DefaultHttpContext { Request = { Method = "GET" } }, new RouteData(), new ControllerActionDescriptor { ActionName = "SearchPaged" });
        var executing = new ActionExecutingContext(action, [], new Dictionary<string, object?> { ["model"] = command }, new object());
        var executed = new ActionExecutedContext(action, [], new object());

        await new SearchFilterActionFilter().OnActionExecutionAsync(executing, async () =>
        {
            var page = await _rig.Request().Service.SearchPagedAsync(command, canViewDetail: true);
            page.Data.Should().BeEmpty();
            executed.Result = new OkObjectResult(page);
            return executed;
        });

        command.SearchState().Error.Should().NotBeNull();
        executed.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    /// <summary>R-13-04-17 (mặc định bảo mật, chờ dev chốt): không giữ quyền <c>Detail</c> ⇒ danh sách không mang nội dung; từ khoá vẫn tìm ra dòng.</summary>
    [Fact]
    public async Task DongDanhSach_KhongCoQuyenDetail_NoiDungRong_TuKhoaVanTim()
    {
        var id = _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, description: "Phòng ồn");

        var page = await _rig.Request().Service.SearchPagedAsync(new ComplaintSearchPagedCommand { Keyword = "ồn", PageIndex = 1, PageSize = 20 }, canViewDetail: false);

        page.Data.Should().ContainSingle();
        page.Data[0].Id.Should().Be(id);
        page.Data[0].Description.Should().BeEmpty();
    }

    [Fact]
    public async Task DongDanhSach_CoMoTa_HoSoDaCheGiuNguyenChuoiAn()
    {
        var plain = _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, description: "Phòng ồn");
        var hidden = _rig.SeedComplaint(1, _rig.Reservation, _rig.Category, description: ComplaintRules.Anonymized);

        var page = await _rig.Request().Service.SearchPagedAsync(new ComplaintSearchPagedCommand { PageIndex = 1, PageSize = 20 }, canViewDetail: true);

        page.Data.Single(x => x.Id == plain).Description.Should().Be("Phòng ồn");
        page.Data.Single(x => x.Id == hidden).Description.Should().Be("ĐÃ ẨN DANH");
    }

    private async Task<List<int>> Rows(ComplaintSearchPagedCommand command)
    {
        command.PageIndex = 1;
        command.PageSize = 50;
        var request = _rig.Request();
        var page = await request.Service.SearchPagedAsync(command, canViewDetail: true);
        page.Status.Should().BeTrue(page.Message + " " + request.Errors);
        command.SearchState().Error.Should().BeNull();
        return page.Data.Select(x => x.Id).ToList();
    }

    private static string Leaf(string field, string operation, string value) => $"{{\"field\":\"{field}\",\"operator\":\"{operation}\",\"value\":{value}}}";

    private static string And(params string[] items) => $"{{\"op\":\"and\",\"items\":[{string.Join(',', items)}]}}";

    private static string Or(params string[] items) => $"{{\"op\":\"or\",\"items\":[{string.Join(',', items)}]}}";
}
