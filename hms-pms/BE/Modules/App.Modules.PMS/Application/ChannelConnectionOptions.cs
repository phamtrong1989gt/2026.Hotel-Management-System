namespace App.Modules.PMS.Application;

/// <summary>
/// Phần mềm đã nối thật được với kênh bán (Hotel Link) chưa — A-251. <c>false</c> ⇒ <c>Hotel/ChannelSync</c> và màn Cấu hình Hotel Link từ chối chiều BẬT, chiều TẮT vẫn được.
/// <para>[Rule] Không khai riêng: suy từ việc máy chủ có đủ địa chỉ, tên đăng nhập, mật khẩu Hotel Link (<c>Pms:HotelLink</c>, R-16-01-3).</para>
/// </summary>
public sealed class ChannelConnectionOptions
{
    /// <summary>true = máy chủ đủ tài khoản Hotel Link nên cho bật công tắc «Kết nối kênh bán».</summary>
    public bool Available { get; set; }
}
