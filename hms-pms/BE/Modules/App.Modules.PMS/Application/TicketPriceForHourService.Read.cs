using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Phần ĐỌC của <see cref="TicketPriceForHourService"/>: một lệnh trả đủ dữ liệu của màn cho một nhóm đối tác. Mọi truy vấn chỉ thấy khách sạn đang mở (R-04-02-1).
/// </summary>
public partial class TicketPriceForHourService
{
    /// <summary>Dữ liệu của màn «Giá theo giờ» cho một nhóm đối tác.</summary>
    /// <param name="command">Nhóm muốn xem (tuỳ chọn).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Nhóm đang xem, danh sách nhóm, loại phòng, bảng giá kèm mốc, tham số và phút ân hạn.</returns>
    /// <remarks>
    /// [Rule] Nhóm: đang Sử dụng, cộng nhóm đã ngừng còn bảng giá; nhóm được yêu cầu không nằm trong danh sách (đã xoá, của khách sạn khác) ⇒ chọn nhóm đầu đang có giá, không lộ gì của khách sạn khác.
    /// Loại phòng: đang Sử dụng, cộng loại đã ngừng còn bảng của nhóm đang xem. Chỉ đọc Id, Tên, trạng thái của nhóm đối tác (R-04-02-3). Cỡ dữ liệu = số loại phòng × vài bảng × tối đa 25 mốc nên không phân trang.
    /// [Side-effect] Không ghi.
    /// </remarks>
    public async Task<APIResponse<TicketPriceForHourBoardDTO>> GetBoardAsync(GetTicketPriceForHourBoardCommand command, CancellationToken ct = default)
    {
        try
        {
            var hotelId = await _hotelContext.RequireHotelIdAsync(ct);
            var headers = (await _repository.SearchAsync(x => true, select: x => new { x.Id, x.PartnerGroupId, x.IsActive }, cancellationToken: ct)).ToList();
            var priced = headers.Where(x => x.IsActive).Select(x => x.PartnerGroupId).ToHashSet();
            var withTables = headers.Select(x => x.PartnerGroupId).ToHashSet();

            var groups = (await _partnerGroupRepository.SearchAsync(x => true, select: x => new { x.Id, x.Name, x.Status }, cancellationToken: ct))
                .Where(x => x.Status || withTables.Contains(x.Id))
                .OrderByDescending(x => x.Status).ThenBy(x => x.Name).ThenBy(x => x.Id)
                .Select(x => new TicketPriceForHourGroupDTO { Id = x.Id, Name = x.Name, Status = x.Status, HasActivePrice = priced.Contains(x.Id) })
                .ToList();
            var selected = groups.FirstOrDefault(x => x.Id == command.PartnerGroupId)
                ?? groups.FirstOrDefault(x => x.HasActivePrice && x.Status)
                ?? groups.FirstOrDefault();

            var tables = selected == null ? [] : await LoadTablesAsync(selected.Id, ct);
            var usedRoomTypes = tables.Select(x => x.RoomTypeId).ToHashSet();
            var roomTypes = (await _roomTypeRepository.SearchAsync(x => true, select: x => new { x.Id, x.Code, x.Name, x.Status, x.Order }, cancellationToken: ct))
                .Where(x => x.Status || usedRoomTypes.Contains(x.Id))
                .OrderBy(x => x.Order).ThenBy(x => x.Code)
                .Select(x => new TicketPriceForHourRoomDTO { Id = x.Id, Code = x.Code, Name = x.Name, Status = x.Status })
                .ToList();

            var setting = await _hourSettingRepository.FirstOrDefaultAsync(x => x.HotelId == hotelId, cancellationToken: ct);
            var hotel = await _hotelRepository.GetSingleAsync(true, x => x.Id == hotelId, ct);

            return APIResponseWith<TicketPriceForHourBoardDTO>.StatusOk(new TicketPriceForHourBoardDTO
            {
                PartnerGroupId = selected?.Id,
                PartnerGroups = groups,
                RoomTypes = roomTypes,
                Tables = tables,
                HourTierMode = setting?.HourTierMode ?? EHourTierMode.SmallestNotBelow,
                HourToDayAfterHours = setting?.HourToDayAfterHours,
                GraceMinutes = hotel?.MinutesBlock ?? 0,
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<TicketPriceForHourBoardDTO>(ex); }
    }

    /// <summary>
    /// Hàm làm gì: nạp mọi bảng giá của một nhóm (khách sạn đang mở) kèm mốc bằng HAI truy vấn. Tham số: <paramref name="partnerGroupId"/>, <paramref name="ct"/>. Trả về: danh sách theo Id. Tác dụng phụ: chỉ đọc.
    /// </summary>
    private async Task<List<TicketPriceForHourTableDTO>> LoadTablesAsync(int partnerGroupId, CancellationToken ct)
    {
        var headers = (await _repository.SearchAsync(x => x.PartnerGroupId == partnerGroupId, q => q.OrderBy(x => x.Id), cancellationToken: ct)).ToList();
        if (headers.Count == 0)
            return [];

        var ids = headers.Select(x => x.Id).ToList();   // đã lọc theo khách sạn ⇒ mốc của các bảng này là của khách sạn đang mở (R-04-02-20)
        var items = (await _itemRepository.GetAllAsync(x => ids.Contains(x.TicketPriceForHourId), ct)).ToLookup(x => x.TicketPriceForHourId);
        return headers.Select(x => ToTableDto(x, items[x.Id])).ToList();
    }
}
