using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả VW-18 cho MỘT mã khách (R-03-03-54): số giấy tờ nguyên văn + loại, hoặc câu nêu lý do không đọc được.</summary>
public class CustomerIdentityNumberDTO
{
    /// <summary>Mã khách được hỏi.</summary>
    public int CustomerId { get; set; }

    /// <summary>Số giấy tờ nguyên văn (không cắt).</summary>
    public string? IdentificationCard { get; set; }

    /// <summary>Loại giấy tờ.</summary>
    public EIdentificationType? IdentificationType { get; set; }

    /// <summary>«Khách không có số giấy tờ để xem» hoặc «Dữ liệu không tồn tại»; trống khi đọc được.</summary>
    public string? Message { get; set; }
}
