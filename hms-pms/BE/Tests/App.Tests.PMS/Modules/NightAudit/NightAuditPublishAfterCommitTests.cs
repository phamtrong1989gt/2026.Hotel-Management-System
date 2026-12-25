using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Persistence;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PTCore.Persistence.Base;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>
/// EV-10 / EV-11 phát SAU commit KHÔNG được gắn với token của yêu cầu (R-11-02-45, R-11-03-25; A-123(1)): client đóng tab ngay sau khi ngày đã đóng / mở lại ⇒ token huỷ ⇒
/// <c>InProcessEventPublisher</c> dừng trước bên nhận đầu tiên (<c>ThrowIfCancellationRequested</c>), lỗi bị nuốt ⇒ KHÔNG ghi <c>ShiftDayCut</c> mà màn vẫn «Đã đóng».
/// Các test dùng bộ phát THẬT (<see cref="InProcessEventPublisher"/>) + bên nhận THẬT (<see cref="ShiftDayClosedHandler"/> / <see cref="ShiftDayReopenedHandler"/> → <c>ShiftDayCut</c>);
/// token bị huỷ ngay sau commit bằng <see cref="CancelAfterCommitTransactionExecutor"/>.
/// Đột biến đã chạy (2026-12-23, sửa tạm trên cây làm việc rồi khôi phục nguyên văn): trả lại <c>_events.PublishAsync(@event, ct)</c> với <c>ct</c> của yêu cầu ở <c>PublishAfterCommitAsync</c> ⇒ cả hai ca đỏ.
/// </summary>
public sealed class NightAuditPublishAfterCommitTests : IDisposable
{
    private readonly NightAuditCloseRig _rig = new();
    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    /// <inheritdoc />
    public void Dispose()
    {
        _cache.Dispose();
        _rig.Dispose();
    }

    /// <summary>Gắn bộ phát thật + hai bên nhận ShiftDayCut (cùng DbContext / khách sạn của yêu cầu) vào bộ phát ghi lại của yêu cầu.</summary>
    private void WireRealPublisher(NightAuditCloseRequest request)
    {
        var recorder = new ShiftDayCutRecorder(new ShiftDayCutRepository(request.Db, _cache, request.Hotel), request.Hotel, new TransactionExecutor(request.Db), NullLogger<ShiftDayCutRecorder>.Instance);
        var services = new ServiceCollection();
        services.AddScoped<IEventHandler<NightAuditClosedEvent>>(_ => new ShiftDayClosedHandler(recorder));
        services.AddScoped<IEventHandler<NightAuditReopenedEvent>>(_ => new ShiftDayReopenedHandler(recorder));
        request.Events.Inner = new InProcessEventPublisher(services.BuildServiceProvider(), NullLogger<InProcessEventPublisher>.Instance);
    }

    private long Cuts() => _rig.Count("SELECT COUNT(*) FROM \"ShiftDayCut\"");

    [Fact]
    public async Task DongNgay_YeuCauBiHuySauCommit_BenNhanEV10VanChay_GhiShiftDayCut_TokenKhongBiHuy()
    {
        using var cancellation = new CancellationTokenSource();
        var request = _rig.Request(cancelAfterCommit: cancellation);
        WireRealPublisher(request);

        var result = await request.Service.CloseDay(_rig.Close(), cancellation.Token);

        cancellation.IsCancellationRequested.Should().BeTrue("giả client đóng tab SAU commit");
        result.Status.Should().BeTrue(result.Message);
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today.AddDays(1));
        request.Events.Events.Should().ContainSingle(x => x.Event is NightAuditClosedEvent && !x.InTransaction);
        request.Events.Tokens.Single().IsCancellationRequested.Should().BeFalse("phát sau commit không dùng token của yêu cầu");
        Cuts().Should().Be(1, "bên nhận EV-10 (ShiftDayClosedHandler) phải ghi mốc Close dù yêu cầu đã bị huỷ");
        _rig.Count($"SELECT COUNT(*) FROM \"ShiftDayCut\" WHERE NightAuditLogId = {result.Data.LogId}").Should().Be(1);
    }

    [Fact]
    public async Task MoLaiNgay_YeuCauBiHuySauCommit_BenNhanEV11VanChay_GhiShiftDayCut_TokenKhongBiHuy()
    {
        _rig.ReopenHours(null);
        var closed = await _rig.Request().Service.CloseDay(_rig.Close("close-for-reopen"));
        closed.Status.Should().BeTrue(closed.Message);
        var preview = (await _rig.Request().Service.PreviewReopen(new NightAuditIssueQuery())).Data;
        Cuts().Should().Be(0, "chưa nối bên nhận ở bước Đóng ngày");

        using var cancellation = new CancellationTokenSource();
        var request = _rig.Request(cancelAfterCommit: cancellation);
        WireRealPublisher(request);
        var result = await request.Service.ReopenDay(
            new ReopenDayCommand { ExpectedDate = preview.BusinessDate, ExpectedLogId = preview.ExpectedLogId, RequestId = "reopen-cancelled", Note = "nhập nhầm tiền phòng" }, cancellation.Token);

        cancellation.IsCancellationRequested.Should().BeTrue("giả client đóng tab SAU commit");
        result.Status.Should().BeTrue(result.Message);
        _rig.BusinessDate().Should().Be(NightAuditCloseRig.Today);
        request.Events.Events.Should().ContainSingle(x => x.Event is NightAuditReopenedEvent && !x.InTransaction);
        request.Events.Tokens.Single().IsCancellationRequested.Should().BeFalse("phát sau commit không dùng token của yêu cầu");
        Cuts().Should().Be(1, "bên nhận EV-11 (ShiftDayReopenedHandler) phải ghi mốc Reopen dù yêu cầu đã bị huỷ");
    }
}
