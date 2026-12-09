using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ FOLIO / sổ giao dịch của đơn (<see cref="Transaction"/>; MOD-08 · F-08-01, 02, 03, 04, 10; module #31, ĐỢT 1 — A-110). THEO KHÁCH SẠN (H1). KHÔNG Xuất / Nhập Excel.
/// Mọi lệnh ghi tiền mang <c>ExpectedDate</c> + <c>RequestId</c>; sổ cái CHỈ GHI THÊM (không sửa, không xoá giao dịch — huỷ = ghi giao dịch đảo dấu).
/// </summary>
public interface IFolioService : IService<Transaction>
{
    /// <summary>Hàm làm gì: nạp màn Folio của một đơn (tiêu đề, tổng hợp, thẻ Folio phân trang 10, thẻ Trang). Tham số: <paramref name="query"/> — đơn, ô Tìm, lọc, Folio chọn. Trả về: <see cref="FolioOverviewDTO"/>; đơn của khách sạn khác ⇒ «Dữ liệu không tồn tại». Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Điều kiện nạp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Màn Folio.</returns>
    Task<APIResponse<FolioOverviewDTO>> GetFolio(FolioOverviewQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: một trang bảng giao dịch của Folio và trang đang chọn (lọc, đếm, nhóm ở máy chủ). Trả về: <see cref="FolioTransactionPageDTO"/>. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Điều kiện lọc và phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang giao dịch.</returns>
    Task<APIResponse<FolioTransactionPageDTO>> SearchTransactions(FolioTransactionSearchCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: bảng bill của đơn (VW-22), phân trang 50. Trả về: danh sách bill có giao dịch. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Điều kiện phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang bill.</returns>
    Task<APIResponse<List<FolioBillDTO>>> SearchBills(FolioBillSearchCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: phần Folio của các đơn đang hiện ở danh sách (mã phòng, Folio còn nợ bị số gộp che), CHỈ ĐỌC. Trả về: mỗi đơn của khách sạn đang chọn một dòng; Id lạ bị bỏ qua. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Id các đơn (tối đa 100).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một dòng mỗi đơn.</returns>
    Task<APIResponse<List<FolioOrderSummaryDTO>>> GetOrderSummaries(FolioOrderSummaryQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: chi tiết MỘT giao dịch, CHỈ ĐỌC (M2). Trả về: <see cref="FolioTransactionDetailDTO"/>; giao dịch khách sạn khác ⇒ «Dữ liệu không tồn tại». Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="id">Id giao dịch.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết giao dịch.</returns>
    Task<APIResponse<FolioTransactionDetailDTO>> GetTransaction(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ngữ cảnh các hộp ghi (ngày hệ thống, cấu hình, dịch vụ chọn được, số dư bill). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Đơn và loại hộp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh hộp ghi.</returns>
    Task<APIResponse<FolioPostContextDTO>> GetPostContext(FolioPostContextQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: thông tin khách của một bill (M3); chưa có dòng ⇒ trống, KHÔNG tạo. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Đơn, Folio, trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thông tin khách của bill.</returns>
    Task<APIResponse<FolioPageInfoDTO>> GetPageInfo(FolioPageInfoQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: cấu hình Folio của khách sạn (M25); chưa có dòng ⇒ mặc định 6 / 100 / tắt, KHÔNG tạo dòng. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Cấu hình hiện hành.</returns>
    Task<APIResponse<FolioSettingDTO>> GetSetting(CancellationToken ct = default);

    /// <summary>Hàm làm gì: lưu thông tin khách của một bill (F-08-01, TX-26). Tác dụng phụ: INSERT / UPDATE / DELETE <c>FolioPageInfo</c>, nhật ký, <c>CommandRequest</c> — một giao dịch.</summary>
    /// <param name="model">Lệnh lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả lưu.</returns>
    Task<APIResponse<FolioPageInfoSaveResultDTO>> SavePageInfo(SaveFolioPageInfoCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: xoá thông tin khách của MỌI bill của đơn (XF-24, TX-27). Tác dụng phụ: DELETE <c>FolioPageInfo</c> của đơn, nhật ký — một giao dịch.</summary>
    /// <param name="model">Lệnh xoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bill đã xoá.</returns>
    Task<APIResponse<FolioClearResultDTO>> ClearPageInfo(ClearFolioPageInfoCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ghi MỘT giao dịch dịch vụ / bán theo sản phẩm (K13, TX-05). Tác dụng phụ: INSERT <c>Transaction</c> (+ <c>TransactionItem</c>), nhật ký, <c>CommandRequest</c> — một giao dịch.</summary>
    /// <param name="model">Lệnh ghi.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    Task<APIResponse<FolioPostResultDTO>> PostService(PostFolioServiceCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Điều chỉnh một phần — ghi một hoặc nhiều dòng điều chỉnh (<c>Quantity</c> âm, <c>ReferentType</c> Edit); gốc KHÔNG đổi. Tác dụng phụ: INSERT <c>Transaction</c> (+ <c>TransactionItem</c>), nhật ký, <c>CommandRequest</c>.</summary>
    /// <param name="model">Lệnh điều chỉnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    Task<APIResponse<FolioPostResultDTO>> AdjustPartial(AdjustFolioPartialCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ghi đền bù thẳng ở Folio (dịch vụ <c>COMPENSATION</c>, <c>Quantity</c> −1; chỉ khi CF-29 Tắt). Tác dụng phụ: INSERT <c>Transaction</c>, nhật ký, <c>CommandRequest</c>.</summary>
    /// <param name="model">Lệnh đền bù.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    Task<APIResponse<FolioPostResultDTO>> PostCompensation(PostFolioCompensationCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ghi giảm giá toàn đơn (dịch vụ <c>IsDiscountTrans</c>, <c>Quantity</c> −1). Tác dụng phụ: INSERT <c>Transaction</c>, nhật ký, <c>CommandRequest</c>.</summary>
    /// <param name="model">Lệnh giảm giá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    Task<APIResponse<FolioPostResultDTO>> PostDiscount(PostFolioDiscountCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ghi thanh toán / đặt cọc / hoàn tiền / công nợ đối tác (K15, TX-05); giao dịch tiền mặt gắn ca MỞ của CHÍNH người ghi. Tác dụng phụ: INSERT <c>Transaction</c>, nhật ký, <c>CommandRequest</c>.</summary>
    /// <param name="model">Lệnh thanh toán.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    Task<APIResponse<FolioPostResultDTO>> PostPayment(PostFolioPaymentCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: huỷ một hoặc nhiều giao dịch (K16, TX-07): ghi giao dịch ĐẢO DẤU (+ dòng sản phẩm đối trừ) và đổi đúng ba cột của gốc. Tác dụng phụ: INSERT <c>Transaction</c> / <c>TransactionItem</c>, UPDATE <c>Page</c> · <c>ReferentId</c> · <c>ReferentType</c> của gốc, nhật ký, <c>CommandRequest</c> — một giao dịch.</summary>
    /// <param name="model">Lệnh huỷ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả huỷ.</returns>
    Task<APIResponse<FolioPostResultDTO>> CancelTransaction(CancelFolioTransactionCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: lưu cấu hình Folio (F-08-10): tạo dòng lần đầu hoặc cập nhật cả ba giá trị một lượt. Tác dụng phụ: INSERT / UPDATE <c>FolioSetting</c>, nhật ký một dòng mỗi trường đổi, <c>CommandRequest</c> — một giao dịch.</summary>
    /// <param name="model">Lệnh lưu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả lưu.</returns>
    Task<APIResponse<FolioSettingSaveResultDTO>> SaveSetting(SaveFolioSettingCommand model, CancellationToken ct = default);

    // ── ĐỢT 2 (A-111) ──

    /// <summary>Hàm làm gì: chuyển trang / chuyển Folio 1..200 giao dịch (K17, F-08-05): đổi ĐÚNG hai cột <c>Page</c> và <c>FolioReservationRoomId</c>, nguyên tử, kiểm dấu bill và tổng Balance trước = sau. Tác dụng phụ: UPDATE <c>Transaction</c> (hai cột), nhật ký, <c>CommandRequest</c> — một giao dịch.</summary>
    /// <param name="model">Lệnh chuyển.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả chuyển.</returns>
    Task<APIResponse<FolioPostResultDTO>> MoveTransaction(MoveFolioTransactionCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Phiếu thanh toán Folio xem trước (F-08-07): danh sách Folio kèm trang có giao dịch và — khi chọn Folio — nội dung phiếu. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Đơn, Folio, trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách Folio và phiếu.</returns>
    Task<APIResponse<FolioReceiptDTO>> ReceiptView(FolioReceiptQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ghi nhận một lần IN phiếu (F-08-07): MỘT dòng nhật ký, không dữ liệu cá nhân. Tác dụng phụ: INSERT <c>adm.Log</c> một dòng; không ghi sổ cái.</summary>
    /// <param name="model">Đơn, Folio, trang đã in.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Đã ghi nhận.</returns>
    Task<APIResponse<FolioPrintResultDTO>> ReceiptPrint(LogFolioReceiptPrintCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: khối «Điều kiện trả phòng» của Folio phòng (F-08-09, M24): chạy kiểm GATE-03 / GATE-04 ở chế độ xem trước. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Đơn và Folio phòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Điều kiện trả phòng.</returns>
    Task<APIResponse<FolioCheckoutConditionDTO>> CheckoutCondition(FolioCheckoutConditionQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: thanh toán thay khách bỏ đi (K15 điểm vào PAY_ON_BEHALF, F-08-03): thanh toán thật vào bill còn nợ, lý do bắt buộc. Tác dụng phụ: INSERT <c>Transaction</c>, nhật ký, <c>CommandRequest</c>.</summary>
    /// <param name="model">Lệnh thanh toán thay.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    Task<APIResponse<FolioPostResultDTO>> PostPaymentOnBehalf(PostFolioPaymentOnBehalfCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: thanh toán các bill còn số dư của đơn (K15 điểm vào PAY_ALL_BILLS, F-08-03): mỗi bill một dòng đưa về 0, nguyên tử. Tác dụng phụ: INSERT <c>Transaction</c> × số bill, nhật ký, <c>CommandRequest</c>.</summary>
    /// <param name="model">Lệnh thanh toán các bill.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    Task<APIResponse<FolioPostResultDTO>> PostPaymentAllBills(PostFolioPaymentAllBillsCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: huỷ và ghi lại MỘT giao dịch (K18, F-08-04): đảo dấu giao dịch cũ rồi ghi giao dịch mới trong MỘT giao dịch cơ sở dữ liệu. Tác dụng phụ: INSERT <c>Transaction</c> × 2, UPDATE gốc, nhật ký, <c>CommandRequest</c>.</summary>
    /// <param name="model">Lệnh huỷ và ghi lại.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả ghi.</returns>
    Task<APIResponse<FolioPostResultDTO>> ReplaceTransaction(ReplaceFolioTransactionCommand model, CancellationToken ct = default);

    // ── ĐỢT 3 (A-136) ──

    /// <summary>Hàm làm gì: xem trước tiền phòng hệ thống của MỘT biến thể (F-08-06, M17): danh sách phòng-đơn Checkin phù hợp, số tiền từng dòng, mã dòng lỗi / trùng / chỉ xem, phân trang và tập chọn «theo bộ lọc». Tác dụng phụ: chỉ đọc, không khoá.</summary>
    /// <param name="query">Biến thể, phạm vi, bộ lọc, trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng xem trước.</returns>
    Task<APIResponse<FolioRoomChargePreviewDTO>> RoomChargePreview(FolioRoomChargePreviewQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: xem trước tiền của MỘT dòng sắp ghi (dev 2026-12-03 — khối tóm tắt tiền của mọi hộp chọn dịch vụ): chọn đơn giá / thuế suất / phí / IsNET theo luật của đường ghi tương ứng rồi gọi CHUNG FolioMath.Compute. Tác dụng phụ: chỉ đọc, không khoá.</summary>
    /// <param name="query">Kiểu dòng, dịch vụ, giá, số lượng, chiết khấu / số tiền / phần trăm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các thành phần tiền như một dòng bill.</returns>
    Task<APIResponse<FolioAmountPreviewDTO>> AmountPreview(FolioAmountPreviewQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Commit tiền phòng theo lô (F-08-06 K14, M18 / M19): lô <c>TINH_TIEN_PHONG</c>, mỗi dòng MỘT giao dịch TX-05 riêng (partial-commit), bảng kết quả từng dòng. Tác dụng phụ: <c>BatchOperation</c> / <c>BatchOperationItem</c>; mỗi dòng INSERT <c>Transaction</c>, nhật ký, <c>CommandRequest</c> của khoá con.</summary>
    /// <param name="model">Lệnh Commit.</param>
    /// <param name="ct">Mã thông báo huỷ (chỉ dùng TRƯỚC khi lô chạy).</param>
    /// <returns>Kết quả lô.</returns>
    Task<APIResponse<FolioBatchResultDTO>> PostRoomCharge(PostFolioRoomChargeCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Ghi dịch vụ theo số phòng (M7, K13): xem trước từng dòng hoặc ghi theo lô <c>GHI_DICH_VU_THEO_SO_PHONG</c> (mỗi dòng MỘT lệnh K13 trong TX-05 riêng). Tác dụng phụ: như <see cref="PostRoomCharge"/> khi ghi; xem trước chỉ đọc.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bảng xem trước / kết quả lô.</returns>
    Task<APIResponse<FolioBatchResultDTO>> PostServiceByRoom(PostFolioServiceByRoomCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Điều chỉnh sau Check-out / sau đóng ngày (F-08-08 K19, M21–M23): xem trước (điều kiện mở, dòng đã tính, bill bị chạm) hoặc ghi MỘT giao dịch TX-05 các dòng PostMode 1 vào sổ quỹ chung + dòng cân về 0. Tác dụng phụ: INSERT <c>Transaction</c> (+ <c>TransactionItem</c>), nhật ký, <c>CommandRequest</c>.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả xem trước / ghi.</returns>
    Task<APIResponse<FolioAdjustResultDTO>> Adjust(AdjustFolioAfterCloseCommand model, CancellationToken ct = default);
}
