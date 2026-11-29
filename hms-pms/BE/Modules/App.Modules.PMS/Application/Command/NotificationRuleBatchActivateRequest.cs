using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Thân Bật hàng loạt quy tắc thông báo: <see cref="BatchActionRequest"/> của lõi chỉ có <c>ConfirmIrreversible</c> (Bật không phải thao tác không đảo ngược) nên thêm cờ xác nhận cảnh báo riêng (R-14-02-74);
/// bộ băm chống gửi trùng của lõi tính cả trường này.
/// </summary>
public class NotificationRuleBatchActivateRequest : BatchActionRequest
{
    /// <summary>Người dùng đã xác nhận các cảnh báo của R-14-02-9 và R-14-02-18.</summary>
    public bool ConfirmWarnings { get; set; }
}
