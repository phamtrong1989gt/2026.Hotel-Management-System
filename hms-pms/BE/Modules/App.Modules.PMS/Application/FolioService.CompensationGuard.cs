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

    /// <summary>
    /// Đơn có dòng đền bù còn hiệu lực không — đọc KHÔNG khoá, CHỈ để CHỌN kiểu khoá Reservation của Huỷ giao dịch / Điều chỉnh một phần (R-08-04-24, R-08-04-45): bill có đền bù thì hai lệnh giảm tiền dịch vụ chạy
    /// đồng thời, mỗi lệnh tự qua kiểm trần, vẫn cộng lại làm đền bù lớn hơn dịch vụ ⇒ phải lấy khoá ĐỘC QUYỀN ngay từ đầu; bill không có đền bù giữ khoá chia sẻ (không làm chậm bill thường). Kiểm trần vẫn đọc LẠI dưới khoá.
    /// </summary>
    private Task<bool> HasActiveCompensationAsync(int reservationId, CancellationToken ct)
        => _transactions.AnyAsync(x => x.ReservationId == reservationId && x.Page != FolioRules.CancelledPage && x.BindingCode == FolioRules.BindingCompensation, ct);

    /// <summary>
    /// Đọc trước khoá chọn nhầm khoá CHIA SẺ: dưới khoá lại thấy đền bù còn hiệu lực (lệnh ghi đền bù khác vừa commit giữa lúc đọc và lúc được cấp khoá) ⇒ không thể nâng khoá, trả ERR-STATE để người dùng nạp lại rồi gửi lại
    /// (lần gửi lại đọc trước thấy đền bù ⇒ khoá độc quyền). Chỉ gọi khi chưa ghi gì.
    /// </summary>
    private static bool CompensationAppearedUnderSharedLock(bool exclusive, IReadOnlyCollection<FolioRules.FolioCompensationRow> effective)
        => !exclusive && effective.Any(x => x.IsCompensation);

    /// <summary>Dòng sắp ghi dưới dạng dòng kiểm đền bù, với mã tạm <paramref name="tempId"/> (âm).</summary>
    private static FolioRules.FolioCompensationRow CompensationRow(Transaction x, int tempId)
        => new(tempId, x.FolioReservationRoomId, x.Page, x.Total, x.Nature == 0 && x.BindingCode != FolioRules.BindingCompensation, x.BindingCode == FolioRules.BindingCompensation,
            x.PostMode == FolioRules.PostModeAdjustment ? x.ReferentId : null);
}
