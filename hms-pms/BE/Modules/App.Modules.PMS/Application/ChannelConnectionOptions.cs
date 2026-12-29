namespace App.Modules.PMS.Application;

/// <summary>
/// Phần mềm đã nối thật được với kênh bán (Hotel Link) chưa — A-251. Mặc định CHƯA ⇒ <c>HotelService.ChannelSync</c> từ chối chiều BẬT, chiều TẮT vẫn được.
/// <para>[Rule] CỐ Ý không đọc từ cấu hình: khai một dòng cấu hình không làm kết nối có thật. Khi module kênh bán có bộ kết nối, module đó đặt <see cref="Available"/> = true lúc đăng ký dịch vụ.</para>
/// </summary>
public sealed class ChannelConnectionOptions
{
    /// <summary>true = đã có bộ kết nối thật nên cho bật công tắc «Kết nối kênh bán».</summary>
    public bool Available { get; set; }
}
