namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả lệnh thêm / sửa cấu hình. <see cref="ResultCode"/> ∈ «OK» · «ERR-DUP» · «ERR-STATE» · «ERR-BUSY» · «CONFIRM_CLOSE_REQUIRED» · «REMOVE_VALUE_CONFIRM_REQUIRED» · mã từ chối. Chỉ «OK» và «ERR-STATE» được lưu theo <c>RequestId</c> (R-09-04-33).
/// [Security] <c>ResultJson</c> lưu CHỈ <see cref="ConfigId"/> / <see cref="ClosedConfigId"/>; <see cref="Item"/> dựng lại khi phát lại.
/// </summary>
public class EInvoiceProviderSaveResultDTO : ICommandRequestResult
{
    /// <summary>Dòng đã ghi.</summary>
    public int? ConfigId { get; set; }

    /// <summary>Dòng cũ vừa đóng khi thêm.</summary>
    public int? ClosedConfigId { get; set; }

    /// <summary>Dòng sau khi ghi (không khoá).</summary>
    public EInvoiceProviderConfigDetailDTO? Item { get; set; }

    /// <summary>Nội dung hộp xác nhận đóng dòng cũ.</summary>
    public EInvoiceCloseConfirmDTO? ConfirmClose { get; set; }

    /// <summary>Nội dung hộp xác nhận xoá giá trị khoá.</summary>
    public EInvoiceRemoveConfirmDTO? ConfirmRemove { get; set; }

    /// <summary>Kết quả cũ của cùng <c>RequestId</c>.</summary>
    public bool IsDuplicate { get; set; }

    /// <summary>Mã kết quả.</summary>
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
