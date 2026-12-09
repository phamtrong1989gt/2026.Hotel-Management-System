using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using Microsoft.AspNetCore.Mvc;
using PTCore.AspNetCore;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Controllers;

/// <summary>
/// Đợt 2 của hồ sơ khách (A-121): ẩn danh hoá F-03-05 (K71, quyền <c>Customer/Anonymize</c> — cả theo lô), gộp F-03-07 (K72, <c>Customer/Merge</c>), sao chép F-03-08 (K69, <c>Customer/Copy</c>).
/// Quyền theo tệp luồng §3 (hành động nhạy cảm có tên riêng — R67, decisions #33). POST cho mọi action vì thân lệnh mang lý do / số giấy tờ (không đặt lên URL).
/// </summary>
public partial class CustomerController
{
    /// <summary>«Kiểm tra điều kiện» ẩn danh hoá (GATE-11, không ghi).</summary>
    [AuthorizePermission("Anonymize")]
    [HttpPost("CheckAnonymize")]
    public async Task<APIResponse<CustomerGateResultDTO>> CheckAnonymize([FromBody] AnonymizeCustomerCommand value, [FromServices] ICustomerErasureService erasure, CancellationToken ct)
        => await erasure.CheckAnonymize(value, ct);

    /// <summary>Ẩn danh hoá một khách (K71).</summary>
    [AuthorizePermission("Anonymize")]
    [HttpPost("Anonymize")]
    public async Task<APIResponse<CustomerAnonymizeResultDTO>> Anonymize([FromBody] AnonymizeCustomerCommand value, [FromServices] ICustomerErasureService erasure, CancellationToken ct)
        => await erasure.Anonymize(value, ct);

    /// <summary>Một lần quét «Lập danh sách» của lô ẩn danh hoá (không ghi).</summary>
    [AuthorizePermission("Anonymize")]
    [HttpPost("PreviewAnonymizeBatch")]
    public async Task<APIResponse<CustomerAnonymizeCandidatePageDTO>> PreviewAnonymizeBatch([FromBody] AnonymizeBatchPreviewCommand value, [FromServices] ICustomerErasureService erasure, CancellationToken ct)
        => await erasure.PreviewAnonymizeBatch(value, ct);

    /// <summary>Ẩn danh hoá theo lô (thao tác con của K71, kế thừa quyền).</summary>
    [AuthorizePermission("Anonymize")]
    [HttpPost("AnonymizeBatch")]
    public async Task<APIResponse<CustomerAnonymizeBatchResultDTO>> AnonymizeBatch([FromBody] AnonymizeBatchCommand value, [FromServices] ICustomerErasureService erasure, CancellationToken ct)
        => await erasure.AnonymizeBatch(value, ct);

    /// <summary>Thử lại dòng lỗi của lô ẩn danh hoá.</summary>
    [AuthorizePermission("Anonymize")]
    [HttpPost("RetryAnonymizeBatch")]
    public async Task<APIResponse<CustomerAnonymizeBatchResultDTO>> RetryAnonymizeBatch([FromBody] RetryAnonymizeBatchCommand value, [FromServices] ICustomerErasureService erasure, CancellationToken ct)
        => await erasure.RetryAnonymizeBatch(value, ct);

    /// <summary>«Kiểm tra điều kiện» gộp (GATE-11 cho cả hai hồ sơ, không ghi).</summary>
    [AuthorizePermission("Merge")]
    [HttpPost("CheckMerge")]
    public async Task<APIResponse<CustomerGateResultDTO>> CheckMerge([FromBody] MergeCustomerCommand value, [FromServices] ICustomerErasureService erasure, CancellationToken ct)
        => await erasure.CheckMerge(value, ct);

    /// <summary>Gộp hai hồ sơ khách (K72 / CMD-07).</summary>
    [AuthorizePermission("Merge")]
    [HttpPost("Merge")]
    public async Task<APIResponse<CustomerMergeResultDTO>> Merge([FromBody] MergeCustomerCommand value, [FromServices] ICustomerErasureService erasure, CancellationToken ct)
        => await erasure.Merge(value, ct);

    /// <summary>Xem trước sao chép hồ sơ khách từ khách sạn khác (không ghi).</summary>
    [AuthorizePermission("Copy")]
    [HttpPost("PreviewCopy")]
    public async Task<APIResponse<CustomerCopyPreviewDTO>> PreviewCopy([FromBody] CopyCustomersCommand value, [FromServices] ICustomerCopyService copy, CancellationToken ct)
        => await copy.PreviewCopy(value, ct);

    /// <summary>Sao chép hồ sơ khách về khách sạn đang mở (K69).</summary>
    [AuthorizePermission("Copy")]
    [HttpPost("Copy")]
    public async Task<APIResponse<CustomerCopyResultDTO>> Copy([FromBody] CopyCustomersCommand value, [FromServices] ICustomerCopyService copy, CancellationToken ct)
        => await copy.Copy(value, ct);
}
