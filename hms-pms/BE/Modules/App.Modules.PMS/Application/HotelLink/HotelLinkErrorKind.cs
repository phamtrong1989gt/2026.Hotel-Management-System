namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Phân loại lỗi của một lệnh Hotel Link (R-16-01-18).</summary>
public enum HotelLinkErrorKind
{
    /// <summary>Hotel Link từ chối xác thực.</summary>
    XacThuc = 1,

    /// <summary>Lỗi mạng, hết giờ, 429, 5xx — thử lại được.</summary>
    TamThoi = 2,

    /// <summary>Hotel Link trả <c>result</c> = false kèm câu lỗi, hoặc cấu hình địa chỉ sai.</summary>
    VinhVien = 3,

    /// <summary>Thân trả lời không đọc được, hoặc bị từ chối không nêu lý do.</summary>
    KhongRo = 4,
}
