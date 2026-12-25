using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dịch vụ hồ sơ khách (MOD-03 · F-03-03, F-03-04) — THEO KHÁCH SẠN: mọi thao tác GHI chỉ ở khách sạn của vai trò (A-83, A-84); đọc chéo CHỈ ĐỌC ở SearchPaged / GetById. Hàm khớp 1-1 với endpoint của <c>api.yaml</c>
/// (Export: <see cref="ICustomerExportSource"/>; Nhập: <c>CustomerImportService</c>). Module khác dùng <see cref="ICustomerCommands"/> và <see cref="ICustomerDirectory"/>.
/// </summary>
public interface ICustomerService : IService<Customer>, ISearchPagedService<CustomerDTO, CustomerSearchPagedCommand>
{
    /// <summary>Nạp một hồ sơ; <paramref name="hotelId"/> khác khách sạn của vai trò ⇒ đọc chéo CHỈ ĐỌC.</summary>
    Task<APIResponse<CustomerDTO>> GetById(int id, int? hotelId, CancellationToken ct = default);

    /// <summary>Số khách theo từng hạng khách đang dùng + «Tất cả», cho hàng chip của danh sách.</summary>
    Task<APIResponse<List<CustomerGuestClassCountDTO>>> Count(CustomerCountCommand command, CancellationToken ct = default);

    /// <summary>Khách sạn cho ô lọc Khách sạn (tối đa 10).</summary>
    Task<APIResponse<List<CustomerHotelOptionDTO>>> SearchHotels(string? key, CancellationToken ct = default);

    /// <summary>Người dùng cho ô «Nhân viên chăm sóc» (tối đa 10; chỉ Id + tên).</summary>
    Task<APIResponse<List<CustomerCareStaffOptionDTO>>> SearchCareStaff(string? key, CancellationToken ct = default);

    /// <summary>Hạng khách cho ô chọn / ô lọc «Hạng khách»: danh mục của khách sạn của vai trò, hoặc của khách sạn đang xem (<paramref name="hotelId"/> khác ⇒ đọc chéo CHỈ ĐỌC — R-03-03-16, A-97).</summary>
    Task<APIResponse<List<MinGuestClassDTO>>> SearchGuestClasses(int? hotelId, CancellationToken ct = default);

    /// <summary>Khách trùng cho hộp cảnh báo (R-03-03-24…26, 31).</summary>
    Task<APIResponse<List<CustomerDuplicateDTO>>> FindDuplicates(FindCustomerDuplicatesCommand command, CancellationToken ct = default);

    /// <summary>Đếm tham chiếu một khách theo bảng (R-03-03-36).</summary>
    Task<APIResponse<List<CustomerReferenceCountDTO>>> CountReferences(int id, CancellationToken ct = default);

    /// <summary>Thêm khách (key K68) — đường ghi của form và mỗi dòng Nhập Excel.</summary>
    Task<APIResponse<CustomerDTO>> CreateCustomer(CreateCustomerCommand model, CancellationToken ct = default);

    /// <summary>Sửa khách.</summary>
    Task<APIResponse<CustomerDTO>> Edit(EditCustomerCommand model, CancellationToken ct = default);

    /// <summary>Xoá thật hồ sơ không còn tham chiếu (key K70).</summary>
    Task<APIResponse<CustomerDTO>> Delete(int id, CancellationToken ct = default);

    /// <summary>Tạo đối tác từ khách (R-03-03-55…57).</summary>
    Task<APIResponse<PartnerDTO>> CreatePartner(CreatePartnerFromCustomerCommand model, CancellationToken ct = default);

    /// <summary>Dữ liệu hộp «Đồng ý nhận thông báo».</summary>
    Task<APIResponse<CustomerConsentSheetDTO>> GetConsents(int customerId, CancellationToken ct = default);

    /// <summary>Lưu hộp «Đồng ý nhận thông báo».</summary>
    Task<APIResponse<CustomerConsentSheetDTO>> SaveConsents(SaveCustomerConsentsCommand model, CancellationToken ct = default);
}
