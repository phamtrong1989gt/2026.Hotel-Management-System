using App.Modules.PMS.Application.DTO;
using Microsoft.Extensions.Logging;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần GHI TRANH CHẤP của <see cref="ServiceService"/> (A-140 C2 / C3 + A-141; dev chốt theo đề xuất reviewer 2026-12-03 — A-142): dịch lỗi ghi khi khoá lạc quan <c>UpdatedDate</c> chạm 0 dòng
/// (hàng còn ⇒ ERR-STATE, hàng mất ⇒ «Dữ liệu không tồn tại») và khi giao dịch SERIALIZABLE bị chọn làm nạn nhân bế tắc 1205 (⇒ <see cref="ResponseMessages.ConcurrentWrite"/>). Khuôn <c>RoomService</c>.
/// </summary>
public partial class ServiceService
{
    /// <summary>Hàm làm gì: có phải nạn nhân deadlock 1205 (giao dịch SERIALIZABLE tranh khoá khoảng) không — dùng <see cref="SqlConcurrencyErrors.IsDeadlock"/> của lõi; huỷ yêu cầu KHÔNG tính. Trả về: true khi là bế tắc.</summary>
    /// <param name="ex">Ngoại lệ bắt được.</param>
    /// <returns>true khi là bế tắc.</returns>
    private static bool IsDeadlockVictim(Exception ex) => ex is not OperationCanceledException && SqlConcurrencyErrors.IsDeadlock(ex);

    /// <summary>Hàm làm gì: phản hồi «thử lại» cho nạn nhân deadlock — SQL Server ĐÃ rollback cả giao dịch, không ghi gì ⇒ <c>ConcurrentWrite</c>, không phải lỗi hệ thống. Tham số: <paramref name="action"/> — chữ thao tác cho log. Tác dụng phụ: ghi log mức Information.</summary>
    /// <param name="action">Chữ thao tác (sửa / đổi giá / xoá).</param>
    /// <returns>Phản hồi lỗi ConcurrentWrite.</returns>
    private APIResponse<ServiceDTO> DeadlockResponse(string action)
    {
        _logger.LogInformation("Deadlock khi {Action} dịch vụ — giao dịch đã huỷ, báo người dùng thử lại.", action);
        return APIResponseWith<ServiceDTO>.WithMessage(false, ResponseMessages.ConcurrentWrite);
    }

    /// <summary>
    /// Hàm làm gì: dịch <c>DbUpdateConcurrencyException</c> (UPDATE / DELETE chạm 0 dòng vì concurrency token <c>UpdatedDate</c>) — hàng CÒN ⇒ ERR-STATE (người khác vừa đổi; giao diện nạp lại), hàng MẤT ⇒ «Dữ liệu không tồn tại».
    /// Tham số: <paramref name="id"/> — Id dịch vụ; <paramref name="action"/> — chữ thao tác cho log; <paramref name="ct"/> — token huỷ. Trả về: phong bì lỗi. Tác dụng phụ: một câu SELECT + log mức Information.
    /// </summary>
    /// <param name="id">Id dịch vụ.</param>
    /// <param name="action">Chữ thao tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>ERR-STATE hoặc NotFound.</returns>
    private async Task<APIResponse<ServiceDTO>> ConcurrencyFailureAsync(int id, string action, CancellationToken ct)
    {
        if (await StillExistsAsync(id, ct))
        {
            _logger.LogInformation("Dịch vụ {ServiceId} đã đổi khi {Action} — trả ERR-STATE.", id, action);
            return CatalogEditStamp.StateChanged<ServiceDTO>();
        }

        _logger.LogInformation("Dịch vụ {ServiceId} không còn khi {Action} (đã bị xoá bởi người khác) — trả 'Dữ liệu không tồn tại'.", id, action);
        return Fail(ResponseMessages.NotFound);
    }

    /// <summary>Hàm làm gì: dịch vụ còn tồn tại (trong khách sạn của vai trò) không. Lỗi khi kiểm ⇒ coi là còn (ERR-STATE, nạp lại sẽ nói rõ). Trả về: true khi còn. Tác dụng phụ: một câu SELECT.</summary>
    /// <param name="id">Id dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>true khi còn.</returns>
    private async Task<bool> StillExistsAsync(int id, CancellationToken ct)
    {
        try { return (await _repository.SearchAsync(x => x.Id == id, select: x => x.Id, cancellationToken: ct)).Count > 0; }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không kiểm được dịch vụ {ServiceId} còn hay không sau lỗi đồng thời — coi là còn.", id);
            return true;
        }
    }
}
