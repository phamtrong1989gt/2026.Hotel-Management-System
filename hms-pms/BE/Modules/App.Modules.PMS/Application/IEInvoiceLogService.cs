using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ tra cứu hoá đơn và nhật ký nhà cung cấp (MOD-09 · F-09-06 — module #35, A-147). CHỈ ĐỌC (R-09-06-2): ghi duy nhất <c>adm.Log</c> khi xem payload. Khách sạn suy từ vai trò (A-83).
/// Root kỹ thuật <see cref="EInvoiceProviderRef"/> (khung controller); màn đọc <c>EInvoice</c> / <c>EInvoiceProviderLog</c>.
/// </summary>
public interface IEInvoiceLogService : IService<EInvoiceProviderRef>, ISearchPagedService<EInvoiceLogListItemDTO, EInvoiceLogSearchPagedCommand>
{
    /// <summary>Hàm làm gì: chip trạng thái — đếm hoá đơn theo khách sạn, KHÔNG theo bộ lọc khác (R-09-06-41). Tham số: token. Trả về: chip Tất cả + 6 trạng thái. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chip.</returns>
    Task<APIResponse<List<StatusCountDTO<EInvoiceStatus>>>> Count(CancellationToken ct = default);

    /// <summary>Hàm làm gì: ngữ cảnh màn — ngày D (VW-01), thời hạn lưu, số hoá đơn quá hạn lưu, mặc định hộp M7 (R-09-06-9, 10, 41). Tham số: token. Trả về: ngữ cảnh. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    Task<APIResponse<EInvoiceLogContextDTO>> GetContext(CancellationToken ct = default);

    /// <summary>Hàm làm gì: chi tiết hoá đơn chỉ đọc (R-09-06-13…20). Tham số: Id; token. Trả về: chi tiết hoặc «Dữ liệu không tồn tại» (khách sạn khác / không còn). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="id">Mã hoá đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết.</returns>
    Task<APIResponse<EInvoiceLogDetailDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: thẻ Nhật ký nhà cung cấp (R-09-06-21…23) — không trả payload. Tham số: bộ lọc; token. Trả về: một trang. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang.</returns>
    Task<APIResponse<List<EInvoiceProviderLogListItemDTO>>> LogSearchPagedAsync(EInvoiceProviderLogSearchCommand command, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: nội dung gửi và nhận của một dòng log (R-09-06-23…26) — nguyên văn, mỗi phần cắt 20000 ký tự. Tham số: Id dòng log; token.
    /// Trả về: nội dung, hoặc NOT_FOUND / NO_PAYLOAD. Tác dụng phụ: ghi MỘT dòng <c>adm.Log</c> (mã dòng log, mã hoá đơn — KHÔNG nội dung) trước khi trả.
    /// </summary>
    /// <param name="id">Mã dòng log.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Nội dung.</returns>
    Task<APIResponse<EInvoiceProviderPayloadDTO>> ViewPayload(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: bill đã lập hoá đơn của một đơn / một giao dịch (R-09-06-28, 29). Tham số: mã đặt phòng hoặc mã giao dịch; token. Trả về: bill + hoá đơn giữ khoá. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Mã tra cứu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bill.</returns>
    Task<APIResponse<List<EInvoiceLockBillDTO>>> SearchLocks(EInvoiceLockSearchCommand command, CancellationToken ct = default);
}
