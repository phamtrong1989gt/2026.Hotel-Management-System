namespace App.Modules.PMS.Application;

/// <summary>
/// Tham số <c>Operation</c> của GATE-11 (MOD-03 làm chủ — F-03-05 R-03-05-5, F-03-07 R-03-07-8): thao tác của MOD-03 đang xin kiểm. Bên đăng ký (<see cref="ICustomerGateCheck"/>) đọc giá trị này để chọn kiểm của mình.
/// </summary>
public enum ECustomerGateOperation
{
    /// <summary>Ẩn danh hoá khách (K71 — XF-24 bước 2).</summary>
    Anonymize = 1,

    /// <summary>Gộp khách (K72 / CMD-07 — XF-29 bước 2).</summary>
    Merge = 2,
}
