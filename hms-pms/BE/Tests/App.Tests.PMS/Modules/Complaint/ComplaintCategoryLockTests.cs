using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.EntityFrameworkCore;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>
/// A-145 (review toàn bộ danh mục, lô 2 — major thuộc #41): Thêm / Sửa khiếu nại đọc lại loại khiếu nại (còn, cùng khách sạn, đang Sử dụng) DƯỚI khoá chia sẻ giữ tới commit
/// (<c>IComplaintRowLock.LockCategoryAsync</c>, HOLDLOCK trên SQL Server). Khoá thật chỉ chạy SQL Server ⇒ giàn dùng khoá giả: <c>BeforeCategoryLock</c> giả lập phiên khác xoá / ngừng loại
/// SAU lần kiểm đầu; nhật ký khoá chứng minh lần đọc quyết định là lần đọc dưới khoá, nằm TRONG giao dịch ghi. Bế tắc 1205 ⇒ ERR-BUSY, không lưu RequestId (decisions #25).
/// </summary>
public sealed class ComplaintCategoryLockTests : IDisposable
{
    private readonly ComplaintRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Ghi_LoaiBiXoaSauLanKiemDau_DocLaiDuoiKhoaTrongGiaoDich_TuChoi_KhongGhi()
    {
        var request = _rig.Request();
        request.Lock.BeforeCategoryLock = () => request.Folio.Db.Database.ExecuteSqlRawAsync("DELETE FROM \"ComplaintCategory\" WHERE Id = {0}", _rig.Category);

        var response = await request.Service.Create(_rig.Create("cl1", confirm: true));

        response.Status.Should().BeFalse();
        response.Data.ResultCode.Should().Be("CATEGORY_INACTIVE", "R-13-01-7: loại vừa bị xoá giữa lần kiểm và lần ghi ⇒ chặn — " + request.Errors);
        response.Field.Should().Be(nameof(CreateComplaintCommand.ComplaintCategoryId));
        request.Journal.Should().Contain($"category:{_rig.Category}:tx=True", "đọc lại loại dưới khoá TRONG giao dịch ghi (A-145)");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Complaint\"").Should().Be(0, "không có khiếu nại trỏ tới loại đã xoá");
        _rig.Base.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId = 'cl1'").Should().Be(0, "từ chối theo ô không lưu RequestId");
    }

    [Fact]
    public async Task Ghi_LoaiBiNgungSauLanKiemDau_TuChoi_LoaiConDungThiGhi()
    {
        var request = _rig.Request();
        request.Lock.BeforeCategoryLock = () => request.Folio.Db.Database.ExecuteSqlRawAsync("UPDATE \"ComplaintCategory\" SET Status = 0 WHERE Id = {0}", _rig.Category);

        var stopped = await request.Service.Create(_rig.Create("cl2", confirm: true));
        stopped.Data.ResultCode.Should().Be("CATEGORY_INACTIVE");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Complaint\"").Should().Be(0);

        var ok = _rig.Request();
        var created = await ok.Service.Create(_rig.Create("cl3", category: _rig.Category2, confirm: true));
        created.Status.Should().BeTrue(created.Message + " " + ok.Errors);
        ok.Journal.Should().Equal($"category:{_rig.Category2}:tx=True");
        _rig.Base.Rows("SELECT ComplaintCategoryId FROM \"Complaint\"").Should().Equal($"{_rig.Category2}");
    }

    [Fact]
    public async Task Ghi_LoaiKhachSanKhac_KhoaKhongThayHang_TuChoi()
    {
        var request = _rig.Request();
        var response = await request.Service.Create(_rig.Create("cl4", category: _rig.OtherHotelCategory, confirm: true));

        response.Data.ResultCode.Should().Be("CATEGORY_INACTIVE", "bộ lọc khách sạn che loại của khách sạn khác (A-97)");
        request.Journal.Should().Contain($"category:{_rig.OtherHotelCategory}:tx=True");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Complaint\"").Should().Be(0);
    }

    [Fact]
    public async Task Sua_DoiSangLoaiBiNgungSauLanKiem_TuChoi_GiuNguyen_KhoaLoaiSauKhoaKhieuNai()
    {
        var (id, stamp) = await _rig.CreateAsync("cl5");
        var request = _rig.Request();
        request.Lock.BeforeCategoryLock = () => request.Folio.Db.Database.ExecuteSqlRawAsync("UPDATE \"ComplaintCategory\" SET Status = 0 WHERE Id = {0}", _rig.Category2);

        var response = await request.Service.Edit(Edit(id, stamp, "cl6", _rig.Category2));

        response.Data.ResultCode.Should().Be("CATEGORY_INACTIVE");
        request.Journal.Should().Equal($"complaint:{id}:tx=True", $"category:{_rig.Category2}:tx=True");
        _rig.Base.Rows($"SELECT ComplaintCategoryId FROM \"Complaint\" WHERE Id = {id}").Should().Equal($"{_rig.Category}");
    }

    [Fact]
    public async Task Sua_GiuLoaiCu_KhongKhoaLoai()
    {
        var (id, stamp) = await _rig.CreateAsync("cl7");
        _rig.Base.Execute($"UPDATE \"ComplaintCategory\" SET Status = 0 WHERE Id = {_rig.Category}");
        var request = _rig.Request();

        var response = await request.Service.Edit(Edit(id, stamp, "cl8", _rig.Category, description: "Mô tả mới"));

        response.Status.Should().BeTrue("R-13-01-7 chỉ kiểm loại khi ĐỔI loại — " + response.Message);
        request.Journal.Should().Equal($"complaint:{id}:tx=True");
    }

    [Fact]
    public async Task Ghi_BeTac1205KhiKhoaLoai_ErrBusy_KhongLuuRequestId_BamLaiChayDuoc()
    {
        var request = _rig.Request();
        request.Lock.BeforeCategoryLock = () => throw new FakeDeadlockException();

        var busy = await request.Service.Create(_rig.Create("cl9", confirm: true));

        busy.Status.Should().BeFalse();
        busy.Data.ResultCode.Should().Be("ERR-BUSY", "decisions #25: 1205 ⇒ ERR-BUSY");
        _rig.Base.Count("SELECT COUNT(*) FROM \"Complaint\"").Should().Be(0);
        _rig.Base.Count("SELECT COUNT(*) FROM \"CommandRequest\" WHERE RequestId = 'cl9'").Should().Be(0);

        var retry = await _rig.Request().Service.Create(_rig.Create("cl9", confirm: true));
        retry.Status.Should().BeTrue("không lưu nên bấm lại cùng mã vẫn chạy — " + retry.Message);
    }

    private EditComplaintCommand Edit(int id, DateTime stamp, string requestId, int category, string description = "Phòng ồn") => new()
    {
        Id = id, ExpectedStatus = EComplaintStatus.Open, ExpectedUpdatedDate = stamp, ReservationId = _rig.Reservation, ComplaintCategoryId = category,
        Severity = EComplaintSeverity.Medium, Description = description, RequestId = requestId,
    };
}
