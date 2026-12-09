using App.Modules.PMS.Application.Command;
using PTCore.Application;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

/// <summary>
/// B1 — lưới giá phòng-đơn × đêm của hộp chi tiết đơn (thiết kế lại 2026-12-03, ui-design-detail 2.4.2; dev chốt UI-06-01-12 / -15). CHỈ ĐỌC, MỘT lần gọi cho cả trang:
/// tập dòng / lọc / phân trang DÙNG CHUNG với <see cref="SearchRooms"/> (RoomListAsync), dòng giá của cả trang MỘT truy vấn, đêm đã có tiền phòng MỘT lần đọc VW-06 (<see cref="IFolioBalanceView.GetChargedNightsAsync"/>).
/// </summary>
public partial class ReservationService
{
    /// <summary>
    /// Hàm làm gì: dựng lưới giá của một trang phòng-đơn: ô từng đêm hiệu lực (giá, IsNET, IsManual, IsPosted, lockReason), tổng dòng, tổng theo đêm, khoá dòng (FINAL / HOURLY), số dư Folio phòng-đơn (B6).
    /// Tham số: <paramref name="command"/> — CÙNG truy vấn của SearchRooms (ReservationId, lọc, PageIndex / PageSize 20 / 50 / 100); <paramref name="ct"/> — token huỷ.
    /// Trả về: lưới, hoặc lỗi theo ô (PageSize / Keyword) / «Dữ liệu không tồn tại» (đơn không còn / khách sạn khác). Tác dụng phụ: chỉ đọc (số truy vấn KHÔNG tăng theo số phòng-đơn).
    /// </summary>
    /// <param name="command">Truy vấn phòng-đơn.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Lưới giá của trang.</returns>
    /// <remarks>[Rule] R-06-01-15 (chỉ đêm IsEffective), R-06-04-17 ĐỔI 2026-12-03 (khoá POSTED → PAST → FINAL → HOURLY — <see cref="ReservationPriceGridRules.CellLock"/>), UI-06-01-15 (không ratePrice).</remarks>
    public async Task<APIResponse<ReservationPriceGridDTO>> GetPriceGrid(ReservationRoomSearchCommand command, CancellationToken ct = default)
    {
        try
        {
            if (ReservationRules.CheckPageSize(command.PageSize) is { } sizeError)
                return APIResponseWith<ReservationPriceGridDTO>.WithMessage(false, sizeError, nameof(command.PageSize));
            if (CheckRoomListInput(command, out var keyword) is { } inputError)
                return APIResponseWith<ReservationPriceGridDTO>.WithMessage(false, inputError.Message, inputError.Field);
            var context = await RoomListAsync(command, keyword, ct, withBalance: true);
            if (context is null)
                return APIResponseWith<ReservationPriceGridDTO>.WithMessage(false, ReservationRules.MsgNotFound);

            var pageSize = ReservationRules.EffectivePageSize(command.PageSize);
            var page = Math.Max(command.PageIndex, 1);
            var ordered = ListStandard.IsAscending(command.SortType) || string.IsNullOrEmpty(command.SortBy) ? context.Rows.OrderBy(x => x.Id) : context.Rows.OrderByDescending(x => x.Id);
            var paged = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();
            var grid = await BuildPriceGridAsync(context.Reservation, paged, ct);
            grid.Total = context.Rows.Count;
            grid.PageIndex = page;
            grid.PageSize = pageSize;
            return APIResponseWith<ReservationPriceGridDTO>.StatusOk(grid);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<ReservationPriceGridDTO>(ex); }
    }

    /// <summary>Dựng ô / tổng của các dòng đã phân trang — 1 truy vấn giá + 1 lần đọc VW-06 + 1 lần đọc ngày hệ thống.</summary>
    private async Task<ReservationPriceGridDTO> BuildPriceGridAsync(Reservation reservation, IReadOnlyList<ReservationRoomDTO> rows, CancellationToken ct)
    {
        var systemDate = (await _timeSystem.GetAsync(ct))?.Date;
        var dayIds = rows.Where(x => x.RentalType == ERentalType.Day).Select(x => x.Id).ToList();
        var prices = dayIds.Count == 0 ? [] : await _prices.GetAllAsync(x => dayIds.Contains(x.ReservationRoomId) && x.IsEffective, ct);
        var charged = dayIds.Count == 0 ? new Dictionary<int, IReadOnlySet<DateTime>>() : await _folioBalance.GetChargedNightsAsync(reservation.Id, dayIds, ct);
        var byRoom = prices.GroupBy(x => x.ReservationRoomId).ToDictionary(g => g.Key, g => g.OrderBy(x => x.Date).ToList());

        var grid = new ReservationPriceGridDTO { ReservationId = reservation.Id, SystemDate = systemDate };
        foreach (var row in rows)
        {
            var nights = byRoom.GetValueOrDefault(row.Id, []);
            var posted = charged.GetValueOrDefault(row.Id);
            var cells = nights.Select(x =>
            {
                var isPosted = posted?.Contains(x.Date.Date) == true;
                return new ReservationPriceGridCellDTO
                {
                    Date = x.Date.Date, Price = x.Price, IsNET = x.IsNET, IsManual = x.IsManual, IsPosted = isPosted,
                    LockReason = ReservationPriceGridRules.CellLock(row.Status, row.RentalType, x.Date, systemDate, isPosted),
                };
            }).ToList();
            grid.Rows.Add(new ReservationPriceGridRowDTO
            {
                ReservationRoomId = row.Id, RoomId = row.RoomId, RoomCode = row.RoomCode, RoomTypeId = row.RoomTypeId, RoomTypeName = row.RoomTypeName, Status = row.Status, RentalType = row.RentalType,
                CheckInTime = row.CheckInTime, CheckOutTime = row.CheckOutTime, IsDefaultPrice = row.IsDefaultPrice, HasManualNights = cells.Any(x => x.IsManual), FolioBalance = row.FolioBalance,
                FolioCharges = row.FolioCharges, FolioPaid = row.FolioPaid, FolioRoomPosted = row.FolioRoomPosted,   // #113: cùng nguồn VW-06 của dòng (RoomListAsync)
                UpdatedDate = row.UpdatedDate, RowLockReason = ReservationPriceGridRules.RowLock(row.Status, row.RentalType),
                Editable = cells.Any(x => x.LockReason == ReservationPriceGridRules.LockNone), Cells = cells, RowTotal = cells.Sum(x => x.Price),
            });
        }

        grid.Nights = ReservationPriceGridRules.NightRange(grid.Rows.SelectMany(x => x.Cells).Select(x => x.Date));
        var allCells = grid.Rows.SelectMany(x => x.Cells).ToList();
        grid.FooterByDate = grid.Nights.Select(night => new ReservationPriceGridDayTotalDTO { Date = night, Total = allCells.Where(c => c.Date == night).Sum(c => c.Price) }).ToList();
        grid.FooterTotal = grid.Rows.Sum(x => x.RowTotal);
        return grid;
    }
}
