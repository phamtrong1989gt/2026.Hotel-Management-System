using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class ComplaintService
{
    /// <inheritdoc />
    /// <remarks>[Rule] R-13-01-5 / 6: chưa gõ ⇒ đơn có phòng-đơn đang ở; 1 ký tự ⇒ rỗng; từ 2 ký tự ⇒ khớp như <see cref="SearchReservations"/>; tối đa 20, đọc theo LÔ.
    /// Phạm vi khách sạn do repository H1. [Side-effect] Chỉ đọc.</remarks>
    public async Task<APIResponse<List<ComplaintReservationChoiceDTO>>> ReservationOptions(string? key, CancellationToken ct = default)
    {
        try
        {
            var keyword = ComplaintRules.Clean(key);
            if (keyword is { Length: > ComplaintRules.KeywordMaxLength })
                return APIResponseWith<List<ComplaintReservationChoiceDTO>>.WithMessage(false, ComplaintRules.MsgKeywordTooLong, nameof(key));
            if (keyword is { Length: < ComplaintRules.KeywordMinLength })
                return APIResponseWith<List<ComplaintReservationChoiceDTO>>.StatusOk([]);

            var ids = keyword is null
                ? (await _reservationRooms.SearchAsync<int>(x => x.Status == EReservationRoomStatus.Checkin, null, x => x.ReservationId, ct)).Distinct().ToList()
                : (await ReservationIdsMatchingAsync(keyword, includeRooms: true, ct)).Ids;
            if (ids.Count == 0)
                return APIResponseWith<List<ComplaintReservationChoiceDTO>>.StatusOk([]);

            var found = await _reservations.SearchTopAsync(ComplaintRules.MaxReservationOptions, x => ids.Contains(x.Id), q => q.OrderByDescending(x => x.BookingReference), cancellationToken: ct);
            var labels = await ReservationLabelsAsync(found, keyword, ct);
            var options = found.Select(x => new ComplaintReservationChoiceDTO { Id = x.Id, Name = labels[x.Id] }).ToList();
            return APIResponseWith<List<ComplaintReservationChoiceDTO>>.StatusOk(options);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<List<ComplaintReservationChoiceDTO>>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: nhãn «phòng · mã đặt phòng · khách · trạng thái» của nhiều đơn bằng HAI lần đọc (phòng-đơn của các đơn, số phòng) — không đọc từng đơn.
    /// Tham số: <paramref name="reservations"/>; <paramref name="keyword"/> — chuỗi đang tìm (phòng khớp đứng trước) hoặc null. Trả về: nhãn theo mã đơn. Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<Dictionary<int, string>> ReservationLabelsAsync(IReadOnlyCollection<Reservation> reservations, string? keyword, CancellationToken ct)
    {
        var ids = reservations.Select(x => x.Id).ToList();
        var rooms = await _reservationRooms.GetAllAsync(x => ids.Contains(x.ReservationId), ct);
        var codes = await RoomCodesAsync(rooms.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value), ct);
        var byReservation = rooms.ToLookup(x => x.ReservationId);
        return reservations.ToDictionary(x => x.Id, x => ComplaintRules.ReservationLabel(
            x, byReservation[x.Id].Select(r => (r.Status, r.RoomId is { } id ? codes.GetValueOrDefault(id) : null)), keyword));
    }
}
