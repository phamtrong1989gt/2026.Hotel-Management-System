using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Đọc bổ sung cho HỘP CHI TIẾT ĐƠN thiết kế lại 2026-12-03 (dev chốt UI-06-01-10…15; ui-design-detail mục 4): tiền của đơn (B3), tab Thanh toán chỉ xem (B4), tab Lịch sử gộp (B5).
/// CHỈ ĐỌC — không khoá, không ghi, không nhật ký. Đọc tiền qua VW-06 / VW-05 của Folio (<see cref="IFolioBalanceView"/>, <see cref="IFolioTransactionView"/>), KHÔNG đọc bảng <c>Transaction</c> trực tiếp,
/// KHÔNG dựng thẻ Folio. Đơn khách sạn khác / không còn ⇒ «Dữ liệu không tồn tại».
/// </summary>
public interface IReservationDetailService
{
    /// <summary>B3 — ô «Tiền của đơn»: tiền phòng dự kiến / đã ghi / chưa ghi, đã thu ròng (cọc · thanh toán · hoàn · công nợ), số dư Folio (quyền Detail — UI-06-01-13).</summary>
    /// <param name="reservationId">Đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số tiền của đơn.</returns>
    Task<APIResponse<ReservationMoneySummaryDTO>> GetMoneySummary(int reservationId, CancellationToken ct = default);

    /// <summary>B4 — giao dịch thanh toán / đặt cọc / hoàn tiền / công nợ của MỌI Folio của đơn (Nature 1), tổng theo loại, kèm dòng đã huỷ khi yêu cầu (quyền Detail).</summary>
    /// <param name="command">Truy vấn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang giao dịch thanh toán.</returns>
    Task<APIResponse<ReservationPaymentListDTO>> SearchPayments(ReservationPaymentSearchCommand command, CancellationToken ct = default);

    /// <summary>
    /// B5 — dòng thời gian Lịch sử gộp: nhật ký <c>adm.Log</c> của đơn (LOG / PRICE — cần <paramref name="canReadLog"/>), đổi phòng (MOVE), lô hàng loạt (BATCH — cần <paramref name="canReadBatch"/>);
    /// lọc loại / phòng-đơn, «tải thêm» theo con trỏ.
    /// </summary>
    /// <param name="query">Truy vấn.</param>
    /// <param name="canReadLog">Người gọi có quyền ActivityLogs/Index.</param>
    /// <param name="canReadBatch">Người gọi có quyền Reservation/BatchLog.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một lượt dòng thời gian.</returns>
    Task<APIResponse<ReservationHistoryPageDTO>> GetHistory(ReservationHistoryQuery query, bool canReadLog, bool canReadBatch, CancellationToken ct = default);
}
