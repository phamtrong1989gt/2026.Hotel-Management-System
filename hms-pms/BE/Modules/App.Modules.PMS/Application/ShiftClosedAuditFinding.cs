using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Kết quả xét MỘT ca đóng trong ngày của NA-13 (<see cref="ShiftClosedAuditNightAuditCheck"/>; R-10-07-28…30) — nội bộ.</summary>
/// <param name="Shift">Ca đã đóng.</param>
/// <param name="Recomputed">Tiền kỳ vọng tính lại.</param>
/// <param name="Mismatch">(a) lệch số đã lưu.</param>
/// <param name="Unexplained">(b) thiếu giải trình.</param>
/// <param name="LateCount">(c1) số khoản / lần sửa ghi hoặc huỷ sau lần đếm đầu.</param>
/// <param name="Recounted">(c2) số đếm cuối khác số đếm đầu.</param>
internal sealed record ShiftClosedAuditFinding(Shift Shift, decimal Recomputed, bool Mismatch, bool Unexplained, int LateCount, bool Recounted);
