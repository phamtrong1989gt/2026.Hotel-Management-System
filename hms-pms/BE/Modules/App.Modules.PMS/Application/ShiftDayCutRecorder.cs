using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// K36 (F-10-07, A-126): ghi ĐÚNG MỘT dòng <see cref="ShiftDayCut"/> cho mỗi EV-10 / EV-11 (R-10-07-2…7). Dùng chung cho <see cref="ShiftDayClosedHandler"/> và <see cref="ShiftDayReopenedHandler"/>.
/// <para>A-123 / A-126 mục 3: MOD-11 phát SAU KHI commit TX-08 ⇒ bên nhận tự mở giao dịch RIÊNG; chống lặp = tra <c>EventId</c> / (<c>HotelId</c>, <c>NightAuditLogId</c>) trong giao dịch, hai chỉ mục duy nhất
/// <c>UX_ShiftDayCut_*</c> là chốt cuối (vỡ chỉ mục ⇒ đọc lại thấy dòng ⇒ coi như đã xử lý). MỌI lỗi chỉ ghi log, KHÔNG ném — đóng / mở lại ngày đã commit và bên nhận đứng sau vẫn phải chạy.
/// KHÔNG sửa <c>Shift</c>, KHÔNG nhật ký <c>adm.Log</c>, KHÔNG <c>CommandRequest</c> (R-10-07-5, 38).</para>
/// </summary>
public sealed class ShiftDayCutRecorder
{
    private readonly IShiftDayCutRepository _dayCuts;
    private readonly IHotelContext _hotelContext;
    private readonly ITransactionExecutor _transaction;
    private readonly ILogger<ShiftDayCutRecorder> _logger;

    /// <summary>Hàm làm gì: dựng bộ ghi mốc. Tham số: repository mốc (có phạm vi khách sạn), ngữ cảnh khách sạn, bộ chạy giao dịch, log kỹ thuật. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="dayCuts">Repository <see cref="ShiftDayCut"/>.</param>
    /// <param name="hotelContext">Ngữ cảnh khách sạn của request.</param>
    /// <param name="transaction">Bộ chạy giao dịch.</param>
    /// <param name="logger">Log kỹ thuật.</param>
    public ShiftDayCutRecorder(IShiftDayCutRepository dayCuts, IHotelContext hotelContext, ITransactionExecutor transaction, ILogger<ShiftDayCutRecorder> logger)
    {
        _dayCuts = dayCuts;
        _hotelContext = hotelContext;
        _transaction = transaction;
        _logger = logger;
    }

    /// <summary>Đồng hồ (UTC+7) cho <c>CreatedDate</c> = giờ nhận; test thay được.</summary>
    public Func<DateTime> Clock { get; set; } = () => AppClock.Now;

    /// <summary>
    /// Hàm làm gì: xử lý MỘT phong bì. Tham số: <paramref name="envelope"/> — phong bì EV-10 / EV-11; <paramref name="ct"/> — token huỷ.
    /// Trả về: kết quả (<see cref="ShiftDayCutOutcome"/>). Tác dụng phụ: tối đa MỘT INSERT <c>ShiftDayCut</c> trong giao dịch riêng; log lỗi khi phong bì thiếu / khác khách sạn / lỗi kỹ thuật. Chỉ ném khi bị huỷ.
    /// </summary>
    /// <param name="envelope">Phong bì.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả xử lý.</returns>
    public async Task<ShiftDayCutOutcome> RecordAsync(ShiftDayCutEnvelope envelope, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        // R-10-07-6: thiếu mã dòng / thời điểm ⇒ KHÔNG ghi, MỘT dòng log lỗi kèm EventId, báo đã xử lý (không giao lại). Mẫu thông điệp tĩnh (R70).
        if (ShiftDayCutRules.EnvelopeError(envelope) is { } missing)
        {
            _logger.LogError("Ca nhận mốc đóng ngày: {Code} — sự kiện {EventId} thiếu {Field}, không ghi ShiftDayCut", ShiftDayCutRules.EnvelopeInvalidCode, envelope.EventId, missing);
            return ShiftDayCutOutcome.Invalid;
        }

        try
        {
            // R-10-07-39: khách sạn của phong bì phải là khách sạn của ngữ cảnh (repository có phạm vi đóng dấu HotelId theo ngữ cảnh).
            var hotelId = await _hotelContext.GetHotelIdAsync(ct);
            if (hotelId != envelope.HotelId)
            {
                _logger.LogError("Ca nhận mốc đóng ngày: {Code} — sự kiện {EventId} của khách sạn khác ngữ cảnh, không ghi ShiftDayCut", ShiftDayCutRules.HotelMismatchCode, envelope.EventId);
                return ShiftDayCutOutcome.HotelMismatch;
            }

            return await _transaction.ExecuteInTransactionAsync(async () =>
            {
                if (await ExistsAsync(envelope, ct))
                    return ShiftDayCutOutcome.Duplicate;   // R-10-07-3: gặp lại ⇒ bỏ qua, không ghi dòng thứ hai
                var row = ShiftDayCutRules.ToRow(envelope, Clock());
                await _dayCuts.AddAsync(row, ct);
                await _dayCuts.SaveChangesAsync(ct);
                return ShiftDayCutOutcome.Written;
            }, cancellationToken: ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // ITransactionExecutor đã rollback và TRẢ bộ theo dõi (dòng Added bị tách) — lần lưu sau của cùng request (bên nhận đứng sau) không mang dòng này.
            // Hai lệnh cùng sự kiện chạy song song: lệnh thua vỡ chỉ mục duy nhất ⇒ đọc lại thấy dòng ⇒ đã xử lý (R-10-07-3).
            if (await ExistsAfterFailureAsync(envelope))
            {
                _logger.LogInformation("Ca nhận mốc đóng ngày: sự kiện {EventId} đã được ghi bởi lượt khác — bỏ qua", envelope.EventId);
                return ShiftDayCutOutcome.Duplicate;
            }
            _logger.LogError(ex, "Ca nhận mốc đóng ngày: sự kiện {EventId} lỗi khi ghi ShiftDayCut — đã bỏ qua (chờ outbox A-55 để giao lại)", envelope.EventId);
            return ShiftDayCutOutcome.Failed;
        }
    }

    private Task<bool> ExistsAsync(ShiftDayCutEnvelope envelope, CancellationToken ct)
    {
        var eventId = envelope.EventId;
        var logId = envelope.NightAuditLogId!.Value;
        return _dayCuts.AnyAsync(x => x.EventId == eventId || x.NightAuditLogId == logId, ct);
    }

    private async Task<bool> ExistsAfterFailureAsync(ShiftDayCutEnvelope envelope)
    {
        try
        {
            return await ExistsAsync(envelope, CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Ca nhận mốc đóng ngày: không đọc lại được mốc của sự kiện {EventId}", envelope.EventId);
            return false;
        }
    }
}
