namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả ô tìm đơn (R-13-01-6): tối đa 20 đơn, sắp mã đặt phòng giảm dần.</summary>
public class ComplaintReservationSearchDTO
{
    // R88-OK: trần 20 (ComplaintRules.MaxReservationOptions)
    /// <summary>Các đơn (≤ 20).</summary>
    public List<ComplaintReservationOptionDTO> Items { get; set; } = [];

    /// <summary>Có nhiều hơn 20 đơn (hiện «Có nhiều hơn 20 đơn, hãy nhập chuỗi tìm cụ thể hơn»).</summary>
    public bool HasMore { get; set; }
}
