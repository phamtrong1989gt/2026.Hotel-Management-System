using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.Partner;

/// <summary>
/// Xoá / Xoá hàng loạt / Đếm tham chiếu của ĐỐI TÁC tính cả hoá đơn điện tử có người mua là đối tác (<c>EInvoice.BuyerSourceType</c> = 1 + <c>BuyerSourceId</c>; mọi trạng thái) — R-03-02-20, dev 2026-12-09
/// «toàn vẹn danh mục»: đối tác đã có hoá đơn không xoá được. Hoá đơn có người mua là KHÁCH cùng Id, hoặc của khách sạn khác, KHÔNG tính.
/// </summary>
public sealed class PartnerEInvoiceReferenceTests : IDisposable
{
    private readonly PartnerServiceRig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    private async Task<int> CreateAsync(int departmentId, string code)
    {
        var request = _rig.Request(departmentId);
        var response = await request.Service.Create(PartnerServiceRig.NewPartner(departmentId == PartnerServiceRig.Dept1 ? 10 : 20, code));
        response.Status.Should().BeTrue(response.Message + request.Errors);
        return response.Data!.Id;
    }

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
            CreatedUser = PartnerServiceRig.ActorId,
        });
        db.SaveChanges();
    }

    [Fact]
    public async Task Xoa_DoiTacLaNguoiMuaCuaHoaDon_BiChan_DonVaHangLoat_MoiTrangThai_ChiDemDungLoaiVaKhachSan()
    {
        var buyer = await CreateAsync(PartnerServiceRig.Dept1, "NGUOI_MUA");
        var customerLike = await CreateAsync(PartnerServiceRig.Dept1, "TRUNG_ID_KHACH");
        var free = await CreateAsync(PartnerServiceRig.Dept1, "TRONG");
        SeedInvoice(PartnerServiceRig.Dept1, 1, EInvoiceBuyerSourceType.Partner, buyer, EInvoiceStatus.Issued);
        SeedInvoice(PartnerServiceRig.Dept1, 1, EInvoiceBuyerSourceType.Partner, buyer, EInvoiceStatus.Cancelled);
        SeedInvoice(PartnerServiceRig.Dept1, 1, EInvoiceBuyerSourceType.Customer, customerLike);   // người mua là KHÁCH cùng Id ⇒ không tính cho đối tác
        SeedInvoice(PartnerServiceRig.Dept2, 2, EInvoiceBuyerSourceType.Partner, free);             // khách sạn 2 cùng Id ⇒ không tính

        var count = await _rig.Request(PartnerServiceRig.Dept1).Service.CountReferences(buyer);
        count.Data!.Select(x => (x.TableName, x.Count)).Should().Equal(("EInvoice", 2));

        var single = await _rig.Request(PartnerServiceRig.Dept1).Service.Delete(buyer);
        (single.Status, single.Message).Should().Be((false, "Không thể xoá vì đã có 2 bản ghi khác sử dụng"));

        var batch = await _rig.Request(PartnerServiceRig.Dept1).Service.BatchDeleteAsync(new BatchActionRequest { SelectedIds = [buyer, customerLike, free], ConfirmIrreversible = true });
        batch.Status.Should().BeTrue(batch.Message);
        batch.Data!.Failed.Select(f => (f.Id, f.Code)).Should().Equal((buyer, "IN_USE"));
        batch.Data.SuccessIds.Should().BeEquivalentTo([customerLike, free]);
        _rig.Rows("SELECT Code FROM \"Partner\" WHERE HotelId = 1 ORDER BY Id").Should().Equal("NGUOI_MUA");
    }

    [Fact]
    public async Task CountReferencesBatch_GomCaHoaDon_ChoTungDoiTac()
    {
        var buyer = await CreateAsync(PartnerServiceRig.Dept1, "NGUOI_MUA");
        var free = await CreateAsync(PartnerServiceRig.Dept1, "TRONG");
        SeedInvoice(PartnerServiceRig.Dept1, 1, EInvoiceBuyerSourceType.Partner, buyer);

        var response = await _rig.Request(PartnerServiceRig.Dept1).Service.CountReferencesBatch(new BatchActionRequest { SelectedIds = [buyer, free] });

        response.Status.Should().BeTrue(response.Message);
        response.Data!.Select(x => (x.Id, x.Count)).Should().Equal([(buyer, 1)], "chỉ liệt kê đối tác có tổng > 0");
    }
}
