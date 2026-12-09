namespace App.Modules.PMS.Application.DTO;

/// <summary>Hộp xem một dòng nhật ký (GET GetById; F-11-04 M2; R-11-04-11…17): thêm các dòng tóm tắt kiểm đã tách.</summary>
public class NightAuditLogDetailDTO : NightAuditLogDTO
{
    /// <summary>Các phần của <c>CheckSummary</c> đã tách (R-11-04-15).</summary>
    // R88-OK: danh sách TÍNH TOÁN — tách MỘT cột chuỗi (CheckSummary) của chính dòng, không phải bản ghi con 1-N; tối đa một phần mỗi (mã kiểm, mức).
    public List<NightAuditSummaryLineDTO> SummaryLines { get; set; } = [];
}
