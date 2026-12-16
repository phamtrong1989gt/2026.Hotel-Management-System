namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Ngữ cảnh của hộp Mở ca (M2; R-10-01-9…16): số bàn giao máy chủ tính, ô Ca chọn sẵn theo giờ máy chủ, và lý do CHẶN Mở ca (đã có ca chưa đóng; két chung còn ca của người khác) để khoá nút từ đầu.
/// </summary>
public class ShiftOpenContextDTO
{
    /// <summary>CF-44 đang bật.</summary>
    public bool SharedCashDrawer { get; set; }

    /// <summary>Số bàn giao đầu ca (trống = chưa có — ô lý do không hiện).</summary>
    public decimal? SuggestedOpeningCash { get; set; }

    /// <summary>CF-44 bật: tên chủ ca Closed gần nhất (dòng chỉ đọc «Số đếm của ca đã đóng gần nhất…»).</summary>
    public string? SuggestedFromUserName { get; set; }

    /// <summary>CF-44 bật: giờ đóng của ca Closed gần nhất.</summary>
    public DateTime? SuggestedFromClosedAt { get; set; }

    /// <summary>Mã chặn Mở ca (<c>ALREADY_OPEN</c> / <c>SHARED_DRAWER_BUSY</c>); trống = mở được.</summary>
    public string? BlockedCode { get; set; }

    /// <summary>Thông điệp chặn.</summary>
    public string? BlockedMessage { get; set; }

    /// <summary>Các ca định nghĩa đang dùng (ô Ca).</summary>
    public List<ShiftDefinitionOptionDTO> Definitions { get; set; } = [];

    /// <summary>Ca chọn sẵn (chứa giờ máy chủ hiện tại; trống = «Không chọn ca»).</summary>
    public int? PreselectedDefinitionId { get; set; }

    /// <summary>Giờ máy chủ (UTC+7) lúc dựng hộp.</summary>
    public DateTime ServerTime { get; set; }
}
