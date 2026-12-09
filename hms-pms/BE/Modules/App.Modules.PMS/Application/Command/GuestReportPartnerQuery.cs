namespace App.Modules.PMS.Application.Command;

/// <summary>Ô lọc Đối tác (M6) tìm QUA MÁY CHỦ (R-15-19-8; bài học review #47).</summary>
public class GuestReportPartnerQuery : GuestReportPagedQuery
{
    /// <summary>Chuỗi tìm (mã / tên đối tác).</summary>
    public string? Keyword { get; set; }

    /// <summary>Bí danh của Keyword (ct-select-for-api gửi «key»).</summary>
    public string? Key { get; set; }
}
