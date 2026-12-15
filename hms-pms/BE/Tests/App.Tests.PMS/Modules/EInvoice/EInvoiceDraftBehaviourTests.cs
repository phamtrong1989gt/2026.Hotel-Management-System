using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Folio;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.EInvoice;

/// <summary>Hành vi quyết định #35–#40: chỉ đơn đã kết thúc (kể cả tìm theo mã), gom tiền phòng, tổng lệch bị chặn khi lưu và khi ký, người mua theo từng kiểu.</summary>
public sealed class EInvoiceDraftBehaviourTests : IDisposable
{
    private readonly EInvoiceServiceRig _rig = new();

    private static CancellationToken Ct => CancellationToken.None;

    public void Dispose() => _rig.Dispose();

    private void TwoNights()
    {
        _rig.Night(FolioRig.Today.AddDays(-2));
        _rig.Night(FolioRig.Today.AddDays(-1));
    }

    private CreateEInvoiceDraftCommand Draft(EInvoiceBuyerInput? buyer = null) => new()
    {
        RequestId = _rig.NextRequestId(), Bills = [_rig.Bill()], Buyer = buyer ?? EInvoiceServiceRig.Company(),
        InvoiceType = EInvoiceType.GTGT, HasTaxAuthorityCode = true, PaymentMethod = EPaymentMethodType.TienMat, LinesMerged = false,
    };

    private async Task<int> CreateAsync(CreateEInvoiceDraftCommand? command = null)
    {
        var response = await _rig.Service().CreateDraft(command ?? Draft(), Ct);
        Assert.True(response.Status, response.Message + " | " + string.Join("; ", (response.Data?.Issues ?? []).Select(x => x.Code + ": " + x.Message)));
        return Assert.Single(response.Data!.InvoiceIds);
    }

    private async Task<EditEInvoiceDraftCommand> EditAsync(int id)
    {
        var detail = (await _rig.Service().GetById(id, Ct)).Data;
        var buyer = EInvoiceServiceRig.Company();
        return new EditEInvoiceDraftCommand
        {
            RequestId = _rig.NextRequestId(), Id = id, ExpectedStamp = detail.Stamp, Buyer = buyer, Bills = [_rig.Bill()],
            InvoiceType = detail.InvoiceType, HasTaxAuthorityCode = detail.HasTaxAuthorityCode, PaymentMethod = detail.PaymentMethod, LinesMerged = detail.LinesMerged,
        };
    }

    private async Task<List<EInvoiceLineInput>> LinesAsync(int id)
        => (await _rig.Service().GetById(id, Ct)).Data.Items.Select(x => new EInvoiceLineInput
        {
            LineNo = x.LineNo, Description = x.Description, ItemCode = x.ItemCode, Unit = x.Unit, Quantity = x.Quantity, UnitPrice = x.UnitPrice,
            AmountBeforeTax = x.AmountBeforeTax, TaxRateType = x.TaxRateType, TaxAmount = x.TaxAmount, SourceTransactionIds = x.SourceTransactionIds,
        }).ToList();

    [Fact]
    public async Task TimTheoMaDatPhong_DonChuaKetThuc_KhongLietKe_LapThangBiChan_LyDoKhongLoMaKyThuat()
    {
        TwoNights();
        _rig.CompletedOrders = [];

        // #36: đơn chưa kết thúc KHÔNG liệt kê, kể cả khi tìm theo mã và xin cả dòng không dùng được.
        var search = await _rig.Service().SearchBills(new EInvoiceBillSearchCommand { BookingReferences = "BK-1", ShowIneligible = true }, Ct);
        var create = await _rig.Service().CreateDraft(Draft(), Ct);

        Assert.True(search.Status);
        Assert.Empty(search.Data);
        Assert.False(create.Status);
        Assert.Contains("chưa kết thúc", create.Message);
        Assert.DoesNotContain("_", create.Message);
        Assert.Equal(0, _rig.Base.Count("SELECT COUNT(*) FROM \"EInvoice\""));
    }

    [Fact]
    public async Task TimTheoMaDatPhong_DonDaKetThuc_ChonDuoc_KemDongDichVu()
    {
        TwoNights();

        var search = await _rig.Service().SearchBills(new EInvoiceBillSearchCommand { BookingReferences = "BK-1" }, Ct);

        var bill = Assert.Single(search.Data);
        Assert.True(bill.IsEligible);
        Assert.Equal(2, bill.ServiceLines.Count);
    }

    [Fact]
    public async Task GomTienPhong_HaiDemLienNhauCungGia_ThanhMotDong_TatGomThiHaiDong()
    {
        TwoNights();

        var grouped = await _rig.Service().PrepareDraft(new EInvoicePrepareDraftCommand { Bills = [_rig.Bill()] }, Ct);
        var apart = await _rig.Service().PrepareDraft(new EInvoicePrepareDraftCommand { Bills = [_rig.Bill()], RoomNightsGrouped = false }, Ct);

        var line = Assert.Single(grouped.Data.Lines);
        Assert.Equal("đêm", line.Unit);
        Assert.Equal(2m, line.Quantity);
        Assert.Equal(1_000_000m, line.AmountBeforeTax + line.TaxAmount);
        Assert.Contains("từ ngày 19/11/2026 đến ngày 21/11/2026", line.Description);
        Assert.Equal(2, apart.Data.Lines.Count);
    }

    [Fact]
    public async Task GomTienPhong_CachMotDemHoacKhacGia_KhongGom()
    {
        _rig.Night(FolioRig.Today.AddDays(-4));
        _rig.Night(FolioRig.Today.AddDays(-2));
        _rig.Night(FolioRig.Today.AddDays(-1), 600_000m);

        var preview = await _rig.Service().PrepareDraft(new EInvoicePrepareDraftCommand { Bills = [_rig.Bill()] }, Ct);

        Assert.Equal(3, preview.Data.Lines.Count);
    }

    [Fact]
    public async Task DieuChinhTay_TongLech_BiChanKhiLuu_TongKhopThiLuuVaGhiNhatKy()
    {
        TwoNights();
        var id = await CreateAsync();

        var wrong = await EditAsync(id);
        wrong.ManualAdjusted = true;
        wrong.Lines = await LinesAsync(id);
        wrong.Lines[0].AmountBeforeTax += 1;
        var rejected = await _rig.Service().EditDraft(wrong, Ct);

        var right = await EditAsync(id);
        right.ManualAdjusted = true;
        right.Lines = await LinesAsync(id);
        right.Lines[0].Description = "Tiền phòng theo thoả thuận";
        var saved = await _rig.Service().EditDraft(right, Ct);

        Assert.False(rejected.Status);
        Assert.Contains(rejected.Data.Issues, x => x.Code == EInvoiceRules.CodeTotalMismatch);
        Assert.True(saved.Status, saved.Message);
        var detail = (await _rig.Service().GetById(id, Ct)).Data;
        Assert.True(detail.LinesAdjusted);
        Assert.Equal(1_000_000m, detail.SourceTotalAmount);
        Assert.Equal(2, detail.Items.Single().SourceTransactionIds.Count);   // liên kết nguồn giữ nguyên
        Assert.Contains(_rig.LogLines(), x => x.Contains("Tiền phòng theo thoả thuận"));
    }

    [Fact]
    public async Task DieuChinhTay_KhoaGomVaBill_ToiKhiBoDieuChinh()
    {
        TwoNights();
        var id = await CreateAsync();
        var adjust = await EditAsync(id);
        adjust.ManualAdjusted = true;
        adjust.Lines = await LinesAsync(id);
        adjust.Lines[0].Description = "Sửa tay";
        Assert.True((await _rig.Service().EditDraft(adjust, Ct)).Status);

        var locked = await EditAsync(id);
        locked.RoomNightsGrouped = false;
        var rejected = await _rig.Service().EditDraft(locked, Ct);

        var revert = await EditAsync(id);
        revert.ManualAdjusted = false;
        revert.RoomNightsGrouped = false;
        var reverted = await _rig.Service().EditDraft(revert, Ct);

        Assert.False(rejected.Status);
        Assert.True(reverted.Status, reverted.Message);
        var detail = (await _rig.Service().GetById(id, Ct)).Data;
        Assert.False(detail.LinesAdjusted);
        Assert.Equal(2, detail.Items.Count);
    }

    [Fact]
    public async Task DieuChinhTay_TongDongLechNguon_BiChanKhiKiemVaKhiKy()
    {
        TwoNights();
        var id = await CreateAsync();
        var adjust = await EditAsync(id);
        adjust.ManualAdjusted = true;
        adjust.Lines = await LinesAsync(id);
        adjust.Lines[0].Description = "Sửa tay";
        Assert.True((await _rig.Service().EditDraft(adjust, Ct)).Status);
        _rig.Base.Execute($"UPDATE \"EInvoiceItem\" SET AmountBeforeTax = '999999.0' WHERE EInvoiceId = {id}");

        var check = await _rig.Service().Validate(new EInvoiceValidateCommand { RequestId = _rig.NextRequestId(), Id = id }, Ct);
        var sign = await _rig.Service().Sign(new EInvoiceSignCommand { RequestId = _rig.NextRequestId(), Id = id }, Ct);

        Assert.True(check.Data.HasBlock);
        Assert.Contains(check.Data.Issues, x => x.Code == EInvoiceRules.CodeTotalMismatch);
        Assert.False(sign.Status);
        Assert.Contains(sign.Data.Issues, x => x.Code == EInvoiceRules.CodeTotalMismatch);
        Assert.Equal(0, _rig.Base.Count($"SELECT Status FROM \"EInvoice\" WHERE Id = {id}"));
    }

    [Theory]
    [InlineData(EInvoiceBuyerKind.Individual, "Nguyễn A", null, null, "001090000001", false)]
    [InlineData(EInvoiceBuyerKind.Individual, "Nguyễn A", "Hà Nội", null, null, false)]
    [InlineData(EInvoiceBuyerKind.Individual, "Nguyễn A", "Hà Nội", null, "001090000001", true)]
    [InlineData(EInvoiceBuyerKind.Organization, "Công ty A", "Hà Nội", null, null, false)]
    [InlineData(EInvoiceBuyerKind.Organization, "Công ty A", null, "0101234567", null, false)]
    [InlineData(EInvoiceBuyerKind.Organization, "Công ty A", "Hà Nội", "0101234567", null, true)]
    [InlineData(EInvoiceBuyerKind.Consumer, null, null, null, null, true)]
    public async Task NguoiMua_TheoKieu_KiemKhiLuu(EInvoiceBuyerKind kind, string? name, string? address, string? taxCode, string? idCard, bool accepted)
    {
        TwoNights();
        var buyer = new EInvoiceBuyerInput
        {
            SourceType = EInvoiceBuyerSourceType.Manual, Kind = kind, Name = name, Address = address, TaxCode = taxCode, IdCard = idCard, IdType = idCard is null ? null : EInvoiceBuyerIdType.CitizenId,
        };

        var response = await _rig.Service().CreateDraft(Draft(buyer), Ct);

        Assert.Equal(accepted, response.Status);
    }

    [Fact]
    public async Task NguoiMua_KhachNuocNgoai_CanHoChieuVaQuocTich_KhongCanDiaChi()
    {
        TwoNights();
        var buyer = new EInvoiceBuyerInput { SourceType = EInvoiceBuyerSourceType.Manual, Kind = EInvoiceBuyerKind.Individual, Name = "John", IdCard = "P1234567", IdType = EInvoiceBuyerIdType.Passport };

        var missing = await _rig.Service().CreateDraft(Draft(buyer), Ct);
        buyer.NationalityId = EInvoiceServiceRig.Nation;
        var id = await CreateAsync(Draft(buyer));

        Assert.False(missing.Status);
        var saved = (await _rig.Service().GetById(id, Ct)).Data.Buyer;
        Assert.Equal(EInvoiceBuyerKind.Individual, saved.Kind);
        Assert.Equal(EInvoiceServiceRig.Nation, saved.NationalityId);
        Assert.Equal("Mỹ", saved.Nationality);
    }

    [Fact]
    public async Task NguoiMua_NguoiTieuDung_GhiCauBanChoNguoiTieuDung()
    {
        TwoNights();

        var id = await CreateAsync(Draft(new EInvoiceBuyerInput { SourceType = EInvoiceBuyerSourceType.Manual, Kind = EInvoiceBuyerKind.Consumer, Name = "Ai đó", TaxCode = "0101234567" }));

        var buyer = (await _rig.Service().GetById(id, Ct)).Data.Buyer;
        Assert.Equal(EInvoiceRules.ConsumerBuyerName, buyer.Name);
        Assert.Null(buyer.TaxCode);
    }

    [Fact]
    public async Task NhapCuKhongCoKieuNguoiMua_VanMoDuoc_NhungBiChanKhiKy()
    {
        TwoNights();
        var id = await CreateAsync();
        _rig.Base.Execute($"UPDATE \"EInvoice\" SET BuyerKind = NULL WHERE Id = {id}");

        var opened = await _rig.Service().GetById(id, Ct);
        var check = await _rig.Service().Validate(new EInvoiceValidateCommand { RequestId = _rig.NextRequestId(), Id = id }, Ct);

        Assert.True(opened.Status);
        Assert.Null(opened.Data.Buyer.Kind);
        Assert.Contains(check.Data.Issues, x => x.Code == EInvoiceRules.CodeBuyerKindMissing && x.Level == EInvoiceIssueLevel.Block);
    }

    [Fact]
    public async Task DanhSachTatCa_TraMaDatPhong_VaLocTheoMa()
    {
        TwoNights();
        await CreateAsync();

        var all = await _rig.Service().SearchPagedAsync(new EInvoiceSearchPagedCommand { View = EInvoiceListView.All }, Ct);
        var other = await _rig.Service().SearchPagedAsync(new EInvoiceSearchPagedCommand { View = EInvoiceListView.All, BookingReference = "KHAC" }, Ct);

        Assert.Equal("BK-1", Assert.Single(Assert.Single(all.Data).BookingReferences));
        Assert.Empty(other.Data);
    }
}
