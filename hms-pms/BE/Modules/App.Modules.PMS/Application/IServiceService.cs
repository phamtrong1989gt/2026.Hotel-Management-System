using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ nghiệp vụ của DỊCH VỤ (MOD-02 · F-02-10, module Service #15) — danh mục THEO KHÁCH SẠN. <see cref="ICrudServiceSplit{TDto,TCreate,TEdit,TSearch}"/> của lõi đã khai SearchPaged / GetById / Create / Edit / Delete / BatchDelete;
/// các hàm dưới đây là phần THÊM: hàng chip, đếm tham chiếu (một dòng + theo lô), bật / tắt hàng loạt, ĐỔI GIÁ THUẾ PHÍ (đơn + hàng loạt «nhập một giá trị»), các hàm ô chọn và mức mặc định của khách sạn.
/// </summary>
public interface IServiceService :
    IService<Service>,
    ICrudServiceSplit<ServiceDTO, CreateServiceCommand, EditServiceCommand, ServiceSearchPagedCommand>
{
    /// <summary>Đếm số dịch vụ theo trạng thái Sử dụng / Ngừng sử dụng cho hàng chip (GET Count).</summary>
    /// <param name="command">Bộ lọc (bỏ qua cột chip Status).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Danh sách chip «Tất cả · Sử dụng · Ngừng sử dụng» kèm số đếm.</returns>
    Task<APIResponse<List<StatusCountDTO<EFlagStatus>>>> Count(ServiceCountCommand command, CancellationToken ct = default);

    /// <summary>Đếm tham chiếu của MỘT dịch vụ theo từng bảng (DC-12; R-02-10-35/36/37).</summary>
    /// <param name="id">Id dịch vụ.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các bảng có tham chiếu.</returns>
    Task<APIResponse<List<ServiceReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default);

    /// <summary>Đếm tham chiếu THEO LÔ cho hộp xác nhận «Đặt Ngừng sử dụng» hàng loạt (recipe B24).</summary>
    /// <param name="req">Lô dòng đã chọn (chỉ dùng SelectedIds).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Mỗi dòng ĐANG Sử dụng có số tham chiếu &gt; 0.</returns>
    Task<APIResponse<List<ServiceBatchReferenceCountDTO>>> CountReferencesBatch(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Sử dụng hàng loạt.</summary>
    /// <param name="req">Lô dòng đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchActivateAsync(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>Đặt Ngừng sử dụng hàng loạt.</summary>
    /// <param name="req">Lô dòng đã chọn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchDeactivateAsync(BatchActionRequest req, CancellationToken ct = default);

    /// <summary>ĐỔI GIÁ, THUẾ, PHÍ của MỘT dịch vụ Revenue (R-02-10-15…18; quyền ChangePricing).</summary>
    /// <param name="model">Bốn giá trị mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Bản ghi đã lưu hoặc lỗi.</returns>
    Task<APIResponse<ServiceDTO>> ChangePricing(ChangeServicePricingCommand model, CancellationToken ct = default);

    /// <summary>Đổi THUẾ SUẤT hàng loạt — MỘT giá trị cho mọi dòng chọn (quyền ChangePricing; GAP G1).</summary>
    /// <param name="req">Lô dòng đã chọn + giá trị mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchSetTaxRateAsync(ServiceBatchRateRequest req, CancellationToken ct = default);

    /// <summary>Đổi PHÍ DỊCH VỤ hàng loạt — MỘT giá trị cho mọi dòng chọn (quyền ChangePricing; GAP G1).</summary>
    /// <param name="req">Lô dòng đã chọn + giá trị mới.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Kết quả từng dòng.</returns>
    Task<APIResponse<BatchActionResult>> BatchSetServiceChargeAsync(ServiceBatchRateRequest req, CancellationToken ct = default);

    /// <summary>Ô chọn loại dịch vụ của khách sạn (kèm Nature / PaymentKind / RequireRoom).</summary>
    /// <param name="command">Từ khoá + cờ chỉ loại đang Sử dụng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 50 loại theo Mã tăng dần.</returns>
    Task<APIResponse<List<ServiceTypeOptionDTO>>> SearchServiceTypes(ServiceTypeLookupCommand command, CancellationToken ct = default);

    /// <summary>Ô chọn kho xuất — kho đang Sử dụng của khách sạn.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tối đa 50 kho theo Mã tăng dần.</returns>
    Task<APIResponse<List<ServiceWarehouseOptionDTO>>> SearchWarehouses(ServiceWarehouseLookupCommand command, CancellationToken ct = default);

    /// <summary>Đơn vị tính CỦA KHÁCH SẠN đang làm việc cho ô chọn «Đơn vị tính» và ô lọc cột Đơn vị (R-02-10-8, R-01-03-18; A-97).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>MỌI đơn vị của khách sạn (kể cả Ngừng sử dụng, kèm <c>Status</c>), Tên tăng dần theo bảng so sánh tiếng Việt.</returns>
    Task<APIResponse<List<MinUnitDTO>>> SearchUnits(CancellationToken ct = default);

    /// <summary>Mức Tax đang Sử dụng của khách sạn (chỉ giá trị) cho ô «Chọn từ danh mục» thuế suất.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các mức theo Percentage tăng dần.</returns>
    Task<APIResponse<List<ServiceRateLevelDTO>>> SearchTaxLevels(ServiceRateLookupCommand command, CancellationToken ct = default);

    /// <summary>Mức ServiceCharge đang Sử dụng của khách sạn (chỉ giá trị) cho ô «Chọn từ danh mục» phí dịch vụ.</summary>
    /// <param name="command">Từ khoá.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các mức theo Percentage tăng dần.</returns>
    Task<APIResponse<List<ServiceRateLevelDTO>>> SearchChargeLevels(ServiceRateLookupCommand command, CancellationToken ct = default);

    /// <summary>Mức thuế / phí mặc định của khách sạn để điền sẵn lúc thêm dịch vụ Revenue (R-02-10-12).</summary>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Hai mức mặc định (null khi cột trống).</returns>
    Task<APIResponse<ServiceCreateDefaultsDTO>> GetCreateDefaults(CancellationToken ct = default);
}
