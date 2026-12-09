using System.Globalization;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Domain.HotelScope;
using App.Modules.PMS.Persistence.HotelScope;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Domain.Core;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// M7 «Ghi dịch vụ theo số phòng» — thao tác con của K13 (F-08-02 R-08-02-31…35; ĐỢT 3, A-136 mục 3): mỗi số phòng tự chọn phòng-đơn đang Checkin (trong đơn khi mở từ Folio); xem trước KHÔNG khoá / không giữ chỗ;
/// xác nhận MỘT lần ⇒ lô <c>GHI_DICH_VU_THEO_SO_PHONG</c>, mỗi dòng gọi ĐÚNG đường ghi K13 (<see cref="RunPostServiceAsync"/>) trong TX-05 riêng — không lặp logic thuế phí / chặn mã gán / trang.
/// Giá là giá niêm yết, không chiết khấu; Folio đích theo DC-17; trang của dòng hoặc của lệnh (trống ⇒ 1) — R-08-02-35.
/// </summary>
public partial class FolioService
{
    /// <summary>Kết quả kiểm MỘT dòng nhập: phòng-đơn đã chọn, lệnh ghi dựng sẵn, hoặc mã / câu chặn.</summary>
    private sealed record ServiceByRoomCheck(int Index, ReservationRoom? Room, PostFolioServiceCommand? Command, decimal? Total, string? Code, string? Message);

    /// <inheritdoc />
    /// <remarks>
    /// [Rule] R-08-02-31…35: hình dạng (ExpectedDate, 1..1000 dòng, phạm vi đơn ≤ CF-10 ⇒ ERR-LIMIT) → kiểm từng dòng (phòng thuộc khách sạn, phòng-đơn Checkin, dịch vụ doanh thu đang dùng không mã gán đặc biệt, sản phẩm đã liên kết, số lượng, trang)
    /// → xem trước: trả bảng; ghi: còn dòng Chặn ⇒ từ chối cả lệnh, không tạo lô; đủ ⇒ khung lô (mỗi dòng K13 với khoá con, phòng-đơn PHẢI còn Checkin dưới khoá).
    /// </remarks>
    public async Task<APIResponse<FolioBatchResultDTO>> PostServiceByRoom(PostFolioServiceByRoomCommand model, CancellationToken ct = default)
    {
        try
        {
            if (model.ExpectedDate is not { } expected || expected == default)
                return BatchReject(FolioRules.CodeErrInput, FolioRules.MsgErrInput);
            var lines = model.Lines ?? [];
            if (lines.Count == 0)
                return BatchReject(FolioRules.CodeNoSelection, "Hãy nhập ít nhất một dòng", nameof(model.Lines));
            if (lines.Any(x => x is null))
                return BatchReject(FolioRules.CodeErrInput, FolioRules.MsgNullLine, nameof(model.Lines));
            var batchSize = await BatchSizeAsync(ct);
            if (lines.Count > FolioRules.MaxBatchRows || (model.ReservationId is not null && lines.Count > batchSize))
                return BatchReject(FolioRules.CodeErrLimit, FolioRules.MsgBatchLimit(model.ReservationId is not null ? batchSize : FolioRules.MaxBatchRows), nameof(model.Lines));

            var preview = model.Preview == true;
            var requestId = CommandRequestGuard.Normalize(model.RequestId);
            var retryOf = FolioRules.Clean(model.RetryOfRequestId);
            if (!preview && ValidateBatchRequestId(requestId, retryOf) is { } badId)
                return badId;

            if (model.ReservationId is { } scopeId)
                await _reservations.RequireSameHotelAsync(scopeId, ct);
            // Ghi: phòng / phòng-đơn / dịch vụ / sản phẩm khách sạn khác ⇒ HOTEL_MISMATCH cả lệnh TRƯỚC khi tạo lô (R-08-02-2) — kiểm THEO TẬP (đếm Id qua repository có phạm vi). Xem trước: dòng đó hiện Chặn.
            if (!preview && !await AllInHotelAsync(lines, ct))
                return BatchReject(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);

            var checks = await CheckServiceByRoomAsync(model, expected.Date, ct);
            if (preview)
                return APIResponseWith<FolioBatchResultDTO>.StatusOk(PreviewResult(checks));

            // Đích của dòng = phòng-đơn (đã xác định khi kiểm, hoặc phòng-đơn chọn thẳng) — thứ tự R-08-02-32: mã phòng-đơn tăng dần, cùng phòng-đơn theo thứ tự bảng nhập.
            var targets = checks.ToDictionary(x => x.Index, x => x.Room?.Id ?? lines[x.Index].ReservationRoomId);
            if (targets.Values.Any(x => x is null))
            {
                if (retryOf is not null)
                    return BatchReject(FolioRules.CodeItemsMismatch, "Có dòng chỉ ghi số phòng mà phòng không còn phòng-đơn đang ở — không xác định lại được dòng của lô; hãy chọn theo phòng-đơn");
                return RowsBlocked(checks);
            }

            var ordered = checks.OrderBy(x => targets[x.Index]).ThenBy(x => x.Index).ToList();
            // Thử lại / Tiếp tục (blocker review #31 đợt 3): CHỈ dòng sẽ chạy lại (Lỗi / Chưa xử lý) phải hợp lệ; dòng đã ghi / bỏ qua giữ nguyên dù phòng nay đã Check-out.
            HashSet<int>? rerun = null;
            if (retryOf is not null)
            {
                var pending = await PendingPositionsAsync(FolioRules.OperationServiceByRoom, retryOf, ct);
                if (pending is null)
                    return BatchReject(FolioRules.CodeBatchStateInvalid, "Không tìm thấy lô cần thử lại hoặc tiếp tục");
                rerun = pending.Where(x => x < ordered.Count).Select(x => ordered[x].Index).ToHashSet();
            }

            if (checks.Any(x => x.Code is not null && (rerun is null || rerun.Contains(x.Index))))
                return RowsBlocked(checks, rerun);

            var plans = ordered
                .Select(x =>
                {
                    var template = x.Command;
                    var target = targets[x.Index]!.Value;
                    return new FolioBatchPlan(target, x.Index, x.Room?.ReservationId, template?.FolioReservationRoomId, template?.Page, x.Total, child =>
                    {
                        if (template is null)   // dòng ĐÃ có kết quả (không chạy lại) mà nay bị Chặn — không bao giờ được gọi; phòng thủ
                            return Task.FromResult(Reject<FolioPostResultDTO>(x.Code ?? FolioRules.CodeErrInput, x.Message ?? FolioRules.MsgStateFallback));
                        var command = new PostFolioServiceCommand
                        {
                            ReservationId = template.ReservationId, ServiceId = template.ServiceId, UseReservationRoomId = template.UseReservationRoomId, FolioReservationRoomId = template.FolioReservationRoomId,
                            Page = template.Page, Quantity = template.Quantity, Products = template.Products, ExpectedDate = expected, RequestId = child,
                        };
                        return ExecuteAsync<FolioPostResultDTO>(child, () => ValidatePostService(command), timeout => RunPostServiceAsync(command, timeout, CancellationToken.None, requireCheckin: true), CancellationToken.None);
                    });
                })
                .ToList();
            return await RunBatchAsync(FolioRules.OperationServiceByRoom, requestId, retryOf, expected.Date, plans, ct);
        }
        catch (Exception ex) when (ex is HotelAccessDeniedException or HotelReferenceNotFoundException)
        {
            return BatchReject(FolioRules.CodeHotelMismatch, FolioRules.MsgNotFound);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioBatchResultDTO>(ex); }
    }

    /// <summary>Còn dòng Chặn ⇒ từ chối CẢ lệnh kèm bảng (decisions #44); khi Thử lại chỉ tính dòng sẽ chạy lại.</summary>
    private static APIResponse<FolioBatchResultDTO> RowsBlocked(List<ServiceByRoomCheck> checks, IReadOnlySet<int>? rerun = null)
    {
        var table = PreviewResult(rerun is null ? checks : checks.Where(x => rerun.Contains(x.Index)).ToList());
        table.ResultCode = "ROWS_BLOCKED";
        var blocked = APIResponseWith<FolioBatchResultDTO>.WithMessage(false, "Còn dòng bị Chặn, hãy sửa hoặc xoá các dòng đó rồi xác nhận lại", nameof(PostFolioServiceByRoomCommand.Lines));
        blocked.Data = table;
        return blocked;
    }

    /// <summary>Mọi phòng / phòng-đơn / dịch vụ / sản phẩm của lệnh thuộc khách sạn đang mở — đếm THEO TẬP qua repository có phạm vi (khác khách sạn = không thấy ⇒ đếm thiếu).</summary>
    private async Task<bool> AllInHotelAsync(List<FolioServiceByRoomLine> lines, CancellationToken ct)
    {
        var rooms = lines.Where(x => x.RoomId is not null).Select(x => x.RoomId!.Value).Distinct().ToList();
        var stays = lines.Where(x => x.ReservationRoomId is not null).Select(x => x.ReservationRoomId!.Value).Distinct().ToList();
        var services = lines.Where(x => x.ServiceId is not null).Select(x => x.ServiceId!.Value).Distinct().ToList();
        var products = lines.Where(x => x.ProductId is not null).Select(x => x.ProductId!.Value).Distinct().ToList();
        return (rooms.Count == 0 || await _rooms.CountAsync(x => rooms.Contains(x.Id), ct) == rooms.Count)
            && (stays.Count == 0 || await _reservationRooms.CountAsync(x => stays.Contains(x.Id), ct) == stays.Count)
            && (services.Count == 0 || await _services.CountAsync(x => services.Contains(x.Id), ct) == services.Count)
            && (products.Count == 0 || await _products.CountAsync(x => products.Contains(x.Id), ct) == products.Count);
    }

    /// <summary>Kiểm từng dòng (chỉ đọc, không khoá — R-08-02-32): trả lệnh K13 dựng sẵn cho dòng hợp lệ hoặc mã / câu chặn.</summary>
    private async Task<List<ServiceByRoomCheck>> CheckServiceByRoomAsync(PostFolioServiceByRoomCommand model, DateTime date, CancellationToken ct)
    {
        var lines = model.Lines!;
        // Dòng chọn thẳng phòng-đơn (mở từ màn Folio của một đơn) ⇒ quy ra phòng của phòng-đơn đó; phòng-đơn không Checkin / ngoài phạm vi ⇒ Chặn như R-08-02-31.
        var rrIds = lines.Where(x => x.ReservationRoomId is not null).Select(x => x.ReservationRoomId!.Value).Distinct().ToList();
        var picked = (await _reservationRooms.GetAllAsync(x => rrIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var roomIds = lines.Select(x => x.ReservationRoomId is { } rr ? picked.GetValueOrDefault(rr)?.RoomId : x.RoomId).Where(x => x is not null).Select(x => x!.Value).Distinct().ToList();
        var rooms = (await _rooms.GetAllAsync(x => roomIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var stays = (await _reservationRooms.GetAllAsync(x => x.RoomId != null && roomIds.Contains(x.RoomId.Value) && x.Status == EReservationRoomStatus.Checkin
            && (model.ReservationId == null || x.ReservationId == model.ReservationId), ct))
            .GroupBy(x => x.RoomId!.Value).ToDictionary(g => g.Key, g => g.OrderBy(x => x.Id).First());
        var resIds = stays.Values.Select(x => x.ReservationId).Distinct().ToList();
        var autoMain = (await _reservations.GetAllAsync(x => resIds.Contains(x.Id), ct)).ToDictionary(x => x.Id, x => x.AutoMoveToMain);
        var serviceIds = lines.Where(x => x.ServiceId is not null).Select(x => x.ServiceId!.Value).Distinct().ToList();
        var services = (await _services.GetAllAsync(x => serviceIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var typeIds = services.Values.Select(x => x.ServiceTypeId).Distinct().ToList();
        var types = (await _serviceTypes.GetAllAsync(x => typeIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var bindings = (await _bindings.GetByServiceIdsAsync(serviceIds, ct)).GroupBy(x => x.ServiceId).ToDictionary(g => g.Key, g => g.First().BindingCode);
        var links = (await _productsServices.GetAllAsync(x => serviceIds.Contains(x.ServiceId), ct)).Select(x => (x.ServiceId, x.ProductId)).ToHashSet();
        var productIds = lines.Where(x => x.ProductId is not null).Select(x => x.ProductId!.Value).Distinct().ToList();
        var products = (await _products.GetAllAsync(x => productIds.Contains(x.Id), ct)).ToDictionary(x => x.Id);
        var (maxPage, maxQuantity) = await LimitsAsync(ct);

        var result = new List<ServiceByRoomCheck>();
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            ServiceByRoomCheck Block(string code, string message, ReservationRoom? rr = null) => new(i, rr, null, null, code, message);
            ReservationRoom rr;
            if (line.ReservationRoomId is { } pickedId)
            {
                // Chọn thẳng phòng-đơn: so CHÍNH phòng-đơn đó — đang Checkin, trong phạm vi đơn, có phòng (R-08-02-31).
                if (!picked.TryGetValue(pickedId, out var chosen))
                {
                    result.Add(Block(FolioRules.CodeHotelMismatch, "Phòng-đơn không tồn tại"));
                    continue;
                }

                var chosenRoom = chosen.RoomId is { } cr ? rooms.GetValueOrDefault(cr) : null;
                if (chosen.Status != EReservationRoomStatus.Checkin || chosenRoom is null || (model.ReservationId is { } only && chosen.ReservationId != only))
                {
                    result.Add(Block(FolioRules.RowNotCheckin, FolioRules.MsgRoomNoCheckin(chosenRoom?.Code ?? chosen.Id.ToString(CultureInfo.InvariantCulture)), chosen));
                    continue;
                }

                rr = chosen;
            }
            else
            {
                if (line.RoomId is not { } roomId || !rooms.TryGetValue(roomId, out var room))
                {
                    result.Add(Block(FolioRules.CodeHotelMismatch, "Phòng không tồn tại"));
                    continue;
                }

                if (!stays.TryGetValue(roomId, out var stay))
                {
                    result.Add(Block(FolioRules.RowNotCheckin, FolioRules.MsgRoomNoCheckin(room.Code)));
                    continue;
                }

                rr = stay;
            }

            if (line.ServiceId is not { } serviceId || !services.TryGetValue(serviceId, out var service) || !types.TryGetValue(service.ServiceTypeId, out var type))
            {
                result.Add(Block(FolioRules.CodeHotelMismatch, "Dịch vụ không tồn tại", rr));
                continue;
            }

            if (!service.Status || !type.Status || type.Nature != EServiceTypeNature.Revenue)
            {
                result.Add(Block(FolioRules.CodeServiceInactive, "Dịch vụ không dùng được để ghi giao dịch doanh thu", rr));
                continue;
            }

            if (FolioRules.RouteMessage(bindings.GetValueOrDefault(service.Id), service.IsDiscountTrans) is { } route)
            {
                result.Add(Block(FolioRules.CodeServiceRoute, route, rr));   // R-08-02-5
                continue;
            }

            var q = line.Quantity ?? 0;
            if (q <= 0 || FolioRules.Scale(q) > 3 || q > maxQuantity)
            {
                result.Add(Block("QTY_INVALID", $"Số lượng phải lớn hơn 0, tối đa {FolioRules.Num(maxQuantity)} và 3 chữ số thập phân", rr));
                continue;
            }

            var page = line.Page ?? model.Page ?? 1;
            if (page < 1 || page > maxPage || page == FolioRules.CancelledPage)
            {
                result.Add(Block(FolioRules.CodePageInvalid, FolioRules.MsgPageInvalid, rr));
                continue;
            }

            decimal total;
            List<FolioProductLine>? productLines = null;
            if (service.BillType == EBillType.BillItems)
            {
                if (!links.Any(x => x.ServiceId == service.Id))
                {
                    result.Add(Block("NO_PRODUCT_LINKED", FolioRules.MsgNoProductLinked, rr));   // R-08-02-31: dịch vụ BillType 1 chưa liên kết sản phẩm ⇒ Chặn
                    continue;
                }

                if (line.ProductId is not { } productId || !links.Contains((service.Id, productId)) || !products.TryGetValue(productId, out var product) || !product.Status)
                {
                    result.Add(Block("PRODUCT_INVALID", "Sản phẩm không thuộc dịch vụ hoặc đã ngừng sử dụng", rr));
                    continue;
                }

                var itemSum = FolioMath.Round(product.Price * q);
                total = FolioMath.Compute(itemSum, 1, 0, 0, service.TaxRate, service.ServiceCharge, service.IsNET).Total;
                productLines = [new FolioProductLine { ProductId = productId, Quantity = q }];
            }
            else
                total = FolioMath.Compute(service.Price, q, 0, 0, service.TaxRate, service.ServiceCharge, service.IsNET).Total;

            var folio = autoMain.GetValueOrDefault(rr.ReservationId) ? (int?)null : rr.Id;   // DC-17
            result.Add(new ServiceByRoomCheck(i, rr, new PostFolioServiceCommand
            {
                ReservationId = rr.ReservationId, ServiceId = service.Id, UseReservationRoomId = rr.Id, FolioReservationRoomId = folio, Page = page,
                Quantity = productLines is null ? q : null, Products = productLines, ExpectedDate = date,
            }, total, null, null));
        }

        return result;
    }

    private static FolioBatchResultDTO PreviewResult(List<ServiceByRoomCheck> checks)
    {
        var rows = checks.Select(x => new FolioBatchRowDTO
        {
            InputIndex = x.Index, ReservationRoomId = x.Room?.Id ?? 0, ReservationId = x.Room?.ReservationId, FolioReservationRoomId = x.Command?.FolioReservationRoomId, Page = x.Command?.Page,
            Result = (byte)(x.Code is null ? EBatchItemResult.Processed : EBatchItemResult.Error), ResultCode = x.Code ?? FolioRules.RowValid, Message = x.Message, Total = x.Total,
        }).ToList();
        return new FolioBatchResultDTO
        {
            ResultCode = CommandRequestGuard.CodeOk, Rows = rows, CountProcessed = rows.Count(x => x.ResultCode == FolioRules.RowValid), CountError = rows.Count(x => x.ResultCode != FolioRules.RowValid),
            Total = rows.Where(x => x.ResultCode == FolioRules.RowValid).Sum(x => x.Total ?? 0),
        };
    }
}
