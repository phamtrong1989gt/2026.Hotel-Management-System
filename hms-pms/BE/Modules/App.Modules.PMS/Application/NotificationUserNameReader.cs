using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PTCore.Modules.Identity.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>
/// Tra TÊN HIỂN THỊ của người dùng cho biến thông báo «người bấm Đóng ngày / đóng ca» (F-14-06 R-14-06-9, 11; dev chốt mặc định 2026-12-23): dùng kho người dùng của lõi như các màn khác của PMS
/// (<see cref="IUserRepository"/>, cùng cách của Khai báo lưu trú). Khoá biến giữ nguyên (<c>CloseUserId</c>, <c>ShiftUserId</c>) để mẫu đã lưu / seed không gãy — chỉ GIÁ TRỊ thành tên.
/// </summary>
public static class NotificationUserNameReader
{
    /// <summary>Chữ khi không tra được tên (mã ≤ 0, không có người dùng, tra lỗi) — KHÔNG in mã số ra thông báo.</summary>
    public const string Unknown = "không rõ";

    /// <summary>
    /// Hàm làm gì: tên hiển thị của <paramref name="userId"/>. Tham số: nhà cung cấp dịch vụ của scope riêng; mã người dùng; token huỷ.
    /// Trả về: <c>DisplayName</c>, thiếu thì <c>UserName</c>, thiếu nữa hoặc không tra được ⇒ <see cref="Unknown"/>. Tác dụng phụ: một lần đọc; lỗi tra (không phải huỷ) bị nuốt để cảnh báo vẫn được ghi, kèm MỘT dòng <c>LogWarning</c> (mã người dùng, không có dữ liệu cá nhân) lấy từ <c>ILoggerFactory</c> của <paramref name="sp"/> nếu có.
    /// </summary>
    /// <param name="sp">Nhà cung cấp dịch vụ của scope riêng.</param>
    /// <param name="userId">Mã người dùng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tên hiển thị hoặc «không rõ».</returns>
    public static async Task<string> ReadAsync(IServiceProvider sp, int userId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(sp);
        if (userId <= 0)
            return Unknown;
        try
        {
            var users = await sp.GetRequiredService<IUserRepository>().GetAllAsync(x => x.Id == userId, ct);
            var user = users.FirstOrDefault();
            if (user is null)
                return Unknown;
            return !string.IsNullOrWhiteSpace(user.DisplayName) ? user.DisplayName.Trim() : !string.IsNullOrWhiteSpace(user.UserName) ? user.UserName.Trim() : Unknown;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Không để lỗi tra tên làm mất cảnh báo, nhưng KHÔNG nuốt không dấu vết (dev 2026-12-23, review F9): ghi MỘT dòng cảnh báo hệ thống, nội dung chỉ có mã người dùng.
            sp.GetService<ILoggerFactory>()?.CreateLogger(typeof(NotificationUserNameReader).FullName!)
                .LogWarning(ex, "Cảnh báo vận hành: không tra được tên người dùng {UserId}, dùng chữ «không rõ»", userId);
            return Unknown;
        }
    }
}
