using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Tests.PMS.Modules.Folio;
using Moq;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Modules.EInvoice;

/// <summary>
/// Lượt phát hành BỊ NGẮT GIỮA CHỪNG không được gửi lại mù (R-09-02-45, 46; EInvoice decisions #57 — review độc lập 2026-12-25 mục G-2).
/// Trước bản sửa: «đã thử» chỉ dựa vào số lần thử và log nhà cung cấp, mà log ghi SAU cuộc gọi bằng token của request ⇒ người dùng đóng tab / máy chủ dừng giữa cuộc gọi thì hoá đơn còn
/// «Đã ký», số lần thử 0, log trống; sau 5 phút bấm «Phát hành» là GỬI LẠI nguyên hoá đơn — nhà cung cấp không tự chống trùng thì ra hai hoá đơn cho một bill.
/// Rig: hoá đơn nháp lập qua dịch vụ rồi đưa về «Đã ký» bằng SQL (không đi qua lệnh Ký); nhà cung cấp là <see cref="EInvoiceScriptedAdapter"/>.
/// Đột biến chạy trên BẢN SAO ngoài cây git — xem dòng FIX 2026-12-25 ở <c>_session/history.md</c>.
/// </summary>
public sealed class EInvoiceIssueInterruptedTests : IDisposable
{
    private const string RequestKey = "REQ-INTERRUPTED-1";
    private readonly EInvoiceServiceRig _rig = new();
    private readonly EInvoiceScriptedAdapter _adapter = new();
    private readonly int _config;

    public EInvoiceIssueInterruptedTests()
    {
        _config = _rig.Base.SeedRaw("EInvoiceProviderConfig", ("HotelId", 1), ("ProviderCode", EInvoiceScriptedAdapter.Code), ("TemplateNo", "1"), ("SeriesSymbol", "C26TAA"),
            ("ApiEndpoint", "https://provider.invalid"), ("IsActive", 1), ("EffectiveFrom", "2026-01-01 00:00:00"), ("EnvironmentLabel", (int)EInvoiceEnvironment.Thu),
            ("CreatedDate", "2026-01-01 00:00:00"), ("CreatedUser", 0));
    }

    public void Dispose() => _rig.Dispose();

    private static CancellationToken Ct => CancellationToken.None;

    private static string Text(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Hoá đơn «Đã ký» của cấu hình giả. <paramref name="startedMinutesAgo"/> có giá trị ⇒ còn mốc <c>IssueStartedAt</c> từ ngần ấy phút trước + mã yêu cầu <see cref="RequestKey"/> (lượt trước đã giữ chỗ), số lần thử 0, không log.</summary>
    private async Task<int> SignedAsync(double? startedMinutesAgo = null)
    {
        _rig.Night(FolioRig.Today.AddDays(-2));
        _rig.Night(FolioRig.Today.AddDays(-1));
        var draft = await _rig.Service().CreateDraft(new CreateEInvoiceDraftCommand
        {
            RequestId = _rig.NextRequestId(), Bills = [_rig.Bill()], Buyer = EInvoiceServiceRig.Company(),
            InvoiceType = EInvoiceType.GTGT, HasTaxAuthorityCode = true, PaymentMethod = EPaymentMethodType.TienMat, LinesMerged = false,
        }, Ct);
        Assert.True(draft.Status, draft.Message);
        var id = Assert.Single(draft.Data!.InvoiceIds);
        var marker = startedMinutesAgo is { } minutes ? $", IssueStartedAt = '{Text(AppClock.Now.AddMinutes(-minutes))}', IssueRequestId = '{RequestKey}'" : string.Empty;
        _rig.Base.Execute($"UPDATE \"EInvoice\" SET Status = {(int)EInvoiceStatus.Signed}, ProviderConfigId = {_config}, TemplateNo = '1', SeriesSymbol = 'C26TAA'{marker} WHERE Id = {id}");
        return id;
    }

    private Task<APIResponse<EInvoiceWriteResultDTO>> IssueAsync(int id, bool? manual = null, CancellationToken ct = default)
        => _rig.Service(_adapter).Issue(new EInvoiceIssueCommand { RequestId = _rig.NextRequestId(), Id = id, ManualReconcileConfirmed = manual }, ct);

    private long Status(int id) => _rig.Base.Count($"SELECT Status FROM \"EInvoice\" WHERE Id = {id}");

    private long Where(int id, string condition) => _rig.Base.Count($"SELECT COUNT(*) FROM \"EInvoice\" WHERE Id = {id} AND {condition}");

    private long ProviderLogs(int id, EInvoiceProviderLogAction action) => _rig.Base.Count($"SELECT COUNT(*) FROM \"EInvoiceProviderLog\" WHERE EInvoiceId = {id} AND Action = {(int)action}");

    // ─────────────── Luật thuần ───────────────

    [Fact]
    public void LuatThuan_MocCuHonThoiGianGiu_LaBiNgat_ConTrongThoiGianGiu_LaDangChay()
    {
        var now = new DateTime(2026, 12, 25, 10, 0, 0);
        Assert.False(EInvoiceRules.IssueInterrupted(null, now));
        Assert.False(EInvoiceRules.IssueInterrupted(now.AddMinutes(-4).AddSeconds(-59), now));
        Assert.True(EInvoiceRules.IssueInterrupted(now - EInvoiceRules.IssueHold, now));
        Assert.True(EInvoiceRules.IssueInterrupted(now.AddDays(-1), now));
    }

    // ─────────────── Lượt trước bị ngắt: KHÔNG gửi mù ───────────────

    [Fact]
    public async Task LuotTruocBiNgat_TraCuuThayDaPhatHanh_GhiIssued_KhongGuiLai()
    {
        var id = await SignedAsync(startedMinutesAgo: 10);
        _adapter.QueryState = EInvoiceQueryState.Issued;

        var result = await IssueAsync(id);

        Assert.True(result.Status, result.Message);
        Assert.Equal(0, _adapter.SignCalls);   // nhà cung cấp ĐÃ có hoá đơn của lượt bị ngắt ⇒ không gửi lần hai
        Assert.Equal(1, _adapter.QueryCalls);
        Assert.Equal((long)EInvoiceStatus.Issued, Status(id));
        Assert.Equal(1, Where(id, "IssueStartedAt IS NULL AND IssueUnknownResult = 0 AND InvoiceNumber IS NOT NULL"));
    }

    [Fact]
    public async Task LuotTruocBiNgat_TraCuuChuaCo_GuiLaiDungMotLan_CungMaYeuCau()
    {
        var id = await SignedAsync(startedMinutesAgo: 10);
        _adapter.QueryState = EInvoiceQueryState.NotFound;

        var result = await IssueAsync(id);

        Assert.True(result.Status, result.Message);
        Assert.Equal(1, _adapter.QueryCalls);   // tra cứu TRƯỚC
        Assert.Equal([RequestKey], _adapter.SignedRequestIds);   // gửi lại bằng CÙNG IssueRequestId để nhà cung cấp chống trùng được
        Assert.Equal((long)EInvoiceStatus.Issued, Status(id));
        Assert.Contains(_rig.LogLines(), x => x.Contains(EInvoiceRules.InterruptedIssueLog));
    }

    [Fact]
    public async Task LuotTruocBiNgat_KhongTraCuuDuoc_ChanToiKhiTick_TickRoiMoiGui()
    {
        var id = await SignedAsync(startedMinutesAgo: 10);
        _adapter.Capabilities = _adapter.Capabilities with { SupportsQuery = false };

        var blocked = await IssueAsync(id);

        Assert.False(blocked.Status);
        Assert.Equal(EInvoiceRules.CodeReconcileRequired, blocked.Data!.ResultCode);
        Assert.Equal(0, _adapter.SignCalls);
        Assert.Equal(1, Where(id, $"Status = {(int)EInvoiceStatus.Signed} AND IssueStartedAt IS NOT NULL AND IssueAttemptCount = 0"));   // từ chối TRƯỚC khi giữ chỗ ⇒ mốc cũ còn nguyên, lần sau vẫn bị chặn

        Assert.Equal(EInvoiceRules.CodeReconcileRequired, (await IssueAsync(id)).Data!.ResultCode);
        Assert.Equal(0, _adapter.SignCalls);

        var confirmed = await IssueAsync(id, manual: true);

        Assert.True(confirmed.Status, confirmed.Message);
        Assert.Equal(1, _adapter.SignCalls);
        Assert.Equal((long)EInvoiceStatus.Issued, Status(id));
        Assert.Contains(_rig.LogLines(), x => x.Contains(EInvoiceRules.ManualReconcileLog));   // tick được DÙNG ⇒ có dòng nhật ký (R-09-02-21)
        Assert.Contains(_rig.LogLines(), x => x.Contains(EInvoiceRules.InterruptedIssueLog));
        Assert.Contains(_rig.LogLines(), x => x == "Kết quả chưa rõ: Không → Có");
    }

    [Fact]
    public async Task LuotTruocBiNgat_TraCuuDangXuLy_GiuCoChuaRo_LanSauVanTraCuuKhongGuiMu()
    {
        var id = await SignedAsync(startedMinutesAgo: 10);
        _adapter.QueryState = EInvoiceQueryState.Processing;

        var first = await IssueAsync(id);

        Assert.Equal(EInvoiceRules.CodeProviderProcessing, first.Data!.ResultCode);
        Assert.Equal(1, Where(id, $"Status = {(int)EInvoiceStatus.Signed} AND IssueStartedAt IS NULL AND IssueUnknownResult = 1 AND IssueAttemptCount = 0"));   // mốc đã xoá nhưng dấu «chưa rõ» CÒN

        var second = await IssueAsync(id);

        Assert.Equal(EInvoiceRules.CodeProviderProcessing, second.Data!.ResultCode);
        Assert.Equal(2, _adapter.QueryCalls);
        Assert.Equal(0, _adapter.SignCalls);   // số lần thử 0, log Ký trống, mốc trống — chỉ cờ chưa rõ giữ cho lượt này không gửi mù

        _adapter.QueryState = EInvoiceQueryState.NotFound;
        var third = await IssueAsync(id);

        Assert.True(third.Status, third.Message);
        Assert.Equal([RequestKey], _adapter.SignedRequestIds);
        Assert.Equal(1, Where(id, $"Status = {(int)EInvoiceStatus.Issued} AND IssueUnknownResult = 0"));
    }

    [Fact]
    public async Task LuotTruocBiNgat_ChuaCoLog_HanKhoaChongTrungTinhTuMocCu_QuaHanThiDoiTick()
    {
        var id = await SignedAsync(startedMinutesAgo: 4 * 24 * 60);   // lượt bị ngắt từ 4 ngày trước, khoá chống trùng của nhà cung cấp chỉ 3 ngày
        _adapter.Capabilities = _adapter.Capabilities with { DedupWindow = TimeSpan.FromDays(3) };

        var result = await IssueAsync(id);

        Assert.Equal(EInvoiceRules.CodeReconcileRequired, result.Data!.ResultCode);
        Assert.Equal(0, _adapter.QueryCalls);   // tra theo mã yêu cầu đã hết hạn ⇒ «Chưa có» không còn đáng tin, không dùng để cho gửi lại
        Assert.Equal(0, _adapter.SignCalls);
    }

    [Fact]
    public async Task MocVuaQuaHanGiuaLanDocVaLucKhoa_TuChoiNhuDangPhatHanh_KhongGuiMu()
    {
        var id = await SignedAsync();
        var service = _rig.Service(_adapter);
        // Bản đọc TRƯỚC khoá chưa thấy mốc; tới lúc khoá thì đã có mốc cũ (một lượt khác giữ chỗ rồi đứt) ⇒ lượt này chưa lập kế hoạch đối soát.
        _rig.LastRowLock.Setup(x => x.LockInvoicesAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns((IReadOnlyCollection<int> ids, TimeSpan _, CancellationToken _) =>
            {
                _rig.Base.Execute($"UPDATE \"EInvoice\" SET IssueStartedAt = '{Text(AppClock.Now.AddMinutes(-10))}', IssueRequestId = '{RequestKey}' WHERE Id = {id}");
                return Task.FromResult(ids.Count);
            });

        var result = await service.Issue(new EInvoiceIssueCommand { RequestId = _rig.NextRequestId(), Id = id }, Ct);

        Assert.Equal(EInvoiceRules.CodeIssueInProgress, result.Data!.ResultCode);
        Assert.Equal(0, _adapter.SignCalls);
        Assert.Equal(0, _adapter.QueryCalls);
        Assert.Equal(1, Where(id, $"Status = {(int)EInvoiceStatus.Signed} AND IssueUnknownResult = 0"));   // không ghi gì: lần bấm sau thấy mốc cũ và đi nhánh đối soát
    }

    // ─────────────── Hành vi cũ giữ nguyên ───────────────

    [Fact]
    public async Task MocConTrongThoiGianGiu_DangPhatHanh_KhongGoiNhaCungCap()
    {
        var id = await SignedAsync(startedMinutesAgo: 1);

        var result = await IssueAsync(id);

        Assert.Equal(EInvoiceRules.CodeIssueInProgress, result.Data!.ResultCode);   // lượt khác đang chạy, KHÔNG phải «bị ngắt»: không đòi đối soát
        Assert.Equal(0, _adapter.SignCalls);
        Assert.Equal(0, _adapter.QueryCalls);
        Assert.Equal(1, Where(id, "IssueUnknownResult = 0"));
    }

    [Fact]
    public async Task PhatHanhLanDau_KhongCoMoc_GuiThang_KhongTraCuu()
    {
        var id = await SignedAsync();

        var result = await IssueAsync(id);

        Assert.True(result.Status, result.Message);
        Assert.Equal(1, _adapter.SignCalls);
        Assert.Equal(0, _adapter.QueryCalls);   // R-09-02-19: lần phát hành đầu không cần tra cứu
        Assert.Equal((long)EInvoiceStatus.Issued, Status(id));
        Assert.Equal(1, ProviderLogs(id, EInvoiceProviderLogAction.Sign));
    }

    // ─────────────── Đã giữ chỗ thì không theo token huỷ của request ───────────────

    [Fact]
    public async Task DaGiuCho_NguoiDungDongTabGiuaCuocGoi_VanGhiLogVaKetQua()
    {
        var id = await SignedAsync();
        using var request = new CancellationTokenSource();
        _adapter.BeforeSignReturns = request.Cancel;   // request bị huỷ ĐÚNG LÚC nhà cung cấp đã nhận và sắp trả lời

        var result = await IssueAsync(id, ct: request.Token);

        Assert.True(result.Status, result.Message);
        Assert.False(_adapter.LastSignToken.CanBeCanceled);   // cuộc gọi không mang token của request
        Assert.Equal(1, ProviderLogs(id, EInvoiceProviderLogAction.Sign));   // trước bản sửa: ghi log ném OperationCanceled ⇒ log trống
        Assert.Equal(1, Where(id, $"Status = {(int)EInvoiceStatus.Issued} AND IssueStartedAt IS NULL AND IssueAttemptCount = 1"));
    }
    // ─────────────── Lượt hỏng TRƯỚC lệnh gửi đầu tiên: nhả mốc ───────────────

    /// <summary>Làm bước dựng ngữ cảnh nhà cung cấp (đọc bảng giá trị cấu hình — chỉ chạy SAU khi giữ chỗ) ném lỗi CSDL, rồi trả lại như cũ.</summary>
    private void BreakProviderContext(bool broken)
        => _rig.Base.Execute(broken
            ? "ALTER TABLE \"EInvoiceProviderConfigValue\" RENAME TO \"EInvoiceProviderConfigValue_off\""
            : "ALTER TABLE \"EInvoiceProviderConfigValue_off\" RENAME TO \"EInvoiceProviderConfigValue\"");

    [Fact]
    public async Task DaGiuCho_HongTruocKhiGui_NhaMoc_LanBamSauGuiThangKhongDoiDoiSoat()
    {
        var id = await SignedAsync();
        BreakProviderContext(true);

        var failed = await IssueAsync(id);

        Assert.False(failed.Status);
        Assert.Equal(0, _adapter.SignCalls);
        Assert.Equal(1, Where(id, $"Status = {(int)EInvoiceStatus.Signed} AND IssueStartedAt IS NULL AND IssueUnknownResult = 0 AND IssueAttemptCount = 0"));   // chưa gửi gì ⇒ mốc được nhả, không để lại dấu «chưa rõ»
        Assert.Contains(_rig.LogLines(), x => x.StartsWith("IssueInvoiceAborted", StringComparison.Ordinal));

        BreakProviderContext(false);
        var retried = await IssueAsync(id);

        Assert.True(retried.Status, retried.Message);
        Assert.Equal(1, _adapter.SignCalls);
        Assert.Equal(0, _adapter.QueryCalls);   // không bị coi là «lượt trước bị ngắt»: không tra cứu, không đòi tick
        Assert.Equal((long)EInvoiceStatus.Issued, Status(id));
    }

    [Fact]
    public async Task LuotTruocBiNgat_LuotNayHongTruocKhiGui_NhaMocNhungGiuCoChuaRo()
    {
        var id = await SignedAsync(startedMinutesAgo: 10);
        BreakProviderContext(true);

        var failed = await IssueAsync(id);

        Assert.False(failed.Status);
        Assert.Equal(1, Where(id, $"Status = {(int)EInvoiceStatus.Signed} AND IssueStartedAt IS NULL AND IssueUnknownResult = 1"));   // mốc của lượt NÀY được nhả; dấu «chưa rõ» của lượt TRƯỚC còn nguyên

        BreakProviderContext(false);
        var retried = await IssueAsync(id);

        Assert.True(retried.Status, retried.Message);
        Assert.Equal(1, _adapter.QueryCalls);   // vẫn tra cứu trước khi gửi
        Assert.Equal([RequestKey], _adapter.SignedRequestIds);
    }

    // ─────────────── Kết quả của lần gửi sau lượt bị ngắt ───────────────

    [Fact]
    public async Task LuotTruocBiNgat_GuiLaiBiTuChoiRo_XoaCoChuaRo_TinhMotLanThu()
    {
        var id = await SignedAsync(startedMinutesAgo: 10);
        _adapter.SignOutcome = EInvoiceAdapterOutcome.Rejected;

        var result = await IssueAsync(id);

        Assert.Equal(EInvoiceRules.CodeProviderRejected, result.Data!.ResultCode);
        Assert.Equal(1, Where(id, $"Status = {(int)EInvoiceStatus.Signed} AND IssueStartedAt IS NULL AND IssueUnknownResult = 0 AND IssueAttemptCount = 1"));   // nhà cung cấp đã trả lời dứt khoát ⇒ hết «chưa rõ»
    }

    [Fact]
    public async Task LuotTruocBiNgat_GuiLaiKhongRoKetQua_GiuCoChuaRo()
    {
        var id = await SignedAsync(startedMinutesAgo: 10);
        _adapter.SignOutcome = EInvoiceAdapterOutcome.Unknown;

        var result = await IssueAsync(id);

        Assert.Equal(EInvoiceRules.CodeProviderUnknown, result.Data!.ResultCode);
        Assert.Equal(1, Where(id, $"Status = {(int)EInvoiceStatus.Signed} AND IssueStartedAt IS NULL AND IssueUnknownResult = 1 AND IssueAttemptCount = 1"));
    }

    [Fact]
    public async Task DaGiuCho_NguoiDungDongTabGiuaLucTraCuu_VanGhiLogVaKetQua()
    {
        var id = await SignedAsync(startedMinutesAgo: 10);
        _adapter.QueryState = EInvoiceQueryState.Issued;
        using var request = new CancellationTokenSource();
        _adapter.BeforeQueryReturns = request.Cancel;

        var result = await IssueAsync(id, ct: request.Token);

        Assert.True(result.Status, result.Message);
        Assert.Equal(1, ProviderLogs(id, EInvoiceProviderLogAction.Query));
        Assert.Equal(1, Where(id, $"Status = {(int)EInvoiceStatus.Issued} AND IssueStartedAt IS NULL AND IssueUnknownResult = 0"));
        Assert.Equal(0, _adapter.SignCalls);
    }
}
