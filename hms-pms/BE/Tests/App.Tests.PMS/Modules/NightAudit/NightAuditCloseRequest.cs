using App.Modules.PMS.Application;
using App.Modules.PMS.Application.HotelScope;
using App.Tests.PMS.HotelScope;

namespace App.Tests.PMS.Modules.NightAudit;

/// <summary>Một «yêu cầu» của <see cref="NightAuditCloseRig"/>: DbContext, ngữ cảnh khách sạn H1, dịch vụ MOD-11 THẬT, khoá giả, bộ phát ghi lại, danh sách kiểm đã đăng ký.</summary>
/// <param name="Db">DbContext.</param>
/// <param name="Hotel">Ngữ cảnh khách sạn.</param>
/// <param name="Service">Dịch vụ MOD-11.</param>
/// <param name="Lock">Khoá TX-08 giả.</param>
/// <param name="Events">Bộ phát ghi lại.</param>
/// <param name="Checks">Các kiểm đã đăng ký.</param>
public sealed record NightAuditCloseRequest(ProbeOperationalContext Db, HotelContext Hotel, NightAuditService Service, FakeTimeSystemRowLock Lock, RecordingNightAuditPublisher Events, IReadOnlyList<INightAuditCheck> Checks);
