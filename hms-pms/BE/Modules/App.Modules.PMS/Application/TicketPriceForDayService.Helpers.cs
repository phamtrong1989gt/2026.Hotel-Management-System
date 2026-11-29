using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.Events;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using PTCore.Application;
using PTCore.Common;

namespace App.Modules.PMS.Application;

public partial class TicketPriceForDayService
{
    /// <summary>
    /// Hàm làm gì: kiểm điều kiện một ngữ cảnh Tìm kiếm / lệnh ghi (R-04-01-14, 15). Tham số: <paramref name="command"/> — ngữ cảnh gửi lên.
    /// Trả về: ngữ cảnh đã chuẩn hoá (phần ngày, loại phòng bỏ trùng) và <c>null</c>; hoặc <c>null</c> kèm (thông điệp, khoá trường). Tác dụng phụ: không.
    /// </summary>
    /// <remarks>[Rule] Thứ tự kiểm: loại phòng → nhóm → đủ hai ngày → Từ ≤ Đến → tối đa 92 ngày. Kiểm ở dịch vụ để đường gọi trực tiếp cũng bị chặn.</remarks>
    private static (DayPriceContext? Context, (string Message, string Field)? Error) ReadContext(DayPriceContextCommand command)
    {
        if (command.RoomTypeIds is not { Count: > 0 })
            return (null, (DayPriceMessages.NoRoomType, nameof(command.RoomTypeIds)));
        if (command.PartnerGroupId is not { } groupId || groupId <= 0)
            return (null, (DayPriceMessages.NoPartnerGroup, nameof(command.PartnerGroupId)));
        if (command.FromDate is not { } from)
            return (null, (DayPriceMessages.NoDateRange, nameof(command.FromDate)));
        if (command.ToDate is not { } to)
            return (null, (DayPriceMessages.NoDateRange, nameof(command.ToDate)));
        if (from.Date > to.Date)
            return (null, (DayPriceMessages.DateRangeInvalid, nameof(command.ToDate)));
        if (DayPriceRules.InclusiveDays(from, to) > DayPriceRules.MaxGridDays)
            return (null, (DayPriceMessages.RangeTooLarge, nameof(command.ToDate)));

        return (new DayPriceContext(from.Date, to.Date, command.RoomTypeIds.Distinct().ToList(), groupId), null);
    }

    /// <summary>
    /// Hàm làm gì: nạp các loại phòng của lệnh sau khi bảo đảm MỌI Id thuộc khách sạn của request (R-04-01-2, A-84 mục 2). Tham số: <paramref name="roomTypeIds"/> — Id đã bỏ trùng; <paramref name="ct"/> — token huỷ.
    /// Trả về: các loại phòng theo Id. Tác dụng phụ: chỉ đọc; Id khách sạn khác ⇒ <c>HotelAccessDeniedException</c> (403); Id không tồn tại ⇒ <c>HotelReferenceNotFoundException</c>.
    /// </summary>
    private async Task<Dictionary<int, RoomType>> RequireRoomTypesAsync(List<int> roomTypeIds, CancellationToken ct)
    {
        var found = (await _roomTypeRepository.GetAllAsync(x => roomTypeIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        // [Guard] Id không thấy trong phạm vi: hỏi theo Id để phân biệt khách sạn khác (403) với không tồn tại — cả hai đều NÉM, không ghi / không trả giá.
        foreach (var id in roomTypeIds.Where(id => !found.ContainsKey(id)))
            await _roomTypeRepository.RequireSameHotelAsync(id, ct);
        return found;
    }

    /// <summary>
    /// Hàm làm gì: câu từ chối khi một loại phòng được gửi không còn đang Sử dụng (R-04-01-51) — chốt chung của Áp dụng, Xoá giá, Xem trước và Áp dụng sao chép.
    /// Tham số: <paramref name="roomTypes"/> — mọi loại phòng đã nạp của lệnh; <paramref name="format"/> — câu của đường gọi, {0} = mã các loại đã ngừng.
    /// Trả về: <c>null</c> khi mọi loại đang Sử dụng, hoặc câu nêu mã các loại đã ngừng (xếp theo mã). Tác dụng phụ: không.
    /// </summary>
    private static string? StoppedRoomTypeMessage(IReadOnlyDictionary<int, RoomType> roomTypes, string format)
    {
        var codes = roomTypes.Values.Where(x => !x.Status).Select(x => x.Code).Order(StringComparer.OrdinalIgnoreCase).ToList();
        return codes.Count == 0 ? null : string.Format(format, string.Join(", ", codes));
    }

    /// <summary>
    /// Hàm làm gì: nạp nhóm nguồn khách của lệnh sau khi bảo đảm thuộc khách sạn của request (R-04-01-2). Tham số: <paramref name="partnerGroupId"/> — Id nhóm; <paramref name="ct"/> — token huỷ.
    /// Trả về: nhóm. Tác dụng phụ: chỉ đọc; khách sạn khác ⇒ 403; không tồn tại ⇒ <c>HotelReferenceNotFoundException</c>.
    /// </summary>
    private async Task<PartnerGroup> RequirePartnerGroupAsync(int partnerGroupId, CancellationToken ct)
    {
        await _partnerGroupRepository.RequireSameHotelAsync(partnerGroupId, ct);
        return await _partnerGroupRepository.GetByIdAsync(partnerGroupId, cancellationToken: ct)
               ?? throw new HotelReferenceNotFoundException(nameof(PartnerGroup), partnerGroupId);
    }

    /// <summary>
    /// Hàm làm gì: nạp các ô giá của một nhóm, danh sách loại phòng, khoảng ngày (tính cả hai đầu), chỉ khách sạn của request. Tham số: <paramref name="tracked"/> — <c>true</c> khi sẽ sửa / xoá trong giao dịch.
    /// Trả về: ô giá theo (loại phòng, ngày). Tác dụng phụ: một lần đọc; khi <paramref name="tracked"/> thì các ô được theo dõi.
    /// </summary>
    private async Task<Dictionary<(int RoomTypeId, DateTime Date), TicketPriceForDay>> LoadCellsAsync(
        int partnerGroupId, List<int> roomTypeIds, DateTime from, DateTime to, bool tracked, CancellationToken ct)
    {
        var rows = await _repository.SearchAsync(
            asNoTracking: !tracked,
            predicate: x => x.PartnerGroupId == partnerGroupId && roomTypeIds.Contains(x.RoomTypeId) && x.Date >= from && x.Date <= to,
            cancellationToken: ct);
        return rows.ToDictionary(x => (x.RoomTypeId, x.Date.Date));
    }

    /// <summary>Hàm làm gì: dựng bản ghi ô giá MỚI — luôn là giá NET (R-04-01-26, 38), đủ cột tạo (R-04-01-48); <c>HotelId</c> do repository gán.</summary>
    private TicketPriceForDay NewCell(int partnerGroupId, int roomTypeId, DateTime date, decimal price)
        => new()
        {
            PartnerGroupId = partnerGroupId,
            RoomTypeId = roomTypeId,
            Date = date.Date,
            Price = price,
            IsNET = true,
            CreatedDate = AppClock.Now,
            CreatedUser = _currentUser.UserId,
        };

    /// <summary>Hàm làm gì: đổi giá một ô đang theo dõi (đặt NET, người / ngày sửa — R-04-01-26, 48) và trả bản ghi nhận thay đổi để ghi nhật ký.</summary>
    private DayPriceChange Overwrite(TicketPriceForDay cell, decimal price)
    {
        var change = new DayPriceChange(cell, cell.Price, cell.IsNET, price, true);
        cell.Price = price;
        cell.IsNET = true;
        cell.UpdatedDate = AppClock.Now;
        cell.UpdatedUser = _currentUser.UserId;
        return change;
    }

    /// <summary>Hàm làm gì: ghi nhật ký đổi giá trị của các ô đã đổi — mỗi trường một dòng, <c>ObjectId</c> = Id ô (R-04-01-46). Gọi TRONG giao dịch ghi, sau khi ô mới đã có Id.</summary>
    /// <remarks>Ghi GỘP một lần lưu (<c>ILogService.AddLogsAsync</c>): một lệnh tới hàng nghìn dòng, ghi từng dòng mất hàng chục giây. Tên đối tượng để trống ⇒ lõi lấy theo hàm của request như bản ghi theo Id số.</remarks>
    private async Task WriteChangeLogsAsync(IEnumerable<DayPriceChange> changes, IReadOnlyDictionary<int, RoomType> roomTypes, string groupName, CancellationToken ct)
    {
        var lines = new List<LogLine>();
        foreach (var change in changes)
        {
            ct.ThrowIfCancellationRequested();
            var cell = change.Cell;   // Id của ô mới chỉ có sau lần lưu đầu — đọc tại thời điểm ghi nhật ký
            var code = roomTypes.TryGetValue(cell.RoomTypeId, out var roomType) ? roomType.Code : $"#{cell.RoomTypeId}";
            var objectId = cell.Id.ToString(CultureInfo.InvariantCulture);
            lines.AddRange(DayPriceChangeLog.Lines(change, code, groupName).Select(line => new LogLine(string.Empty, objectId, line)));
        }
        await _logService.AddLogsAsync(lines);
    }

    /// <summary>
    /// Hàm làm gì: phát EV-22 của bộ giá ngày cho MỘT lệnh (R-04-01-45). Tham số: loại phòng, nhóm và khoảng ngày bị ảnh hưởng. Trả về: tác vụ. Tác dụng phụ: tác dụng của bên nhận — gọi TRONG giao dịch ghi nên bên nhận ném thì huỷ cả lệnh.
    /// </summary>
    private async Task PublishPriceChangedAsync(IEnumerable<int> roomTypeIds, int partnerGroupId, DateTime from, DateTime to, CancellationToken ct)
    {
        var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
        await _eventPublisher.PublishAsync(
            new RatePriceChangedEvent(hotelId, RatePriceChangedEvent.Day, roomTypeIds.Distinct().OrderBy(x => x).ToList(), partnerGroupId, from.Date, to.Date), ct);
    }
}
