using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Caching.Memory;

namespace App.Tests.PMS.Modules.Customer;

/// <summary>
/// GATE-11 — bên đăng ký MOD-09 (<see cref="EInvoiceCustomerGateCheck"/>, F-09-01 R-09-01-43; A-145 Lô 9): chỉ hoá đơn Draft CÙNG khách sạn có người mua là KHÁCH
/// (<c>BuyerSourceType</c> 2) mới chặn <c>HOA_DON_NHAP_CAN_NGUOI_MUA</c>; Signed / khách sạn khác / người mua Đối tác KHÔNG chặn; quá 20 nháp liệt kê 20 + «và N nháp khác»;
/// câu báo nêu «của khách sạn [mã khách sạn]»; qua <see cref="CustomerGate"/> với Operation = Merge cổng gửi CẢ HAI mã.
/// </summary>
public sealed class CustomerEInvoiceGateTests
{
    private static int Invoice(CustomerServiceRig rig, int departmentId, int hotelId, EInvoiceStatus status, EInvoiceBuyerSourceType buyerType, int? buyerId)
    {
        var db = rig.Request(departmentId).Db;
        var invoice = new App.Modules.PMS.Domain.EInvoice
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
        };
        db.Add(invoice);
        db.SaveChanges();
        return invoice.Id;
    }

    private static EInvoiceCustomerGateCheck Check(CustomerRequest request)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        return new EInvoiceCustomerGateCheck(new EInvoiceRepository(request.Db, cache, request.Hotel), new HotelRepository(request.Db, cache));
    }

    private static Task<CustomerGateCheckResult> RunAsync(CustomerServiceRig rig, ECustomerGateOperation operation, params int[] customerIds)
        => Check(rig.Request(CustomerServiceRig.Dept1)).CheckAsync(new CustomerGateRequest { Operation = operation, HotelId = 1, CustomerIds = customerIds }, CancellationToken.None);

    [Fact]
    public async Task Draft_CungKhachSan_NguoiMuaLaKhach_Chan_CauBaoCoMaKhachSan()
    {
        using var rig = new CustomerServiceRig();
        var customer = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khách HĐ", "HD000001"));
        var draft = Invoice(rig, CustomerServiceRig.Dept1, 1, EInvoiceStatus.Draft, EInvoiceBuyerSourceType.Customer, customer);

        var result = await RunAsync(rig, ECustomerGateOperation.Anonymize, customer);

        result.Issues.Should().ContainSingle();
        var issue = result.Issues[0];
        issue.CustomerId.Should().Be(customer);
        issue.Source.Should().Be("MOD-09");
        issue.Level.Should().Be(ECustomerGateLevel.Block);
        issue.Code.Should().Be(EInvoiceRules.CodeDraftNeedsCustomer);
        issue.Message.Should().Be($"Khách là người mua của hoá đơn nháp số {draft} của khách sạn KS1, hãy xoá nháp hoặc đổi người mua rồi thực hiện lại", "R-09-01-43");
    }

    [Fact]
    public async Task Signed_KhachSanKhac_NguoiMuaDoiTac_KhongChan()
    {
        using var rig = new CustomerServiceRig();
        var customer = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khách HĐ", "HD000002"));
        Invoice(rig, CustomerServiceRig.Dept1, 1, EInvoiceStatus.Signed, EInvoiceBuyerSourceType.Customer, customer);
        Invoice(rig, CustomerServiceRig.Dept1, 1, EInvoiceStatus.Issued, EInvoiceBuyerSourceType.Customer, customer);
        Invoice(rig, CustomerServiceRig.Dept2, 2, EInvoiceStatus.Draft, EInvoiceBuyerSourceType.Customer, customer);
        Invoice(rig, CustomerServiceRig.Dept1, 1, EInvoiceStatus.Draft, EInvoiceBuyerSourceType.Partner, customer);
        Invoice(rig, CustomerServiceRig.Dept1, 1, EInvoiceStatus.Draft, EInvoiceBuyerSourceType.Manual, null);

        var result = await RunAsync(rig, ECustomerGateOperation.Anonymize, customer);

        result.Issues.Should().BeEmpty("Signed / Issued, nháp của khách sạn khác và người mua Đối tác (cùng số Id) KHÔNG chặn (R-09-01-43)");
    }

    [Fact]
    public async Task QuaHaiMuoiNhap_LietKe20_VaSoNhapKhac()
    {
        using var rig = new CustomerServiceRig();
        var customer = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khách HĐ", "HD000003"));
        var drafts = Enumerable.Range(0, EInvoiceRules.MaxGateInvoices + 3)
            .Select(_ => Invoice(rig, CustomerServiceRig.Dept1, 1, EInvoiceStatus.Draft, EInvoiceBuyerSourceType.Customer, customer)).ToList();

        var result = await RunAsync(rig, ECustomerGateOperation.Anonymize, customer);

        var issue = result.Issues.Should().ContainSingle().Subject;
        var shown = string.Join(", ", drafts.Take(EInvoiceRules.MaxGateInvoices));
        issue.Message.Should().Be($"Khách là người mua của hoá đơn nháp số {shown} (và 3 nháp khác; tổng 23) của khách sạn KS1, hãy xoá nháp hoặc đổi người mua rồi thực hiện lại");
    }

    [Fact]
    public async Task QuaCong_Merge_GuiHaiMa_MoiHoSoMotVuongChan()
    {
        using var rig = new CustomerServiceRig();
        var keep = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khách giữ", "HD000004"));
        var merged = await rig.CreateAsync(CustomerServiceRig.Dept1, CustomerServiceRig.NewCustomer("Khách gộp", "HD000005"));
        var keepDraft = Invoice(rig, CustomerServiceRig.Dept1, 1, EInvoiceStatus.Draft, EInvoiceBuyerSourceType.Customer, keep);
        var mergedDraft = Invoice(rig, CustomerServiceRig.Dept1, 1, EInvoiceStatus.Draft, EInvoiceBuyerSourceType.Customer, merged);
        var gated = CustomerErasureHarness.Build(rig, CustomerServiceRig.Dept1, request => [Check(request)]);

        var result = await gated.Erasure.CheckMerge(new MergeCustomerCommand { KeepCustomerId = keep, MergedCustomerId = merged });

        result.Status.Should().BeTrue(result.Message);
        result.Data!.Operation.Should().Be(ECustomerGateOperation.Merge);
        result.Data.HasBlocking.Should().BeTrue();
        result.Data.Issues.Select(x => (x.CustomerId, x.Code)).Should().BeEquivalentTo(new[] { (keep, EInvoiceRules.CodeDraftNeedsCustomer), (merged, EInvoiceRules.CodeDraftNeedsCustomer) });
        result.Data.Issues.Single(x => x.CustomerId == keep).Message.Should().Contain($"số {keepDraft} của khách sạn KS1");
        result.Data.Issues.Single(x => x.CustomerId == merged).Message.Should().Contain($"số {mergedDraft} của khách sạn KS1");
    }
}
