// today-work.util.ts — HÀM THUẦN của khối «Hôm nay: n việc» trên hộp chi tiết đơn (F-06-01 M2) và Màn Folio (F-08-01 R-08-01-39, phần riêng ở `folio/main/folio-today-work.util.ts`): hình dữ liệu máy chủ sẽ trả, chữ và biểu tượng của từng việc. Không Angular, không đọc đồng hồ máy trạm.
// MỘT việc = một loại trên các phòng cùng cảnh; mỗi phòng khách đến chỉ góp BƯỚC KẾ TIẾP (xếp phòng → nhập khách → Check-in). `required` = còn thì Đóng ngày bị chặn (cùng điều kiện NA-02, NA-03, NA-06, NA-07, NA-19).
import type { ReservationTodayWorkDTO } from '../../reservation.detail.model';
import { moneyText } from '../../reservation.list.util';
import { dayShort } from '../../reservation.detail.util';
import { canUndo } from '../../reservation.undo.util';
import type { ReservationUndoKind } from '../../reservation.undo.model';

/** Vị trí = số của `EReservationTodayWork` ở máy chủ. */
export const TODAY_WORK_KINDS = ['overdue', 'checkOut', 'notArrived', 'roomCharge', 'assign', 'guestArriving', 'checkIn', 'guestStaying', 'hold', 'unsettled', 'declaration', 'roomMoney'] as const;
export type TodayWorkKind = (typeof TODAY_WORK_KINDS)[number];

/** `undo` (chỉ loại `unsettled`): lệnh hoàn tác còn làm được hôm nay; trống ⇒ phòng đóng từ hôm trước, chỉ còn xem ở Folio. `due` (chỉ việc trả phòng): số phải xử lý ở Folio của phòng, dương = khách còn nợ, âm = phải hoàn cho khách; ở `roomMoney`: số lệch của tiền tính cho phòng, dương = còn thiếu, âm = thu thừa. */
export interface TodayWorkRoom { reservationRoomId: number; roomCode: string | null; roomTypeName: string; undo?: ReservationUndoKind | null; due?: number }

/** Nút của việc ở màn KHÁC hộp đơn (Màn Folio): thao tác, khoá nhãn, biểu tượng và khoá câu nhắc riêng của màn đó (câu nhắc nhận `{{name}}` = tên đứng đầu dòng). */
export interface TodayWorkButton { op: string; label: string; icon: string; hint?: string }

/** Các phòng của việc còn hoàn tác được. */
export function undoableRooms(rooms: readonly TodayWorkRoom[]): TodayWorkRoom[] { return rooms.filter((r) => !!r.undo); }

export interface TodayWorkItem {
  kind: TodayWorkKind;
  /** Còn việc này thì chưa Đóng ngày được. */
  required: boolean;
  rooms: readonly TodayWorkRoom[];
  /**
   * Tiền đêm sẽ ghi (`roomCharge`); `checkOut`, `overdue`, `unsettled`: DƯƠNG = khách còn nợ, ÂM = hết nợ mà còn dư tiền của khách. null = không có số. */
  amount: number | null;
  /** Mốc của việc «yyyy-MM-ddTHH:mm»: ngày trả, ngày nhận, hạn giữ phòng; `declaration`: hạn khai báo sớm nhất (có thể CHƯA tới — xem `late`). */
  since?: string | null;
  /** Tiền của việc có cả sổ quỹ chung của đơn (`unsettled`, hoặc việc trả phòng khi trả xong là hết đơn). */
  sharedFolio?: boolean;
  /** Việc trả phòng: các phòng phải trả là những phòng còn mở cuối cùng của đơn ⇒ mọi bill của đơn phải về 0. */
  closesOrder?: boolean;
  /** Việc trả phòng còn dư tiền khách: hoàn thẳng đúng số đó là xong (không có ⇒ phải xem Folio trước). */
  refundable?: boolean;
  /** Việc trả phòng còn nợ mà đơn đang giữ tiền của khách ở bill khác (vd cọc ở sổ quỹ chung): số tiền và Folio đang giữ (0 = sổ quỹ chung). */
  held?: { amount: number; folio: number };
  /** `roomMoney`: Folio nên mở để xử lý (0 = sổ quỹ chung). */
  folio?: number;
  /** Màn khác hộp đơn đặt nút riêng; vắng ⇒ nút của hộp đơn. */
  button?: TodayWorkButton;
  /** `declaration`: đã quá hạn khai báo sớm nhất (máy chủ so theo giờ nghiệp vụ). */
  late?: boolean;
  /** `declaration`: số khách còn phải khai báo, kể cả khách chưa có hồ sơ. */
  guestCount?: number;
  /** `declaration`: có khách chưa có hồ sơ ⇒ ở màn Khai báo phải bấm «Làm mới dữ liệu» trước. */
  needsRefresh?: boolean;
  /** Người dùng có quyền làm việc này. */
  allowed: boolean;
}

/** Việc của một đơn trong ngày hệ thống `date` (yyyy-MM-dd); thứ tự do máy chủ xếp. */
export interface TodayWork { date: string; items: readonly TodayWorkItem[] }

/** Phản hồi máy chủ ⇒ dữ liệu của khối. Đơn không có gì để theo dõi (hoặc khách sạn chưa có ngày hệ thống) ⇒ `null`; loại việc màn chưa biết ⇒ bỏ qua. */
export function toTodayWork(dto: ReservationTodayWorkDTO | null, allowed: (kind: TodayWorkKind, rooms: readonly TodayWorkRoom[]) => boolean): TodayWork | null {
  if (!dto?.isRelevant || !dto.systemDate) return null;
  const items = (dto.items ?? []).flatMap((x): TodayWorkItem[] => {
    const kind = TODAY_WORK_KINDS[x.kind];
    if (!kind) return [];
    const rooms = (x.rooms ?? []).map((r) => ({ reservationRoomId: r.reservationRoomId, roomCode: r.roomCode ?? null, roomTypeName: r.roomTypeName ?? '—', ...(kind === 'unsettled' ? { undo: canUndo(r, dto.systemDate) } : {}), ...(typeof r.due === 'number' ? { due: r.due } : {}) }));
    return [{ kind, required: x.required, rooms, amount: x.amount ?? null, since: x.since ?? null, allowed: allowed(kind, rooms), ...(x.sharedFolio ? { sharedFolio: true } : {}), ...(x.closesOrder ? { closesOrder: true } : {}), ...(x.refundable ? { refundable: true } : {}),
      ...(x.held ? { held: { amount: x.held, folio: x.heldFolioReservationRoomId ?? 0 } } : {}),
      ...(kind === 'roomMoney' ? { folio: x.folioReservationRoomId ?? 0 } : {}),
      ...(kind === 'declaration' ? { late: !!x.late, guestCount: x.guestCount ?? 0, needsRefresh: !!x.needsRefresh } : {}) }];
  });
  return { date: dto.systemDate.slice(0, 10), items };
}

export type TodayWorkTranslate = (key: string, params?: Record<string, unknown>) => string;

export interface TodayWorkRow { item: TodayWorkItem; icon: string; title: string; detail: string; fullRooms: string; action: string; actionIcon: string; actionAria: string }
export interface TodayWorkGroup { key: 'must' | 'should'; rows: TodayWorkRow[] }

/** Biểu tượng của việc; nút lấy đúng nhãn + biểu tượng của thao tác phòng đang có ở bảng điều khiển bên phải. */
const UI: Record<TodayWorkKind, { icon: string; actionIcon: string; label: string }> = {
  overdue: { icon: 'alarm', actionIcon: 'logout', label: 'reservation.panel.checkOut' },
  checkOut: { icon: 'logout', actionIcon: 'logout', label: 'reservation.panel.checkOut' },
  notArrived: { icon: 'event_busy', actionIcon: 'person_off', label: 'reservation.panel.noShow' },
  roomCharge: { icon: 'hotel', actionIcon: 'add_card', label: 'reservation.today.postRoom' },
  assign: { icon: 'no_meeting_room', actionIcon: 'meeting_room', label: 'reservation.room.assign' },
  guestArriving: { icon: 'person_add', actionIcon: 'person_add', label: 'reservation.panel.guestNew' },
  checkIn: { icon: 'login', actionIcon: 'login', label: 'reservation.panel.checkIn' },
  guestStaying: { icon: 'person_add', actionIcon: 'person_add', label: 'reservation.panel.guestNew' },
  hold: { icon: 'schedule', actionIcon: 'edit_note', label: 'reservation.act.edit' },
  unsettled: { icon: 'account_balance_wallet', actionIcon: 'undo', label: 'reservation.act.undo' },
  declaration: { icon: 'badge', actionIcon: 'open_in_new', label: 'reservation.today.declare' },
  roomMoney: { icon: 'compare_arrows', actionIcon: 'open_in_new', label: 'reservation.panel.openFolioShort' },
};

/** `unsettled` mà không phòng nào hoàn tác được: máy chủ không nêu được phòng (sổ quỹ chung chưa về 0, nhiều phòng cùng đóng hôm nay) hoặc phòng đóng từ hôm trước ⇒ mở Folio. */
const FOLIO_UI = { icon: 'account_balance_wallet', actionIcon: 'open_in_new', label: 'reservation.panel.openFolioShort' };

/** Số phòng gọi tên trên một dòng; nhiều hơn thì ghi «và n phòng khác» (tên đủ ở chú giải). */
export const TODAY_WORK_ROOMS_SHOWN = 4;

/** Một tên trên dòng việc; tên theo loại phòng đại diện cho nhiều phòng nên giữ số phòng để đếm đúng. */
export interface TodayWorkName { text: string; rooms: number }

/** Phòng đã xếp gọi bằng số («P.201, P.203»); chưa xếp gọi theo loại («2 phòng Deluxe»). */
export function roomNames(rooms: readonly TodayWorkRoom[], t: TodayWorkTranslate): TodayWorkName[] {
  const named = rooms.filter((r) => r.roomCode).map((r) => ({ text: t('reservation.label.room', { code: r.roomCode }), rooms: 1 }));
  const types = new Map<string, number>();
  for (const r of rooms) if (!r.roomCode) types.set(r.roomTypeName, (types.get(r.roomTypeName) ?? 0) + 1);
  return [...named, ...[...types].map(([type, n]) => ({ text: t('reservation.today.typeCount', { n, type }), rooms: n }))];
}

/** Nối mọi tên phòng, không cắt (dùng cho chú giải và cho dòng ngắn). */
function joinNames(names: readonly TodayWorkName[]): string { return names.map((x) => x.text).join(', '); }

/** Tên phòng trên một dòng việc: quá `shown` tên thì cắt và đếm số PHÒNG còn lại. */
export function roomsLine(names: readonly TodayWorkName[], t: TodayWorkTranslate, shown: number = TODAY_WORK_ROOMS_SHOWN): string {
  // Chỉ dư một tên thì ghi thẳng tên đó, không ghi «và 1 phòng khác».
  if (names.length <= shown + 1) return joinNames(names);
  return t('reservation.today.moreRooms', { rooms: joinNames(names.slice(0, shown)), n: names.slice(shown).reduce((s, x) => s + x.rooms, 0) });
}

/** «27/12»; khác năm của ngày hệ thống ⇒ «27/12/2026» (việc quá hạn từ năm trước đọc như sắp tới). */
function dayOf(day: string, date: string): string { return day.slice(0, 4) === date.slice(0, 4) ? dayShort(day) : `${dayShort(day)}/${day.slice(0, 4)}`; }

/** «18:00 27/12» từ mốc máy chủ; thiếu ⇒ «—». */
function stampText(value: string | null | undefined, date: string): string { return value ? `${value.slice(11, 16)} ${dayOf(value.slice(0, 10), date)}`.trim() : '—'; }

/** Các việc nói về số dư của khách. */
const OWES: readonly TodayWorkKind[] = ['overdue', 'checkOut', 'unsettled'];

/** Hết nợ mà còn dư tiền của khách. */
function hasCredit(item: TodayWorkItem): boolean { return OWES.includes(item.kind) && (item.amount ?? 0) < 0; }

/** Khoá tiêu đề của việc: tiền dư của khách và ba cảnh của khai báo lưu trú có câu riêng. */
function titleKey(item: TodayWorkItem): string {
  if (hasCredit(item)) return `${item.kind}Credit`;
  if (item.kind === 'declaration' && item.since) return item.late ? 'declarationLate' : 'declarationDue';
  return item.kind;
}

/** Khai báo lưu trú: «2 khách»; có khách chưa có hồ sơ thì chỉ luôn nút phải bấm ở màn Khai báo, vì màn đó chưa hiện khách này. */
function declarationText(item: TodayWorkItem, t: TodayWorkTranslate): string {
  const guests = item.guestCount ?? 0;
  return [guests > 0 ? t('reservation.today.guestCount', { n: guests }) : '', item.needsRefresh ? t('reservation.today.needsRefresh') : ''].filter(Boolean).join(' · ');
}

/** `roomMoney`: mỗi phòng kèm số lệch của nó («P.201 thiếu 500.000»), không cộng chung vì phòng thiếu và phòng thừa ngược chiều. */
function offNames(rooms: readonly TodayWorkRoom[], t: TodayWorkTranslate): TodayWorkName[] {
  return rooms.map((r) => ({ rooms: 1, text: t((r.due ?? 0) > 0 ? 'reservation.today.roomShort' : 'reservation.today.roomOver', { room: joinNames(roomNames([r], t)), v: moneyText(Math.abs(r.due ?? 0)) }) }));
}

/** Cách gỡ của `roomMoney`. Trả xong là hết đơn thì mọi bill đã về 0: thu thêm hay hoàn nữa sẽ làm lệch bill, chỉ còn chia lại hoặc ghi lại khoản đã thu. */
function offHint(item: TodayWorkItem): string {
  const short = item.rooms.some((r) => (r.due ?? 0) > 0);
  if (short && item.rooms.some((r) => (r.due ?? 0) < 0)) return 'reservation.today.offMixed';
  return `reservation.today.${short ? 'offShort' : 'offOver'}${item.closesOrder ? 'Last' : ''}`;
}

/** Dựng chữ của một việc: tiêu đề (kèm ngày / giờ của mốc), phòng + tiền, nút và nhãn đọc màn hình. */
export function workRow(item: TodayWorkItem, date: string, t: TodayWorkTranslate): TodayWorkRow {
  // Việc trả phòng của hộp đơn làm trên PHÒNG: sổ quỹ chung chỉ ghi kèm ở phần tiền. Còn lại (nơi phải thu / phải xem) thì gọi tên sổ quỹ chung như một nơi.
  const sharedNamed = !!item.sharedFolio && (item.kind === 'unsettled' || !!item.button);
  const names = [...(sharedNamed ? [{ text: t('reservation.tx.mainFund'), rooms: 0 }] : []), ...(item.kind === 'roomMoney' ? offNames : roomNames)(item.rooms, t)];
  const rooms = roomsLine(names, t);
  const owes = OWES.includes(item.kind);
  const money = hasCredit(item) ? t('reservation.today.credit', { v: moneyText(-(item.amount ?? 0)) }) : item.amount === null || (owes && item.amount <= 0) ? '' : owes ? t('reservation.today.due', { v: moneyText(item.amount) }) : moneyText(item.amount);
  const title = t(`reservation.today.kind.${titleKey(item)}`, { day: dayOf(item.kind === 'roomCharge' ? date : (item.since ?? date).slice(0, 10), date), at: stampText(item.since, date) });
  const folioOnly = item.kind === 'unsettled' && undoableRooms(item.rooms).length === 0;
  const own = folioOnly ? FOLIO_UI : UI[item.kind];
  const { icon, actionIcon, label } = item.button ? { icon: own.icon, actionIcon: item.button.icon, label: item.button.label } : own;
  const hint = item.kind === 'roomMoney' ? t(offHint(item)) : item.button?.hint ? t(item.button.hint, { name: names[0]?.text ?? '' }) : item.kind !== 'unsettled' ? '' : t(folioOnly && item.rooms.length > 0 ? 'reservation.today.closedEarlier' : 'reservation.today.reopenHint');
  const action = t(label);
  return {
    item, title, action, icon, actionIcon,
    detail: [item.kind === 'hold' ? t('reservation.today.holdHint') : rooms, money, item.sharedFolio && !sharedNamed ? t('reservation.today.withShared') : '', item.held ? t('reservation.today.held', { v: moneyText(item.held.amount) }) : '', item.kind === 'declaration' ? declarationText(item, t) : '', hint].filter(Boolean).join(' · '),
    fullRooms: joinNames(names),
    actionAria: `${action}: ${item.kind === 'hold' ? title : rooms}`,
  };
}

/** Hai nhóm: phải xong trước khi Đóng ngày · nên làm. Nhóm rỗng thì bỏ; thứ tự trong nhóm giữ theo máy chủ. */
export function workGroups(work: TodayWork | null, t: TodayWorkTranslate): TodayWorkGroup[] {
  if (!work) return [];
  const rows = work.items.map((item) => workRow(item, work.date, t));
  return ([['must', true], ['should', false]] as const)
    .map(([key, required]) => ({ key, rows: rows.filter((r) => r.item.required === required) }))
    .filter((g) => g.rows.length > 0);
}
