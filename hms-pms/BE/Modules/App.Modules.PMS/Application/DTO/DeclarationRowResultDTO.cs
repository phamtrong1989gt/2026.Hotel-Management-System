namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả của MỘT hồ sơ trong lệnh nhiều dòng (M6 hồ sơ bị loại, M11 — R-07-03-18). KHÔNG số giấy tờ; bản lưu ở <c>CommandRequest</c> KHÔNG có họ tên (lưu ở <c>CommandRequest</c> — DEV CHỐT 4); giao diện ghép họ tên từ lưới.</summary>
public class DeclarationRowResultDTO
{
    /// <summary>Mã hồ sơ.</summary>
    public int Id { get; set; }

    /// <summary>Đã xử lý (false = bị loại).</summary>
    public bool Ok { get; set; }

    /// <summary>Mã lý do loại (ERR-STATE, CONTENT_CHANGED, RETRY_NOT_ALLOWED, REDECLARE_NOT_ALLOWED, NOT_FOUND, MISSING…).</summary>
    public string? ReasonCode { get; set; }

    /// <summary>Câu lý do (cố định, có thể kèm mã thiếu).</summary>
    public string? Message { get; set; }

    /// <summary>Họ tên để người thao tác nhận ra hồ sơ bị loại khi xuất. Chỉ gắn lúc trả về — KHÔNG lưu theo RequestId, không vào nhật ký (decisions #4).</summary>
    public string? FullName { get; set; }
}
