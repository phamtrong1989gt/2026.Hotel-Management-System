using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ module Sản phẩm (F-02-11, R-02-11-1…28) — mọi thao tác chỉ trong khách sạn của request (repository có phạm vi).
/// </summary>
public interface IProductService : IService<Product>, ICrudServiceSplit<ProductDTO, CreateProductCommand, EditProductCommand, ProductSearchPagedCommand>
{
    /// <summary>Hàm làm gì: đếm cho hàng chip trạng thái theo cùng bộ lọc (bỏ qua lọc Trạng thái).</summary>
    /// <param name="command">Điều kiện lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Chip «Tất cả» · Sử dụng · Ngừng sử dụng.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(ProductCountCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: số tham chiếu theo bảng của một sản phẩm (DC-12 — R-02-11-6 / 19 / 20).</summary>
    /// <param name="id">Id sản phẩm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các bảng có số &gt; 0.</returns>
    Task<APIResponse<List<ProductReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default);

    /// <summary>Hàm làm gì: số tham chiếu của các dòng đang Sử dụng đã chọn (hộp ngừng sử dụng hàng loạt — R-02-11-27).</summary>
    /// <param name="req">Danh sách Id.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các dòng có tham chiếu.</returns>
    Task<APIResponse<List<ProductBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Hàm làm gì: đặt Sử dụng hàng loạt (R-02-11-27).</summary>
    /// <param name="req">Yêu cầu lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Hàm làm gì: đặt Ngừng sử dụng hàng loạt (R-02-11-20 / 27).</summary>
    /// <param name="req">Yêu cầu lô.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Hàm làm gì: đổi giá bán, giá nhập và cờ kho (quyền <c>EditPricing</c> — R-02-11-16…18, 28). Tắt cờ kho khi còn tồn khác 0 ở bất kỳ kho nào bị từ chối STOCK_REMAINS dưới ô <c>UseWarehouse</c> (R-02-11-30).</summary>
    /// <param name="model">Lệnh đổi giá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Sản phẩm sau khi đổi (kèm cờ nhắc tồn đầu kỳ).</returns>
    Task<APIResponse<ProductDTO>> EditPricing(EditProductPricingCommand model, CancellationToken ct = default);

    /// <summary>Hàm làm gì: dịch vụ <c>BillType</c> 1 đang Sử dụng của khách sạn cho ô «Dịch vụ liên kết» (R-02-11-12).</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 50 dịch vụ, Mã tăng dần.</returns>
    Task<APIResponse<List<ProductServiceOptionDTO>>> SearchServices(ProductServiceLookupCommand command, CancellationToken ct = default);

    /// <summary>Hàm làm gì: đơn vị tính CỦA KHÁCH SẠN đang làm việc cho ô chọn «Đơn vị tính» và ô lọc cột Đơn vị (R-02-11-5, R-01-03-18; A-97).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>MỌI đơn vị của khách sạn (kể cả Ngừng sử dụng, kèm <c>Status</c> — bên dùng tự ẩn khỏi ô chọn mới), Tên tăng dần theo bảng so sánh tiếng Việt.</returns>
    Task<APIResponse<List<MinUnitDTO>>> SearchUnits(CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: kiểm MỌI luật nghiệp vụ của thao tác Thêm (trừ trùng Mã / Tên) mà KHÔNG ghi — lượt «Kiểm tra» và lượt «Nhập» của Nhập Excel dùng CÙNG bộ kiểm với Thêm (R-02-11-26).
    /// Tham số: <paramref name="model"/> — lệnh đã dựng từ dòng tệp; <paramref name="ct"/> — token huỷ. Trả về: thông điệp lỗi hoặc null khi đạt. Tác dụng phụ: đọc CSDL.
    /// </summary>
    /// <param name="model">Lệnh thêm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Thông điệp lỗi hoặc null.</returns>
    Task<string?> ValidateNewAsync(CreateProductCommand model, CancellationToken ct = default);
}
