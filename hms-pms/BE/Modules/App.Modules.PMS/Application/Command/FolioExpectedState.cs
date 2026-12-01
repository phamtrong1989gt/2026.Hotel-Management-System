namespace App.Modules.PMS.Application.Command;

/// <summary>Dấu trạng thái của giao dịch cũ lúc mở hộp «Huỷ và ghi lại» (R-08-04-39): bốn cột duy nhất đổi được. Lệch ⇒ <c>ERR-STATE</c>.</summary>
public class FolioExpectedState
{
    /// <summary>Trang lúc mở hộp.</summary>
    public int Page { get; set; }

    /// <summary>Folio lúc mở hộp (trống = sổ quỹ chung).</summary>
    public int? FolioReservationRoomId { get; set; }

    /// <summary>Giao dịch liên kết lúc mở hộp.</summary>
    public int? ReferentId { get; set; }

    /// <summary>Loại liên kết lúc mở hộp.</summary>
    public byte? ReferentType { get; set; }
}
