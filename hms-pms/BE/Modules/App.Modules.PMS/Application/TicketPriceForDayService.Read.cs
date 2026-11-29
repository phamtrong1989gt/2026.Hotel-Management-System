using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Application;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class TicketPriceForDayService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Chỉ bản ghi đang Sử dụng của khách sạn của request (R-04-01-3); loại phòng sắp theo Thứ tự rồi Mã [AI-PROPOSED], nhóm theo Tên. Cờ «đã có giá» đếm trên MỌI loại phòng, MỌI ngày (R-04-01-39a) bằng một câu GROUP BY.
    /// </remarks>
    public async Task<APIResponse<DayPriceOptionsDTO>> GetOptionsAsync(CancellationToken ct = default)
    {
        try
        {
            var roomTypes = await _roomTypeRepository.GetAllAsync(x => x.Status, ct);
            var groups = await _partnerGroupRepository.GetAllAsync(x => x.Status, ct);
            var priced = await _repository.CountByPartnerGroupAsync(groups.Select(x => x.Id).ToList(), ct);

            return APIResponseWith<DayPriceOptionsDTO>.StatusOk(new DayPriceOptionsDTO
            {
                RoomTypes = roomTypes.OrderBy(x => x.Order).ThenBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
                    .Select(x => new DayPriceRoomTypeOptionDTO { Id = x.Id, Code = x.Code, Name = x.Name }).ToList(),
                PartnerGroups = groups.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(x => new DayPriceGroupOptionDTO { Id = x.Id, Name = x.Name, HasPrice = priced.TryGetValue(x.Id, out var count) && count > 0 }).ToList(),
            });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DayPriceOptionsDTO>(ex); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Hàng = loại phòng đang Sử dụng trong các loại đã chọn; cột = từng ngày; ô chưa có bản ghi = <c>null</c> (R-04-01-16). Trả trọn một lần — cận trên số loại phòng × 92 (R-04-01-17). Chỉ đọc.
    /// </remarks>
    public async Task<APIResponse<DayPriceGridDTO>> GetGridAsync(DayPriceContextCommand command, CancellationToken ct = default)
    {
        try
        {
            var (context, error) = ReadContext(command);
            if (context is null)
                return Reject<DayPriceGridDTO>(error!.Value.Message, error.Value.Field);

            await RequirePartnerGroupAsync(context.PartnerGroupId, ct);
            var roomTypes = await RequireRoomTypesAsync(context.RoomTypeIds, ct);
            // [Rule] Hàng của lưới = loại phòng đang Sử dụng trong số đã chọn (R-04-01-3); Tìm kiếm chỉ đọc nên ẩn hàng thay vì từ chối (R-04-01-51 chỉ áp cho lệnh ghi và sao chép).
            var rows = roomTypes.Values.Where(x => x.Status).OrderBy(x => x.Order).ThenBy(x => x.Code, StringComparer.OrdinalIgnoreCase).ToList();
            var days = Enumerable.Range(0, DayPriceRules.InclusiveDays(context.From, context.To)).Select(i => context.From.AddDays(i)).ToList();
            var cells = await LoadCellsAsync(context.PartnerGroupId, rows.Select(x => x.Id).ToList(), context.From, context.To, tracked: false, ct);

            return APIResponseWith<DayPriceGridDTO>.StatusOk(new DayPriceGridDTO
            {
                FromDate = DayPriceRules.IsoDate(context.From),
                ToDate = DayPriceRules.IsoDate(context.To),
                PartnerGroupId = context.PartnerGroupId,
                Dates = days.Select(DayPriceRules.IsoDate).ToList(),
                Rows = rows.Select(roomType => new DayPriceGridRowDTO
                {
                    RoomTypeId = roomType.Id,
                    Code = roomType.Code,
                    Name = roomType.Name,
                    Prices = days.Select(day => cells.TryGetValue((roomType.Id, day), out var cell) ? cell.Price : (decimal?)null).ToList(),
                }).ToList(),
                HasAnyPrice = cells.Count > 0,
            });
        }
        catch (HotelReferenceNotFoundException)
        {
            return Reject<DayPriceGridDTO>(DayPriceMessages.ReferenceInvalid);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<DayPriceGridDTO>(ex); }
    }
}
