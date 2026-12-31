// channel-sync.sample-data.ts — DỮ LIỆU GIẢ của bản mẫu «Đồng bộ phòng trống» (decisions A-202). Số phòng là minh hoạ, ngày hệ thống minh hoạ 16/12/2026.

import { HOLD_BLOCKED } from '../../main/channel-sync/parts/channel-sync-holds.component';
import type { ChannelSyncHold } from '../../main/channel-sync/parts/channel-sync-holds.component';
import { RESERVATION_STATUS } from '../../main/reservation/reservation.model';

export type SampleCase = 'default' | 'read' | 'synced' | 'auto-late' | 'auto-error' | 'push-error' | 'test' | 'auto-off' | 'off' | 'nomap' | 'loading' | 'error' | 'viewer';
export const SAMPLE_CASES: SampleCase[] = ['default', 'read', 'synced', 'auto-late', 'auto-error', 'push-error', 'test', 'auto-off', 'off', 'nomap', 'loading', 'error', 'viewer'];
export const caseOf = (value: string | null): SampleCase => SAMPLE_CASES.find((c) => c === value) ?? 'default';

export const SAMPLE_SYSTEM_DATE = '2026-12-16';
/** «Bây giờ» minh hoạ lúc mở màn. */
export const SAMPLE_NOW = '2026-12-16T10:45:00';
/** Chu kỳ hai job tự động (phút) — khớp màn Cấu hình. */
export const SAMPLE_JOB_MINUTES = 5;
/** Ca «Đẩy tự động tắt» minh hoạ luôn «Số ngày đẩy trước» ngắn: đêm sau mốc này bị khoá. */
export const SAMPLE_PUSH_UNTIL = '2026-12-25';
/** Lượt kéo đơn tự động gần nhất. */
export const SAMPLE_PULL = { at: '2026-12-16T10:43:00', orders: 2 };

/** Loại phòng ĐÃ ghép với Hotel Link (loại chưa ghép không vào lưới). */
export const SAMPLE_ROOMS = [
  { id: 1, name: 'Standard', channelName: 'Standard Double', total: 10, reserve: 1 },
  { id: 2, name: 'Superior', channelName: 'Superior Twin', total: 8, reserve: 0 },
  { id: 3, name: 'Deluxe hướng biển', channelName: 'Deluxe Sea View', total: 6, reserve: 0 },
  { id: 4, name: 'Family', channelName: 'Family Room', total: 4, reserve: 0 },
];
export const SAMPLE_UNMAPPED = ['Suite Tổng thống hướng biển có hồ bơi riêng tầng thượng'];

/** Số ngày lệch so với ngày hệ thống. */
export const offsetOf = (date: string): number => Math.round((Date.parse(`${date}T00:00:00Z`) - Date.parse(`${SAMPLE_SYSTEM_DATE}T00:00:00Z`)) / 86_400_000);

/** Phòng trống của PMS: lặp theo tuần, cuối tuần kín hơn. */
export function freeRooms(roomTypeId: number, date: string): number {
  const room = SAMPLE_ROOMS.find((r) => r.id === roomTypeId)!;
  const offset = offsetOf(date);
  const weekday = new Date(`${date}T00:00:00Z`).getUTCDay();
  const weekend = weekday === 5 || weekday === 6 ? 2 : 0;
  const christmas = date.endsWith('-12-24') || date.endsWith('-12-31') ? room.total : 0;
  return Math.max(0, room.total - ((offset * 3 + roomTypeId * 2) % 4) - weekend - christmas);
}

const GUESTS = ['Nguyễn Văn An', 'Trần Thị Bình', 'Lê Minh Châu', 'Phạm Quốc Dũng', 'Hoàng Thu Hà', 'Vũ Đức Khang', 'Đặng Mỹ Linh', 'Bùi Tuấn Nam', 'John Carter', 'Sakura Tanaka', 'Emma Wilson', 'Park Ji-ho'];

/** dd/MM của ngày lệch `offset` so với ngày hệ thống. */
const dayMonth = (offset: number): string => {
  const iso = new Date(Date.parse(`${SAMPLE_SYSTEM_DATE}T00:00:00Z`) + offset * 86_400_000).toISOString();
  return `${iso.slice(8, 10)}/${iso.slice(5, 7)}`;
};

/** Các phòng đang giữ chỗ đêm đó: đúng bằng quỹ phòng − phòng còn trống, để phép trừ trên khung khớp số trên lịch. */
export function holdsOf(roomTypeId: number, date: string): ChannelSyncHold[] {
  const room = SAMPLE_ROOMS.find((r) => r.id === roomTypeId)!;
  const offset = offsetOf(date);
  const count = room.total - freeRooms(roomTypeId, date);
  return Array.from({ length: count }, (_, i): ChannelSyncHold => {
    const blocked = i === count - 1 && (offset + roomTypeId) % 5 === 0;
    const arrive = offset - ((i + roomTypeId) % 3);
    const leave = offset + 1 + ((i + offset) % 3);
    const status = blocked ? HOLD_BLOCKED : arrive < 0 || (arrive === 0 && i % 2 === 0) ? RESERVATION_STATUS.Checkin : RESERVATION_STATUS.Booked;
    const unassigned = status === RESERVATION_STATUS.Booked && i % 3 === 0;
    // Một số đêm có đơn kênh chưa vào đặt phòng (đếm riêng ở khung giải thích).
    const channelOrder = unassigned && (offset + roomTypeId) % 3 === 0;
    return {
      id: i + 1,
      channelOrder,
      room: unassigned ? '' : String(roomTypeId * 100 + i + 1),
      code: blocked ? '' : `BK-2026-${String(roomTypeId * 1000 + (arrive + 5) * 10 + i).padStart(5, '0')}`,
      guest: blocked ? 'Sửa điều hoà' : GUESTS[(offset + roomTypeId * 3 + i) % GUESTS.length],
      stay: `${dayMonth(arrive)} – ${dayMonth(leave)}`,
      status,
    };
  });
}

/** Số sẽ đưa lên kênh = phòng trống − số giữ lại, không âm. */
export function pushValue(roomTypeId: number, date: string): number {
  const room = SAMPLE_ROOMS.find((r) => r.id === roomTypeId)!;
  return Math.max(0, freeRooms(roomTypeId, date) - room.reserve);
}

/** Những ô Hotel Link đang giữ số khác PMS: «loại phòng:số ngày lệch» ⇒ phần chênh. */
export const SAMPLE_DRIFT: Record<string, number> = { '3:8': 2, '2:3': 2, '2:4': 2, '1:1': -1, '1:15': 3, '4:9': 1, '4:10': 1 };

/** Loại lần gọi giữa PMS và Hotel Link. */
export const SYNC_OP = { Push: 1, Receive: 2, Ack: 3, Catalog: 4 } as const;

export interface SampleSyncLog {
  id: number;
  op: number;
  at: string;
  user: string;
  range: string;
  cells: number;
  result: number;
  message: string;
}

export const SYNC_RESULT = { Success: 1, Failed: 2, Test: 3 } as const;
export const SYNC_RESULT_PILL = {
  [SYNC_RESULT.Success]: { text: 'Thành công', textKey: 'channel-sync.results.1', icon: 'task_alt', color: 'success' as const },
  [SYNC_RESULT.Failed]: { text: 'Lỗi', textKey: 'channel-sync.results.2', icon: 'error', color: 'error' as const },
  [SYNC_RESULT.Test]: { text: 'Chạy thử', textKey: 'channel-sync.results.3', icon: 'science', color: 'info' as const },
};

/** Lượt tự động gần nhất theo ca: đúng nhịp, đã lâu chưa chạy, hoặc lỗi. */
function lastAuto(state: SampleCase): SampleSyncLog {
  const run = { id: 65, op: SYNC_OP.Push as number, at: '2026-12-16T10:42:00', user: '', range: '16/12 – 24/12', cells: 4, result: SYNC_RESULT.Success as number, message: '' };
  if (state === 'auto-late') return { ...run, at: '2026-12-16T10:17:00' };
  if (state === 'auto-error') return { ...run, cells: 0, result: SYNC_RESULT.Failed, message: 'Hotel Link đang bận (gọi quá nhanh)' };
  return run;
}

const FAIL_BUSY = 'Hotel Link đang bận (gọi quá nhanh), đã thử lại ở lượt sau';

/** Các lượt cũ hơn để thấy phân trang: khoảng 3 giờ một lượt, phần lớn do job, xen đẩy tay. */
function olderLog(): SampleSyncLog[] {
  const iso = (ms: number) => new Date(ms).toISOString().slice(0, 19);
  const short = (ms: number) => `${iso(ms).slice(8, 10)}/${iso(ms).slice(5, 7)}`;
  return Array.from({ length: 60 }, (_, i) => {
    const at = Date.parse('2026-12-15T15:00:00Z') - i * 3 * 3_600_000 - (i % 4) * 420_000;
    const first = at + (1 + (i % 6)) * 86_400_000;
    const failed = i % 11 === 6;
    const booking = i % 4 === 1 || i % 4 === 3;
    const op: number = i % 4 === 1 ? SYNC_OP.Receive : i % 4 === 3 ? SYNC_OP.Ack : SYNC_OP.Push;
    return {
      id: 60 - i, op, at: iso(at), user: !booking && i % 5 === 2 ? (i % 2 ? 'Trần Văn Hùng' : 'Nguyễn Thị Lan') : '',
      range: booking ? `BDC-48391${String(90000 - i * 13).padStart(5, '0')}` : `${short(first)} – ${short(first + (i % 9) * 86_400_000)}`,
      cells: booking ? 1 : 1 + ((i * 7) % 15), result: failed ? SYNC_RESULT.Failed : SYNC_RESULT.Success, message: failed ? FAIL_BUSY : '',
    };
  });
}

/** `user` rỗng = job tự động. */
export function sampleLog(state: SampleCase): SampleSyncLog[] {
  return [
    { id: 67, op: SYNC_OP.Ack, at: '2026-12-16T10:43:05', user: '', range: 'AGD-771209348', cells: 1, result: SYNC_RESULT.Success, message: '' },
    { id: 66, op: SYNC_OP.Receive, at: '2026-12-16T10:43:00', user: '', range: 'AGD-771209348', cells: 1, result: SYNC_RESULT.Success, message: '' },
    lastAuto(state),
    { id: 64, op: SYNC_OP.Push, at: '2026-12-16T09:05:00', user: 'Nguyễn Thị Lan', range: '16/12 – 29/12', cells: 12, result: SYNC_RESULT.Success, message: '' },
    { id: 63, op: SYNC_OP.Push, at: '2026-12-16T08:30:00', user: '', range: '16/12 – 31/12', cells: 6, result: SYNC_RESULT.Failed, message: FAIL_BUSY },
    { id: 62, op: SYNC_OP.Push, at: '2026-12-15T22:15:00', user: '', range: '20/12 – 21/12', cells: 2, result: SYNC_RESULT.Success, message: '' },
    { id: 61, op: SYNC_OP.Push, at: '2026-12-15T17:02:00', user: 'Trần Văn Hùng', range: '24/12 – 31/12', cells: 16, result: SYNC_RESULT.Success, message: '' },
    ...olderLog(),
    { id: 0, op: SYNC_OP.Catalog, at: '2026-12-01T09:00:00', user: 'Nguyễn Thị Lan', range: '', cells: 5, result: SYNC_RESULT.Success, message: '' },
  ];
}

/** Dữ liệu gửi / nhận MINH HOẠ của một lần gọi — định dạng thật theo tài liệu của Hotel Link. */
export function payloadOf(row: SampleSyncLog): { request: string; response: string } {
  const ok = row.result !== SYNC_RESULT.Failed;
  const response = ok ? '<Response Status="OK" />' : '<Response Status="ERROR" Code="429">Too many requests</Response>';
  if (row.op === SYNC_OP.Receive) {
    return { request: `<Booking PropertyId="24587" Code="${row.range}" Status="New">\n  <Room Code="HL-10232" CheckIn="2026-12-19" CheckOut="2026-12-21" Quantity="2" />\n  <Guest Name="(đã lược)" />\n</Booking>`, response: '<Response Status="OK" />' };
  }
  if (row.op === SYNC_OP.Ack) return { request: `<Confirm PropertyId="24587" BookingCode="${row.range}" />`, response };
  if (row.op === SYNC_OP.Catalog) return { request: '<GetRooms PropertyId="24587" />', response: '<Rooms>\n  <Room Code="HL-10231" Name="Standard Double" />\n  <Room Code="HL-10232" Name="Superior Twin" />\n</Rooms>' };
  return { request: `<Availability PropertyId="24587">\n  <Room Code="HL-10231" From="2026-12-17" To="2026-12-17" Count="8" />\n  <Room Code="HL-10233" From="2026-12-24" To="2026-12-24" Count="0" />\n</Availability>`, response };
}
