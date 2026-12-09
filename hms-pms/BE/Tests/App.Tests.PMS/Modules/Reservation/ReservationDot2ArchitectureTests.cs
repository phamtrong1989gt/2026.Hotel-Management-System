using System.Reflection;
using App.Modules.PMS;
using App.Modules.PMS.Application;
using App.Modules.PMS.Controllers;
using App.Modules.PMS.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>
/// Gate kiến trúc ĐỢT 2 (A-113): (1) điểm nối phí huỷ <see cref="IFolioCancelFeePoster"/> đăng ký THẬT trong <c>AddPmsModule</c> và do <see cref="FolioService"/> cài; (2) Reservation KHÔNG phụ thuộc bảng <c>Transaction</c>
/// (A-113 mục 2 — chỉ qua <see cref="IFolioBalanceView"/> / <see cref="IFolioCheckoutGate"/> / <see cref="IFolioCancelFeePoster"/>); (3) ba mã nhạy cảm gắn tham số kiểm ở máy chủ (controller lấy <c>IAuthorizedUserResolver</c> và gọi Holds).
/// Đột biến đã chạy 2026-12-01 (bản sao ngoài cây git — lessons #3): xoá dòng đăng ký IFolioCancelFeePoster ở PmsModule ⇒ <c>DiemNoiPhiHuy_DaDangKy</c> đỏ.
/// </summary>
public sealed class ReservationDot2ArchitectureTests
{
    private static readonly IServiceCollection Services = new ServiceCollection().AddPmsModule();

    [Fact]
    public void DiemNoiPhiHuy_DaDangKy_VaDoFolioServiceCaiDat()
    {
        Services.Should().Contain(x => x.ServiceType == typeof(IFolioCancelFeePoster) && !x.IsKeyedService);
        typeof(IFolioCancelFeePoster).IsAssignableFrom(typeof(FolioService)).Should().BeTrue("phí huỷ ghi trong TX-05 của CHÍNH Folio");
        Services.Should().Contain(x => x.ServiceType == typeof(IReservationService) && !x.IsKeyedService);
    }

    [Fact]
    public void Reservation_KhongPhuThuocBangTransaction_ChiQuaHopDongFolio()
    {
        var parameters = typeof(ReservationService).GetConstructors().Single().GetParameters().Select(p => p.ParameterType).ToList();
        parameters.Should().Contain([typeof(IFolioBalanceView), typeof(IFolioCheckoutGate), typeof(IFolioCancelFeePoster), typeof(IRoomMoveHistoryRepository)]);
        parameters.Should().NotContain(typeof(ITransactionRepository), "Reservation KHÔNG đọc / ghi thẳng bảng Transaction (A-113 mục 2, 4)");
        parameters.Should().NotContain(typeof(IFolioService), "chỉ dùng interface HẸP của Folio, không cả dịch vụ Folio");
    }

    [Theory]
    [InlineData(nameof(ReservationController.EditRoom))]
    [InlineData(nameof(ReservationController.CheckOut))]
    [InlineData(nameof(ReservationController.Cancel))]
    [InlineData(nameof(ReservationController.CreateReservation))]   // giá tay: SetManualPrice (review Tạo đơn #1, sso-122)
    [InlineData(nameof(ReservationController.AddRoom))]
    public void ActionCoMaNhayCamGanThamSo_NhanBoDocQuyenTuDichVu(string action)
    {
        var method = typeof(ReservationController).GetMethod(action, BindingFlags.Public | BindingFlags.Instance)!;
        method.GetParameters().Should().Contain(p => p.ParameterType.Name == "IAuthorizedUserResolver" && p.GetCustomAttribute<FromServicesAttribute>() != null,
            "mã ShortenStay / EditActualCheckOut / CancelHoldAny kiểm ở MÁY CHỦ bằng PermissionFilter.Holds (decisions #33)");
    }
}
