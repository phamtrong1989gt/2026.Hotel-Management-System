using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// Ca của vòng sửa sau review: nhánh ĐẾM LẠI trong giao dịch xoá (R-03-03-38), từ chối Sửa / Xoá hồ sơ đã ẩn danh hoá hoặc đã gộp (R-03-03-35/39), so trùng điện thoại có tab / dấu cách không ngắt (R-03-03-12),
/// số dòng của nhật ký xuất khi khung xuất đọc lại từ trang đầu.
/// </summary>
public sealed class CustomerReviewFixTests : IDisposable
{
    private readonly CustomerServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task Xoa_ThamChieuMoiXuatHienTrongGiaoDich_ErrState_HuyToanBo()
    {
        var id = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Bi Chen"));
        _rig.AddReferenceWhenCustomerDeleted();
        var logCount = _rig.ActivityLog().Count;

        var request = _rig.Request(CustomerServiceRig.Dept1);
        var result = await request.Service.Delete(id);

        (result.Status, result.Message).Should().Be((false, CustomerRules.StateChangedMessage), request.Errors);
        _rig.Rows("SELECT COUNT(*) FROM \"Customer\"").Should().Equal(["1"], "giao dịch xoá bị huỷ");
        _rig.Rows("SELECT COUNT(*) FROM \"CustomerChannelConsent\"").Should().Equal(["2"], "dòng đồng ý được trả lại");
        _rig.Rows("SELECT COUNT(*) FROM \"ReservationRoomCustomer\"").Should().Equal(["0"], "tham chiếu mô phỏng nằm trong cùng giao dịch");
        _rig.ActivityLog().Should().HaveCount(logCount, "không ghi «đã xoá» cho lần xoá bị huỷ");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HoSoAnDanhHoacDaGop_TuChoiSuaVaXoa_KhongDoiGi(bool merged)
    {
        var keeper = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Ho So Giu"));
        var id = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Ho So Khoa"));
        if (merged) _rig.MarkMerged(id, keeper);
        else _rig.MarkAnonymized(id);
        List<string> Snapshot() => _rig.Rows("SELECT Id, FullName, Sex, UpdatedDate, IdDocRevision FROM \"Customer\" ORDER BY Id")
            .Concat(_rig.Rows("SELECT CustomerId, Channel FROM \"CustomerChannelConsent\" ORDER BY CustomerId, Channel")).Concat(_rig.ActivityLog()).ToList();
        var before = Snapshot();

        var edit = await _rig.Request(CustomerServiceRig.Dept1).Service.Edit(new EditCustomerCommand { Id = id, FullName = "Doi Ten", Sex = ESex.Female, NationalityId = CustomerServiceRig.Vietnam });
        var delete = await _rig.Request(CustomerServiceRig.Dept1).Service.Delete(id);

        (edit.Status, edit.Message).Should().Be((false, CustomerRules.ReadOnlyMessage));
        (delete.Status, delete.Message).Should().Be((false, CustomerRules.ReadOnlyMessage));
        Snapshot().Should().Equal(before);
    }

    [Theory]
    [InlineData("0901\t000 111")]
    [InlineData("0901\u00A0000\u00A0111")]
    [InlineData("+84\u00A0901\r\n000111")]
    public async Task DienThoaiCoTabHoacDauCachKhongNgat_VanTinhLaTrung_VaTimThay(string stored)
    {
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Goc", phone: stored));

        var warned = await _rig.Request(CustomerServiceRig.Dept1).Service.CreateCustomer(CustomerServiceRig.NewCustomer("Trung", phone: "0901000111"));
        (warned.Status, warned.Field).Should().Be((false, "ConfirmWarnings"), warned.Message);
        var found = await _rig.Request(CustomerServiceRig.Dept1).Service.SearchPagedAsync(new CustomerSearchPagedCommand { PageIndex = 1, PhoneKeyword = "0901000111" });
        found.Data!.Select(x => x.FullName).Should().Equal("Goc");
    }

    [Fact]
    public async Task Xuat_DocLaiTuTrangDau_NhatKyKhongCongDonSoDong()
    {
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("A"));
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("B"));
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("C"));
        var request = _rig.Request(CustomerServiceRig.Dept1);
        var body = new ExportRequest<CustomerSearchPagedCommand> { Search = new CustomerSearchPagedCommand() };
        await request.Export.PrepareAsync(body);

        // Khung xuất của lõi: đọc trang 1, 2; thấy dữ liệu đổi thì đọc LẠI từ trang 1.
        foreach (var page in new[] { 1, 2, 1, 2 })
            (await request.Export.SearchPagedAsync(new CustomerSearchPagedCommand { PageIndex = page, PageSize = 2 })).Status.Should().BeTrue(request.Errors);
        await request.Export.LogAsync(body);

        _rig.ActivityLog().Single(x => x.Contains("ExportCustomer:")).Should().EndWith("số dòng: 3");
    }
}
