using System.Data;
using System.Linq.Expressions;
using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using MapsterMapper;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Modules.AuditLog.Application;
using PTCore.Modules.Identity.Application;
using PTCore.Persistence.Base;
using App.Modules.PMS.Application.DTO;
using HotelEntity = App.Modules.PMS.Domain.Hotel;
using LevelEntity = App.Modules.PMS.Domain.TaxAndServiceCharge;

namespace App.Tests.PMS.Modules.TaxAndServiceCharge;

/// <summary>Máy chủ kiểm TRƯỚC khi ghi (R-02-13-6, R-02-13-11): trùng cặp ⇒ từ chối mà KHÔNG chạm <c>AddAsync</c> (Thêm) / <c>Update</c> (Sửa) — chỉ mục duy nhất của CSDL là lưới an toàn phía sau, không phải đường kiểm chính (các ca này tách hai lớp bằng repository giả).</summary>
public sealed class TaxAndServiceChargePreCheckTests
{
    private static TaxAndServiceChargeService NewService(Mock<ITaxAndServiceChargeRepository> repository)
        => new(
            NullLogger<TaxAndServiceChargeService>.Instance, repository.Object, new Mock<IHotelRepository>().Object, new Mock<IHotelContext>().Object, new Mock<ILogService>().Object,
            new Mock<IResponseService>().Object, new Mock<ICurrentUserService>().Object, new Mock<IMapper>().Object, new Mock<ITransactionExecutor>().Object,
            new Mock<IBatchActionExecutor>().Object, new Mock<IUserMappingService>().Object);

    [Fact]
    public async Task Them_TrungCap_TuChoiTruocKhiGhi_KhongGoiAddAsync()
    {
        var repository = new Mock<ITaxAndServiceChargeRepository>();
        repository.Setup(r => r.AnyAsync(It.IsAny<Expression<Func<LevelEntity, bool>>>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await NewService(repository).Create(new() { Type = ETaxServiceChargeType.ServiceCharge, Percentage = 7.5m });

        (result.Status, result.Message, result.Field).Should().Be((false, "Mức này đã tồn tại", "Percentage"));
        repository.Verify(r => r.AddAsync(It.IsAny<LevelEntity>(), It.IsAny<CancellationToken>()), Times.Never, "kiểm trùng đứng TRƯỚC bước ghi");
    }

    /// <summary>Dựng dịch vụ với repository giả cho đường Sửa: bản ghi hiện có (Thuế 8, Sử dụng) của khách sạn 1 (thuế mặc định 7 ⇒ KHÔNG phải mức mặc định), giao dịch giả CHẠY hàm được truyền, <c>AnyAsync</c> trả <paramref name="duplicateExists"/>.</summary>
    private static (TaxAndServiceChargeService Service, Mock<ITaxAndServiceChargeRepository> Repository) NewEditService(bool duplicateExists)
    {
        var repository = new Mock<ITaxAndServiceChargeRepository>();
        repository.Setup(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync(new LevelEntity { Id = 5, HotelId = 1, Type = ETaxServiceChargeType.Tax, Percentage = 8m, Status = true });
        repository.Setup(r => r.AnyAsync(It.IsAny<Expression<Func<LevelEntity, bool>>>(), It.IsAny<CancellationToken>())).ReturnsAsync(duplicateExists);

        var hotelContext = new Mock<IHotelContext>();
        hotelContext.Setup(h => h.GetHotelIdAsync(It.IsAny<CancellationToken>())).Returns(new ValueTask<int?>(1));
        var hotels = new Mock<IHotelRepository>();
        hotels.Setup(h => h.GetByIdAsync(It.IsAny<int>(), It.IsAny<bool>(), It.IsAny<CancellationToken>(), It.IsAny<bool>()))
            .ReturnsAsync(new HotelEntity { DefaultTaxRate = 7m, DefaultServiceCharge = 5m });   // Thuế 8 KHÔNG phải mức mặc định ⇒ qua bước khoá, tới bước kiểm trùng

        var transaction = new Mock<ITransactionExecutor>();
        transaction.Setup(t => t.ExecuteInTransactionAsync(It.IsAny<Func<Task<APIResponse<TaxAndServiceChargeDTO>?>>>(), It.IsAny<IsolationLevel>(), It.IsAny<CancellationToken>()))
            .Returns((Func<Task<APIResponse<TaxAndServiceChargeDTO>?>> action, IsolationLevel _, CancellationToken __) => action());

        var service = new TaxAndServiceChargeService(
            NullLogger<TaxAndServiceChargeService>.Instance, repository.Object, hotels.Object, hotelContext.Object, new Mock<ILogService>().Object,
            new Mock<IResponseService>().Object, new Mock<ICurrentUserService>().Object, new Mock<IMapper>().Object, transaction.Object,
            new Mock<IBatchActionExecutor>().Object, new Mock<IUserMappingService>().Object);
        return (service, repository);
    }

    [Fact]
    public async Task Sua_TrungCap_TuChoiTruocKhiGhi_KhongGoiUpdate()
    {
        var (service, repository) = NewEditService(duplicateExists: true);

        var result = await service.Edit(new() { Id = 5, Type = ETaxServiceChargeType.Tax, Percentage = 10m, Status = true, ExpectedUpdatedDate = default(DateTime) });   // đổi Mức 8 → 10 mà cặp (Thuế, 10) đã có ở mức KHÁC

        (result.Status, result.Message, result.Field).Should().Be((false, "Mức này đã tồn tại", "Percentage"));
        repository.Verify(r => r.Update(It.IsAny<LevelEntity>()), Times.Never, "kiểm trùng đứng TRƯỚC bước ghi");
        repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Sua_KhongTrung_DiTiepTaiBuocGhi_ChungMinhCaTrungKhongRongTuech()
    {
        // Ca này CHỈ Verify Update / SaveChanges: IMapper giả trả null nên bước dựng DTO sau khi ghi rơi vào catch chung (không khẳng định kết quả trả về) — mục đích duy nhất là chứng minh giàn giả đi TỚI bước ghi khi không trùng.
        var (service, repository) = NewEditService(duplicateExists: false);

        await service.Edit(new() { Id = 5, Type = ETaxServiceChargeType.Tax, Percentage = 10m, Status = true, ExpectedUpdatedDate = default(DateTime) });

        repository.Verify(r => r.Update(It.Is<LevelEntity>(x => x.Id == 5 && x.Percentage == 10m)), Times.Once, "không trùng ⇒ tới bước ghi (cùng giàn giả với ca trên ⇒ kết quả khác nhau là do kiểm trùng, không do giàn)");
        repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Them_MienSai_TuChoiTruocKhiHoiCsdl_KhongGoiAnyAsyncHayAddAsync()
    {
        var repository = new Mock<ITaxAndServiceChargeRepository>(MockBehavior.Strict);   // gọi BẤT KỲ hàm nào ⇒ ném — miền sai phải bị chặn trước mọi truy vấn

        var tax = await NewService(repository).Create(new() { Type = ETaxServiceChargeType.Tax, Percentage = 7m });
        var charge = await NewService(repository).Create(new() { Type = ETaxServiceChargeType.ServiceCharge, Percentage = 100.5m });

        tax.Message.Should().Be("Thuế suất chỉ nhận 0, 5, 8 hoặc 10");
        charge.Message.Should().Be("Mức phần trăm phải từ 0 đến 100, tối đa 2 chữ số thập phân");
    }
}
