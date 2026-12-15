using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>Kết quả áp điều chỉnh tay: dòng sau điều chỉnh, vướng, dòng nhật ký trước / sau.</summary>
/// <param name="Lines">Dòng mới (kèm nguồn).</param>
/// <param name="Issues">Vướng Chặn.</param>
/// <param name="Log">Dòng nhật ký «cũ → mới».</param>
public sealed record EInvoiceAdjustResult(List<EInvoiceBuiltLine> Lines, List<EInvoiceIssueDTO> Issues, List<string> Log);
