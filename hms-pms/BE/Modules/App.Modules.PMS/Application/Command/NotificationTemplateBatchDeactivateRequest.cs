using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Thân Tắt hàng loạt mẫu thông báo: <see cref="BatchActionRequest"/> của lõi chỉ có <c>ConfirmIrreversible</c> (Tắt không phải thao tác không đảo ngược) nên thêm cờ xác nhận riêng (R-14-01-37);
/// bộ băm chống gửi trùng của lõi tính cả trường này.
/// </summary>
public class NotificationTemplateBatchDeactivateRequest : BatchActionRequest
{
    /// <summary>Người dùng đã xác nhận tắt dù còn quy tắc hoạt động dùng các mẫu đã chọn.</summary>
    public bool ConfirmInUse { get; set; }
}
