namespace App.Modules.PMS.Application;

/// <summary>Một ô của bảng khả năng bộ chuyển đổi (R-09-04-26; <c>06_tich-hop.md</c> «Bảng khả năng»).</summary>
/// <param name="Code">Số khả năng (<c>1</c>…<c>20</c>; khả năng 3 tách <c>3a</c> / <c>3b</c> / <c>3c</c>).</param>
/// <param name="Name">Tên khả năng.</param>
/// <param name="IsSupported">Có / không với khả năng dạng có-không; <c>null</c> khi khả năng là một giá trị mô tả.</param>
/// <param name="Description">Mô tả theo bảng.</param>
/// <param name="Evidence">Mức bằng chứng của nguồn: CT (đã chạy thật) · VC (đã viết mã, chưa chạy thật) · TL (chỉ có tài liệu) · KC (không có mã, không có tài liệu ⇒ khai KHÔNG có); <c>null</c> khi bảng không ghi.</param>
public sealed record EInvoiceProviderCapability(string Code, string Name, bool? IsSupported, string Description, string? Evidence);
