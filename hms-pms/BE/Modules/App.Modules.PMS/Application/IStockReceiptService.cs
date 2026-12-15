using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ PHIẾU NHẬP KHO (MOD-12 · F-12-03, A-197): danh sách / đếm / ô lọc / ngữ cảnh hộp / xem phiếu (chỉ đọc) và hai lệnh ghi — K57 <c>ReceiveStock</c> (lập phiếu) và K81 <c>CancelStockReceipt</c> (huỷ phiếu), mỗi lệnh MỘT giao dịch TX-13.
/// Thay API nhập MỘT sản phẩm cũ (<c>Stock/Receive</c>, đã BỎ). Phiếu và dòng sổ kho chỉ ghi thêm: KHÔNG có hàm sửa / xoá (R-12-03-18). Mọi dữ liệu theo khách sạn của vai trò (R-12-03-2).
/// </summary>
public interface IStockReceiptService : IService<StockReceipt>
{
    /// <summary>Hàm làm gì: danh sách phiếu phân trang, lọc và sắp ở máy chủ (R-12-03-29). Tham số: bộ lọc + phân trang; token huỷ. Trả về: một trang phiếu. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Bộ lọc + phân trang / sắp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang phiếu kèm tổng số dòng.</returns>
    Task<APIResponse<List<StockReceiptDTO>>> SearchPagedAsync(StockReceiptSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: số đếm của hàng chip trạng thái theo mọi bộ lọc TRỪ trạng thái. Tham số: bộ lọc; token huỷ. Trả về: Tất cả / Đã nhập / Đã huỷ. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Bộ lọc (bỏ qua trạng thái).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số đếm theo trạng thái.</returns>
    Task<APIResponse<StockReceiptCountDTO>> Count(StockReceiptSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: danh sách nạp sẵn của các ô lọc (kho, sản phẩm có theo dõi kho kể cả đã ngừng, người đã lập / huỷ). Tham số: token huỷ. Trả về: ba danh sách. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách của các ô lọc.</returns>
    Task<APIResponse<StockReceiptFilterOptionsDTO>> GetFilterOptions(CancellationToken ct = default);

    /// <summary>Hàm làm gì: ngữ cảnh mở hộp lập phiếu — ngày hệ thống, kho đang Sử dụng, sản phẩm đạt kèm tồn từng kho (MỘT lần gọi). Tham số: token huỷ. Trả về: ngữ cảnh. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh mở hộp.</returns>
    Task<APIResponse<StockReceiptFormContextDTO>> GetFormContext(CancellationToken ct = default);

    /// <summary>Hàm làm gì: một phiếu kèm các dòng và tồn hiện tại. Tham số: số phiếu; token huỷ. Trả về: phiếu hoặc «Không tìm thấy phiếu nhập» (kể cả phiếu khách sạn khác). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="id">Số phiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết phiếu.</returns>
    Task<APIResponse<StockReceiptDetailDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: K57 <c>ReceiveStock</c> — lập phiếu nhập kho nhiều dòng vào MỘT kho trong MỘT giao dịch TX-13. Tham số: lệnh; token huỷ.
    /// Trả về: phiếu vừa lập; kết quả cũ khi gửi lại cùng <c>RequestId</c>; hoặc lỗi kèm <c>ResultCode</c> / tên ô. Tác dụng phụ: một phiếu + một dòng sổ <c>Import</c> mỗi sản phẩm + MỘT dòng nhật ký + <c>CommandRequest</c>; EV-13 cho từng sản phẩm còn tồn âm.
    /// </summary>
    /// <param name="model">Lệnh lập phiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả lập phiếu.</returns>
    Task<APIResponse<StockReceiptSaveResultDTO>> Create(CreateStockReceiptCommand model, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: K81 <c>CancelStockReceipt</c> — huỷ cả phiếu bằng một dòng <c>Export</c> đối ứng mỗi sản phẩm (không xoá, không sửa dòng cũ), trong MỘT giao dịch TX-13. Tham số: lệnh; token huỷ.
    /// Trả về: phiếu đã huỷ; kết quả cũ khi gửi lại cùng <c>RequestId</c>; <c>ERR-STATE</c> khi phiếu đã huỷ; hoặc lỗi. Tác dụng phụ: một dòng Xuất mỗi sản phẩm + phiếu sang Đã huỷ + MỘT dòng nhật ký + <c>CommandRequest</c>; EV-13 cho từng sản phẩm còn tồn âm.
    /// </summary>
    /// <param name="model">Lệnh huỷ phiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả huỷ phiếu.</returns>
    Task<APIResponse<StockReceiptSaveResultDTO>> Cancel(CancelStockReceiptCommand model, CancellationToken ct = default);
}
