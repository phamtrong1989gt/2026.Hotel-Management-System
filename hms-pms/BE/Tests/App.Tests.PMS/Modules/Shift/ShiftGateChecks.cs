using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Shift;

/// <summary>Năm kiểm cổng MOD-10 của F-10-07 dựng bởi <see cref="ShiftDayCutRig.GateChecks"/>.</summary>
public sealed record ShiftGateChecks(
    ShiftCashNoShiftNightAuditCheck Na11,
    ShiftTransactionLinkNightAuditCheck Na12,
    ShiftClosedAuditNightAuditCheck Na13,
    ShiftOwnOverdueNightAuditCheck Na14,
    ShiftDayCutReopenCheck Gate06);
