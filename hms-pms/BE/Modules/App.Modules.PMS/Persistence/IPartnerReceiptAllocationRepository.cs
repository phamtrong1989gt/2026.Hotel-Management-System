using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="PartnerReceiptAllocation"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>; #32). Chỉ INSERT (K20) và đọc; KHÔNG sửa / xoá (R-08-11-8).
/// Đọc / ghi bằng hàm chung của <see cref="IEntityBaseRepository{T}"/> (GetAllAsync, SearchAsync, AddAsync) — không thêm hàm riêng.
/// </summary>
public interface IPartnerReceiptAllocationRepository : IEntityBaseRepository<PartnerReceiptAllocation>, IRoutedRepository<IPartnerReceiptAllocationRepository>
{
}
