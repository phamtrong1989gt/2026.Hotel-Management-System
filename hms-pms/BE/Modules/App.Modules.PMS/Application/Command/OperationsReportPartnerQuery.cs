namespace App.Modules.PMS.Application.Command;

/// <summary>Ô Đối tác của City Ledger (R-15-05-35): đối tác của khách sạn đang chọn, kể cả Ngừng sử dụng.</summary>
public class OperationsReportPartnerQuery : OperationsReportPagedQuery
{
    /// <summary>Chuỗi tìm ở Mã / Tên (trống = mọi đối tác).</summary>
    public string? Keyword { get; set; }

    /// <summary>Tên tham số tìm của ô <c>ct-select-for-api</c> của lõi (gửi <c>key</c>) — dùng khi <see cref="Keyword"/> trống (review #47 minor 8: ô Đối tác tìm qua máy chủ).</summary>
    public string? Key { get; set; }
}
