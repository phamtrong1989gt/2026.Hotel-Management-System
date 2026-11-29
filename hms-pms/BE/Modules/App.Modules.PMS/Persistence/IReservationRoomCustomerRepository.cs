using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="ReservationRoomCustomer"/> — bảng của MOD-06; ở module Customer (#20) CHỈ ĐỌC để đếm <c>CustomerId</c> (R-03-03-36, DC-12; luật B1–B2). Entity THEO KHÁCH SẠN (hàm chuẩn đã lọc theo khách sạn của request).
/// </summary>
public interface IReservationRoomCustomerRepository : IEntityBaseRepository<ReservationRoomCustomer>, IRoutedRepository<IReservationRoomCustomerRepository>
{
}
