using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

public partial class FolioService
{
    /// <summary>Cặp (Folio, trang) của giao dịch hiệu lực — chiếu cột hẹp để liệt kê trang CÓ giao dịch.</summary>
    private sealed record PageKey(int? FolioReservationRoomId, int Page);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] F-08-07 (R-08-07-1…17, M20): CHỈ ĐỌC. Danh sách Folio của đơn (MAIN luôn có; nhãn «FOLIO [mã] - [mã phòng hoặc MAIN]») kèm các trang CÓ giao dịch hiệu lực (KHÔNG trang 100). Khi có <c>FolioKey</c>: phiếu của Folio và trang (trống = «Tất cả trang», mỗi trang một phần kèm thông tin khách RIÊNG của trang),
    /// thân phiếu nhóm theo loại dịch vụ, số cuối theo D89 (<see cref="FolioRules.ReceiptTotals"/>). Mọi trạng thái Folio, kể cả đã đóng sổ, đều in được. Trang không có giao dịch hiệu lực / 100 ⇒ từ chối; Folio chưa có giao dịch ⇒ «Folio này chưa có giao dịch». Phiếu KHÔNG phải hoá đơn.
    /// Đơn / Folio của khách sạn khác ⇒ «Dữ liệu không tồn tại». [Side-effect] Chỉ đọc; không nhật ký (chỉ lần IN mới ghi — <see cref="ReceiptPrint"/>).
    /// </remarks>
    public async Task<APIResponse<FolioReceiptDTO>> ReceiptView(FolioReceiptQuery query, CancellationToken ct = default)
    {
        try
        {
            var ctx = await LoadContextAsync(query.ReservationId, ct);
            if (ctx is null)
                return APIResponseWith<FolioReceiptDTO>.WithMessage(false, NotFoundMessage);

            var effective = await _transactions.SearchAsync(x => x.ReservationId == ctx.Reservation.Id && x.Page != FolioRules.CancelledPage, null, x => new PageKey(x.FolioReservationRoomId, x.Page), ct);
            List<int> PagesOf(int? folio) => effective.Where(x => x.FolioReservationRoomId == folio).Select(x => x.Page).Distinct().Order().ToList();
            var roomIds = ctx.Rooms.Where(x => x.RoomId != null).Select(x => x.RoomId!.Value).Distinct().ToList();
            var codes = await RoomCodesAsync(roomIds, ct);

            var dto = new FolioReceiptDTO
            {
                Folios =
                [
                    new FolioReceiptFolioDTO { FolioKey = 0, Label = "FOLIO MAIN - MAIN", Pages = PagesOf(null) },
                    .. ctx.Rooms.Select(room => new FolioReceiptFolioDTO
                    {
                        FolioKey = room.Id, Label = $"FOLIO {room.Id} - {(room.RoomId is { } id && codes.TryGetValue(id, out var code) ? code : FolioRules.UnassignedRoomText)}", RoomStatus = (byte)room.Status,
                        Pages = PagesOf(room.Id),
                    }),
                ],
            };

            if (query.FolioKey is not { } key)
                return APIResponseWith<FolioReceiptDTO>.StatusOk(dto);
            var folio = dto.Folios.FirstOrDefault(x => x.FolioKey == key);
            if (folio is null)
                return APIResponseWith<FolioReceiptDTO>.WithMessage(false, NotFoundMessage);
            if (query.Page is { } page && !folio.Pages.Contains(page))
                return APIResponseWith<FolioReceiptDTO>.WithMessage(false, FolioRules.MsgReceiptPageInvalid);

            dto.Body = await BuildReceiptAsync(ctx, folio, query.Page, codes, ct);
            return APIResponseWith<FolioReceiptDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioReceiptDTO>(ex); }
    }

    private async Task<FolioReceiptBodyDTO> BuildReceiptAsync(FolioContext ctx, FolioReceiptFolioDTO folio, int? page, Dictionary<int, string> codes, CancellationToken ct)
    {
        int? folioRoomId = folio.FolioKey == 0 ? null : folio.FolioKey;
        var hotel = await _hotels.FirstOrDefaultAsync(x => x.Id == ctx.Reservation.HotelId, cancellationToken: ct);
        var room = folioRoomId is { } rid ? ctx.Rooms.FirstOrDefault(x => x.Id == rid) : null;
        var body = new FolioReceiptBodyDTO
        {
            Title = FolioRules.MsgReceiptTitle, Disclaimer = FolioRules.MsgReceiptNotInvoice, HotelName = hotel?.Name ?? string.Empty, BookingReference = ctx.Reservation.BookingReference,
            OrdererFullName = ctx.Reservation.OrdererFullName, FolioKey = folio.FolioKey, FolioLabel = folio.Label,
            RoomCode = room?.RoomId is { } roomId && codes.TryGetValue(roomId, out var code) ? code : null,
            CheckInTime = room is null ? null : room.ActualCheckInTime ?? room.CheckInTime, CheckOutTime = room is null ? null : room.ActualCheckOutTime ?? room.CheckOutTime,
            Page = page, PrintedAt = AppClock.Now,
        };

        var pages = page is { } only ? [only] : folio.Pages;
        if (pages.Count == 0)
        {
            body.IsEmpty = true;
            body.EmptyMessage = FolioRules.MsgReceiptEmpty;
            return body;
        }

        var rows = await _transactions.GetAllAsync(x => x.ReservationId == ctx.Reservation.Id && x.FolioReservationRoomId == folioRoomId && pages.Contains(x.Page) && x.Page != FolioRules.CancelledPage, ct);
        var infos = await _pageInfos.GetAllAsync(x => x.ReservationId == ctx.Reservation.Id && x.FolioReservationRoomId == folioRoomId, ct);
        var types = await ServiceTypeNamesAsync(rows.Select(x => x.ServiceId).Distinct().ToList(), ct);
        var rowIds = rows.Where(x => x.BillType == (byte)EBillType.BillItems).Select(x => x.Id).ToList();
        var items = rowIds.Count == 0 ? [] : await _items.GetAllAsync(x => rowIds.Contains(x.TransactionId), ct);

        foreach (var number in pages)
        {
            var pageRows = rows.Where(x => x.Page == number).OrderBy(x => x.DateSystem).ThenBy(x => x.Id).ToList();
            var info = infos.FirstOrDefault(x => x.Page == number);
            var totals = FolioRules.ReceiptTotals(pageRows.Select(x => (x.Nature, x.PaymentKind, x.Total)));
            body.Sections.Add(new FolioReceiptSectionDTO
            {
                Page = number,
                Info = info is null ? null : new FolioReceiptInfoDTO
                {
                    ReceiverName = info.ReceiverName, ReceiverAddress = info.ReceiverAddress, ReceiverTaxCode = info.ReceiverTaxCode, ReceiverPhone = info.ReceiverPhone, ReceiverEmail = info.ReceiverEmail, Note = info.Note,
                },
                Groups = pageRows.GroupBy(x => types.GetValueOrDefault(x.ServiceId, (0, string.Empty)).Item2).OrderBy(g => g.Key).Select(g => new FolioReceiptGroupDTO
                {
                    ServiceTypeName = g.Key, Total = g.Sum(x => x.Total),
                    Lines = g.Select(x => new FolioReceiptLineDTO
                    {
                        Id = x.Id, DateSystem = x.DateSystem, ServiceName = x.ServiceName, Quantity = x.Quantity, Price = x.Price, TotalDiscount = x.TotalDiscount, TotalService = x.TotalService, TotalTax = x.TotalTax, Total = x.Total,
                        Items = items.Where(i => i.TransactionId == x.Id).OrderBy(i => i.Id).Select(i => new FolioReceiptItemDTO { ProductName = i.ProductName, Quantity = i.Quantity, Price = i.Price, Total = i.Total }).ToList(),
                    }).ToList(),
                }).ToList(),
                ServiceTotal = totals.Service, PaidTotal = totals.Paid, ReceivableTotal = totals.Receivable, Balance = totals.Balance,
            });
        }

        var all = FolioRules.ReceiptTotals(rows.Select(x => (x.Nature, x.PaymentKind, x.Total)));
        body.ServiceTotal = all.Service;
        body.PaidTotal = all.Paid;
        body.ReceivableTotal = all.Receivable;
        body.Balance = all.Balance;
        return body;
    }

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] F-08-07 R-08-07-14, 15 (LOG-01 / LOG-02): lệnh NHẸ — KHÔNG ghi sổ cái, KHÔNG <c>ExpectedDate</c>, KHÔNG khoá <c>TimeSystem</c>; chỉ ghi MỘT dòng nhật ký <c>adm.Log</c> (<c>ReceiptPrint</c>: đơn, Folio, trang) và KHÔNG chứa nội dung phiếu, sáu cột thông tin khách hay tên người đặt.
    /// Đơn / Folio của khách sạn khác ⇒ «Dữ liệu không tồn tại», KHÔNG ghi. Ghi nhật ký lỗi ⇒ «Không ghi nhận được lần in, hãy thử lại» (giao diện KHÔNG mở hộp in). [Side-effect] INSERT <c>adm.Log</c> (một dòng).
    /// </remarks>
    public async Task<APIResponse<FolioPrintResultDTO>> ReceiptPrint(LogFolioReceiptPrintCommand model, CancellationToken ct = default)
    {
        try
        {
            var ctx = await LoadContextAsync(model.ReservationId!.Value, ct);
            if (ctx is null)
                return APIResponseWith<FolioPrintResultDTO>.WithMessage(false, NotFoundMessage);
            var key = model.FolioKey!.Value;
            if (key != 0 && ctx.Rooms.All(x => x.Id != key))
                return APIResponseWith<FolioPrintResultDTO>.WithMessage(false, NotFoundMessage);
            if (model.Page is { } page)
            {
                int? folioRoomId = key == 0 ? null : key;
                var exists = (await _transactions.SearchTopAsync(1, x => x.ReservationId == ctx.Reservation.Id && x.FolioReservationRoomId == folioRoomId && x.Page == page && x.Page != FolioRules.CancelledPage, q => q.OrderBy(x => x.Id), cancellationToken: ct)).Count > 0;
                if (!exists)
                    return APIResponseWith<FolioPrintResultDTO>.WithMessage(false, FolioRules.MsgReceiptPageInvalid);
            }

            try
            {
                var action = $"ReceiptPrint: đơn {ctx.Reservation.Id}, Folio {(key == 0 ? "MAIN" : key.ToString())}, trang {(model.Page is { } p ? p.ToString() : "tất cả")}";
                await _logService.AddLogsAsync([new LogLine("Folio", ctx.Reservation.Id.ToString(), action)]);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Folio: không ghi được nhật ký lần in phiếu");
                return APIResponseWith<FolioPrintResultDTO>.WithMessage(false, FolioRules.MsgPrintLogFailed);
            }

            return APIResponseWith<FolioPrintResultDTO>.StatusOk(new FolioPrintResultDTO { Logged = true });
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioPrintResultDTO>(ex); }
    }
}
