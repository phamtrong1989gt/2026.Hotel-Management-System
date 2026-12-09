using System.Diagnostics;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// GATE-11 (MOD-03 làm chủ — F-03-05 R-03-05-5…8, F-03-07 R-03-07-8…10): chạy LẦN LƯỢT mọi <see cref="ICustomerGateCheck"/> đã đăng ký (cùng DbContext / giao dịch của nơi gọi — không chạy song song), gộp vướng.
/// Thời hạn cả lần chạy = CF-31 (<c>Hotel.GateRunTimeoutSeconds</c>, trống = 60): bên đăng ký chưa xong khi hết ⇒ vướng CHẶN <c>QUA_THOI_GIAN</c>; bên đăng ký ném lỗi ⇒ vướng CHẶN <c>KIEM_TRA_LOI</c> (fail-closed) [AI-PROPOSED].
/// Kiểm sẵn của chủ cổng (lý do) do dịch vụ kiểm như lỗi ô TRƯỚC khi gọi cổng (decisions #39).
/// </summary>
public sealed class CustomerGate : ICustomerGate
{
    private readonly IReadOnlyList<ICustomerGateCheck> _checks;
    private readonly IHotelContext _hotelContext;
    private readonly IHotelRepository _hotels;
    private readonly ILogger<CustomerGate> _logger;

    /// <summary>Hàm làm gì: dựng cổng từ các bên đăng ký DI. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="checks">Bên đăng ký.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn.</param>
    /// <param name="hotels">Repository khách sạn (CF-12, CF-31).</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public CustomerGate(IEnumerable<ICustomerGateCheck> checks, IHotelContext hotelContext, IHotelRepository hotels, ILogger<CustomerGate> logger)
    {
        _checks = checks.OrderBy(x => x.Source, StringComparer.Ordinal).ToList();
        _hotelContext = hotelContext;
        _hotels = hotels;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<CustomerGateResultDTO> RunAsync(ECustomerGateOperation operation, IReadOnlyList<int> customerIds, bool isBatch, CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        var hotel = await _hotels.GetByIdAsync(hotelId, cancellationToken: ct);
        var total = TimeSpan.FromSeconds(hotel?.GateRunTimeoutSeconds ?? HotelDefaults.GateRunTimeoutSeconds);
        var request = new CustomerGateRequest
        {
            Operation = operation,
            HotelId = hotelId,
            CustomerIds = customerIds,
            IsBatch = isBatch,
            CheckTimeoutSeconds = hotel?.GateCheckTimeoutSeconds ?? 15,
        };

        var result = new CustomerGateResultDTO { Operation = operation };
        var clock = Stopwatch.StartNew();
        foreach (var check in _checks)
        {
            var remaining = total - clock.Elapsed;
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero);
            try
            {
                cts.Token.ThrowIfCancellationRequested();
                var outcome = await check.CheckAsync(request, cts.Token);
                result.Issues.AddRange(outcome.Issues.Where(x => customerIds.Contains(x.CustomerId)));
                if (outcome.Truncated)
                    result.TruncatedSources.Add(check.Source);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                _logger.LogWarning("GATE-11 {Source} quá thời hạn CF-31 ({Seconds} giây)", check.Source, total.TotalSeconds);
                result.Issues.AddRange(customerIds.Select(id => Issue(id, check.Source, CustomerErasureRules.CodeTimeout, CustomerErasureRules.MsgTimeout)));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "GATE-11 {Source} lỗi khi kiểm", check.Source);
                result.Issues.AddRange(customerIds.Select(id => Issue(id, check.Source, CustomerErasureRules.CodeCheckFailed, CustomerErasureRules.MsgCheckFailed)));
            }
        }

        foreach (var issue in result.Issues)
            issue.LevelName = issue.Level.ToDisplayName();
        result.HasBlocking = result.Issues.Any(x => x.Level == ECustomerGateLevel.Block);
        return result;
    }

    private static CustomerGateIssueDTO Issue(int customerId, string source, string code, string message)
        => new() { CustomerId = customerId, Source = source, Code = code, Message = message, Level = ECustomerGateLevel.Block };
}
