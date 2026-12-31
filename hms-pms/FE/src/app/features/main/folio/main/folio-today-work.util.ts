// folio-today-work.util.ts — HÀM THUẦN của nhãn «Hôm nay: n việc» ở Màn Folio (F-08-01 R-08-01-39): từ «việc hôm nay» của đơn (`Reservation/GetTodayWork`) chỉ giữ các việc VỀ TIỀN và đặt nút của Màn Folio cho từng việc.
// Điều kiện của việc nằm ở máy chủ, KHÔNG xét lại ở đây. Không Angular.
import type { ReservationTodayWorkDTO } from '../../reservation/reservation.detail.model';
import type { ReservationUndoKind } from '../../reservation/reservation.undo.model';
import { TodayWork, TodayWorkButton, TodayWorkItem, TodayWorkRoom, toTodayWork, undoableRooms } from '../../reservation/detail/parts/today-work.util';
import { FOLIO_CANCELLED_PAGE, type FolioPageTabDTO } from '../folio.model';

/** Quyền của các nút. */
export interface FolioTodayRights { postRoom: boolean; pay: boolean; payAll: boolean; undo: (kind: ReservationUndoKind) => boolean }

/** Việc trả phòng đang ở phía HOÀN tiền (hết nợ, còn dư tiền khách) hay phía thu. */
function refunds(item: TodayWorkItem): boolean { return (item.amount ?? 0) < 0; }

/** Các phòng phải xử lý tiền của một việc trả phòng: còn nợ, hoặc còn dư khi việc là hoàn tiền. */
function dueRooms(item: TodayWorkItem): TodayWorkRoom[] { return item.rooms.filter((r) => (refunds(item) ? (r.due ?? 0) < 0 : (r.due ?? 0) > 0)); }

/** Các Folio phải thu / phải hoàn của một việc trả phòng, theo thứ tự làm: sổ quỹ chung (khoá 0) rồi các phòng. */
export function dueFolios(item: TodayWorkItem): number[] {
  return [...(item.sharedFolio ? [0] : []), ...dueRooms(item).map((r) => r.reservationRoomId)];
}

/** Folio mở ra khi chỉ xem: nơi máy chủ chỉ ra (tiền tính cho phòng còn lệch), nơi đang giữ tiền của khách, không có thì nơi đứng đầu dòng việc. */
export function viewFolio(item: TodayWorkItem): number { return item.folio ?? item.held?.folio ?? (item.sharedFolio ? 0 : item.rooms[0]?.reservationRoomId ?? 0); }

const VIEW: TodayWorkButton = { op: 'view', label: 'folio.today.view', icon: 'visibility' };

/** Việc trả phòng ⇒ việc VỀ TIỀN: thu ở nơi còn nợ, hoặc hoàn ở nơi còn dư. Đã cân ⇒ null (trả phòng làm ở hộp đơn). */
function moneyItem(item: TodayWorkItem, rights: FolioTodayRights): TodayWorkItem | null {
  const targets = dueFolios(item).length;
  if (targets === 0) return null;
  const rooms = dueRooms(item);
  if (refunds(item)) {
    // Máy chủ báo chưa hoàn thẳng được: phòng quá hạn phải gia hạn trước (tiền dư có thể là của đêm ở thêm); còn lại là công nợ đối tác, hoặc tiền phải chuyển / chia lại cho phòng.
    if (!item.refundable) return { ...item, rooms, allowed: true, button: { ...VIEW, hint: item.kind === 'overdue' ? 'folio.today.extendFirst' : 'folio.today.reviewCredit' } };
    // Đơn còn phòng ở lại: tiền dư có thể là của phòng đó, chuyển sang được chứ không chỉ hoàn.
    const hint = targets > 1 ? 'folio.today.refundOneByOne' : item.closesOrder ? 'folio.today.refundFirst' : 'folio.today.refundOrMove';
    return { ...item, rooms, allowed: rights.pay, button: { op: 'refund', label: 'folio.btn.refund', icon: 'undo', hint } };
  }
  // Đơn đang giữ tiền của khách ở bill khác (cọc ở sổ quỹ chung, thu nhầm trang) ⇒ KHÔNG mời thu, bấm theo là thu hai lần: đưa tới nơi đang giữ để chuyển sang trước.
  if (item.held) return { ...item, rooms, allowed: true, button: { ...VIEW, hint: 'folio.today.useHeld' } };
  // Hộp «cả đơn» thu MỌI bill còn số dư ⇒ chỉ dùng khi trả các phòng này xong là hết đơn; còn phòng ở lại mà dùng thì thu cả phòng chưa đến hạn.
  if (targets > 1 && item.closesOrder && rights.payAll) return { ...item, rooms, allowed: true, button: { op: 'payAll', label: 'folio.today.payAll', icon: 'receipt_long' } };
  const button: TodayWorkButton = { op: 'pay', label: 'folio.btn.payment', icon: 'payments' };
  return { ...item, rooms, allowed: rights.pay, button: targets > 1 ? { ...button, hint: 'folio.today.oneByOne' } : button };
}

/** Sổ đã đóng, không thu được nữa: phòng đóng trong ngày ⇒ hoàn tác (nút sẵn có của khối); còn lại ⇒ xem Folio đó. */
function closedItem(item: TodayWorkItem, rights: FolioTodayRights): TodayWorkItem {
  const undoable = undoableRooms(item.rooms);
  if (undoable.length > 0) return { ...item, allowed: undoable.some((r) => rights.undo(r.undo!)) };
  return { ...item, allowed: true, button: item.rooms.length > 0 ? VIEW : { ...VIEW, hint: 'folio.today.reopenInOrder' } };
}

/** «Việc hôm nay» của đơn ⇒ các việc về tiền của Màn Folio; không còn việc nào ⇒ null (không vẽ nhãn). */
export function folioTodayWork(dto: ReservationTodayWorkDTO | null, rights: FolioTodayRights): TodayWork | null {
  const work = toTodayWork(dto, () => true);
  const items = (work?.items ?? []).flatMap((item): TodayWorkItem[] => {
    if (item.kind === 'roomCharge') return [{ ...item, allowed: rights.postRoom }];
    if (item.kind === 'unsettled') return [closedItem(item, rights)];
    if (item.kind === 'roomMoney') return [{ ...item, allowed: true, button: VIEW }];
    const money = item.kind === 'overdue' || item.kind === 'checkOut' ? moneyItem(item, rights) : null;
    return money ? [money] : [];
  });
  return work && items.length > 0 ? { date: work.date, items } : null;
}

/** Trang phải thu (`refund`: phải hoàn) của Folio: trang đang xem nếu đúng là nó, không thì trang đầu tiên còn nợ (còn dư); không còn trang nào (vừa có người làm xong) ⇒ null. */
export function duePage(pages: readonly FolioPageTabDTO[], current: number, refund: boolean): number | null {
  const due = pages.filter((p) => p.page !== FOLIO_CANCELLED_PAGE && (refund ? p.balance < 0 : p.balance > 0)).map((p) => p.page);
  return due.includes(current) ? current : due.length > 0 ? Math.min(...due) : null;
}
