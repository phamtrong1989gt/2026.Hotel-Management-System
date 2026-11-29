using PTCore.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using Microsoft.Extensions.Logging;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>Xuất danh sách phòng-đơn của MỘT đơn (<c>M06-F01-EXPORT</c>, R-06-01-19/20).</summary>
public partial class ReservationService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] Xuất phòng-đơn theo bộ lọc đang chọn, tối đa CF-10 (<c>Hotel.MaxRoomsPerReservation</c>) dòng; vượt ⇒ <c>EXPORT_TOO_MANY</c>, KHÔNG tạo file, KHÔNG ghi nhật ký. File KHÔNG có số giấy tờ / điện thoại / email / địa chỉ.
    /// [Side-effect] Một dòng nhật ký của đơn (mã đơn, số dòng; KHÔNG họ tên khách) — R-06-01-20.
    /// </remarks>
    public async Task<APIResponse<ExportFileDto>> ExportRooms(ReservationRoomExportCommand command, CancellationToken ct = default)
    {
        try
        {
            if (ReservationRules.CheckKeyword(command.Keyword, out var keyword) is { } keywordError)
                return APIResponseWith<ExportFileDto>.WithMessage(false, keywordError, nameof(command.Keyword));
            var context = await RoomListAsync(command, keyword, ct);
            if (context is null)
                return APIResponseWith<ExportFileDto>.WithMessage(false, ReservationRules.MsgNotFound);

            var limit = (await CurrentHotelAsync(ct))?.MaxRoomsPerReservation ?? 100;
            if (context.Rows.Count > limit)
                return APIResponseWith<ExportFileDto>.WithMessage(false, $"EXPORT_TOO_MANY: {ReservationRules.MsgExportTooMany} (tối đa {limit} dòng)");

            var rows = context.Rows.Select(x => new ReservationRoomExportRowDTO
            {
                Id = x.Id, RoomTypeName = x.RoomTypeName, RoomCode = x.RoomCode, RentalType = x.RentalType.ToDisplayName(), CheckInTime = x.CheckInTime, CheckOutTime = x.CheckOutTime,
                Status = x.Status.ToDisplayName(), GuestCount = x.GuestCount, RepresentativeGuestName = x.RepresentativeGuestName, FolioBalance = x.FolioBalance,
            }).ToList();
            var file = await _export.ExportRowsAsync(rows, "Reservation", "export", ct);
            if (file.Status)
            {
                var reason = string.IsNullOrWhiteSpace(command.Reason) ? string.Empty : $", lý do {ChangeLogText.Quote(command.Reason.Trim(), 500)}";
                await LogAsync(context.Reservation.Id, $"Export: xuất {rows.Count} dòng phòng-đơn của đơn {context.Reservation.BookingReference}{reason}");
            }

            return file;
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ExportFileDto>(ex); }
    }
}
