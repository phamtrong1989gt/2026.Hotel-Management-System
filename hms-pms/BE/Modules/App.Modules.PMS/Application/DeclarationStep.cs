using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Một lần đổi trạng thái hồ sơ khai báo do bước làm mới (K44) — mỗi bước ghi MỘT dòng lịch sử (R-07-01-2, 23).</summary>
/// <param name="From">Trạng thái trước.</param>
/// <param name="To">Trạng thái sau.</param>
public sealed record DeclarationStep(EStayDeclarationStatus From, EStayDeclarationStatus To);
