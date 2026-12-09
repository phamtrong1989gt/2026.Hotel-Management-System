using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ KHO (module #38 — MOD-12 F-12-01 tồn kho, F-12-02 sổ biến động, F-12-03 nhập kho K57, F-12-05 đối soát + kiểm toàn vẹn). THEO KHÁCH SẠN (H1): mọi đọc / ghi qua repository có phạm vi.
/// K59 (ghi kho tự động) KHÔNG nằm ở đây — xem <see cref="StockFolioSink"/>.
/// </summary>
public interface IStockService : IService<StockMovement>
{
    /// <summary>M1 — danh sách tồn kho (R-12-01-3, 5, 10…18). Tham số: <paramref name="command"/>; <paramref name="ct"/>. Trả về: trang dòng tồn + tổng. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang dòng tồn.</returns>
    Task<APIResponse<List<StockInventoryDTO>>> SearchInventory(StockInventorySearchCommand command, CancellationToken ct = default);

    /// <summary>Hàng chip Tình trạng của M1 (UI-12-01-2). Trả về: «Tất cả» + năm chip. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Tham số (bỏ qua Tình trạng).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Danh sách chip.</returns>
    Task<APIResponse<List<StatusCountDTO<EStockLevel>>>> CountInventory(StockInventorySearchCommand command, CancellationToken ct = default);

    /// <summary>M2 — sổ biến động (R-12-02-4…16). Trả về: trang dòng sổ. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang dòng sổ.</returns>
    Task<APIResponse<List<StockMovementDTO>>> SearchPagedAsync(StockMovementSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>Hàng chip Loại của M2 (UI-12-02-3). Trả về: «Tất cả» + ba chip. Tác dụng phụ: chỉ đọc.</summary>
    /// <param name="command">Tham số (bỏ qua Loại).</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Danh sách chip.</returns>
    Task<APIResponse<List<StatusCountDTO<EStockMovementType>>>> Count(StockMovementSearchPagedCommand command, CancellationToken ct = default);

    /// <summary>M3 — một dòng sổ. Không còn / khách sạn khác ⇒ «Dữ liệu không tồn tại».</summary>
    /// <param name="id">Id dòng sổ.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Chi tiết dòng sổ.</returns>
    Task<APIResponse<StockMovementDetailDTO>> GetById(int id, CancellationToken ct = default);

    /// <summary>Ô chọn sản phẩm của hộp Nhập kho (UseWarehouse + Status true — R-12-03-3).</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tối đa 20 mục.</returns>
    Task<APIResponse<List<StockProductOptionDTO>>> SearchProducts(StockProductLookupCommand command, CancellationToken ct = default);

    /// <summary>Ô lọc sản phẩm của M2 / M5 (mọi sản phẩm của khách sạn — R-12-02-10).</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tối đa 20 mục.</returns>
    Task<APIResponse<List<StockProductOptionDTO>>> SearchFilterProducts(StockProductLookupCommand command, CancellationToken ct = default);

    /// <summary>Ngày hệ thống + danh sách kho.</summary>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Ngữ cảnh.</returns>
    Task<APIResponse<StockFormContextDTO>> GetFormContext(CancellationToken ct = default);

    /// <summary>Dải tồn của hộp Nhập kho (R-12-03-10).</summary>
    /// <param name="query">Sản phẩm + kho.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tồn hiện tại.</returns>
    Task<APIResponse<StockReceiveStockDTO>> GetStock(StockReceiveStockQuery query, CancellationToken ct = default);

    /// <summary>K57 Nhập kho (R-12-03-1…25). Tác dụng phụ: INSERT một dòng Import + nhật ký + CommandRequest trong giao dịch TX-13; EV-13 khi tồn còn âm.</summary>
    /// <param name="model">Lệnh.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Kết quả.</returns>
    Task<APIResponse<StockReceiveResultDTO>> Receive(ReceiveStockCommand model, CancellationToken ct = default);

    /// <summary>M5 — đối soát dòng kho tự sinh (R-12-05-21…24).</summary>
    /// <param name="command">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang dòng tự sinh.</returns>
    Task<APIResponse<List<StockReconciliationDTO>>> SearchReconciliation(StockReconciliationSearchCommand command, CancellationToken ct = default);

    /// <summary>M6 — một dòng tự sinh kèm giao dịch nguồn.</summary>
    /// <param name="id">Id dòng kho.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Chi tiết.</returns>
    Task<APIResponse<StockReconciliationDTO>> GetReconciliationById(int id, CancellationToken ct = default);

    /// <summary>M7 — tab Kiểm toàn vẹn kho (R-12-05-38, 39).</summary>
    /// <param name="command">Tham số.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Trang vướng.</returns>
    Task<APIResponse<List<StockIntegrityIssueDTO>>> SearchIntegrity(StockIntegritySearchCommand command, CancellationToken ct = default);
}
