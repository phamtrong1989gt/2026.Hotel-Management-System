using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;

namespace App.Tests.PMS.Modules.RoomPlan;

/// <summary>Kiểm NA-35 dựng trên cùng request của <see cref="RoomPlanRig"/> + ngữ cảnh khách sạn (để test đọc <c>Violation</c>).</summary>
/// <param name="Check">Kiểm NA-35.</param>
/// <param name="Hotel">Ngữ cảnh khách sạn của request.</param>
public sealed record NightAuditProbe(RoomPlanBlockOverdueNightAuditCheck Check, HotelContext Hotel);
