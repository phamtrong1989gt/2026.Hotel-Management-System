using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một mục ô chọn loại dịch vụ (SearchServiceTypes) — kèm Nature / PaymentKind / RequireRoom để giao diện dựng bố cục hộp M2 theo loại (R-02-10-7).</summary>
public class ServiceTypeOptionDTO
{
    /// <summary>Id loại dịch vụ.</summary>
    public int Id { get; set; }

    /// <summary>Mã loại.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên loại.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Nhãn hiển thị «Mã - Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Bản chất: Revenue / Payment.</summary>
    public EServiceTypeNature Nature { get; set; }

    /// <summary>Loại thanh toán (chỉ Payment).</summary>
    public EServiceTypePaymentKind? PaymentKind { get; set; }

    /// <summary>Loại có yêu cầu gắn phòng.</summary>
    public bool RequireRoom { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }
}
