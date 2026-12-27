using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>Che số giấy tờ ở bảng nhiều dòng, hồ sơ chi tiết đủ + nhật ký xem (R-03-03-20, A-237).</summary>
public sealed class CustomerIdentityMaskTests
{
    private const string Card = "079123456789";
    private const string Masked = "••••••••6789";

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData("1234", "••••••••")]
    [InlineData("7", "••••••••")]
    [InlineData("12345", "••••••••2345")]
    [InlineData(Card, Masked)]
    public void CheSo_GiuBonKyTuCuoi_SoChamCoDinh(string? number, string? expected)
        => IdentityNumberMask.Apply(number).Should().Be(expected);

    [Fact]
    public async Task DanhSach_Che_LocTheoSoDayDuVanRa_ChiTietDu_GhiNhatKyXemKhongCoSo()
    {
        using var rig = new CustomerServiceRig();
        var id = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Mot", Card));
        var service = rig.Request(CustomerServiceRig.Dept1).Service;

        var list = await service.SearchPagedAsync(new CustomerSearchPagedCommand { IdentificationCard = Card });
        list.Data!.Should().ContainSingle().Which.IdentificationCard.Should().Be(Masked);
        rig.ActivityLog().Should().NotContain(x => x.Contains("ViewCustomer"), "đọc bảng không phải xem hồ sơ");

        var detail = await rig.Request(CustomerServiceRig.Dept1).Service.GetById(id, null);

        detail.Data!.IdentificationCard.Should().Be(Card);
        rig.ActivityLog().Where(x => x.Contains("ViewCustomer")).Should().Equal($"Customer|{id}|ViewCustomer: xem hồ sơ khách #{id}");
        rig.Rows("SELECT IdentificationCard FROM \"Customer\"").Should().Equal([Card], "che chỉ ở phản hồi");
    }

    [Theory]
    [InlineData(false, "0791234", 0)]
    [InlineData(false, "1234", 0)]
    [InlineData(false, "789", 0)]
    [InlineData(false, "56789", 0)]
    [InlineData(false, "6789", 1)]
    [InlineData(false, Card, 1)]
    [InlineData(false, "0791-2345-6789", 1)]
    [InlineData(true, "0791234", 1)]
    [InlineData(true, "1234", 1)]
    public async Task LocTheoSo_KhongCoQuyenDetail_ChiKhopDuSoHoacBonKyTuCuoi(bool detail, string typed, int expected)
    {
        using var rig = new CustomerServiceRig { CanViewDetail = detail };
        await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Mot", Card));
        CustomerSearchPagedCommand[] commands =
        [
            new() { CardKeyword = typed }, new() { Keyword = typed }, new() { IdentificationCard = typed },
        ];

        foreach (var command in commands)
        {
            var request = rig.Request(CustomerServiceRig.Dept1);
            var list = await request.Service.SearchPagedAsync(command);
            list.Data!.Should().HaveCount(expected, "danh sách «{0}»", typed);
            var count = await request.Service.Count(new CustomerCountCommand { CardKeyword = command.CardKeyword, Keyword = command.Keyword, IdentificationCard = command.IdentificationCard });
            count.Data!.First().Count.Should().Be(expected, "chip đếm khớp danh sách");
            (await request.Export.SearchPagedAsync(command)).Data!.Should().HaveCount(expected, "xuất theo bộ lọc khớp danh sách");
            command.IdentificationCard.Should().Be(command.IdentificationCard is null ? null : typed, "lệnh giữ nguyên sau khi lọc");
        }

        var rows = await rig.Request(CustomerServiceRig.Dept1).Directory.SearchAsync(
            new CustomerDirectoryQuery { HotelId = 1, Reader = ECustomerReader.Mod06, Columns = ["Id", "FullName"] }, typed);
        rows.Data!.Should().HaveCount(expected, "ô chọn khách ở Đặt phòng");
    }

    [Fact]
    public async Task SoDaChe_KhongGhiDeSoThat()
    {
        using var rig = new CustomerServiceRig();
        var id = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Mot", Card));
        var edit = new EditCustomerCommand
        {
            Id = id, FullName = "Khach Mot", Sex = ESex.Male, NationalityId = CustomerServiceRig.Vietnam, IdentificationCard = Masked,
            IdentificationType = EIdentificationType.CitizenId, ExpectedUpdatedDate = rig.Stamp(id),
        };

        var updated = await rig.Request(CustomerServiceRig.Dept1).Service.Edit(edit);
        var created = await rig.Request(CustomerServiceRig.Dept1).Service.CreateCustomer(CustomerServiceRig.NewCustomer("Khach Hai", Masked));
        var viaCommand = await rig.Request(CustomerServiceRig.Dept1).Commands.FindOrCreateAsync(new FindOrCreateCustomerCommand
        {
            FullName = "Khach Ba", Sex = ESex.Male, NationalityId = CustomerServiceRig.Vietnam, IdentificationCard = Masked,
            IdentificationType = EIdentificationType.CitizenId, RequestId = "masked-1", HotelId = 1,
        });

        updated.Status.Should().BeFalse();
        updated.Message.Should().Be(CustomerRules.IdCardMaskedMessage);
        created.Status.Should().BeFalse();
        created.Message.Should().Be(CustomerRules.IdCardMaskedMessage);
        viaCommand.Status.Should().BeFalse("thêm khách ở Đặt phòng đi qua CMD-04");
        viaCommand.Message.Should().Be(CustomerRules.IdCardMaskedMessage);
        CustomerInputValidator.ValidateValues(CustomerServiceRig.NewCustomer("Khach Bon", "12•456"))!.Value.Message.Should().Be(CustomerRules.IdCardMaskedMessage);
        rig.Rows("SELECT IdentificationCard FROM \"Customer\"").Should().Equal(Card);
    }

    [Fact]
    public async Task ChiTiet_GhiNhatKyLoi_VanXemDuoc()
    {
        using var rig = new CustomerServiceRig();
        var id = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Mot", Card));
        var log = new Mock<PTCore.Application.ILogService>();
        log.Setup(x => x.AddLogAsync(It.IsAny<string>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<PTCore.Application.LogType>(), It.IsAny<bool>())).ThrowsAsync(new InvalidOperationException("log"));

        var detail = await rig.Request(CustomerServiceRig.Dept1, log.Object).Service.GetById(id, null);

        detail.Status.Should().BeTrue(detail.Message);
        detail.Data!.IdentificationCard.Should().Be(Card);
    }

    [Fact]
    public async Task TimTrung_KhopTheoSoGiuDu_KhopVeSoDienThoaiThiChe()
    {
        using var rig = new CustomerServiceRig();
        var byCard = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Trung so", Card));
        var byPhone = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Trung may", "088000001111", "0988000111"));

        var found = await rig.Request(CustomerServiceRig.Dept1).Service.FindDuplicates(
            new FindCustomerDuplicatesCommand { IdentificationCard = Card, NationalityId = CustomerServiceRig.Vietnam, Phone = "0988000111" });

        found.Data!.Single(x => x.Id == byCard).IdentificationCard.Should().Be(Card);
        found.Data!.Single(x => x.Id == byPhone).IdentificationCard.Should().Be("••••••••1111");
    }

    [Fact]
    public async Task SaoChep_XemTruocVaKetQua_Che_BanSaoGiuDu()
    {
        using var rig = new CustomerServiceRig();
        var source = await rig.CreateAsync(CustomerServiceRig.Dept2, CustomerServiceRig.NewCustomer("Nguon", Card, "0988000111"));
        await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Dich cung may", "088000001111", "0988000111"));
        var copy = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Copy;
        var command = new CopyCustomersCommand { SourceHotelId = 2, CustomerIds = [source], ForceCreateIds = [source], RequestId = "copy-mask" };

        var preview = (await copy.PreviewCopy(command)).Data!.Rows.Single();
        preview.IdentificationCard.Should().Be(Masked);
        preview.Duplicates.Should().ContainSingle().Which.IdentificationCard.Should().Be("••••••••1111");

        var result = (await copy.Copy(command)).Data!.Rows.Single();

        result.IdentificationCard.Should().Be(Masked);
        rig.Rows($"SELECT IdentificationCard FROM \"Customer\" WHERE Id = {result.TargetCustomerId}").Should().Equal(Card);
    }

    [Fact]
    public async Task UngVienAnDanh_Che()
    {
        using var rig = new CustomerServiceRig();
        await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khach Mot", Card));
        rig.Rows("UPDATE \"Customer\" SET CreatedDate = '2025-06-01 00:00:00'");

        var page = await CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1).Erasure.PreviewAnonymizeBatch(
            new AnonymizeBatchPreviewCommand { CreatedBefore = CustomerRules.TodayVietnam() });

        page.Data!.Rows.Should().ContainSingle().Which.IdentificationCard.Should().Be(Masked);
    }
}
