using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// MOD-07 đăng ký TỐI THIỂU vào GATE-11 (A-129 mục 1; F-07-06 R-07-06-16/17): khách còn hồ sơ khai báo lưu trú <c>IsObsolete</c> false ở trạng thái Sẵn sàng / Đã xuất / Lỗi (cùng khách sạn)
/// ⇒ MỘT vướng mức CHẶN <c>KHAI_BAO_CHUA_GUI</c> mỗi khách, cho ẩn danh hoá, gộp (từng hồ sơ) và lô. Chỉ đọc qua repository có sẵn; tệp MỚI — không sửa tệp của #37.
/// Chưa làm: kiểm «còn trong thời hạn lưu» <c>CON_TRONG_THOI_HAN_LUU</c> của lô (R-07-06-18) — cần ngày hệ thống + <c>RecordRetentionYears</c>, backlog cho #37.
/// </summary>
public sealed class DeclarationCustomerGateCheck : ICustomerGateCheck
{
    /// <summary>Mã vướng (R-07-06-16).</summary>
    public const string CodePending = "KHAI_BAO_CHUA_GUI";

    private readonly IStayDeclarationRepository _declarations;

    /// <summary>Hàm làm gì: khởi tạo kiểm. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="declarations">Hồ sơ khai báo lưu trú (có phạm vi khách sạn).</param>
    public DeclarationCustomerGateCheck(IStayDeclarationRepository declarations) => _declarations = declarations;

    /// <inheritdoc />
    public string Source => "MOD-07";

    /// <inheritdoc />
    public async Task<CustomerGateCheckResult> CheckAsync(CustomerGateRequest request, CancellationToken ct)
    {
        var ids = request.CustomerIds.Distinct().ToList();
        var hotelId = request.HotelId;
        var pending = await _declarations.SearchAsync(
            x => x.HotelId == hotelId && x.CustomerId != null && ids.Contains(x.CustomerId.Value) && !x.IsObsolete
                 && (x.Status == EStayDeclarationStatus.Ready || x.Status == EStayDeclarationStatus.Exported || x.Status == EStayDeclarationStatus.Error),
            select: x => new { x.Id, x.CustomerId },
            cancellationToken: ct);
        var issues = pending.GroupBy(x => x.CustomerId!.Value).Select(g => new CustomerGateIssueDTO
        {
            CustomerId = g.Key,
            Source = Source,
            Code = CodePending,
            Message = $"Khách còn {g.Count()} hồ sơ khai báo lưu trú đang chờ khai báo (trạng thái Sẵn sàng, Đã xuất hoặc Lỗi). Hãy xác nhận đã khai báo hoặc xử lý hồ sơ trước",
            Level = ECustomerGateLevel.Block,
        }).ToList();
        return new CustomerGateCheckResult { Issues = issues };
    }
}
