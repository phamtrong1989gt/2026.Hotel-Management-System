// folio.payfor.util.ts — ô «Trả cho phòng» của hộp thu chi và Thanh toán thay khách (R-08-03-41, dev chốt 2026-12-11): chọn phòng được TÍNH khoản tiền, độc lập
// với Folio chịu ghi. Luật tiền theo phòng giữ nguyên (Reservation decisions #147 / #148: chỉ khoản ĐÍNH phòng được tính cho phòng). Hàm thuần.

import { FOLIO_PAYMENT_KIND, FolioCardDTO, FolioPaymentKind } from './folio.model';
import { PAY_FOR, folioMoney, isOpenRoom } from './folio.util';

/** Một lựa chọn của ô: `id` = mã phòng-đơn (chữ), `DUE_ROOMS` hoặc `NONE`. */
export interface PayForOption { id: string; name: string }

type Translate = (key: string, params?: object) => string;

/** Phòng hiện trong ô: còn mở (đã đặt / đang ở), hoặc còn lệch tiền (kể cả đã trả phòng). */
export function payForRooms(rooms: readonly FolioCardDTO[]): FolioCardDTO[] {
  return rooms.filter((r) => r.folioKey !== 0 && (isOpenRoom(r) || !!r.roomDue));
}

/** Tên phòng kèm «thiếu X» / «thừa Y» khi lệch. */
function roomName(room: FolioCardDTO, t: Translate): string {
  const name = room.roomCode ? t('folio.card.room', { room: room.roomCode }) : `${t('folio.card.noRoom')} · ${t('folio.main.folio', { code: room.code })}`;
  const due = room.roomDue ?? 0;
  if (!due) return name;
  return t(due > 0 ? 'folio.payForOpt.short' : 'folio.payForOpt.over', { room: name, amount: folioMoney(Math.abs(due)) });
}

/**
 * Lựa chọn: «Các phòng còn thiếu» (chỉ khi KHÔNG hoàn tiền, ghi ở sổ quỹ chung, đơn nhiều phòng và có phòng thiếu) → từng phòng → «Không gắn phòng».
 * Đơn không có phòng nào ⇒ rỗng (ẩn ô).
 */
export function payForOptions(rooms: readonly FolioCardDTO[], kind: FolioPaymentKind, folioKey: number | null, t: Translate): PayForOption[] {
  const list = payForRooms(rooms);
  if (!list.length) return [];
  const options: PayForOption[] = [];
  const short = list.reduce((sum, r) => sum + Math.max(0, r.roomDue ?? 0), 0);
  if (kind !== FOLIO_PAYMENT_KIND.Refund && !folioKey && list.length > 1 && short > 0) {
    options.push({ id: PAY_FOR.DueRooms, name: t('folio.payForOpt.dueRooms', { amount: folioMoney(short) }) });
  }
  options.push(...list.map((r) => ({ id: String(r.folioKey), name: roomName(r, t) })), { id: PAY_FOR.None, name: t('folio.payForOpt.none') });
  return options;
}

/** Tiền của phòng đang nằm ở nơi khác Folio của nó (cọc thu ở sổ quỹ chung, tính cho phòng): khoản đã tính cho phòng nhiều hơn khoản Folio phòng nhận. */
function paidElsewhere(room: FolioCardDTO): boolean { return (room.roomDue ?? 0) < room.balance; }

/**
 * Mặc định: đang ở Folio phòng ⇒ phòng đó. Sổ quỹ chung, khi thu: đơn một phòng đang mở ⇒ phòng đó; còn phòng thiếu ⇒ «Các phòng còn thiếu»; còn lại ⇒ «Không gắn phòng».
 * Sổ quỹ chung, khi hoàn: đúng một phòng thu thừa ⇒ phòng đó; còn lại ⇒ «Không gắn phòng» (dev 2026-12-29: gắn vào phòng đã cân thì phòng đó thành thiếu, Check-out bị chặn),
 * TRỪ đơn một phòng đang mở mà chính cọc của phòng đang nằm ở đây ⇒ phòng đó (trả lại cọc để khách trả bằng cách khác). Đổi luật này thì đổi cả `CanRefund` ở `ReservationDetailService.TodayWork.cs`.
 */
export function payForDefault(options: readonly PayForOption[], rooms: readonly FolioCardDTO[], kind: FolioPaymentKind, folioKey: number | null): string | null {
  if (!options.length) return null;
  const has = (id: string): boolean => options.some((o) => o.id === id);
  if (folioKey && has(String(folioKey))) return String(folioKey);
  const open = rooms.filter(isOpenRoom);
  if (kind === FOLIO_PAYMENT_KIND.Refund) {
    const over = payForRooms(rooms).filter((r) => (r.roomDue ?? 0) < 0);
    if (over.length === 1) return String(over[0].folioKey);
    return open.length === 1 && !over.length && paidElsewhere(open[0]) ? String(open[0].folioKey) : PAY_FOR.None;
  }
  if (open.length === 1) return String(open[0].folioKey);
  return has(PAY_FOR.DueRooms) ? PAY_FOR.DueRooms : PAY_FOR.None;
}
