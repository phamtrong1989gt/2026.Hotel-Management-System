using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>Phản hồi dùng chung của hai dịch vụ hoá đơn điện tử: từ chối kèm mã, và phát lại <c>RequestId</c> với câu <c>ERR-DUP</c> (hai bảng lỗi F-09-04 / F-09-05).</summary>
public static class EInvoiceResponses
{
    /// <summary>
    /// Hàm làm gì: phản hồi từ chối (KHÔNG lưu theo <c>RequestId</c>) mang câu, ô đặt lỗi và mã ở <c>Data.ResultCode</c>. Tham số: <paramref name="error"/> — lỗi. Trả về: phản hồi lỗi. Tác dụng phụ: không.
    /// </summary>
    /// <typeparam name="TResult">DTO kết quả.</typeparam>
    /// <param name="error">Lỗi.</param>
    /// <returns>Phản hồi.</returns>
    public static APIResponse<TResult> Reject<TResult>(EInvoiceInputError error) where TResult : class, ICommandRequestResult, new()
    {
        var response = APIResponseWith<TResult>.WithMessage(false, error.Message, error.Field);
        response.Data = new TResult { ResultCode = error.Code };
        return response;
    }

    /// <summary>
    /// Hàm làm gì: từ chối nghiệp vụ dựng TRONG giao dịch ghi — tra <c>RequestId</c> LẦN NỮA trước khi trả, vì lần gửi song song cùng mã có thể vừa ghi xong (chính dữ liệu nó ghi khiến lần này bị từ chối).
    /// Tham số: <paramref name="response"/> — phản hồi của giao dịch; <paramref name="replay"/> — hàm tra lại dùng chung. Trả về: phản hồi thành công giữ nguyên; bị từ chối mà đã có kết quả lưu thì trả kết quả đó. Tác dụng phụ: một lần đọc khi bị từ chối.
    /// </summary>
    /// <typeparam name="TResult">DTO kết quả.</typeparam>
    /// <param name="response">Phản hồi của giao dịch.</param>
    /// <param name="replay">Hàm tra lại.</param>
    /// <returns>Phản hồi trả cho người gọi.</returns>
    public static async Task<APIResponse<TResult>> UnlessReplayedAsync<TResult>(APIResponse<TResult> response, Func<Task<APIResponse<TResult>?>> replay)
        => response.Status ? response : await replay() ?? response;

    /// <summary>
    /// Hàm làm gì: tra <c>RequestId</c> bằng <see cref="CommandRequestGuard"/>; kết quả cũ đã Thành công được gắn câu <c>ERR-DUP</c>. Tham số: bộ chống gửi trùng, mã, câu ERR-STATE dự phòng, hàm dựng lại phần không lưu, token huỷ.
    /// Trả về: <c>null</c> khi chưa có. Tác dụng phụ: đọc CSDL.
    /// </summary>
    /// <typeparam name="TResult">DTO kết quả.</typeparam>
    /// <param name="guard">Bộ chống gửi trùng.</param>
    /// <param name="requestId">Mã ý định.</param>
    /// <param name="stateFallback">Câu ERR-STATE dự phòng.</param>
    /// <param name="rebuild">Dựng lại phần không lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Phản hồi phát lại hoặc null.</returns>
    public static async Task<APIResponse<TResult>?> ReplayAsync<TResult>(
        CommandRequestGuard guard, string requestId, string stateFallback, Func<TResult, Task>? rebuild, CancellationToken ct) where TResult : class, ICommandRequestResult, new()
    {
        var replay = await guard.ReplayAsync(requestId, stateFallback, rebuild, ct);
        if (replay is { Status: true })
            replay.Message = EInvoiceCodes.MsgDuplicate;
        return replay;
    }
}
