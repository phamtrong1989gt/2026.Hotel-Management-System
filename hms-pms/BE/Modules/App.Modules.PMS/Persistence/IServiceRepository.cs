using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Service"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c> từ module Dịch vụ #15; trước đó là mô hình chỉ đọc của MeasureUnit / ServiceType / Warehouse). Mọi hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> đã lọc theo khách sạn của request.
/// Hàm gom nhóm của module ServiceType (#13) <see cref="CountByServiceTypeAsync"/>, Warehouse (#14) <see cref="CountByWarehouseAsync"/> GIỮ NGUYÊN chữ ký — nay đếm CHỈ trong khách sạn của request (module MeasureUnit đếm <c>Service.UnitId</c> trong khách sạn là đúng từ A-97); module Dịch vụ thêm <see cref="CountByStatusAsync"/> (hàng chip trạng thái).
/// </summary>
public interface IServiceRepository : IEntityBaseRepository<Service>, IRoutedRepository<IServiceRepository>, ICrossHotelWriteRepository<Service>
{
    /// <summary>
    /// Hàm làm gì: đếm dịch vụ theo từng loại dịch vụ bằng MỘT câu GROUP BY — tổng (mọi dịch vụ, kể cả đã Ngừng sử dụng) VÀ số dịch vụ đang Sử dụng (<c>Status</c> = true); nền của đếm tham chiếu DC-12 của ServiceType
    /// (khoá ba thuộc tính, chặn xoá, chặn / cảnh báo Ngừng sử dụng — R-02-09-12/16/17/19) cho cả một dòng lẫn thao tác hàng loạt.
    /// Tham số: <paramref name="serviceTypeIds"/> — các Id loại dịch vụ cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «ServiceTypeId → (tổng, đang Sử dụng)» chỉ gồm loại CÓ dịch vụ. Tác dụng phụ: một lần đọc CSDL, không ghi. Đếm theo Id loại (duy nhất toàn bảng) nên không lẫn khách sạn kể cả trước khi <c>Service</c> chuyển sang <c>IHotelScoped</c>.
    /// </summary>
    /// <param name="serviceTypeIds">Các Id loại dịch vụ cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dịch vụ (tổng, đang Sử dụng) theo từng Id loại có tham chiếu.</returns>
    Task<Dictionary<int, (int Total, int Active)>> CountByServiceTypeAsync(IReadOnlyCollection<int> serviceTypeIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm dịch vụ theo từng KHO XUẤT (<c>Service.WarehouseId</c>) bằng MỘT câu GROUP BY — tổng (mọi dịch vụ, kể cả đã Ngừng sử dụng — nền của chặn xoá IN_USE, R-02-16-14) VÀ số dịch vụ đang Sử dụng (<c>Status</c> = true — nền của chặn Ngừng sử dụng
    /// USED_BY_ACTIVE_SERVICE, R-02-16-11b), kèm tối đa <paramref name="maxCodes"/> mã dịch vụ đang Sử dụng theo mã tăng dần (để câu báo nêu «Kho đang là kho xuất của dịch vụ [Code]»). Nền của đếm tham chiếu DC-12 của Warehouse cho cả một dòng lẫn thao tác hàng loạt.
    /// Tham số: <paramref name="warehouseIds"/> — các Id kho cần đếm; <paramref name="maxCodes"/> — số mã tối đa cho mỗi kho (0 = không lấy mã); <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «WarehouseId → (tổng, đang Sử dụng, mã)» chỉ gồm kho CÓ dịch vụ (hàng <c>WarehouseId</c> NULL không tính). Tác dụng phụ: một lần đọc CSDL cho phần đếm + thêm MỘT truy vấn lấy mã cho MỖI kho có dịch vụ đang Sử dụng khi <paramref name="maxCodes"/> &gt; 0, không ghi.
    /// Đếm theo Id kho (duy nhất toàn bảng) nên không lẫn khách sạn kể cả khi <c>Service</c> chưa chuyển sang <c>IHotelScoped</c> — người gọi PHẢI nạp kho qua repository có phạm vi TRƯỚC.
    /// </summary>
    /// <param name="warehouseIds">Các Id kho cần đếm.</param>
    /// <param name="maxCodes">Số mã dịch vụ đang Sử dụng tối đa cho mỗi kho; 0 = không lấy mã.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số dịch vụ (tổng, đang Sử dụng, ≤ <paramref name="maxCodes"/> mã) theo từng Id kho có tham chiếu.</returns>
    Task<Dictionary<int, WarehouseServiceUsage>> CountByWarehouseAsync(IReadOnlyCollection<int> warehouseIds, int maxCodes, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì (module Dịch vụ #15 THÊM — không đổi thành viên cũ): đếm dịch vụ CỦA KHÁCH SẠN đang làm việc theo cờ <see cref="Service.Status"/> bằng MỘT câu GROUP BY (nền của hàng chip trạng thái, Rule 16 — S1).
    /// Tham số: <paramref name="predicate"/> — điều kiện lọc đã dựng ở dịch vụ (KHÔNG chứa cột chip); <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «Status → số dòng» chỉ gồm nhóm CÓ dòng. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="predicate">Điều kiện lọc áp trước khi gom nhóm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số bản ghi theo cờ Sử dụng / Ngừng sử dụng.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<Service, bool>> predicate, CancellationToken ct = default);
}
