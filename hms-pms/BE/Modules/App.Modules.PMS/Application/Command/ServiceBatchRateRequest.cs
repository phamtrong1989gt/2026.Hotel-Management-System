using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Thân của <c>BatchSetTaxRate</c> / <c>BatchSetServiceCharge</c>: <see cref="BatchActionRequest"/> của lõi (SelectedIds, DryRun, IdempotencyKey…) CỘNG MỘT giá trị <see cref="Value"/> áp cho mọi dòng chọn.
/// Khung hàng loạt của lõi CHƯA có sẵn «nhập một giá trị» ⇒ phương án gần nhất trong khung là lớp dẫn xuất này + <c>BatchActionConfig</c> tự viết (GAP G1). Giá trị 0…100, ≤ 2 chữ số thập phân; thiếu / ngoài miền ⇒ từ chối cả lô, không ghi.
/// </summary>
public class ServiceBatchRateRequest : BatchActionRequest
{
    /// <summary>Giá trị phần trăm mới (0…100, tối đa 2 chữ số thập phân) — thuế suất hoặc phí dịch vụ tuỳ endpoint.</summary>
    public decimal? Value { get; set; }
}
