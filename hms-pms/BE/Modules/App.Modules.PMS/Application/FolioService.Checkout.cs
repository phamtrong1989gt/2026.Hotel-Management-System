using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;
using Microsoft.Extensions.Logging;
using PTCore.Application;
using PTCore.Common;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application;

public partial class FolioService
{
    /// <inheritdoc />
    /// <remarks>
    /// [Rule] F-08-09 R-08-09-67, 68 (M24): xem trước ĐIỀU KIỆN TRẢ PHÒNG của Folio phòng — phòng-đơn Checkin chạy kiểm GATE-03 (<see cref="IFolioCheckoutGate.CheckCheckoutAsync"/>), phòng-đơn Booked chạy GATE-04 (<c>CheckCancelAsync</c>); phòng-đơn nhóm Cuối và MAIN không áp dụng.
    /// Chỉ ĐỌC, chỉ để tham khảo — Check-out thật chạy cổng từ đầu ở module Đặt phòng. Đơn / Folio của khách sạn khác ⇒ «Dữ liệu không tồn tại». [Side-effect] Chỉ đọc, không khoá, không nhật ký.
    /// </remarks>
    public async Task<APIResponse<FolioCheckoutConditionDTO>> CheckoutCondition(FolioCheckoutConditionQuery query, CancellationToken ct = default)
    {
        try
        {
            var ctx = await LoadContextAsync(query.ReservationId, ct);
            if (ctx is null)
                return APIResponseWith<FolioCheckoutConditionDTO>.WithMessage(false, NotFoundMessage);
            var dto = new FolioCheckoutConditionDTO { SystemDate = (await _timeSystem.GetAsync(ct))?.Date };
            if (query.FolioKey == 0)
            {
                dto.NotApplicableReason = "Sổ quỹ chung không có điều kiện trả phòng";
                return APIResponseWith<FolioCheckoutConditionDTO>.StatusOk(dto);
            }

            var room = ctx.Rooms.FirstOrDefault(x => x.Id == query.FolioKey);
            if (room is null)
                return APIResponseWith<FolioCheckoutConditionDTO>.WithMessage(false, NotFoundMessage);
            dto.ReservationRoomId = room.Id;
            dto.RoomStatus = (byte)room.Status;
            if (!FolioRules.IsOpenGroup(room.Status))
            {
                dto.NotApplicableReason = "Phòng-đơn đã ở trạng thái cuối, Folio đã đóng sổ";
                return APIResponseWith<FolioCheckoutConditionDTO>.StatusOk(dto);
            }

            dto.Applicable = true;
            IReadOnlyList<FolioGateIssue> issues;
            if (room.Status == EReservationRoomStatus.Booked)
            {
                dto.Gate = "GATE-04";
                dto.RoomFeeEnough = true;
                issues = await _checkoutGate.CheckCancelAsync(new FolioCancelGateRequest(ctx.Reservation.Id, [room.Id]), ct);
            }
            else
            {
                dto.Gate = "GATE-03";
                var facts = await _balanceView.GetRoomFactsAsync(room.Id, null, false, ct);
                dto.RoomFeeEnough = facts?.RoomFeeEnough ?? true;
                dto.MissingNights = facts?.MissingNights.ToList() ?? [];
                issues = await _checkoutGate.CheckCheckoutAsync(new FolioCheckoutGateRequest(ctx.Reservation.Id, room.Id), ct);
            }

            dto.OrderBalance = (await _balanceView.GetOrderBalanceAsync(ctx.Reservation.Id, null, ct))?.Balance ?? 0;
            // Đọc HẾT các trang bill của đơn: lọc theo Folio SAU khi đọc nên một trang đầu có thể không chứa bill của phòng này; trần MaxCheckoutBillPages trang, còn dư ⇒ MoreBillCount (không cắt lặng lẽ).
            var allBills = new List<FolioBillBalance>();
            var billTotal = 0;
            for (var index = 1; index <= FolioRules.MaxCheckoutBillPages; index++)
            {
                var billPage = await _balanceView.GetBillsAsync(new FolioBillQuery([ctx.Reservation.Id], null, index, FolioRules.MaxPageSize), ct);
                allBills.AddRange(billPage.Items);
                billTotal = billPage.Total;
                if (!billPage.IsAccepted || billPage.Items.Count == 0 || allBills.Count >= billTotal)
                    break;
            }

            dto.MoreBillCount = Math.Max(billTotal - allBills.Count, 0);
            dto.Bills = allBills.Where(x => x.FolioReservationRoomId == room.Id).Select(x => new FolioBillDTO
            {
                FolioReservationRoomId = x.FolioReservationRoomId, FolioName = FolioRules.FolioName(x.FolioReservationRoomId), Page = x.Page, RevenueTotal = x.RevenueTotal,
                PaymentTotal = x.PaymentTotal, Balance = x.Balance, RefundableMax = x.RefundableMax, Count = x.Count, HasDeposit = x.HasDeposit,
            }).ToList();
            dto.Issues = issues.Select(x => new FolioGateIssueDTO
            {
                Code = x.Code, Message = x.Message, Level = x.Level.ToString(), FolioReservationRoomId = x.FolioReservationRoomId, Page = x.Page, Balance = x.Balance,
            }).ToList();
            dto.HasBlock = issues.Any(x => x.Level == FolioGateLevel.Block);
            return APIResponseWith<FolioCheckoutConditionDTO>.StatusOk(dto);
        }
        catch (Exception ex) { return _logger.LogErrorAndReturn<FolioCheckoutConditionDTO>(ex); }
    }
}
