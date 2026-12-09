using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>Một «yêu cầu» Rà soát dữ liệu của <see cref="NightAuditCloseRig.Scan"/>: dịch vụ, bản tạm, xuất giả, các kiểm đã đăng ký, và dịch vụ MOD-11 cùng yêu cầu (để Đóng ngày dựng mốc).</summary>
/// <param name="Service">Dịch vụ Rà soát.</param>
/// <param name="Store">Bản tạm.</param>
/// <param name="Export">Xuất giả.</param>
/// <param name="Checks">Các kiểm đã đăng ký.</param>
/// <param name="NightAudit">Dịch vụ MOD-11 cùng yêu cầu.</param>
public sealed record NightAuditScanRequest(NightAuditScanService Service, NightAuditScanStore Store, FakeScanExport Export, IReadOnlyList<INightAuditCheck> Checks, NightAuditService NightAudit);
