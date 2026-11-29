using App.Modules.PMS.Persistence;
using PTCore.Modules.Category.Persistence;

namespace App.Modules.PMS.Application;

/// <summary>Nạp theo LÔ tên tra cứu của hồ sơ khách (quốc tịch dùng chung của lõi; hạng khách THEO KHÁCH SẠN — A-97) — lưới, hộp cảnh báo trùng, nhật ký sửa và Xuất Excel dùng CÙNG hai hàm này (R47.K).</summary>
public static class CustomerLookups
{
    /// <summary>Hàm làm gì: Id quốc tịch → tên, kể cả quốc tịch đã ngừng dùng (R-03-03-8). Tác dụng phụ: một lần đọc (không đọc khi rỗng).</summary>
    /// <param name="repository">Danh mục quốc tịch của lõi.</param>
    /// <param name="ids">Id cần tra.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Từ điển.</returns>
    public static async Task<Dictionary<int, string>> NationalityNamesAsync(INationalityRepository repository, IEnumerable<int> ids, CancellationToken ct)
    {
        var wanted = ids.Distinct().ToList();
        if (wanted.Count == 0)
            return [];
        return (await repository.GetAllAsync(x => wanted.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.Name);
    }

    /// <summary>
    /// Hàm làm gì: Id hạng khách → tên, kể cả hạng đã Ngừng sử dụng (R-01-02-7), CHỈ trong MỘT khách sạn: khách sạn của vai trò, hoặc khách sạn đang xem ở chế độ chỉ đọc (R-03-03-16).
    /// Hạng của khách sạn khác không có trong từ điển (tên hiện trống). Tác dụng phụ: một lần đọc (không đọc khi rỗng); đọc chéo đi đường tường minh <c>GetAllFromHotelAsync</c>.
    /// </summary>
    /// <param name="repository">Danh mục hạng khách (repository có phạm vi khách sạn).</param>
    /// <param name="ids">Id cần tra (trống bỏ qua).</param>
    /// <param name="crossHotelId">Khách sạn đang đọc chéo (null = khách sạn của vai trò).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Từ điển.</returns>
    public static async Task<Dictionary<int, string>> GuestClassNamesAsync(IGuestClassRepository repository, IEnumerable<int?> ids, int? crossHotelId, CancellationToken ct)
    {
        var wanted = ids.OfType<int>().Distinct().ToList();
        if (wanted.Count == 0)
            return [];
        var rows = crossHotelId is { } source
            ? await repository.GetAllFromHotelAsync(source, x => wanted.Contains(x.Id), ct)   // CHỈ ĐỌC
            : await repository.GetAllAsync(x => wanted.Contains(x.Id), ct);
        return rows.ToDictionary(x => x.Id, x => x.Name);
    }
}
