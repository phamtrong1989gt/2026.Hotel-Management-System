using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ chuyển kho (MOD-12 · F-12-07): danh sách và xem phiếu (chỉ đọc), tra sản phẩm / kho / tồn cho hộp «Chuyển kho», và lệnh K58 <c>TransferStock</c>.
/// Phiếu chỉ ghi thêm: KHÔNG có hàm sửa / xoá (R-12-07-20). Mọi dữ liệu theo khách sạn của vai trò (R-12-07-2).
/// </summary>
public interface IStockTransferService : IService<StockTransfer>
{
    /// <summary>Hàm làm gì: danh sách phiếu phân trang, lọc và sắp ở máy chủ (R-12-07-25 / 26). Tham số: bộ lọc + phân trang; token huỷ. Trả về: một trang phiếu. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Bộ lọc + phân trang / sắp.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Một trang phiếu kèm tổng số dòng.</returns>
    Task<APIResponse<List<StockTransferDTO>>> SearchPagedAsync(StockTransferSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: một phiếu kèm đơn vị tính. Tham số: số phiếu; token huỷ. Trả về: phiếu hoặc «Dữ liệu không tồn tại» (kể cả phiếu khách sạn khác). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="id">Số phiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chi tiết phiếu.</returns>
    Task<APIResponse<StockTransferDetailDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: các dòng sổ kho mang <c>TransferId</c> của một phiếu (Export trước, Import sau). Tham số: số phiếu; token huỷ. Trả về: các dòng, hoặc «Dữ liệu không tồn tại» khi phiếu không còn / thuộc khách sạn khác. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="id">Số phiếu.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng sổ kho của phiếu.</returns>
    Task<APIResponse<List<StockTransferMovementDTO>>> GetMovements(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: tìm sản phẩm theo dõi kho đang Sử dụng cho ô chọn (R-12-07-4). Tham số: từ khoá; token huỷ. Trả về: tối đa 20 sản phẩm theo Mã. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chọn.</returns>
    Task<APIResponse<List<StockTransferProductOptionDTO>>> SearchProducts(StockTransferProductLookupCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: tìm sản phẩm cho Ô LỌC của danh sách phiếu — MỌI sản phẩm của khách sạn, kể cả đã ngừng sử dụng hoặc thôi theo dõi kho, để tra phiếu cũ (R-12-07-25); nhãn nêu tình trạng. Tham số: từ khoá; token huỷ. Trả về: tối đa 20 sản phẩm theo Mã. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chọn của ô lọc.</returns>
    Task<APIResponse<List<StockTransferProductOptionDTO>>> SearchFilterProducts(StockTransferProductLookupCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: ngày hệ thống (VW-01) và danh sách kho cho hộp và hàng lọc. Tham số: token huỷ. Trả về: ngữ cảnh. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Ngữ cảnh mở hộp.</returns>
    Task<APIResponse<StockTransferFormContextDTO>> GetFormContext(CancellationToken ct = default);

    /// <summary>Hàm làm gì: tồn của sản phẩm ở hai kho tại ngày hệ thống (R-12-07-23). Tham số: sản phẩm + hai kho; token huỷ. Trả về: tồn và đơn vị tính. Tác dụng phụ: chỉ đọc, không khoá.</summary>
    /// <param name="query">Sản phẩm và hai kho.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tồn hai kho.</returns>
    Task<APIResponse<StockTransferStockDTO>> GetStock(StockTransferStockQuery query, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: K58 <c>TransferStock</c> — chuyển một sản phẩm từ kho nguồn sang kho đích trong MỘT giao dịch TX-28. Tham số: lệnh; token huỷ.
    /// Trả về: phiếu vừa ghi; kết quả cũ khi gửi lại cùng <c>RequestId</c>; hoặc lỗi kèm <c>ResultCode</c> / tên ô. Tác dụng phụ: một phiếu + hai dòng sổ kho + một dòng nhật ký + <c>CommandRequest</c>; EV-13 khi tồn còn âm.
    /// </summary>
    /// <param name="model">Lệnh chuyển kho.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả chuyển kho.</returns>
    Task<APIResponse<StockTransferSaveResultDTO>> CreateStockTransfer(CreateStockTransferCommand model, CancellationToken ct = default);
}
