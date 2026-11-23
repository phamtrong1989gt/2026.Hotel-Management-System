using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Hợp đồng dịch vụ của kho (<see cref="Warehouse"/>) — đúng các hàm mà <c>api.yaml</c> khai: SearchPaged · GetById · Create · Edit · Delete · BatchDelete (thành viên của <see cref="ICrudServiceSplit{TDto, TCreateCmd, TEditCmd, TSearch}"/>)
/// + Count · CountReferences · CountReferencesBatch · BatchActivate · BatchDeactivate (khai thêm ở đây). KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22). Module CHỈ lưu danh mục kho: KHÔNG ghi sổ kho / kiểm kê / chuyển kho / dòng giao dịch, KHÔNG tính tồn, KHÔNG phát sự kiện (R-02-16-15).
/// Mọi hàm chỉ làm việc trong khách sạn của vai trò đang dùng (repository có phạm vi — H1, A-84): KHÔNG có tham số <c>HotelId</c> ở bất kỳ hàm nào (A-83).
/// </summary>
public interface IWarehouseService :
    IService<Warehouse>,
    ICrudServiceSplit<WarehouseDTO, CreateWarehouseCommand, EditWarehouseCommand, WarehouseSearchPagedCommand>
{
    /// <summary>Đếm cho hàng chip trạng thái: «Tất cả» + Sử dụng + Không sử dụng, theo bộ lọc Mã / Tên (bỏ qua cột chip).</summary>
    /// <param name="command">Bộ lọc như SearchPaged.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(WarehouseCountCommand command, CancellationToken ct = default);

    /// <summary>Đếm số bản ghi đang tham chiếu kho theo từng bảng (<c>Service</c> kèm số đang Sử dụng + ≤ 10 mã, <c>TransactionItem</c>, <c>StockMovement</c>, <c>StockCount</c>, <c>StockTransfer</c>) — cho hộp xác nhận xoá (M3), cảnh báo ngừng sử dụng (M4) và thông báo chặn kho xuất của dịch vụ trong hộp sửa.</summary>
    /// <param name="id">Id kho.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách (tên bảng, tổng, đang Sử dụng, mã dịch vụ) chỉ gồm bảng có tổng &gt; 0; rỗng = không bị cản.</returns>
    Task<APIResponse<List<WarehouseReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default);

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp M6 «Đặt Ngừng sử dụng hàng loạt»: các dòng ĐANG Sử dụng trong số đã chọn có tham chiếu, là Kho chính hoặc có dịch vụ đang dùng làm kho xuất (MỘT truy vấn gom mỗi bảng).</summary>
    /// <param name="req">Thân lô — chỉ dùng <c>SelectedIds</c>.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng (Id, Mã, Tên, tổng, đang Sử dụng làm kho xuất, cờ Kho chính); rỗng = có thể ngừng thẳng không cần cảnh báo.</returns>
    Task<APIResponse<List<WarehouseBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Sử dụng hàng loạt — <c>IsActive = true</c> từng dòng, bỏ qua dòng đã Sử dụng (non-atomic, idempotent; quyền Edit).</summary>
    /// <param name="req">Thân lô (<c>SelectedIds</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Ngừng sử dụng hàng loạt — <c>IsActive = false</c> từng dòng, bỏ qua dòng đã Ngừng; dòng Kho chính hoặc là kho xuất của dịch vụ đang Sử dụng bị chặn (non-atomic, idempotent; quyền Edit). Bước cảnh báo tham chiếu là của giao diện.</summary>
    /// <param name="req">Thân lô (<c>SelectedIds</c>).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default);
}
