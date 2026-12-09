using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ KIỂM KÊ (module #39 — MOD-12 F-12-04 phiếu kiểm kê K60 / K61 / K62, F-12-06 duyệt K63 / từ chối K64 + ngưỡng CF-21). THEO KHÁCH SẠN (H1): mọi đọc / ghi qua repository có phạm vi.
/// Ghi kho qua đường ghi sổ dùng chung của #38 (<c>IStockMovementRepository</c> + <c>IStockTransferRowLock</c>; DEV CHỐT 4, A-132). Mọi lệnh ghi: <c>RequestId</c> (DC-08) + so sánh-rồi-ghi.
/// </summary>
public interface IStockCountService : IService<StockCount>
{
    /// <summary>M1 — danh sách phiếu (R-12-04-44). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang phiếu.</returns>
    Task<APIResponse<List<StockCountDTO>>> SearchPagedAsync(StockCountSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Chip Trạng thái của M1. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Tham số (bỏ qua Status).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Danh sách chip.</returns>
    Task<APIResponse<List<StatusCountDTO<EStockCountStatus>>>> Count(StockCountSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>M4 — phiếu đã gửi duyệt (R-12-06-31, 32). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang phiếu.</returns>
    Task<APIResponse<List<StockCountDTO>>> SearchReview(StockCountSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Chip Trạng thái của M4. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Tham số (bỏ qua Status).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Danh sách chip.</returns>
    Task<APIResponse<List<StatusCountDTO<EStockCountStatus>>>> CountReview(StockCountSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>M3 / M5 — đầu phiếu + đếm dòng + quyền quyết định của người xem. Không còn / khách sạn khác ⇒ «Dữ liệu không tồn tại».</summary>
    /// <param name="id">Số phiếu.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Đầu phiếu.</returns>
    Task<APIResponse<StockCountDetailDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Lưới dòng của M3 / M5 (đếm mù cho phiếu Nháp; tồn hiện tại cho phiếu Chờ duyệt). Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang dòng.</returns>
    Task<APIResponse<List<StockCountLineDTO>>> SearchLines(StockCountLineSearchCommand command, CancellationToken ct = default);

    /// <summary>Ngày hệ thống + kho + CF-21 + người xem.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    Task<APIResponse<StockCountFormContextDTO>> GetFormContext(CancellationToken ct = default);

    /// <summary>Ô chọn sản phẩm theo dõi kho (mọi Status — R-12-04-10).</summary>
    /// <param name="command">Từ khoá + phiếu.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tối đa 20 mục.</returns>
    Task<APIResponse<List<StockProductOptionDTO>>> SearchProducts(StockCountProductLookupCommand command, CancellationToken ct = default);

    /// <summary>K60 Lập phiếu. Tác dụng phụ: INSERT phiếu (+ dòng) + nhật ký + CommandRequest.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<StockCountSaveResultDTO>> Create(CreateStockCountCommand model, CancellationToken ct = default);

    /// <summary>Lưu nháp theo trang (thao tác con của K60).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<StockCountSaveResultDTO>> SaveDraft(SaveStockCountDraftCommand model, CancellationToken ct = default);

    /// <summary>Thêm một sản phẩm (thao tác con của K60).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<StockCountSaveResultDTO>> AddLine(AddStockCountLineCommand model, CancellationToken ct = default);

    /// <summary>Thêm mọi sản phẩm theo dõi kho chưa có dòng (R-12-04-12).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<StockCountSaveResultDTO>> AddAllLines(StockCountStateCommand model, CancellationToken ct = default);

    /// <summary>Bỏ một dòng (R-12-04-17, 19).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<StockCountSaveResultDTO>> RemoveLine(RemoveStockCountLineCommand model, CancellationToken ct = default);

    /// <summary>Lấy lại tồn (R-12-04-13, 14).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<StockCountSaveResultDTO>> RefreshStock(StockCountStateCommand model, CancellationToken ct = default);

    /// <summary>K62 Xoá phiếu nháp (xoá thật — R-12-04-39).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<StockCountSaveResultDTO>> Delete(StockCountStateCommand model, CancellationToken ct = default);

    /// <summary>K61 Ghi phiếu (R-12-04-20…33).</summary>
    /// <param name="model">Lệnh (Lines rỗng).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<StockCountSaveResultDTO>> Post(PostStockCountCommand model, CancellationToken ct = default);

    /// <summary>Xác nhận tồn mới và ghi lại (R-12-04-34).</summary>
    /// <param name="model">Lệnh (Lines ≥ 1).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<StockCountSaveResultDTO>> ConfirmPost(PostStockCountCommand model, CancellationToken ct = default);

    /// <summary>K63 Duyệt (R-12-06-3…16).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<StockCountSaveResultDTO>> Approve(ApproveStockCountCommand model, CancellationToken ct = default);

    /// <summary>K64 Từ chối (R-12-06-17…21).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<StockCountSaveResultDTO>> Reject(RejectStockCountCommand model, CancellationToken ct = default);

    /// <summary>Đặt ngưỡng CF-21 (R-12-06-26…30).</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<StockCountSettingResultDTO>> SetThreshold(SetStockCountThresholdCommand model, CancellationToken ct = default);
}
