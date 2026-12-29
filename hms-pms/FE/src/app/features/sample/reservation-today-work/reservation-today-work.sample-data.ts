// reservation-today-work.sample-data.ts — đơn GIẢ + các ca của bản mẫu «Hôm nay: n việc» (`/sample/reservation-today-work?state=<ca>`). `workOf` giả lập phần máy chủ sẽ tính, theo đúng điều kiện Đóng ngày
// đang có (NA-02 đến hạn trả, NA-03 khách chưa đến, NA-06 chưa ghi tiền đêm, NA-07 / NA-19 đã trả hoặc huỷ mà sổ chưa về 0, NA-04 quá hạn giữ phòng, NA-05 / NA-31 khách chưa khai báo lưu trú); `perform` giả lập kết quả khi làm xong một việc để bấm thử được.
import { TodayWork, TodayWorkItem, TodayWorkKind } from '../../main/reservation/detail/parts/today-work.util';
import { RESERVATION_STATUS } from '../../main/reservation/reservation.model';

export const SAMPLE_BAR = { title: 'Bản mẫu', state: 'Ca', reset: 'Đặt lại ca', done: 'Bản mẫu: coi như đã làm xong', open: 'Mở hộp chi tiết đơn' };

export const SAMPLE_CASES = [
  { id: 'busy', name: 'Nhiều việc' },
  { id: 'one', name: 'Một việc' },
  { id: 'soft', name: 'Chỉ còn việc nên làm' },
  { id: 'late', name: 'Có việc quá hạn' },
  { id: 'owe', name: 'Đã trả hết phòng, còn nợ' },
  { id: 'credit', name: 'Đã trả hết phòng, còn dư tiền khách' },
  { id: 'group', name: 'Đoàn 32 phòng' },
  { id: 'viewer', name: 'Lễ tân không có quyền ghi tiền' },
  { id: 'done', name: 'Đã xong hết' },
  { id: 'future', name: 'Đơn chưa tới ngày nhận (không có nhãn)' },
  { id: 'loading', name: 'Đang tải' },
  { id: 'fail', name: 'Lỗi tải' },
] as const;
export type SampleCase = (typeof SAMPLE_CASES)[number]['id'];
export function caseOf(value: string | null): SampleCase { return SAMPLE_CASES.find((c) => c.id === value)?.id ?? 'busy'; }

export const SYSTEM_DATE = '2026-12-28';
const YESTERDAY = '2026-12-27';

export interface SampleRoom {
  id: number; code: string | null; type: string; status: number; from: string; to: string; guests: number; adults: number;
  price: number; posted: boolean; service: number; paid: number;
  /** Khai báo lưu trú: đã xong · có hồ sơ chưa khai báo · khách chưa có hồ sơ. */
  declaration: 'done' | 'record' | 'none';
}
export interface SampleOrder { ref: string; orderer: string; phone: string; partner: string; group: boolean; holdUntil: string | null; rooms: SampleRoom[] }

const { Booked, Checkin, Checkout, NoShow } = RESERVATION_STATUS;
const room = (id: number, code: string | null, type: string, status: number, from: string, to: string, more: Partial<SampleRoom> = {}): SampleRoom =>
  ({ id, code, type, status, from, to, guests: 2, adults: 2, price: 850_000, posted: false, service: 0, paid: 0, declaration: 'done', ...more });

function roomsOf(state: SampleCase): SampleRoom[] {
  const staying = room(1, '201', 'Deluxe', Checkin, '2026-12-26', '2026-12-30', { service: 1_700_000, paid: 1_700_000 });
  const staying2 = room(2, '203', 'Deluxe', Checkin, '2026-12-26', '2026-12-30', { service: 1_700_000, paid: 1_000_000 });
  const leaving = room(3, '305', 'Superior', Checkin, '2026-12-25', SYSTEM_DATE, { price: 650_000, service: 2_150_000, paid: 950_000 });
  const posted: Partial<SampleRoom> = { posted: true, service: 2_550_000, paid: 2_550_000 };
  switch (state) {
    case 'one': return [staying, { ...staying2, ...posted }];
    case 'soft': return [{ ...staying, ...posted, declaration: 'none' }, { ...staying2, ...posted, guests: 0 }];
    case 'late': return [
      { ...leaving, to: YESTERDAY, declaration: 'record' }, room(4, '402', 'Superior', Booked, YESTERDAY, '2026-12-29'), room(5, null, 'Deluxe', Booked, '2026-12-29', '2026-12-31', { guests: 0 }), staying,
    ];
    case 'group': return Array.from({ length: 32 }, (_, i) => {
      const code = `${3 + Math.floor(i / 8)}${String((i % 8) + 1).padStart(2, '0')}`;
      if (i < 20) return room(i + 1, code, 'Deluxe', Checkin, '2026-12-27', '2026-12-30', { service: 850_000, paid: 850_000 });
      if (i < 26) return room(i + 1, code, 'Superior', Booked, SYSTEM_DATE, '2026-12-30', { guests: i % 2 ? 2 : 0 });
      return room(i + 1, null, i < 29 ? 'Superior' : 'Family 2 phòng ngủ', Booked, SYSTEM_DATE, '2026-12-30', { guests: 0 });
    });
    case 'owe': return [{ ...leaving, status: Checkout }, room(4, '402', 'Superior', NoShow, SYSTEM_DATE, '2026-12-30', { guests: 0, service: 325_000 })];
    case 'credit': return [{ ...leaving, status: Checkout, paid: leaving.service + 350_000 }];
    case 'done': return [{ ...staying, ...posted }, { ...staying2, ...posted }, { ...leaving, status: Checkout, paid: leaving.service }];
    case 'future': return [room(1, null, 'Deluxe', Booked, '2026-12-31', '2027-01-02', { guests: 0 }), room(2, null, 'Deluxe', Booked, '2026-12-31', '2027-01-02', { guests: 0 })];
    default: return [
      { ...staying, declaration: 'record' }, { ...staying2, declaration: 'none' }, leaving,
      room(4, '204', 'Superior', Checkin, YESTERDAY, '2026-12-29', { ...posted, price: 650_000, service: 1_300_000, paid: 1_300_000, guests: 0 }),
      room(5, '402', 'Superior', Booked, SYSTEM_DATE, '2026-12-30', { price: 650_000 }),
      room(6, null, 'Deluxe', Booked, SYSTEM_DATE, '2026-12-30', { guests: 0 }),
    ];
  }
}

export function orderOf(state: SampleCase): SampleOrder {
  const group = state === 'group';
  return {
    ref: 'BK-2026-00128', orderer: group ? 'Công ty Du lịch Ví Dụ' : 'Nguyễn Văn Mẫu', phone: '0900 000 001', partner: group ? 'Đại lý Ví Dụ' : 'Khách lẻ', group,
    holdUntil: state === 'late' ? '2026-12-27T18:00' : null, rooms: roomsOf(state),
  };
}

/** Bước kế tiếp của một phòng hôm nay; null = không có việc. */
function stepOf(r: SampleRoom): TodayWorkKind | null {
  if (r.status === Checkin) {
    if (r.to < SYSTEM_DATE) return 'overdue';
    if (r.to === SYSTEM_DATE) return 'checkOut';
    return r.posted ? null : 'roomCharge';
  }
  if (r.status !== Booked || r.from > SYSTEM_DATE) return null;
  if (r.from < SYSTEM_DATE) return 'notArrived';
  return !r.code ? 'assign' : r.guests === 0 ? 'guestArriving' : 'checkIn';
}

const ORDER: readonly TodayWorkKind[] = ['overdue', 'checkOut', 'notArrived', 'roomCharge', 'assign', 'guestArriving', 'checkIn', 'guestStaying', 'hold', 'unsettled', 'declaration'];

/** Phòng đã trả / không đến mà tiền chưa về 0: còn phòng NỢ thì chỉ nêu phần nợ, hết nợ mới nêu phần dư (như máy chủ). */
function unsettledOf(order: SampleOrder): TodayWorkItem[] {
  const open = order.rooms.filter((r) => (r.status === Checkout || r.status === NoShow) && r.service !== r.paid);
  const owed = open.filter((r) => r.service > r.paid);
  const rooms = owed.length ? owed : open;
  if (!rooms.length) return [];
  return [{ kind: 'unsettled', required: true, amount: rooms.reduce((s, r) => s + r.service - r.paid, 0), rooms: rooms.map((r) => ({ reservationRoomId: r.id, roomCode: r.code, roomTypeName: r.type, undo: r.status === Checkout ? 'UndoCheckOut' : 'UndoCancel' })), allowed: true }];
}

/** Khai báo lưu trú: khách có hồ sơ chưa khai báo và khách chưa có hồ sơ gộp một việc; phòng chưa nhập khách đã có việc riêng. */
function declarationOf(order: SampleOrder, state: SampleCase): TodayWorkItem[] {
  const rooms = order.rooms.filter((r) => r.declaration !== 'done' && r.guests > 0 && (r.status === Checkin || r.status === Checkout));
  if (!rooms.length) return [];
  const late = state === 'late';
  return [{
    kind: 'declaration', required: false, amount: null, since: `${late ? YESTERDAY : SYSTEM_DATE}T23:00`, late, guestCount: rooms.reduce((s, r) => s + r.guests, 0), needsRefresh: rooms.some((r) => r.declaration === 'none'),
    rooms: rooms.map((r) => ({ reservationRoomId: r.id, roomCode: r.code, roomTypeName: r.type })), allowed: true,
  }];
}

export function workOf(order: SampleOrder, state: SampleCase): TodayWork | null {
  if (order.rooms.every((r) => r.status === Booked && r.from > SYSTEM_DATE)) return null;
  const items: TodayWorkItem[] = ORDER.flatMap((kind): TodayWorkItem[] => {
    if (kind === 'hold') return order.holdUntil ? [{ kind, required: false, rooms: [], amount: null, since: order.holdUntil, allowed: true }] : [];
    if (kind === 'unsettled') return unsettledOf(order);
    if (kind === 'declaration') return declarationOf(order, state);
    const rooms = order.rooms.filter((r) => (kind === 'guestStaying' ? r.status === Checkin && r.guests === 0 : stepOf(r) === kind));
    if (!rooms.length) return [];
    const amount = kind === 'roomCharge' ? rooms.reduce((s, r) => s + r.price, 0)
      : kind === 'checkOut' || kind === 'overdue' ? rooms.reduce((s, r) => s + Math.max(0, r.service - r.paid), 0) : null;
    return [{
      kind, required: kind !== 'guestStaying', amount, since: kind === 'overdue' ? rooms[0].to : kind === 'notArrived' ? rooms[0].from : null,
      rooms: rooms.map((r) => ({ reservationRoomId: r.id, roomCode: r.code, roomTypeName: r.type })), allowed: !(state === 'viewer' && kind === 'roomCharge'),
    }];
  });
  return { date: SYSTEM_DATE, items };
}

/** Kết quả giả của một việc: đổi trạng thái các phòng của việc đó (Check-in xong thì phát sinh việc ghi tiền đêm, như thật). */
export function perform(order: SampleOrder, item: TodayWorkItem): SampleOrder {
  if (item.kind === 'hold') return { ...order, holdUntil: null };
  const ids = new Set(item.rooms.map((r) => r.reservationRoomId));
  let free = 501;
  const done = (r: SampleRoom): SampleRoom => {
    switch (item.kind) {
      case 'roomCharge': return { ...r, posted: true, service: r.service + r.price };
      case 'overdue': case 'checkOut': return { ...r, status: Checkout, paid: r.service };
      case 'unsettled': return { ...r, status: r.status === Checkout ? Checkin : Booked };
      case 'notArrived': return { ...r, status: NoShow };
      case 'declaration': return { ...r, declaration: 'done' };
      case 'assign': return { ...r, code: String(free++) };
      case 'checkIn': return { ...r, status: Checkin };
      default: return { ...r, guests: r.adults };
    }
  };
  return { ...order, rooms: order.rooms.map((r) => (ids.has(r.id) ? done(r) : r)) };
}
