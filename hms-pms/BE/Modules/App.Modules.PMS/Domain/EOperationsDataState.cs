namespace App.Modules.PMS.Domain;

/// <summary>Nhãn số liệu của một ngày kinh doanh X (F-15-07 R-15-07-7, F-15-10 R-15-10-14) — giá trị TÍNH RA, KHÔNG lưu; FE gắn nhãn bằng i18n.</summary>
public enum EOperationsDataState : byte
{
    /// <summary>«Đã chốt»: X &lt; D, dòng Close/Reopen mới nhất là Close và có dòng NightAuditAvailability.</summary>
    Closed = 0,

    /// <summary>«Tạm tính»: X = D, hoặc X &lt; D và dòng mới nhất là Reopen (đã mở lại, chưa đóng lại).</summary>
    Provisional = 1,

    /// <summary>«Chưa có số chốt»: X &lt; D còn lại (không có dòng Close, hoặc Close không có số chốt).</summary>
    NoSnapshot = 2,
}
