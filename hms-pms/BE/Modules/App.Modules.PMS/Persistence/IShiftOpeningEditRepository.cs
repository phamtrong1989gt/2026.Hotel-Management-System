using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="ShiftOpeningEdit"/> (ca B — Operational, gắn route; THEO KHÁCH SẠN, H1): chỉ ghi thêm một dòng mỗi lần Sửa tiền đầu ca (R-10-01-27) và đọc cho báo cáo bàn giao (phần 5c).</summary>
public interface IShiftOpeningEditRepository : IEntityBaseRepository<ShiftOpeningEdit>, IRoutedRepository<IShiftOpeningEditRepository>
{
}
