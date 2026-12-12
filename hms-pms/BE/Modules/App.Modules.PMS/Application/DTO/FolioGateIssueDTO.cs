namespace App.Modules.PMS.Application.DTO;

/// <summary>Một vướng của kiểm điều kiện trả phòng (GATE-03 / GATE-04; R-08-09-30, 33…37): mã, thông điệp, mức (<c>Block</c> chặn · <c>Warn</c> cảnh báo không chặn) và bill liên quan nếu có.</summary>
public class FolioGateIssueDTO
{
    /// <summary>Mã vướng: <c>THIEU_TIEN_PHONG</c> · <c>SO_DU_BILL</c> · <c>LECH_THANH_TOAN_PHONG</c> · <c>THIEU_PHU_PHI_EAL_OUT</c>.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Thông điệp theo đặc tả.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Mức: <c>Block</c> hoặc <c>Warn</c>.</summary>
    public string Level { get; set; } = string.Empty;

    /// <summary>Folio của bill vướng (trống = sổ quỹ chung hoặc vướng không theo bill).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Trang của bill vướng (0 khi không theo bill).</summary>
    public int Page { get; set; }

    /// <summary>Số dư có dấu của bill vướng (0 khi không theo bill).</summary>
    public decimal Balance { get; set; }
}
