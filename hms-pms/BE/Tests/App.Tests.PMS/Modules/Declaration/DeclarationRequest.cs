using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;

namespace App.Tests.PMS.Modules.Declaration;

/// <summary>Một yêu cầu của test #37: DbContext riêng + dịch vụ khai báo dựng trên nó.</summary>
/// <param name="Db">DbContext của yêu cầu.</param>
/// <param name="Service">Dịch vụ khai báo.</param>
/// <param name="Lock">Khoá hàng giả của yêu cầu.</param>
/// <param name="Overdue">Kiểm NA-05 dựng trên cùng DbContext.</param>
/// <param name="Missing">Kiểm NA-31 dựng trên cùng DbContext.</param>
public sealed record DeclarationRequest(OperationalContext Db, DeclarationService Service, FakeDeclarationRowLock Lock, DeclarationOverdueNightAuditCheck Overdue, DeclarationMissingRecordNightAuditCheck Missing);
