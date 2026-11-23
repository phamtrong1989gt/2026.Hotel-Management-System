using System.Collections.Concurrent;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Bộ nhớ đệm «đơn vị → khách sạn» của <see cref="HotelResolver"/> (singleton, trong tiến trình): MỘT mục cho mỗi đơn vị, hết hạn tuyệt đối sau <see cref="Ttl"/> (5 phút — dev chốt), nhớ cả kết quả «chưa gán khách sạn» (<c>null</c>) — PRD Hotel §10, §9.14.
/// Resolver chạy ở MỌI request mang <c>RoleCode</c> nên cache sai = chặn nhầm cả hệ thống; vì vậy: (1) lỗi hạ tầng KHÔNG bao giờ được nhớ (resolver ném trước khi gọi <see cref="Set"/>); (2) mỗi đơn vị có một SỐ PHIÊN — <see cref="Invalidate"/> tăng số phiên nên một lượt đọc
/// bắt đầu TRƯỚC khi K77 / đổi Code commit nhưng kết thúc SAU khi xoá cache sẽ không ghi kết quả cũ vào cache (đóng cửa sổ chạy đua «null nằm lại 5 phút»); (3) số mục bị chặn bởi số đơn vị (vài chục).
/// Dùng <see cref="TimeProvider"/> để test điều khiển được thời gian; cache theo TIẾN TRÌNH nên nhiều bản chạy có thể lệch tối đa <see cref="Ttl"/> (PRD 9.14 — chấp nhận).
/// </summary>
public sealed class HotelResolverCache : IHotelResolverCacheInvalidator
{
    /// <summary>Thời gian giữ một kết quả — 5 phút (dev chốt 2026-11-22, prep-prompt).</summary>
    public static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);

    private readonly TimeProvider _time;
    private readonly ConcurrentDictionary<int, Entry> _entries = new();
    private readonly ConcurrentDictionary<int, long> _generations = new();

    /// <summary>
    /// Hàm làm gì: khởi tạo bộ nhớ đệm. Tham số: <paramref name="time"/> — nguồn thời gian (mặc định đồng hồ hệ thống; test truyền đồng hồ giả). Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="time">Nguồn thời gian; <c>null</c> = <see cref="TimeProvider.System"/>.</param>
    public HotelResolverCache(TimeProvider? time = null)
    {
        _time = time ?? TimeProvider.System;
    }

    /// <summary>
    /// Hàm làm gì: tra kết quả đã nhớ của một đơn vị. Tham số: <paramref name="departmentId"/> — Id đơn vị; <paramref name="hotelId"/> — kết quả (<c>null</c> = đã nhớ «chưa gán khách sạn»). Trả về: <c>true</c> khi có mục còn hạn; mục hết hạn bị gỡ.
    /// Tác dụng phụ: gỡ mục hết hạn.
    /// </summary>
    /// <param name="departmentId">Id đơn vị.</param>
    /// <param name="hotelId">Id khách sạn đã nhớ, hoặc <c>null</c>.</param>
    /// <returns><c>true</c> khi trúng cache.</returns>
    public bool TryGet(int departmentId, out int? hotelId)
    {
        if (_entries.TryGetValue(departmentId, out var entry))
        {
            if (entry.ExpiresAt > _time.GetUtcNow())
            {
                hotelId = entry.HotelId;
                return true;
            }
            _entries.TryRemove(new KeyValuePair<int, Entry>(departmentId, entry));
        }
        hotelId = null;
        return false;
    }

    /// <summary>
    /// Hàm làm gì: đọc SỐ PHIÊN hiện tại của đơn vị — resolver gọi TRƯỚC khi đọc CSDL và truyền lại cho <see cref="Set"/>. Tham số: <paramref name="departmentId"/> — Id đơn vị. Trả về: số phiên (0 nếu chưa từng xoá). Tác dụng phụ: không.
    /// </summary>
    /// <param name="departmentId">Id đơn vị.</param>
    /// <returns>Số phiên hiện tại.</returns>
    public long Generation(int departmentId) => _generations.TryGetValue(departmentId, out var g) ? g : 0;

    /// <summary>
    /// Hàm làm gì: nhớ kết quả vừa đọc từ CSDL, CHỈ khi đơn vị chưa bị xoá cache kể từ lúc bắt đầu đọc. Tham số: <paramref name="departmentId"/> — Id đơn vị; <paramref name="hotelId"/> — kết quả (<c>null</c> = chưa gán);
    /// <paramref name="generationAtRead"/> — số phiên lấy bằng <see cref="Generation"/> trước khi đọc. Trả về: <c>true</c> khi đã nhớ. Tác dụng phụ: ghi một mục hết hạn sau <see cref="Ttl"/>.
    /// </summary>
    /// <param name="departmentId">Id đơn vị.</param>
    /// <param name="hotelId">Id khách sạn đọc được, hoặc <c>null</c>.</param>
    /// <param name="generationAtRead">Số phiên trước lúc đọc.</param>
    /// <returns><c>true</c> khi đã ghi vào cache.</returns>
    public bool Set(int departmentId, int? hotelId, long generationAtRead)
    {
        if (Generation(departmentId) != generationAtRead) return false;   // bị xoá giữa lúc đọc: kết quả có thể đã cũ
        _entries[departmentId] = new Entry(hotelId, _time.GetUtcNow() + Ttl);
        // Kiểm lại sau khi ghi: nếu một lần xoá chen vào giữa hai dòng trên thì gỡ mục vừa ghi.
        if (Generation(departmentId) != generationAtRead)
        {
            _entries.TryRemove(departmentId, out _);
            return false;
        }
        return true;
    }

    /// <inheritdoc />
    public void Invalidate(int departmentId)
    {
        if (departmentId <= 0) return;
        _generations.AddOrUpdate(departmentId, 1, (_, g) => g + 1);
        _entries.TryRemove(departmentId, out _);
    }

    private readonly record struct Entry(int? HotelId, DateTimeOffset ExpiresAt);
}
