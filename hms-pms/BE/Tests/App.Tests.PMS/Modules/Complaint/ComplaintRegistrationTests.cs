using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.DependencyInjection;

namespace App.Tests.PMS.Modules.Complaint;

/// <summary>
/// Nối dây module Khiếu nại (#41) + hai điểm nối HẸP của Folio (A-116 DEV CHỐT 2 / 3): dịch vụ, khoá hàng (CÙNG thể hiện repository — cùng DbContext / giao dịch), <c>Complaint</c> có phạm vi khách sạn (A-84),
/// VW-05 chỉ đọc, dịch vụ khiếu nại KHÔNG tiêm repository giao dịch (không đọc / ghi thẳng <c>Transaction</c>).
/// </summary>
public sealed class ComplaintRegistrationTests
{
    private static readonly IServiceCollection Services = new ServiceCollection().AddPmsModule();

    [Theory]
    [InlineData(typeof(IComplaintService))]
    [InlineData(typeof(IComplaintRepository))]
    [InlineData(typeof(IComplaintRowLock))]
    [InlineData(typeof(IFolioCompensationPoster))]
    [InlineData(typeof(IFolioTransactionView))]
    public void DichVuVaDiemNoi_DaDangKy(Type service)
        => Services.Should().Contain(x => x.ServiceType == service && !x.IsKeyedService);

    [Fact]
    public void KhoaHang_LaCungTheHienVoiComplaintRepository_QuaFactory()
    {
        var descriptor = Services.Single(x => x.ServiceType == typeof(IComplaintRowLock) && !x.IsKeyedService);
        descriptor.ImplementationFactory.Should().NotBeNull("khoá hàng PHẢI lấy từ IComplaintRepository đã đăng ký (cùng DbContext)");
        typeof(IComplaintRowLock).IsAssignableFrom(typeof(ComplaintRepository)).Should().BeTrue();
        descriptor.Lifetime.Should().Be(ServiceLifetime.Scoped);
    }

    [Fact]
    public void Complaint_CoPhamViKhachSan_RepositoryKeThuaHotelScoped()
    {
        typeof(IHotelScoped).IsAssignableFrom(typeof(App.Modules.PMS.Domain.Complaint)).Should().BeTrue("A-84: entity có HotelId cài IHotelScoped");
        typeof(ComplaintRepository).BaseType!.GetGenericTypeDefinition().Should().Be(typeof(HotelScopedRepository<,>));
    }

    [Fact]
    public void DichVuKhieuNai_KhongTiemRepositoryGiaoDich_VW05ChiDoc()
    {
        typeof(ComplaintService).GetConstructors().Single().GetParameters().Select(p => p.ParameterType).Should()
            .NotContain([typeof(ITransactionRepository), typeof(IFolioRowLock)], "DEV CHỐT 2 / 3: đọc qua VW-05, ghi qua IFolioCompensationPoster");
        typeof(IFolioCompensationPoster).IsAssignableFrom(typeof(FolioService)).Should().BeTrue();
        Services.Single(x => x.ServiceType == typeof(IFolioTransactionView)).ImplementationType.Should().Be(typeof(FolioTransactionView));
        typeof(FolioTransactionView).GetConstructors().Single().GetParameters().Select(p => p.ParameterType.Name).Should().NotContain(["ILogService", "ITransactionExecutor", "IFolioRowLock"], "VW-05 CHỈ ĐỌC");
    }
}
