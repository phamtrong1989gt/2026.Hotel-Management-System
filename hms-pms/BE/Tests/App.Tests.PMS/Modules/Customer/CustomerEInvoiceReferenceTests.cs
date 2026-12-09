using App.Modules.PMS.Application;
using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// Xoá / Đếm tham chiếu của KHÁCH tính cả hoá đơn điện tử có người mua là khách (<c>EInvoice.BuyerSourceType</c> = 2 + <c>BuyerSourceId</c>; mọi trạng thái hoá đơn) — R-03-03-36, dev 2026-12-09
/// «toàn vẹn danh mục»: khách đã có hoá đơn không xoá được (mất người mua của hoá đơn đã lập). Hoá đơn có người mua là ĐỐI TÁC cùng Id, hoặc của khách sạn khác, KHÔNG tính.
/// </summary>
public sealed class CustomerEInvoiceReferenceTests : IDisposable
{
    private readonly CustomerServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private void SeedInvoice(int departmentId, int hotelId, EInvoiceBuyerSourceType buyerType, int buyerId, EInvoiceStatus status = EInvoiceStatus.Draft)
    {
        var db = _rig.Request(departmentId).Db;
        db.Add(new App.Modules.PMS.Domain.EInvoice
        {
            HotelId = hotelId,
            InvoiceDate = new DateTime(2026, 12, 1, 9, 0, 0),
            Status = status,
            BuyerName = "Người mua",
            BuyerSourceType = (byte)buyerType,
            BuyerSourceId = buyerId,
            AmountInWords = "Không đồng",
            CreatedDate = new DateTime(2026, 12, 1, 9, 0, 0),
            CreatedUser = CustomerServiceRig.ActorId,
        });
        db.SaveChanges();
    }

    [Fact]
    public async Task Xoa_KhachLaNguoiMuaCuaHoaDon_BiChan_MoiTrangThai_ChiDemDungLoaiVaKhachSan()
    {
        var buyer = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Nguoi Mua"));
        var partnerLike = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Trung Id Doi Tac"));
        var otherHotel = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Trung Id Khach San Khac"));
        SeedInvoice(CustomerServiceRig.Dept1, 1, EInvoiceBuyerSourceType.Customer, buyer, EInvoiceStatus.Draft);
        SeedInvoice(CustomerServiceRig.Dept1, 1, EInvoiceBuyerSourceType.Customer, buyer, EInvoiceStatus.Cancelled);   // hoá đơn đã huỷ vẫn là số liệu báo cáo
        SeedInvoice(CustomerServiceRig.Dept1, 1, EInvoiceBuyerSourceType.Partner, partnerLike);                          // người mua là ĐỐI TÁC cùng Id ⇒ không tính cho khách
        SeedInvoice(CustomerServiceRig.Dept2, 2, EInvoiceBuyerSourceType.Customer, otherHotel, EInvoiceStatus.Issued);    // khách sạn 2 cùng Id ⇒ không tính

        var count = await _rig.Request(CustomerServiceRig.Dept1).Service.CountReferences(buyer);
        count.Data!.Select(x => (x.TableName, x.Count)).Should().Equal(("EInvoice", 2));

        var blocked = await _rig.Request(CustomerServiceRig.Dept1).Service.Delete(buyer);
        (blocked.Status, blocked.Message).Should().Be((false, CustomerRules.InUseMessage(2)));
        _rig.Rows($"SELECT COUNT(*) FROM \"Customer\" WHERE Id = {buyer}").Should().Equal("1");

        (await _rig.Request(CustomerServiceRig.Dept1).Service.Delete(partnerLike)).Status.Should().BeTrue("hoá đơn có người mua là đối tác không chặn khách cùng Id");
        (await _rig.Request(CustomerServiceRig.Dept1).Service.Delete(otherHotel)).Status.Should().BeTrue("hoá đơn của khách sạn khác không chặn");
    }

    [Fact]
    public async Task Xoa_KhachChuaCoHoaDon_VanXoaDuoc_VaCountReferencesRong()
    {
        var free = await _rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Chua Co HD"));

        (await _rig.Request(CustomerServiceRig.Dept1).Service.CountReferences(free)).Data.Should().BeEmpty();
        (await _rig.Request(CustomerServiceRig.Dept1).Service.Delete(free)).Status.Should().BeTrue();
    }
}
