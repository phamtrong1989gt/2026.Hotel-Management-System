namespace App.Modules.PMS.Application.DTO;

/// <summary>Một lần Sửa tiền đầu ca ở phần 5c của báo cáo bàn giao (R-10-05-23 / 25).</summary>
public class ShiftOpeningEditDTO
{
    /// <summary>Mã dòng.</summary>
    public int Id { get; set; }

    /// <summary>Giờ sửa.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Ngày hệ thống lúc sửa (hiển thị «ngày hệ thống + giờ trong ngày»); trống với lần sửa cũ.</summary>
    public DateTime? BusinessDate { get; set; }

    /// <summary>Người sửa (tên theo lõi).</summary>
    public string? EditedByName { get; set; }

    /// <summary>Số cũ.</summary>
    public decimal OldOpeningCash { get; set; }

    /// <summary>Số mới.</summary>
    public decimal NewOpeningCash { get; set; }

    /// <summary>Lý do sửa.</summary>
    public string EditReason { get; set; } = string.Empty;

    /// <summary>Nhãn «Ghi sau lần đếm đầu».</summary>
    public bool WrittenAfterFirstCount { get; set; }
}
