using System.Linq.Expressions;

namespace App.Modules.PMS.Persistence.HotelScope;

/// <summary>
/// Đường ĐỌC CHÉO khách sạn TƯỜNG MINH của repository có phạm vi — NGOÀI đường này mọi hàm đều chỉ thấy khách sạn đang chọn (A-82 mục 6).
/// <see cref="HotelScopedRepository{T, TRepo}"/> CÀI giao diện này cho MỌI repository có phạm vi (hàm tồn tại ở lớp cụ thể), nhưng chỉ giao diện repository của module nào CẦN sao chép / tìm sang khách sạn khác
/// (sao chép danh mục M02-F15, sao chép / tìm hồ sơ khách M03-F08 — D76 / D77) khai thêm <c>ICrossHotelReadRepository&lt;T&gt;</c> thì dịch vụ mới gọi được qua giao diện; module khác không khai thì dịch vụ của nó không có đường đi chéo
/// (gọi thẳng lớp cụ thể là việc phải qua review — dịch vụ chỉ nhận giao diện repository).
/// </summary>
/// <typeparam name="T">Entity theo khách sạn.</typeparam>
public interface ICrossHotelReadRepository<T> where T : class
{
    /// <summary>
    /// Hàm làm gì: ĐỌC các bản ghi của MỘT khách sạn NGUỒN khác (chỉ đọc, không đổi ngữ cảnh khách sạn của request, không theo dõi thay đổi). CHỈ DÙNG cho chức năng sao chép danh mục từ khách sạn khác (M02-F15, D76)
    /// và sao chép / tìm hồ sơ khách ở khách sạn khác (M03-F08, D77) — KHÔNG dùng cho màn hình thường. Tham số: <paramref name="sourceHotelId"/> — khách sạn nguồn (&gt; 0);
    /// <paramref name="predicate"/> — điều kiện thêm (tuỳ chọn); <paramref name="cancellationToken"/> — token huỷ.
    /// Trả về: bản ghi RIÊNG của khách sạn nguồn (mẫu chung <c>HotelId = null</c> không tính); không có <c>isReadOnly</c>. Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// <para><b>NỢ BẢO MẬT (ghi nhận, chưa làm mã — A-84 vòng ba mục 6a):</b> hàm đọc BẤT KỲ <paramref name="sourceHotelId"/>, không kiểm người dùng có quyền ở khách sạn nguồn. Giai đoạn 1 (D12: luồng phẳng, mọi người dùng vào mọi khách sạn) thì hợp lệ;
    /// từ giai đoạn có PHÂN QUYỀN THEO KHÁCH SẠN phải kiểm tài khoản giữ vai trò ở đơn vị của khách sạn nguồn (cách làm do dev quyết — chưa quyết) TRƯỚC khi gọi, nếu không là đường đọc chéo không kiểm soát.</para>
    /// </summary>
    /// <param name="sourceHotelId">Khách sạn nguồn.</param>
    /// <param name="predicate">Điều kiện lọc thêm.</param>
    /// <param name="cancellationToken">Mã thông báo huỷ.</param>
    /// <returns>Danh sách bản ghi (không theo dõi).</returns>
    Task<List<T>> GetAllFromHotelAsync(int sourceHotelId, Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default);
}
