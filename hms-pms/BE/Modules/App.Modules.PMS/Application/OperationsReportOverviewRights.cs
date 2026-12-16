namespace App.Modules.PMS.Application;

/// <summary>
/// Quyền <c>Index</c> từng nguồn của GetOverview, do controller kiểm ở MÁY CHỦ (R-15-10-41). Nguồn không được quyền thì dịch vụ KHÔNG đọc và phản hồi KHÔNG có thuộc tính của nó.
/// </summary>
/// <param name="RoomPlan">Sơ đồ phòng (Tình trạng phòng, phòng cần dọn gấp).</param>
/// <param name="NightAudit">Đóng ngày (số ngày chậm).</param>
/// <param name="Shift">Ca (ca đang mở, yêu cầu đóng ca chờ duyệt).</param>
/// <param name="Reservation">Đặt phòng (giữ chỗ quá hạn).</param>
/// <param name="Complaint">Khiếu nại.</param>
public sealed record OperationsReportOverviewRights(bool RoomPlan, bool NightAudit, bool Shift, bool Reservation, bool Complaint);
