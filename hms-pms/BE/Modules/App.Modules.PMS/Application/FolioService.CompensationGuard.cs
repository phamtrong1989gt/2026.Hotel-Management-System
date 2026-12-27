using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Đọc dữ liệu cho kiểm đền bù so với tiền dịch vụ còn lại (R-08-02-38) — dùng chung cho Huỷ giao dịch, Điều chỉnh một phần và Điều chỉnh sau Check-out.</summary>
public partial class FolioService
{
    /// <summary>Mọi dòng hiệu lực của đơn (gọi dưới khoá đơn). Chỉ đọc.</summary>
    private async Task<List<FolioRules.FolioCompensationRow>> CompensationRowsAsync(int reservationId, CancellationToken ct)
        => (await _transactions.SearchAsync(x => x.ReservationId == reservationId && x.Page != FolioRules.CancelledPage, null,
            x => new FolioRules.FolioCompensationRow(x.Id, x.FolioReservationRoomId, x.Page, x.Total,
                x.Nature == 0 && x.BindingCode != FolioRules.BindingCompensation, x.BindingCode == FolioRules.BindingCompensation,
                x.PostMode == FolioRules.PostModeAdjustment ? x.ReferentId : null), ct)).ToList();

    /// <summary>Dòng sắp ghi dưới dạng dòng kiểm đền bù, với mã tạm <paramref name="tempId"/> (âm).</summary>
    private static FolioRules.FolioCompensationRow CompensationRow(Transaction x, int tempId)
        => new(tempId, x.FolioReservationRoomId, x.Page, x.Total, x.Nature == 0 && x.BindingCode != FolioRules.BindingCompensation, x.BindingCode == FolioRules.BindingCompensation,
            x.PostMode == FolioRules.PostModeAdjustment ? x.ReferentId : null);
}
