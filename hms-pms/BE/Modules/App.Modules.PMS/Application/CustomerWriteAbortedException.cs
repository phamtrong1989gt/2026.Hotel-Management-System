namespace App.Modules.PMS.Application;

/// <summary>
/// Ném BÊN TRONG giao dịch ghi của module Khách hàng để HUỶ giao dịch (trả lỗi cho người dùng ở ngoài): tham chiếu mới xuất hiện khi xoá (R-03-03-38), hoặc lệnh thêm đối tác bị module Partner từ chối. Không thoát khỏi dịch vụ.
/// </summary>
public sealed class CustomerWriteAbortedException : Exception
{
    /// <summary>Hàm làm gì: dựng lỗi huỷ giao dịch. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="response">Phản hồi sẽ trả cho người dùng, hoặc null.</param>
    public CustomerWriteAbortedException(object? response = null) : base("Huỷ giao dịch ghi hồ sơ khách.") => Response = response;

    /// <summary>Phản hồi sẽ trả cho người dùng.</summary>
    public object? Response { get; }
}
