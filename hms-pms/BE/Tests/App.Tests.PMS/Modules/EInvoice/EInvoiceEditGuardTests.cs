using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Folio;
using Moq;
using System.Text.RegularExpressions;

namespace App.Tests.PMS.Modules.EInvoice;

/// <summary>
/// Chốt chặn của lệnh SỬA nháp (EditDraft / EditAdjustment): chỉ nháp mới sửa được (ký / phát hành / huỷ ⇒ ERR-STATE, không ghi gì), khoá hàng hoá đơn trước khi đọc,
/// bật điều chỉnh tay mà không gửi dòng bị từ chối, và các kiểu điều chỉnh tay thật (thêm / xoá / dòng âm / đổi loại thuế khi tổng khớp). Chạy luật thật — chỉ khoá hàng là bản giả.
/// </summary>
public sealed class EInvoiceEditGuardTests : IDisposable
{
    private readonly EInvoiceServiceRig _rig = new();

    private static CancellationToken Ct => CancellationToken.None;

    public void Dispose() => _rig.Dispose();

    private void TwoNights()
    {
        _rig.Night(FolioRig.Today.AddDays(-2));
        _rig.Night(FolioRig.Today.AddDays(-1));
    }

    private async Task<int> CreateAsync(bool? roomNightsGrouped = null)
    {
        var command = new CreateEInvoiceDraftCommand
        {
            RequestId = _rig.NextRequestId(), Bills = [_rig.Bill()], Buyer = EInvoiceServiceRig.Company(), RoomNightsGrouped = roomNightsGrouped,
            InvoiceType = EInvoiceType.GTGT, HasTaxAuthorityCode = true, PaymentMethod = EPaymentMethodType.TienMat, LinesMerged = false,
        };
        var response = await _rig.Service().CreateDraft(command, Ct);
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

    private async Task<List<EInvoiceLineInput>> LinesAsync(int id)
        => (await _rig.Service().GetById(id, Ct)).Data.Items.Select(x => new EInvoiceLineInput
        {
            LineNo = x.LineNo, Description = x.Description, ItemCode = x.ItemCode, Unit = x.Unit, Quantity = x.Quantity, UnitPrice = x.UnitPrice,
            AmountBeforeTax = x.AmountBeforeTax, TaxRateType = x.TaxRateType, TaxAmount = x.TaxAmount, SourceTransactionIds = x.SourceTransactionIds,
        }).ToList();

    private async Task<EInvoiceWriteResultDTO> SaveManualAsync(int id, Action<List<EInvoiceLineInput>> change, bool expectOk = true)
    {
        var command = await EditAsync(id);
        command.ManualAdjusted = true;
        command.Lines = await LinesAsync(id);
        change(command.Lines);
        var response = await _rig.Service().EditDraft(command, Ct);
        if (expectOk)
            Assert.True(response.Status, response.Message);
        return response.Data;
    }

    private string BuyerName(int id) => _rig.Base.Rows($"SELECT BuyerName FROM \"EInvoice\" WHERE Id = {id}").Single();

    [Theory]
    [InlineData(EInvoiceStatus.Signed)]
    [InlineData(EInvoiceStatus.Issued)]
    [InlineData(EInvoiceStatus.Cancelled)]
    public async Task SuaNhap_HoaDonKhongConLaNhap_BiErrState_KhongGhiGi(EInvoiceStatus status)
    {
        TwoNights();
        var id = await CreateAsync();
        var command = await EditAsync(id);   // mốc lấy khi còn Nháp; sau đó hoá đơn "đi tiếp" trạng thái mà mốc cập nhật không đổi
        command.Buyer!.Name = "Công ty ĐỔI TÊN";
        _rig.Base.Execute($"UPDATE \"EInvoice\" SET Status = {(int)status} WHERE Id = {id}");

        var response = await _rig.Service().EditDraft(command, Ct);

        Assert.False(response.Status);
        Assert.Equal(CommandRequestGuard.CodeErrState, response.Data.ResultCode);
        Assert.Equal("Công ty A", BuyerName(id));
        Assert.DoesNotContain(_rig.LogLines(), x => x.StartsWith("EditInvoiceDraft", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(EInvoiceStatus.Signed)]
    [InlineData(EInvoiceStatus.Issued)]
    [InlineData(EInvoiceStatus.Cancelled)]
    public async Task SuaNhapDieuChinh_HoaDonKhongConLaNhap_BiErrState_KhongGhiGi(EInvoiceStatus status)
    {
        TwoNights();
        var id = await CreateAsync();
        var stamp = (await _rig.Service().GetById(id, Ct)).Data.Stamp;
        _rig.Base.Execute($"UPDATE \"EInvoice\" SET Status = {(int)status}, RelationType = {(int)EInvoiceRelationType.Adjustment}, RelatedInvoiceId = 999 WHERE Id = {id}");

        var response = await _rig.Service().EditAdjustment(
            new EditEInvoiceAdjustmentCommand { RequestId = _rig.NextRequestId(), Id = id, ExpectedStamp = stamp, Bills = [_rig.Bill()], Reason = "Điều chỉnh giá" }, Ct);

        Assert.False(response.Status);
        Assert.Equal(CommandRequestGuard.CodeErrState, response.Data.ResultCode);
        Assert.DoesNotContain(_rig.LogLines(), x => x.StartsWith("EditInvoiceAdjustment", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SuaNhap_MocCapNhatCu_BiErrState()
    {
        TwoNights();
        var id = await CreateAsync();
        var command = await EditAsync(id);
        _rig.Base.Execute($"UPDATE \"EInvoice\" SET UpdatedDate = '2026-11-22 10:00:00' WHERE Id = {id}");   // người khác đã sửa sau khi mở

        var response = await _rig.Service().EditDraft(command, Ct);

        Assert.False(response.Status);
        Assert.Equal(CommandRequestGuard.CodeErrState, response.Data.ResultCode);
    }

    /// <summary>Câu đọc bảng hoá đơn hoặc bảng con của nó (dòng, nguồn dòng, bill, tổng hợp thuế) — lần đọc dữ liệu hoá đơn đầu tiên của lệnh sửa.</summary>
    private static readonly Regex InvoiceRead = new("(FROM|JOIN) \"EInvoice(Item|ItemSource|Reservation|TaxSummary)?\" ", RegexOptions.Compiled);

    /// <summary>Chứng minh THỨ TỰ: sự kiện xin khoá hàng hoá đơn xảy ra TRƯỚC câu đọc hoá đơn đầu tiên (và cả hai đều có — không vô nghĩa).</summary>
    private void AssertLockedBeforeFirstInvoiceRead()
    {
        List<string> events;
        lock (_rig.Events)
            events = [.. _rig.Events];
        var lockAt = events.IndexOf(EInvoiceServiceRig.LockEvent);
        var readAt = events.FindIndex(x => InvoiceRead.IsMatch(x));
        var trace = string.Join(" | ", events.Select((x, i) => $"{i}:{(x.Length > 70 ? x[..70] : x)}"));
        Assert.True(lockAt >= 0, $"không xin khoá hàng hoá đơn. Sự kiện: {trace}");
        Assert.True(readAt >= 0, $"không có câu đọc hoá đơn nào (test vô nghĩa). Sự kiện: {trace}");
        Assert.True(lockAt < readAt, $"khoá (#{lockAt}) phải đứng trước lần đọc hoá đơn đầu tiên (#{readAt}). Sự kiện: {trace}");
    }

    [Fact]
    public async Task SuaNhap_XinKhoaHangHoaDonMotLan_VaKhoaDungTruocLanDocHoaDonDauTien()
    {
        TwoNights();
        var id = await CreateAsync();
        var command = await EditAsync(id);
        var service = _rig.Service();
        lock (_rig.Events)
            _rig.Events.Clear();

        var response = await service.EditDraft(command, Ct);

        Assert.True(response.Status, response.Message);
        _rig.LastRowLock.Verify(x => x.LockInvoicesAsync(It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { id })), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
        AssertLockedBeforeFirstInvoiceRead();
    }

    [Fact]
    public async Task SuaNhapDieuChinh_XinKhoaHangHoaDonMotLan_VaKhoaDungTruocLanDocHoaDonDauTien()
    {
        TwoNights();
        var id = await CreateAsync();
        var stamp = (await _rig.Service().GetById(id, Ct)).Data.Stamp;
        _rig.Base.Execute($"UPDATE \"EInvoice\" SET RelationType = {(int)EInvoiceRelationType.Adjustment}, RelatedInvoiceId = 999 WHERE Id = {id}");
        var service = _rig.Service();
        lock (_rig.Events)
            _rig.Events.Clear();

        await service.EditAdjustment(new EditEInvoiceAdjustmentCommand { RequestId = _rig.NextRequestId(), Id = id, ExpectedStamp = stamp, Bills = [_rig.Bill()], Reason = "Điều chỉnh giá" }, Ct);

        _rig.LastRowLock.Verify(x => x.LockInvoicesAsync(It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { id })), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
        AssertLockedBeforeFirstInvoiceRead();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SuaNhap_BatDieuChinhTayNhungKhongGuiDong_BiTuChoi_KhongDungLaiDongCu(bool emptyList)
    {
        TwoNights();
        var id = await CreateAsync();
        var command = await EditAsync(id);
        command.ManualAdjusted = true;
        command.Lines = emptyList ? [] : null;

        var response = await _rig.Service().EditDraft(command, Ct);

        Assert.False(response.Status);
        Assert.Equal(EInvoiceRules.MsgNoLines, response.Message);
        Assert.False((await _rig.Service().GetById(id, Ct)).Data.LinesAdjusted);
    }

    [Fact]
    public async Task DieuChinhTay_ThemDongTay_TongKhopThiLuu_NguonKhongDoi()
    {
        TwoNights();
        var id = await CreateAsync();

        await SaveManualAsync(id, lines =>
        {
            lines[0].AmountBeforeTax -= 100_000m;
            lines.Add(new EInvoiceLineInput
            {
                Description = "Phụ thu trả thêm", Unit = "lần", Quantity = 1, UnitPrice = 100_000m, AmountBeforeTax = 100_000m, TaxRateType = ETaxRateType.Percent0, TaxAmount = 0m,
            });
        });

        var detail = (await _rig.Service().GetById(id, Ct)).Data;
        Assert.Equal(2, detail.Items.Count);
        Assert.Equal(1_000_000m, detail.TotalAmount);
        Assert.Equal(1_000_000m, detail.SourceTotalAmount);
        Assert.Empty(detail.Items[1].SourceTransactionIds);        // dòng tay không mang nguồn
        Assert.Equal(2, detail.Items[0].SourceTransactionIds.Count);   // nguồn vẫn đủ hai giao dịch (INV-23)
        Assert.Contains(_rig.LogLines(), x => x.StartsWith("EditInvoiceDraft", StringComparison.Ordinal));
    }

    [Fact]
    public async Task DieuChinhTay_ThemDongTay_TongLech_BiChan()
    {
        TwoNights();
        var id = await CreateAsync();

        var result = await SaveManualAsync(id, lines => lines.Add(new EInvoiceLineInput
        {
            Description = "Phụ thu", Unit = "lần", Quantity = 1, UnitPrice = 100_000m, AmountBeforeTax = 100_000m, TaxRateType = ETaxRateType.Percent0, TaxAmount = 0m,
        }), expectOk: false);

        Assert.Contains(result.Issues, x => x.Code == EInvoiceRules.CodeTotalMismatch);
        Assert.False((await _rig.Service().GetById(id, Ct)).Data.LinesAdjusted);
        Assert.Single((await _rig.Service().GetById(id, Ct)).Data.Items);
    }

    [Fact]
    public async Task DieuChinhTay_XoaDongTay_NguonDonVeDongConLai_GhiNhatKyBoDong()
    {
        TwoNights();
        var id = await CreateAsync(roomNightsGrouped: false);
        Assert.Equal(2, (await LinesAsync(id)).Count);

        await SaveManualAsync(id, lines =>
        {
            lines[0].AmountBeforeTax += lines[1].AmountBeforeTax;   // dồn tiền hai đêm vào một dòng
            lines.RemoveAt(1);
        });

        var detail = (await _rig.Service().GetById(id, Ct)).Data;
        var line = Assert.Single(detail.Items);
        Assert.Equal(1_000_000m, line.AmountBeforeTax + line.TaxAmount);
        Assert.Equal(2, line.SourceTransactionIds.Count);          // nguồn của dòng bị xoá chuyển sang dòng còn lại
        Assert.Contains(_rig.LogLines(), x => x.StartsWith("EditInvoiceDraft", StringComparison.Ordinal));
        Assert.Contains(_rig.LogLines(), x => x.Contains("Bỏ dòng 2", StringComparison.Ordinal));
    }

    [Fact]
    public async Task DieuChinhTay_XoaDongTay_MaMatTien_TongLech_BiChan()
    {
        TwoNights();
        var id = await CreateAsync(roomNightsGrouped: false);

        var result = await SaveManualAsync(id, lines => lines.RemoveAt(1), expectOk: false);

        Assert.Contains(result.Issues, x => x.Code == EInvoiceRules.CodeTotalMismatch);
        Assert.Equal(2, (await LinesAsync(id)).Count);
    }

    [Fact]
    public async Task DieuChinhTay_DongAm_TongKhopThiLuu_DongKhongHopLeKhiThieuSo()
    {
        TwoNights();
        var id = await CreateAsync();

        await SaveManualAsync(id, lines =>
        {
            lines[0].AmountBeforeTax += 500_000m;
            lines.Add(new EInvoiceLineInput
            {
                Description = "Giảm giá thoả thuận", Unit = "lần", Quantity = 1, UnitPrice = -500_000m, AmountBeforeTax = -500_000m, TaxRateType = ETaxRateType.Percent0, TaxAmount = 0m,
            });
        });
        var missing = await SaveManualAsync(id, lines => lines[1].Quantity = null, expectOk: false);

        var detail = (await _rig.Service().GetById(id, Ct)).Data;
        Assert.Equal(-500_000m, detail.Items[1].AmountBeforeTax);
        Assert.Equal(1_000_000m, detail.TotalAmount);
        Assert.Contains(missing.Issues, x => x.Code == EInvoiceRules.CodeLineInvalid && x.Message.Contains("Dòng 2", StringComparison.Ordinal));
    }

    [Fact]
    public async Task DieuChinhTay_DoiLoaiThue_TongKhopThiLuu_TongLechThiBiChan()
    {
        TwoNights();
        var id = await CreateAsync();

        var wrong = await SaveManualAsync(id, lines =>
        {
            lines[0].TaxRateType = ETaxRateType.Percent10;
            lines[0].AmountBeforeTax = 909_091m;
            lines[0].TaxAmount = 90_000m;   // 999.091 ≠ 1.000.000
        }, expectOk: false);
        Assert.Contains(wrong.Issues, x => x.Code == EInvoiceRules.CodeTotalMismatch);
        Assert.Equal(ETaxRateType.Percent0, (await _rig.Service().GetById(id, Ct)).Data.Items.Single().TaxRateType);

        await SaveManualAsync(id, lines =>
        {
            lines[0].TaxRateType = ETaxRateType.Percent10;
            lines[0].AmountBeforeTax = 909_091m;
            lines[0].TaxAmount = 90_909m;   // 1.000.000 đúng bằng tổng nguồn
        });

        var detail = (await _rig.Service().GetById(id, Ct)).Data;
        Assert.Equal(ETaxRateType.Percent10, detail.Items.Single().TaxRateType);
        Assert.Equal(1_000_000m, detail.TotalAmount);
        Assert.Contains(detail.TaxSummaries, x => x.TaxRateType == ETaxRateType.Percent10 && x.TotalTaxAmount == 90_909m);
    }
}
