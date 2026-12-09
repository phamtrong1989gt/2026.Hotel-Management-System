using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ hoá đơn điện tử (MOD-09 · F-09-01, 02, 03; K37…K42 — module #34). Mọi lệnh ghi mang <c>RequestId</c> (DC-08); khách sạn suy từ vai trò (A-83).
/// </summary>
public interface IEInvoiceService : IService<EInvoice>, ISearchPagedService<EInvoiceListItemDTO, EInvoiceSearchPagedCommand>
{
    /// <summary>Hàm làm gì: chip trạng thái của nhóm danh sách. Tham số: bộ lọc; token. Trả về: chip. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chip.</returns>
    Task<APIResponse<List<StatusCountDTO<EInvoiceStatus>>>> Count(EInvoiceSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ngữ cảnh màn (ngày hệ thống, thiết lập, cấu hình + khả năng). Tham số: token. Trả về: ngữ cảnh. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    Task<APIResponse<EInvoiceContextDTO>> GetContext(CancellationToken ct = default);

    /// <summary>Hàm làm gì: tìm bill (M2 / M3 / bill điều chỉnh). Tham số: bộ lọc; token. Trả về: trang bill. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bill.</returns>
    Task<APIResponse<List<EInvoiceBillDTO>>> SearchBills(EInvoiceBillSearchCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: dựng thử nháp (CHỈ ĐỌC). Tham số: lệnh; token. Trả về: dựng thử. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dựng thử.</returns>
    Task<APIResponse<EInvoiceDraftPreviewDTO>> PrepareDraft(EInvoicePrepareDraftCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: tìm người mua (đối tác / khách). Tham số: bộ lọc; token. Trả về: danh sách. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Người mua.</returns>
    Task<APIResponse<List<EInvoiceBuyerOptionDTO>>> SearchBuyers(EInvoiceBuyerSearchCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: chi tiết hoá đơn. Tham số: mã; token. Trả về: chi tiết. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="id">Mã.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết.</returns>
    Task<APIResponse<EInvoiceDetailDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K37 lập nháp (tách k nháp khi vượt trần). Tham số: lệnh; token. Trả về: kết quả. Tác dụng phụ: một giao dịch ghi.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceWriteResultDTO>> CreateDraft(CreateEInvoiceDraftCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: sửa nháp. Tham số: lệnh; token. Trả về: kết quả. Tác dụng phụ: một giao dịch ghi.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceWriteResultDTO>> EditDraft(EditEInvoiceDraftCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K38 xoá cứng nháp. Tham số: lệnh; token. Trả về: kết quả. Tác dụng phụ: một giao dịch ghi.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceWriteResultDTO>> DeleteDraft(DeleteEInvoiceDraftCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Kiểm tra nháp (không đổi dữ liệu trừ xoá Cần kiểm lại). Tham số: mã; token. Trả về: vướng. Tác dụng phụ: có thể xoá cờ.</summary>
    /// <param name="command">Mã hoá đơn + RequestId (lệnh có thể ghi cờ).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Vướng.</returns>
    Task<APIResponse<EInvoiceValidationDTO>> Validate(EInvoiceValidateCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Lấy số giấy tờ của khách (VW-18). Tham số: truy vấn; token. Trả về: số + loại. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="query">Truy vấn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số giấy tờ.</returns>
    Task<APIResponse<EInvoiceIdCardDTO>> LoadIdCard(EInvoiceIdCardQuery query, CancellationToken ct = default);

    /// <summary>Hàm làm gì: xem trước nháp (file PDF trong bộ nhớ). Tham số: mã; token. Trả về: nội dung file hoặc lỗi. Tác dụng phụ: một dòng EInvoiceProviderLog Action 7.</summary>
    /// <param name="id">Mã.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>File.</returns>
    Task<APIResponse<EInvoicePreviewFileDTO>> PreviewDraft(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K39 ký. Tham số: lệnh; token. Trả về: kết quả. Tác dụng phụ: TX-15.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceWriteResultDTO>> Sign(EInvoiceSignCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: Ký và phát hành một thao tác (OneStep). Tham số: lệnh; token. Trả về: kết quả. Tác dụng phụ: hai TX-15 + gọi nhà cung cấp.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceWriteResultDTO>> SignIssue(EInvoiceSignCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K40 phát hành / thử lại. Tham số: lệnh; token. Trả về: kết quả. Tác dụng phụ: gọi nhà cung cấp + ghi log + TX-15.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceWriteResultDTO>> Issue(EInvoiceIssueCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: đối soát. Tham số: lệnh; token. Trả về: kết quả. Tác dụng phụ: gọi Tra cứu + log.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceWriteResultDTO>> Reconcile(EInvoiceReconcileCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K41 huỷ hoá đơn đã ký. Tham số: lệnh; token. Trả về: kết quả. Tác dụng phụ: TX-15.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceWriteResultDTO>> CancelSigned(CancelSignedEInvoiceCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K37 lập nháp điều chỉnh. Tham số: lệnh; token. Trả về: kết quả. Tác dụng phụ: TX-15.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceWriteResultDTO>> CreateAdjustment(CreateEInvoiceRelationCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K37 lập nháp thay thế. Tham số: lệnh; token. Trả về: kết quả. Tác dụng phụ: TX-15.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceWriteResultDTO>> CreateReplacement(CreateEInvoiceRelationCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: sửa nháp điều chỉnh. Tham số: lệnh; token. Trả về: kết quả. Tác dụng phụ: một giao dịch ghi.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceWriteResultDTO>> EditAdjustment(EditEInvoiceAdjustmentCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: K42 huỷ hoá đơn đã phát hành. Tham số: lệnh; token. Trả về: kết quả. Tác dụng phụ: gọi Huỷ (khi có) + TX-15.</summary>
    /// <param name="command">Lệnh.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<EInvoiceWriteResultDTO>> CancelIssued(CancelIssuedEInvoiceCommand command, CancellationToken ct = default);
}
