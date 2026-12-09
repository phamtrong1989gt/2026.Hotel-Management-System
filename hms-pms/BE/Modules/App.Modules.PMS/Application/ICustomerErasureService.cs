using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ XOÁ DẤU dữ liệu cá nhân của hồ sơ khách (MOD-03 đợt 2 — A-121): ẩn danh hoá từng khách / theo lô (F-03-05, K71) và gộp khách (F-03-07, K72 / CMD-07), đều qua GATE-11.
/// Mọi thao tác CHỈ ở khách sạn của vai trò; KHÔNG hoàn tác; nhật ký / log kỹ thuật / <c>ResultJson</c> KHÔNG chứa giá trị cột cá nhân.
/// </summary>
public interface ICustomerErasureService
{
    /// <summary>Hàm làm gì: «Kiểm tra điều kiện» ẩn danh hoá — GATE-11, không ghi (R-03-05-7/8).</summary>
    /// <param name="command">Khách cần kiểm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Vướng gộp.</returns>
    Task<APIResponse<CustomerGateResultDTO>> CheckAnonymize(AnonymizeCustomerCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ẩn danh hoá MỘT khách (K71 — R-03-05-1…21).</summary>
    /// <param name="command">Khách + lý do + RequestId.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả (OK / ERR-DUP / GATE_BLOCKED / ERR-STATE / lỗi ô).</returns>
    Task<APIResponse<CustomerAnonymizeResultDTO>> Anonymize(AnonymizeCustomerCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: một lần quét của «Lập danh sách» lô ẩn danh hoá (R-03-05-29/31).</summary>
    /// <param name="command">Bộ lọc + vị trí quét.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang quét.</returns>
    Task<APIResponse<CustomerAnonymizeCandidatePageDTO>> PreviewAnonymizeBatch(AnonymizeBatchPreviewCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ẩn danh hoá theo lô (R-03-05-32…35).</summary>
    /// <param name="command">Khách đã chọn + lý do + RequestId.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    Task<APIResponse<CustomerAnonymizeBatchResultDTO>> AnonymizeBatch(AnonymizeBatchCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: thử lại dòng Lỗi của lô (R-03-05-33).</summary>
    /// <param name="command">Mã lô gốc + lý do.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng kết quả.</returns>
    Task<APIResponse<CustomerAnonymizeBatchResultDTO>> RetryAnonymizeBatch(RetryAnonymizeBatchCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: «Kiểm tra điều kiện» gộp — GATE-11 cho cả hai hồ sơ, không ghi (R-03-07-11).</summary>
    /// <param name="command">Cặp hồ sơ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Vướng gộp.</returns>
    Task<APIResponse<CustomerGateResultDTO>> CheckMerge(MergeCustomerCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: gộp hai hồ sơ khách (K72 / CMD-07 — R-03-07-1…31).</summary>
    /// <param name="command">Cặp hồ sơ + lý do + RequestId + mốc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả (OK / ERR-DUP / GATE_BLOCKED / ERR-STATE / lỗi ô).</returns>
    Task<APIResponse<CustomerMergeResultDTO>> Merge(MergeCustomerCommand command, CancellationToken ct = default);
}
