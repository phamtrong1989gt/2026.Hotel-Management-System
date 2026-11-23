namespace App.Modules.PMS.Domain.HotelScope;

/// <summary>
/// Dấu hiệu của entity CHUNG HOẶC RIÊNG khách sạn (MOD-14 — mẫu thông báo): <c>HotelId</c> CHO PHÉP TRỐNG; trống = mẫu CHUNG mà MỌI khách sạn đều thấy, có giá trị = mẫu riêng của khách sạn đó (SRS §5.2, A-82 mục 5).
/// <para>Đọc: khách sạn đang chọn thấy mẫu chung + mẫu của mình, KHÔNG thấy mẫu của khách sạn khác. Ghi vào mẫu chung từ ngữ cảnh khách sạn bị CHẶN mặc định
/// (<c>HotelScopedRepository.AllowSharedWrites</c> = false).</para>
/// </summary>
public interface ISharedOrHotelScoped
{
    /// <summary>Khách sạn sở hữu bản ghi; <c>null</c> = bản ghi chung cho mọi khách sạn.</summary>
    int? HotelId { get; set; }
}
