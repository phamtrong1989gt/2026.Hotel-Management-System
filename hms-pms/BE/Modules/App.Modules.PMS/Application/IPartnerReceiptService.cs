using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ THU CÔNG NỢ ĐỐI TÁC (MOD-08 · F-08-11, module #32; K20 <c>CreatePartnerReceipt</c> · K21 <c>ReversePartnerReceipt</c>) — THEO KHÁCH SẠN (H1).
/// Công nợ, dư chưa phân bổ, tuổi nợ, phần còn nợ TÍNH RA tại ngày hệ thống (R-08-11-10…14) qua <see cref="PartnerDebtReader"/>; Receivable đọc QUA Folio (<see cref="IFolioReceivableView"/>).
/// </summary>
public interface IPartnerReceiptService : IService<PartnerReceipt>
{
    /// <summary>
    /// Hàm làm gì: danh sách công nợ đối tác (M1 — R-08-11-5, R-08-11-42): đối tác đã phát sinh công nợ, chip còn nợ / hết nợ, lọc Mã / Tên, sắp (mặc định công nợ giảm dần), phân trang ở máy chủ.
    /// Tham số: <paramref name="command"/> — lọc + trang; <paramref name="ct"/> — token huỷ. Trả về: trang dòng + tổng. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="command">Lọc và phân trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang công nợ đối tác.</returns>
    Task<APIResponse<List<PartnerDebtItemDTO>>> SearchPagedAsync(PartnerDebtSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: số đối tác mỗi chip công nợ (Tất cả · Còn nợ · Hết nợ) theo đúng bộ lọc của danh sách trừ chip. Tham số: <paramref name="command"/>, <paramref name="ct"/>.
    /// Trả về: một dòng mỗi chip. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="command">Bộ lọc của danh sách.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đếm theo chip.</returns>
    Task<APIResponse<List<StatusCountDTO<EPartnerDebtState>>>> Count(PartnerDebtSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: xuất Excel danh sách công nợ theo bộ lọc đang chọn (mọi trang). Tham số: <paramref name="request"/>, <paramref name="ct"/>.
    /// Trả về: tệp .xlsx hoặc lý do từ chối. Tác dụng phụ: ghi nhật ký kết xuất.
    /// </summary>
    /// <param name="request">Thân xuất chuẩn của lõi (chỉ nhận bộ lọc).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp Excel.</returns>
    Task<APIResponse<ExportFileDto>> Export(ExportRequest<PartnerDebtSearchPagedCommand> request, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: xuất Excel khoản công nợ của một đối tác (kèm khoản đã trả khi <c>OnlyOutstanding = false</c>). Tham số: <paramref name="request"/>, <paramref name="ct"/>.
    /// Trả về: tệp .xlsx; đối tác khách sạn khác ⇒ 403. Tác dụng phụ: ghi nhật ký kết xuất.
    /// </summary>
    /// <param name="request">Thân xuất chuẩn: <c>Search.PartnerId</c>, <c>Search.OnlyOutstanding</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tệp Excel.</returns>
    Task<APIResponse<ExportFileDto>> ExportReceivables(ExportRequest<PartnerReceivableSearchPagedCommand> request, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đầu hộp + KPI công nợ của một đối tác (M2). Tham số: <paramref name="partnerId"/>, <paramref name="ct"/>.
    /// Trả về: tóm tắt công nợ; đối tác khách sạn khác ⇒ 403 (A-84); không còn ⇒ «Dữ liệu không tồn tại». Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="partnerId">Đối tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tóm tắt công nợ.</returns>
    Task<APIResponse<PartnerDebtSummaryDTO>> GetPartnerDebt(int partnerId, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: Receivable gốc của đối tác và phần còn nợ (M2 tab 1 — R-08-11-11, UI-08-11-5), cũ nhất trước, phân trang.
    /// Tham số: <paramref name="command"/>, <paramref name="ct"/>. Trả về: trang dòng. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="command">Đối tác, cờ «chỉ còn nợ», trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang phần còn nợ.</returns>
    Task<APIResponse<List<PartnerReceivableLineDTO>>> SearchReceivablesAsync(PartnerReceivableSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: phiếu thu và phiếu đảo của đối tác (M2 tab 2 — UI-08-11-6), mới nhất trước, phân trang.
    /// Tham số: <paramref name="command"/>, <paramref name="ct"/>. Trả về: trang phiếu. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="command">Đối tác và trang.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trang phiếu.</returns>
    Task<APIResponse<List<PartnerReceiptItemDTO>>> SearchReceiptsAsync(PartnerReceiptSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: chi tiết một phiếu (M6) + dòng phân bổ + liên kết đảo. Tham số: <paramref name="id"/>, <paramref name="ct"/>.
    /// Trả về: chi tiết; khách sạn khác ⇒ 403; không còn ⇒ «Dữ liệu không tồn tại». Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="id">Số phiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết phiếu.</returns>
    Task<APIResponse<PartnerReceiptDetailDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: ngữ cảnh hộp lập phiếu (M3 — R-08-11-15, 16, 23, 27): công nợ, ngày hệ thống, dịch vụ chọn được, ≤ 500 Receivable còn nợ cũ nhất.
    /// Tham số: <paramref name="partnerId"/>, <paramref name="ct"/>. Trả về: ngữ cảnh. Tác dụng phụ: chỉ đọc.
    /// </summary>
    /// <param name="partnerId">Đối tác.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh lập phiếu.</returns>
    Task<APIResponse<PartnerReceiptCreateContextDTO>> GetCreateContext(int partnerId, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: K20 — lập phiếu thu và phân bổ (R-08-11-15…34, 49) trong MỘT giao dịch TX-19.
    /// Tham số: <paramref name="model"/> — lệnh; <paramref name="ct"/> — token huỷ. Trả về: kết quả (OK · ERR-DUP · ERR-STATE · mã từ chối). Tác dụng phụ: INSERT phiếu + phân bổ + nhật ký + CommandRequest.
    /// </summary>
    /// <param name="model">Lệnh lập phiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả lệnh.</returns>
    Task<APIResponse<PartnerReceiptSaveResultDTO>> Create(CreatePartnerReceiptCommand model, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: K21 — đảo một phiếu thu (R-08-11-35…37, 50): ghi THÊM phiếu Kind 1, phiếu gốc và phân bổ giữ nguyên.
    /// Tham số: <paramref name="model"/> — lệnh; <paramref name="ct"/> — token huỷ. Trả về: kết quả. Tác dụng phụ: INSERT phiếu đảo + nhật ký + CommandRequest.
    /// </summary>
    /// <param name="model">Lệnh đảo phiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả lệnh.</returns>
    Task<APIResponse<PartnerReceiptSaveResultDTO>> Reverse(ReversePartnerReceiptCommand model, CancellationToken ct = default);
}
