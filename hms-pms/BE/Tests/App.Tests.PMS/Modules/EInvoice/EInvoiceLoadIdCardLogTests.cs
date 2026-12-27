using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.EInvoice;

/// <summary>Lấy số giấy tờ khách lên hoá đơn ghi nhật ký xem, không ghi số (A-237).</summary>
public sealed class EInvoiceLoadIdCardLogTests
{
    private const string Card = "079123456789";

    [Fact]
    public async Task LoadIdCard_TraSoDu_GhiNhatKyXemKhongCoSo()
    {
        using var rig = new EInvoiceServiceRig();
        var id = rig.Base.SeedRaw("Customer", ("HotelId", 1), ("FullName", "Khach Mot"), ("Sex", 1), ("NationalityId", 1), ("IdentificationCard", Card),
            ("IdentificationType", (int)EIdentificationType.CitizenId), ("IsAnonymized", 0), ("IdDocRevision", 0), ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));

        var result = await rig.Service().LoadIdCard(new EInvoiceIdCardQuery { CustomerId = id });

        result.Data!.IdCard.Should().Be(Card);
        rig.LogLines().Where(x => x.Contains("ViewCustomer")).Should().Equal($"ViewCustomer: xem số giấy tờ khách #{id} khi lập hoá đơn");
        rig.LogLines().Should().NotContain(x => x.Contains(Card));
    }
}
