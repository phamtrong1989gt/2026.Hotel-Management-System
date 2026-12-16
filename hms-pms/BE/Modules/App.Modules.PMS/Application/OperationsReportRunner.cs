using App.Modules.PMS.Domain.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Khung chạy MỘT lệnh đọc của Báo cáo vận hành, dùng chung cho <see cref="OperationsReportService"/> và <see cref="OperationsReportOverviewService"/>: trần 60 giây (R-15-05-42,
/// R-15-10-20), đổi lỗi nghiệp vụ / quá hạn / lỗi truy vấn thành phản hồi (không trả số nào), ghi log máy chủ (không phải nhật ký thao tác).
/// </summary>
internal static class OperationsReportRunner
{
    /// <summary>
    /// Hàm làm gì: chạy thân lệnh với trần thời gian và bộ bắt lỗi chung.
    /// Tham số: log, ngữ cảnh khách sạn (chỉ để ghi mã khách sạn vào log), tên lệnh, thân lệnh, token của yêu cầu, bộ lọc để ghi log.
    /// Trả về: kết quả của thân; lỗi nghiệp vụ ⇒ thông điệp (kèm ô nếu có); quá hạn / lỗi truy vấn ⇒ «Lỗi tính báo cáo, vui lòng thử lại.».
    /// Tác dụng phụ: ghi log máy chủ khi lỗi.
    /// </summary>
    public static async Task<APIResponse<T>> RunAsync<T>(ILogger logger, IHotelContext hotelContext, string operation, Func<CancellationToken, Task<APIResponse<T>>> body, CancellationToken ct,
        object? filter = null)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(OperationsReportRules.QueryTimeout);
        try
        {
            return await body(timeout.Token);
        }
        catch (OperationsReportException ex)
        {
            if (ex.Code == OperationsReportRules.CodeReportFailed)
            {
                logger.LogWarning("Báo cáo vận hành lỗi phép kiểm {Check} — {Operation}, khách sạn {HotelId}, bộ lọc {Filter}", ex.Field, operation, await HotelForLogAsync(hotelContext), OperationsReportRules.LogFilter(filter));
                return APIResponseWith<T>.WithMessage(false, ex.Message);
            }

            return APIResponseWith<T>.WithMessage(false, ex.Message, ex.Field);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("Báo cáo vận hành quá {Seconds} giây — {Operation}, khách sạn {HotelId}, bộ lọc {Filter}", OperationsReportRules.QueryTimeout.TotalSeconds, operation, await HotelForLogAsync(hotelContext), OperationsReportRules.LogFilter(filter));
            return APIResponseWith<T>.WithMessage(false, OperationsReportRules.MsgReportFailed);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not HotelAccessDeniedException and not HotelContextRequiredException)
        {
            logger.LogError(ex, "Báo cáo vận hành lỗi truy vấn — {Operation}, khách sạn {HotelId}, bộ lọc {Filter}", operation, await HotelForLogAsync(hotelContext), OperationsReportRules.LogFilter(filter));
            return APIResponseWith<T>.WithMessage(false, OperationsReportRules.MsgReportFailed);
        }
    }

    /// <summary>Hàm làm gì: mã khách sạn của vai trò cho dòng log máy chủ; không đọc được ⇒ null (log không được làm hỏng phản hồi lỗi). Tác dụng phụ: đọc ngữ cảnh khách sạn (đã nạp sẵn).</summary>
    private static async Task<int?> HotelForLogAsync(IHotelContext hotelContext)
    {
        try
        {
            return await hotelContext.GetHotelIdAsync(CancellationToken.None);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return null;
        }
    }
}
