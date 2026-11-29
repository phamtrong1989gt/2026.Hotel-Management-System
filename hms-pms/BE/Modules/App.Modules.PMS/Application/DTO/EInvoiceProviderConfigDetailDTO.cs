namespace App.Modules.PMS.Application.DTO;

/// <summary>Hộp sửa cấu hình: dòng + trạng thái khoá (không giá trị) + ô bị khoá (R-09-04-9, -16).</summary>
public class EInvoiceProviderConfigDetailDTO : EInvoiceProviderConfigDTO
{
    /// <summary>Bộ chuyển đổi bắt buộc tên đăng nhập.</summary>
    public bool RequiresUsername { get; set; }

    /// <summary>Bộ chuyển đổi bắt buộc khoá bí mật.</summary>
    public bool RequiresSecret { get; set; }

    /// <summary>Tên ô bị khoá khi dòng đã được hoá đơn dùng.</summary>
    public List<string> LockedFields { get; set; } = [];

    /// <summary>Khoá riêng theo danh sách của bộ chuyển đổi.</summary>
    // R88-OK: danh sách TÍNH TOÁN theo khai báo tĩnh của bộ chuyển đổi (vài khoá, kèm cờ «đã đặt / khoá / được xoá») — không phải bản ghi con, ghi cùng lệnh của dòng.
    public List<EInvoiceProviderKeyDTO> Keys { get; set; } = [];
}
