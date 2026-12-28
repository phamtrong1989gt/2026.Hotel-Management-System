using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>Cách ly khách sạn (R-03-03-3/4/5, A-83, A-84): mọi đường ghi / xuất / hợp đồng tới khách sạn khác bị từ chối và không ghi gì; đọc chéo CHỈ ĐỌC.</summary>
public sealed class CustomerIsolationTests : IDisposable
{
    private readonly CustomerServiceRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task BanGhiKhachSanKhac_DocTheoIdVaGhi_403_KhongDoiGi()
    {
        var foreign = await _rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Khach Hai", "AB123456", "0901000222"));
        var before = Snapshot();

        var actions = new Dictionary<string, Func<CustomerRequest, Task<bool>>>
        {
            ["GetById"] = async r => (await r.Service.GetById(foreign, null)).Status,
            ["Edit"] = async r => (await r.Service.Edit(new EditCustomerCommand { Id = foreign, FullName = "Doi", Sex = ESex.Female, NationalityId = 1 })).Status,
            ["Delete"] = async r => (await r.Service.Delete(foreign)).Status,
            ["CountReferences"] = async r => (await r.Service.CountReferences(foreign)).Status,
            ["GetConsents"] = async r => (await r.Service.GetConsents(foreign)).Status,
            ["SaveConsents"] = async r => (await r.Service.SaveConsents(new SaveCustomerConsentsCommand { CustomerId = foreign, Channels = [new() { Channel = ENotificationChannel.Email, IsAllowed = true }] })).Status,
            ["CreatePartner"] = async r => (await r.Service.CreatePartner(new CreatePartnerFromCustomerCommand { CustomerId = foreign, PartnerGroupId = 10, Code = "KH9", Name = "X" })).Status,
            ["FindDuplicates"] = async r => (await r.Service.FindDuplicates(new FindCustomerDuplicatesCommand { Id = foreign })).Status,
            ["GrantConsent"] = async r => (await r.Commands.GrantConsentAsync(new GrantCustomerConsentCommand { HotelId = 1, CustomerId = foreign, Channel = ENotificationChannel.Email, IsAllowed = true, ConsentSource = EConsentSource.CheckIn, RequestId = "r-x" })).Status,
        };
        foreach (var (name, act) in actions)
        {
            var request = _rig.Request(CustomerServiceRig.Dept1);
            (await act(request)).Should().BeFalse(name);
            request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>($"{name}: bộ lọc action đổi vi phạm thành 403");
        }

        Snapshot().Should().Equal(before);
        _rig.Rows("SELECT COUNT(*) FROM \"Partner\"").Should().Equal("0");
    }

    [Fact]
    public async Task LenhMangKhachSanKhac_403_KhongGhi_KeCaXuatVaHopDong()
    {
        var own = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Mot"));
        var before = Snapshot();
        var create = CustomerServiceRig.NewCustomer("Gui Nham");
        create.HotelId = 2;

        var actions = new Dictionary<string, Func<CustomerRequest, Task<bool>>>
        {
            ["CreateCustomer"] = async r => (await r.Service.CreateCustomer(create)).Status,
            ["Edit"] = async r => (await r.Service.Edit(new EditCustomerCommand { Id = own, HotelId = 2, FullName = "Doi", Sex = ESex.Male, NationalityId = 1 })).Status,
            ["SaveConsents"] = async r => (await r.Service.SaveConsents(new SaveCustomerConsentsCommand { CustomerId = own, HotelId = 2, Channels = [new() { Channel = ENotificationChannel.Sms, IsAllowed = true }] })).Status,
            ["CreatePartner"] = async r => (await r.Service.CreatePartner(new CreatePartnerFromCustomerCommand { CustomerId = own, HotelId = 2, PartnerGroupId = 10, Code = "KH9", Name = "X" })).Status,
            ["CMD-04"] = async r => (await r.Commands.FindOrCreateAsync(new FindOrCreateCustomerCommand { HotelId = 2, RequestId = "c-1", Mode = ECustomerCommandMode.Apply, FullName = "A", Sex = ESex.Male, NationalityId = 1 })).Status,
            ["CMD-09"] = async r => (await r.Commands.GrantConsentAsync(new GrantCustomerConsentCommand { HotelId = 2, CustomerId = own, Channel = ENotificationChannel.Email, IsAllowed = true, ConsentSource = EConsentSource.CheckIn, RequestId = "c-2" })).Status,
            ["VW-09"] = async r => (await r.Directory.SearchAsync(new CustomerDirectoryQuery { HotelId = 2, Reader = ECustomerReader.Mod06, Columns = ["FullName"] }, "a")).Status,
            ["VW-18"] = async r => (await r.Directory.GetIdentityNumbersAsync(2, ECustomerReader.Mod07, [own])).Status,
        };
        foreach (var (name, act) in actions)
        {
            var request = _rig.Request(CustomerServiceRig.Dept1);
            (await act(request)).Should().BeFalse(name);
            request.Hotel.Violation.Should().BeOfType<HotelAccessDeniedException>(name);
        }

        var export = _rig.Request(CustomerServiceRig.Dept1);
        var act2 = () => export.Export.PrepareAsync(new ExportRequest<CustomerSearchPagedCommand> { Search = new CustomerSearchPagedCommand { HotelId = 2 } });
        await act2.Should().ThrowAsync<HotelAccessDeniedException>("đang xem khách sạn khác thì không xuất (R-03-03-62)");
        (await export.Export.SearchPagedAsync(new CustomerSearchPagedCommand { HotelId = 2 })).Status.Should().BeFalse();

        Snapshot().Should().Equal(before);
        _rig.Rows("SELECT COUNT(*) FROM \"CommandRequest\"").Should().Equal("0");
    }

    [Fact]
    public async Task DocCheo_ChiDoc_ThayDungKhachSanDuocChon_VaVungChuaGanKhachSanBiChan()
    {
        await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Mot"));
        var command = CustomerServiceRig.NewCustomer("Khach Hai", "AB123456");
        command.AllowNotification = true;
        var foreign = await _rig.CreateAsync(CustomerServiceRig.Dept2, command);

        var own = await _rig.Request(CustomerServiceRig.Dept1).Service.SearchPagedAsync(new CustomerSearchPagedCommand { PageIndex = 1 });
        own.Data!.Select(x => x.FullName).Should().Equal("Khach Mot");
        own.Data![0].IsReadOnly.Should().BeFalse();

        var cross = await _rig.Request(CustomerServiceRig.Dept1).Service.SearchPagedAsync(new CustomerSearchPagedCommand { PageIndex = 1, HotelId = 2, ConsentEmail = true });
        cross.Status.Should().BeTrue(cross.Message);
        cross.Data!.Should().ContainSingle();
        cross.Data![0].Should().Match<App.Modules.PMS.Application.DTO.CustomerDTO>(x => x.Id == foreign && x.IsReadOnly && x.ConsentEmail && x.ConsentSms && x.HotelName == "Khach san 2" && x.IdentificationCard == "••••••••3456");
        var read = await _rig.Request(CustomerServiceRig.Dept1).Service.GetById(foreign, 2);
        read.Data!.IsReadOnly.Should().BeTrue();

        var unmapped = _rig.Request(99);
        (await unmapped.Service.SearchPagedAsync(new CustomerSearchPagedCommand { PageIndex = 1 })).Status.Should().BeFalse("đơn vị chưa gán khách sạn ⇒ fail-closed");
        unmapped.Hotel.Violation.Should().BeOfType<HotelContextRequiredException>();
    }

    /// <summary>A-243: người dùng KHÔNG có vai trò ở khách sạn 2 ⇒ không đọc được hồ sơ khách, số đếm, hạng khách của nó và không thấy nó ở danh sách chọn.</summary>
    [Fact]
    public async Task DocCheo_KhongCoVaiTroOKhachSanKia_BiTuChoi_MoiDuongDoc()
    {
        var foreign = await _rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Khach Hai", "AB123456"));
        _rig.RoleDepartments.Remove(CustomerServiceRig.Dept2);
        var service = _rig.Request(CustomerServiceRig.Dept1).Service;

        var page = await service.SearchPagedAsync(new CustomerSearchPagedCommand { PageIndex = 1, HotelId = 2 });
        (page.Status, page.Field, page.Data?.Count ?? 0).Should().Be((false, nameof(CustomerSearchPagedCommand.HotelId), 0));
        (await service.Count(new CustomerCountCommand { HotelId = 2 })).Status.Should().BeFalse();
        var read = await service.GetById(foreign, 2);
        read.Status.Should().BeFalse();
        read.Data.Should().BeNull();
        (await service.SearchGuestClasses(2)).Status.Should().BeFalse();
        (await service.SearchHotels(null)).Data!.Select(x => x.Id).Should().Equal(1);
    }

    private List<string> Snapshot()
        => _rig.Rows("SELECT Id, HotelId, FullName, Sex, IdentificationCard, Phone, UpdatedDate FROM \"Customer\" ORDER BY Id")
            .Concat(_rig.Rows("SELECT HotelId, CustomerId, Channel, IsAllowed, ConsentSource FROM \"CustomerChannelConsent\" ORDER BY CustomerId, Channel"))
            .ToList();
}
