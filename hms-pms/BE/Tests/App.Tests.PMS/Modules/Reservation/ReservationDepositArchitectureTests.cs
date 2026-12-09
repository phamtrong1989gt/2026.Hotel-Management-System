using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Gate kiến trúc của ĐẶT CỌC LÚC TẠO ĐƠN (F-06-02 R-06-02-36…39, dev chốt 2026-12-03): điểm nối <see cref="IFolioDepositPoster"/> đăng ký THẬT trong <c>AddPmsModule</c> (theo vai trò Operational — cùng DbContext / giao dịch với
/// <see cref="ReservationService"/>), do <see cref="FolioService"/> cài (luật K15 một nơi), và Reservation nhận nó qua hàm dựng — vẫn KHÔNG phụ thuộc bảng <c>Transaction</c>.
/// </summary>
public sealed class ReservationDepositArchitectureTests
{
    private static readonly IServiceCollection Services = new ServiceCollection().AddPmsModule();

    [Fact]
    public void DiemNoiDatCoc_DaDangKy_DoFolioServiceCaiDat_ReservationNhanQuaHamDung()
    {
        Services.Should().Contain(x => x.ServiceType == typeof(IFolioDepositPoster) && !x.IsKeyedService);
        typeof(IFolioDepositPoster).IsAssignableFrom(typeof(FolioService)).Should().BeTrue("cọc ghi bằng CÙNG hàm luật K15 của Folio — không chép luật sang Reservation");
        var parameters = typeof(ReservationService).GetConstructors().Single().GetParameters().Select(p => p.ParameterType).ToList();
        parameters.Should().Contain(typeof(IFolioDepositPoster));
        parameters.Should().NotContain(typeof(ITransactionRepository), "Reservation KHÔNG ghi thẳng bảng Transaction");
    }
}
