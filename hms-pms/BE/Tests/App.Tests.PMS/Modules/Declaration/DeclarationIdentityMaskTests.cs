using App.Modules.PMS.Application.Command;

namespace App.Tests.PMS.Modules.Declaration;

/// <summary>Bốn lưới khai báo và danh sách khách lưu trú chỉ trả số đã che; chi tiết và bản in giữ đủ; xem chi tiết có nhật ký (A-237).</summary>
public sealed class DeclarationIdentityMaskTests : IDisposable
{
    private const string Card = "012345678901";
    private const string Masked = "••••••••8901";

    private readonly DeclarationRig _rig = new();

    public void Dispose() => _rig.Dispose();

    private async Task<int> SeedAsync()
    {
        var (_, stay) = _rig.SeedStay(1, "101");
        var customer = _rig.SeedCustomer(1, "Nguyễn Văn An", card: Card);
        _rig.SeedGuest(1, stay, customer);
        (await _rig.Request().Service.RefreshAsync(new DeclarationRefreshCommand { ArrivalDateFrom = new DateTime(2026, 11, 19), ArrivalDateTo = new DateTime(2026, 11, 21) })).Status.Should().BeTrue();
        return _rig.DeclarationId(stay, customer);
    }

    [Fact]
    public async Task BonLuoi_Che_ChiTietDu_GhiNhatKyXemKhongCoSo()
    {
        var id = await SeedAsync();
        var service = _rig.Request().Service;

        (await service.SearchPagedAsync(new DeclarationSearchCommand())).Data!.Should().ContainSingle().Which.IdentificationCard.Should().Be(Masked);
        (await service.SearchExportableAsync(new DeclarationSearchCommand())).Data!.Should().ContainSingle().Which.IdentificationCard.Should().Be(Masked);
        _rig.Execute($"UPDATE \"StayDeclaration\" SET Status = 2 WHERE Id = {id}");   // lưới xử lý chỉ có hồ sơ đã xuất
        (await service.SearchProcessingAsync(new DeclarationSearchCommand())).Data!.Should().ContainSingle().Which.IdentificationCard.Should().Be(Masked);
        (await service.SearchOverdueAsync(new DeclarationOverdueSearchCommand())).Data!.Should().ContainSingle().Which.IdentificationCard.Should().Be(Masked);
        _rig.LogLines().Should().NotContain(x => x.StartsWith("ViewDeclaration"));

        var detail = await service.GetByIdAsync(id);

        detail.Data!.IdentificationCard.Should().Be(Card);
        _rig.LogLines().Where(x => x.StartsWith("ViewDeclaration")).Should().Equal($"ViewDeclaration: xem hồ sơ khai báo #{id}");
    }

    [Fact]
    public async Task DanhSachKhachLuuTru_XemThiChe_BanInGiuDu()
    {
        await SeedAsync();
        var command = new DeclarationGuestListCommand { FromDate = new DateTime(2026, 11, 20) };

        var view = await _rig.Request().Service.SearchGuestListAsync(command);
        var print = await _rig.Request().Service.PrintGuestListAsync(command);

        view.Data!.Should().ContainSingle().Which.IdentificationText.Should().Be("Căn cước công dân: " + Masked);
        print.Data!.Rows.Should().ContainSingle().Which.IdentificationText.Should().Be("Căn cước công dân: " + Card);
    }
}
