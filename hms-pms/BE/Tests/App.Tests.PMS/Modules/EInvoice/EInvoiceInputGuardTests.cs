using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Folio;

namespace App.Tests.PMS.Modules.EInvoice;

/// <summary>
/// Chốt chặn ĐẦU VÀO của hoá đơn điện tử, mỗi cái chạy luật thật và đỏ khi xoá kiểm tương ứng: ô lọc mã đặt phòng ngắn hơn ba ký tự (danh sách, chip đếm; hộp chọn bill chỉ tìm đoạn từ ba ký tự),
/// giá trị enum của người mua (nguồn, loại giấy tờ, kiểu) ngoài miền, và vượt trần số dòng ở điều chỉnh tay (trả lỗi trần NGAY, không dựng lỗi cho từng dòng).
/// </summary>
public sealed class EInvoiceInputGuardTests : IDisposable
{
    private readonly EInvoiceServiceRig _rig = new();

    private static CancellationToken Ct => CancellationToken.None;

    public void Dispose() => _rig.Dispose();

    private CreateEInvoiceDraftCommand Draft(EInvoiceBuyerInput? buyer = null)
        => new()
        {
            RequestId = _rig.NextRequestId(), Bills = [_rig.Bill()], Buyer = buyer ?? EInvoiceServiceRig.Company(), InvoiceType = EInvoiceType.GTGT, HasTaxAuthorityCode = true,
            PaymentMethod = EPaymentMethodType.TienMat, LinesMerged = false,
        };

    private async Task<int> CreateAsync()
    {
        _rig.Night(FolioRig.Today.AddDays(-1));
        var response = await _rig.Service().CreateDraft(Draft(), Ct);
        Assert.True(response.Status, response.Message);
        return Assert.Single(response.Data!.InvoiceIds);
    }

    private async Task<EditEInvoiceDraftCommand> EditAsync(int id)
    {
        var detail = (await _rig.Service().GetById(id, Ct)).Data;
        return new EditEInvoiceDraftCommand
        {
            RequestId = _rig.NextRequestId(), Id = id, ExpectedStamp = detail.Stamp, Buyer = EInvoiceServiceRig.Company(), Bills = [_rig.Bill()],
            InvoiceType = detail.InvoiceType, HasTaxAuthorityCode = detail.HasTaxAuthorityCode, PaymentMethod = detail.PaymentMethod, LinesMerged = detail.LinesMerged,
        };
    }

    // ───── (a) ô lọc mã đặt phòng: tối thiểu 3 ký tự ─────

    [Theory]
    [InlineData("b")]
    [InlineData("bk")]
    [InlineData("  bk  ")]
    public async Task DanhSach_LocMaDatPhongDuoiBaKyTu_BiTuChoi_KemCauNhac(string reference)
    {
        var response = await _rig.Service().SearchPagedAsync(new EInvoiceSearchPagedCommand { BookingReference = reference }, Ct);

        Assert.False(response.Status);
        Assert.Equal(EInvoiceRules.MsgBookingReferenceTooShort, response.Message);
    }

    [Theory]
    [InlineData("bk")]
    [InlineData("  bk  ")]
    public async Task ChipDem_LocMaDatPhongDuoiBaKyTu_BiTuChoi_CungLuatVoiDanhSach(string reference)
    {
        var response = await _rig.Service().Count(new EInvoiceSearchPagedCommand { BookingReference = reference }, Ct);

        Assert.False(response.Status);
        Assert.Equal(EInvoiceRules.MsgBookingReferenceTooShort, response.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("BK-")]
    [InlineData("  BK-1  ")]
    public async Task DanhSachVaChipDem_MaDatPhongTuBaKyTuHoacTrong_ChayBinhThuong(string? reference)
    {
        var list = await _rig.Service().SearchPagedAsync(new EInvoiceSearchPagedCommand { BookingReference = reference }, Ct);
        var count = await _rig.Service().Count(new EInvoiceSearchPagedCommand { BookingReference = reference }, Ct);

        Assert.True(list.Status, list.Message);
        Assert.True(count.Status, count.Message);
    }

    [Fact]
    public async Task HopChonBill_DoanMaDatPhongTuBaKyTu_TimTheoDoan_DuoiBaKyTuChiKhopNguyenMa()
    {
        _rig.Night(FolioRig.Today.AddDays(-1));

        var fragment = await _rig.Service().SearchBills(new EInvoiceBillSearchCommand { BookingReferences = "BK-" }, Ct);        // mã thật là "BK-1": đoạn 3 ký tự khớp
        var tooShort = await _rig.Service().SearchBills(new EInvoiceBillSearchCommand { BookingReferences = "BK" }, Ct);          // 2 ký tự: chỉ khớp nguyên mã ⇒ không ra
        var exact = await _rig.Service().SearchBills(new EInvoiceBillSearchCommand { BookingReferences = "BK-1" }, Ct);

        Assert.Single(fragment.Data);
        Assert.True(tooShort.Status, tooShort.Message);
        Assert.Empty(tooShort.Data);
        Assert.Single(exact.Data);
    }

    // ───── (b) giá trị enum của người mua ngoài miền ─────

    public static TheoryData<string> EnumFields => new() { "SourceType", "IdType", "Kind" };

    private static EInvoiceBuyerInput BuyerWithOutOfRange(string field)
    {
        var buyer = EInvoiceServiceRig.Company();
        switch (field)
        {
            case "SourceType":
                buyer.SourceType = (EInvoiceBuyerSourceType)99;
                break;
            case "IdType":
                buyer.IdType = (EInvoiceBuyerIdType)99;
                break;
            default:
                buyer.Kind = (EInvoiceBuyerKind)99;
                break;
        }
        return buyer;
    }

    private static string ExpectedEnumMessage(string field) => field == "Kind" ? EInvoiceRules.MsgBuyerKindRequired : EInvoiceRules.MsgBuyerEnumInvalid;

    [Theory]
    [MemberData(nameof(EnumFields))]
    public async Task LapNhap_NguoiMuaCoGiaTriEnumNgoaiMien_BiChan_KhongGhiGi(string field)
    {
        _rig.Night(FolioRig.Today.AddDays(-1));

        var response = await _rig.Service().CreateDraft(Draft(BuyerWithOutOfRange(field)), Ct);

        Assert.False(response.Status);
        Assert.Equal(ExpectedEnumMessage(field), response.Message);
        Assert.Equal(0, _rig.Base.Count("SELECT COUNT(*) FROM \"EInvoice\""));
    }

    [Theory]
    [MemberData(nameof(EnumFields))]
    public async Task SuaNhap_NguoiMuaCoGiaTriEnumNgoaiMien_BiChan_NguoiMuaCuKhongDoi(string field)
    {
        var id = await CreateAsync();
        var command = await EditAsync(id);
        command.Buyer = BuyerWithOutOfRange(field);
        command.Buyer.Name = "Công ty ĐỔI TÊN";

        var response = await _rig.Service().EditDraft(command, Ct);

        Assert.False(response.Status);
        Assert.Equal(ExpectedEnumMessage(field), response.Message);
        Assert.Equal("Công ty A", _rig.Base.Rows($"SELECT BuyerName FROM \"EInvoice\" WHERE Id = {id}").Single());
    }

    // ───── (c) vượt trần số dòng: trả lỗi trần NGAY ─────

    [Fact]
    public void BoDieuChinh_VuotTranDong_ChiMotLoiTran_KhongDungLoiTungDong()
    {
        const int cap = 3;
        var lines = Enumerable.Range(0, cap + 7).Select(_ => new EInvoiceLineInput()).ToList();   // mọi dòng đều không hợp lệ (thiếu số lượng, đơn giá…)

        var result = EInvoiceLineAdjuster.Apply([], [], lines, cap);

        var issue = Assert.Single(result.Issues);
        Assert.Equal(EInvoiceRules.CodeLinesOverLimit, issue.Code);
        Assert.Equal(EInvoiceIssueLevel.Block, issue.Level);
        Assert.Empty(result.Lines);
        Assert.Empty(result.Log);
    }

    [Fact]
    public void BoDieuChinh_DungTranDong_VanKiemTungDong()
    {
        const int cap = 3;
        var lines = Enumerable.Range(0, cap).Select(_ => new EInvoiceLineInput()).ToList();

        var result = EInvoiceLineAdjuster.Apply([], [], lines, cap);

        Assert.DoesNotContain(result.Issues, x => x.Code == EInvoiceRules.CodeLinesOverLimit);
        Assert.True(result.Issues.Count >= cap, "đúng trần thì lỗi từng dòng vẫn được báo");
    }

    [Fact]
    public async Task SuaNhap_DieuChinhTayVuotTranDongCuaCauHinh_ChiMotLoiTran()
    {
        var id = await CreateAsync();
        var command = await EditAsync(id);
        command.ManualAdjusted = true;
        command.Lines = Enumerable.Range(0, EInvoiceSettingValues.Defaults.MaxLinesPerInvoice + 1).Select(_ => new EInvoiceLineInput()).ToList();

        var response = await _rig.Service().EditDraft(command, Ct);

        Assert.False(response.Status);
        var issue = Assert.Single(response.Data.Issues);
        Assert.Equal(EInvoiceRules.CodeLinesOverLimit, issue.Code);
        Assert.False((await _rig.Service().GetById(id, Ct)).Data.LinesAdjusted);
    }
}
