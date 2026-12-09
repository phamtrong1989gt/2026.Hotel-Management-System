namespace App.Modules.PMS.Application;

/// <summary>Kết quả CHUẨN HOÁ của một cuộc gọi bộ chuyển đổi — đúng một trong ba loại (R-09-02-30): lỗi mạng / ngoại lệ KHÔNG lên giao diện dưới dạng ngoại lệ.</summary>
public enum EInvoiceAdapterOutcome
{
    /// <summary>Thành công.</summary>
    Success = 0,

    /// <summary>Từ chối rõ (mã + thông điệp rút gọn).</summary>
    Rejected = 1,

    /// <summary>Chưa rõ kết quả (quá 60 giây, mất kết nối, phản hồi rỗng / sai dạng).</summary>
    Unknown = 2,
}
