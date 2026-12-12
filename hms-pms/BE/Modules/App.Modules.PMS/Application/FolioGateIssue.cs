namespace App.Modules.PMS.Application;

/// <summary>Một vướng MOD-08 trả cho chủ cổng (F-08-09 R-08-09-28): mã, thông điệp, mức và bill liên quan (nếu có).</summary>
/// <param name="Code"><c>THIEU_TIEN_PHONG</c> · <c>SO_DU_BILL</c> · <c>LECH_THANH_TOAN_PHONG</c> · <c>THIEU_PHU_PHI_EAL_OUT</c>.</param>
/// <param name="Message">Thông điệp theo đặc tả.</param>
/// <param name="Level">Mức vướng.</param>
/// <param name="FolioReservationRoomId">Folio của bill vướng; trống = sổ quỹ chung hoặc vướng không theo bill.</param>
/// <param name="Page">Trang của bill vướng; 0 khi không theo bill.</param>
/// <param name="Balance">Số dư có dấu của bill vướng; 0 khi không theo bill.</param>
public sealed record FolioGateIssue(string Code, string Message, FolioGateLevel Level, int? FolioReservationRoomId = null, int Page = 0, decimal Balance = 0);
