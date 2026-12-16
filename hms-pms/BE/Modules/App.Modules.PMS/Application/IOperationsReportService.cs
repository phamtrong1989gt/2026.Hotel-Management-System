using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ Báo cáo vận hành (MOD-15 · F-15-05 Sổ công nợ đang mở, F-15-06 Khách đến và đi, F-15-07 Báo cáo nhanh cuối ngày, F-15-09 Tồn kho, F-15-10 Dashboard, F-15-12 Kiểm soát nội bộ — module #47, A-128).
/// CHỈ ĐỌC (R-15-05-2): không ghi bảng nào của PMS; Xuất / In ghi MỘT dòng <c>adm.Log</c> TRƯỚC khi dựng tệp / trả bản in. Khách sạn = khách sạn của vai trò (H1, A-83).
/// Root kỹ thuật <see cref="ReservationRoom"/> (dùng chung, chủ Reservation #28) chỉ để khớp khuôn <c>IService&lt;T&gt;</c> / <c>BaseController</c>.
/// </summary>
public interface IOperationsReportService : IService<ReservationRoom>
{
    /// <summary>Hàm làm gì: ngữ cảnh mở màn (D, mặc định ngày, trần, ô lọc Loại phòng / Kho). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    Task<APIResponse<OperationsReportContextDTO>> GetContext(CancellationToken ct = default);

    /// <summary>Hàm làm gì: ô Đối tác của City Ledger (R-15-05-35), phân trang. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Từ khoá + trang.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Một trang đối tác.</returns>
    Task<APIResponse<List<OperationsReportOptionDTO>>> GetPartners(OperationsReportPartnerQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: F-15-05 thẻ Guest Ledger (R-15-05-13…19). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Một trang bill + hàng Tổng.</returns>
    Task<APIResponse<OperationsReportPageDTO<OperationsReportGuestLedgerRowDTO>>> GetGuestLedger(OperationsReportGuestLedgerQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: F-15-05 thẻ Tiền cọc nhận trước (R-15-05-22…25). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Một trang đơn + hàng Tổng.</returns>
    Task<APIResponse<OperationsReportPageDTO<OperationsReportDepositRowDTO>>> GetDeposits(OperationsReportDepositQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: hộp M2 — bill có cọc của một đơn Booked (R-15-05-26). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Đơn.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Bill có cọc.</returns>
    Task<APIResponse<List<OperationsReportDepositBillDTO>>> GetDepositDetail(OperationsReportReservationQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: F-15-05 thẻ City Ledger (R-15-05-27…36). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Một trang đối tác + hàng Tổng.</returns>
    Task<APIResponse<OperationsReportPageDTO<OperationsReportCityLedgerRowDTO>>> GetCityLedger(OperationsReportCityLedgerQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: hộp M3 — đơn còn nợ của một đối tác (R-15-05-37). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Đối tác + Đến ngày + trang.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Một trang đơn.</returns>
    Task<APIResponse<List<OperationsReportCityLedgerDetailRowDTO>>> GetCityLedgerDetail(OperationsReportCityLedgerDetailQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: F-15-06 Khách đến và đi (R-15-06-6…23). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Khối tổng hợp + trang.</returns>
    Task<APIResponse<OperationsReportArrivalPageDTO>> GetArrivalDeparture(OperationsReportArrivalQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: hộp M5 — phòng-đơn khớp bộ lọc của MỘT đơn (R-15-06-23). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Bộ lọc + đơn.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Một trang phòng-đơn.</returns>
    Task<APIResponse<List<OperationsReportArrivalRowDTO>>> GetArrivalDepartureRooms(OperationsReportArrivalRoomsQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: F-15-07 Báo cáo nhanh cuối ngày (R-15-07-6…21). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Ngày.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Báo cáo.</returns>
    Task<APIResponse<OperationsReportDailyFlashDTO>> GetDailyFlash(OperationsReportDayQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: F-15-09 Báo cáo tồn kho (R-15-09-6…20). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Một trang dòng tồn (không hàng Tổng).</returns>
    Task<APIResponse<OperationsReportPageDTO<OperationsReportStockRowDTO>>> GetStock(OperationsReportStockQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: hộp M8 — biến động kho của một sản phẩm (R-15-09-21…23). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Sản phẩm + kỳ + kho + trang.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Một trang biến động.</returns>
    Task<APIResponse<List<OperationsReportStockMovementRowDTO>>> GetStockMovements(OperationsReportStockMovementQuery query, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: số dòng «Âm» / «Dưới định mức» của báo cáo Tồn kho tại ngày hệ thống D (R-15-10-40) — cùng phép tính với <see cref="GetStock"/>, đếm MỌI dòng. Dùng cho Dashboard (GetOverview).
    /// Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Hai số đếm.</returns>
    Task<APIResponse<OperationsReportStockWarningDTO>> GetStockWarnings(CancellationToken ct = default);

    /// <summary>Hàm làm gì: F-15-10 Dashboard (R-15-10-6…14, 24…31). Tác dụng phụ: chỉ đọc, KHÔNG nhật ký.</summary>
    /// <param name="query">Ngày xem.</param>
    /// <param name="revenueAllowed">Vai trò giữ <c>RevenueReport/Index</c> (nơi gọi kiểm) — false ⇒ không đọc sổ giao dịch, không trả số tiền nào (R-15-10-29).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Dashboard.</returns>
    Task<APIResponse<OperationsReportDashboardDTO>> GetDashboard(OperationsReportDayQuery query, bool revenueAllowed, CancellationToken ct = default);

    /// <summary>Hàm làm gì: F-15-12 Kiểm soát nội bộ (R-15-12-6…30). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Hai phần.</returns>
    Task<APIResponse<OperationsReportInternalControlDTO>> GetInternalControl(OperationsReportInternalControlQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Xuất Excel (LF-M15-02): chạy lại, trần 50.000, nhật ký TRƯỚC, rồi tệp. Tác dụng phụ: một dòng adm.Log.</summary>
    /// <param name="command">Báo cáo + bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tệp.</returns>
    Task<APIResponse<ExportFileDto>> Export(OperationsReportOutputCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: In (LF-M15-02): chạy lại, trần 2.000, nhật ký TRƯỚC, trả mọi dòng + đầu báo cáo. Tác dụng phụ: một dòng adm.Log.</summary>
    /// <param name="command">Báo cáo + bộ lọc.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Bản in.</returns>
    Task<APIResponse<OperationsReportPrintDTO>> Print(OperationsReportOutputCommand command, CancellationToken ct = default);
}
