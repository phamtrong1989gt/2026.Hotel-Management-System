using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.OperationsReport;
using App.Tests.PMS.Modules.RevenueReport;

namespace App.Tests.PMS.Modules.ReportPdf;

/// <summary>Bản in đọc được: ô không có nghĩa thì để TRỐNG (không in 0); dòng «Điều kiện lọc» ghi TÊN, nhật ký thao tác vẫn ghi MÃ.</summary>
public sealed class ReportReadabilityTests : IDisposable
{
    private readonly OperationsReportRig _operations = new();
    private readonly RevenueReportRig _revenue = new();

    public void Dispose()
    {
        _operations.Dispose();
        _revenue.Dispose();
    }

    [Fact]
    public async Task TienCoc_HangTong_KhongInSoPhongSoBill_DongThuong_KhongInSoDon()
    {
        var result = await _operations.Request().Service.GetDeposits(new OperationsReportDepositQuery { PageSize = 20 });

        result.Data.Total!.RoomCount.Should().BeNull("R-15-05-25: hàng Tổng chỉ có số đơn và hai cột tiền");
        result.Data.Total.DepositBillCount.Should().BeNull();
        result.Data.Total.ReservationCount.Should().Be(1);
        result.Data.Rows.Should().OnlyContain(x => x.ReservationCount == null && x.RoomCount > 0 && x.DepositBillCount > 0);
    }

    [Fact]
    public async Task GuestLedger_DongThuong_KhongInSoBill_HangTong_KhongInTrang()
    {
        var result = await _operations.Request().Service.GetGuestLedger(new OperationsReportGuestLedgerQuery { PageSize = 20 });

        result.Data.Rows.Should().OnlyContain(x => x.BillCount == null && x.Page != null);
        result.Data.Total!.Page.Should().BeNull();
        result.Data.Total.BillCount.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Kho_DongLocInTenKho_NhatKyGhiMa()
    {
        var command = new OperationsReportOutputCommand
        {
            Report = EOperationsReportKind.Stock, FromDate = new DateTime(2026, 11, 1), ToDate = OperationsReportRig.Today, WarehouseIds = [_operations.Warehouse1],
        };
        var request = _operations.Request();

        var print = await request.Service.Print(command);

        print.Data.Header.FilterText.Should().Contain("Kho: Kho chính");
        ((string)request.Log.Invocations.Single().Arguments[2]!).Should().Contain($"Kho: {_operations.Warehouse1}").And.NotContain("Kho chính");
    }

    [Fact]
    public async Task CongSuat_DongLocInTenLoaiPhong_NhatKyGhiMa()
    {
        var command = new RevenueReportOutputCommand
        {
            Report = ERevenueReportKind.Occupancy, FromDate = RevenueReportRig.From, ToDate = RevenueReportRig.Today, RoomTypeIds = [_revenue.TypeB],
        };
        var request = _revenue.Request();

        var print = await request.Service.Print(command);

        print.Status.Should().BeTrue(print.Message);
        print.Data.Header.FilterText.Should().Contain("loại phòng Loai B");
        ((string)request.Log.Invocations.Single().Arguments[2]!).Should().Contain($"loại phòng {_revenue.TypeB}").And.NotContain("Loai B");
    }
}
