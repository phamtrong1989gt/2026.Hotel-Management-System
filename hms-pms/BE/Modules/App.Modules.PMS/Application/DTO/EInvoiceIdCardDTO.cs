using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả Lấy số giấy tờ của khách (R-09-01-23). [PII] chỉ trả khi người dùng bấm, không ghi đâu cả.</summary>
public class EInvoiceIdCardDTO
{
    /// <summary>Số giấy tờ (nguyên văn) — trống khi không điền.</summary>
    public string? IdCard { get; set; }

    /// <summary>Loại giấy tờ đích.</summary>
    public EInvoiceBuyerIdType? IdType { get; set; }

    /// <summary>Thông báo (loại không ánh xạ được, số dài…).</summary>
    public string? Message { get; set; }

    /// <summary>Quốc tịch của khách (điền sẵn ô quốc tịch khi là khách nước ngoài).</summary>
    public int? NationalityId { get; set; }
}
