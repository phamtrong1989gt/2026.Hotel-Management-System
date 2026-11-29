using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="ShiftCashMovement"/> (ca B — Operational, gắn route; THEO KHÁCH SẠN, H1). ĐỢT 1 của #26: CHỈ ĐỌC (đếm khoản chi chờ xác nhận, tổng nộp / chi, phần 5a / 5b của báo cáo); #27 sở hữu và ghi (F-10-08).</summary>
public interface IShiftCashMovementRepository : IEntityBaseRepository<ShiftCashMovement>, IRoutedRepository<IShiftCashMovementRepository>
{
}
