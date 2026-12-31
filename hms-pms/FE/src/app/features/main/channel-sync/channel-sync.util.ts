// channel-sync.util.ts — HÀM THUẦN của màn «Đồng bộ phòng trống» (F-16-05, F-16-08). Không Angular lúc chạy (test `scripts/tests/channel-sync-util.test.mjs`).
import type { ChannelSyncCell, ChannelSyncRoom } from './parts/channel-sync-board.component';
import type { ChannelSyncHold } from './parts/channel-sync-holds.component';
import { isDrift, toneOf } from './parts/channel-sync-tone';
import type { ChannelSyncHeldDTO, ChannelSyncHoldDTO, ChannelSyncPushCell, ChannelSyncPushCellDTO, ChannelSyncPushState, ChannelSyncRoomDTO, ChannelSyncStatusDTO } from './channel-sync.model';

export const DAY_CHOICES = [7, 14, 31];
export const DEFAULT_DAYS = 31;
export const SHIFT_DAYS = 7;

/** Khoá một ô lịch, cũng là tên ô nhập. */
export const cellKey = (roomTypeId: number, date: string): string => `${roomTypeId}:${date.slice(0, 10)}`;

/** dd/MM của một ngày ISO. */
export const dayMonth = (date: string): string => `${date.slice(8, 10)}/${date.slice(5, 7)}`;

/** Số Hotel Link của một ô; `value` null = CHƯA BIẾT (khác 0), `error` = câu vì sao chưa biết. */
export interface HeldCell { value: number | null; error: string | null; }

/** Kết quả đọc ⇒ bảng tra theo ô. Ô trong khoảng mà máy chủ không trả (đoạn hỏng) là «chưa biết» kèm câu của lượt đọc. */
export function heldOf(cells: readonly ChannelSyncHeldDTO[], rooms: readonly ChannelSyncRoomDTO[], message: string): Map<string, HeldCell> {
  const held = new Map<string, HeldCell>();
  for (const room of rooms) for (const cell of room.cells) held.set(cellKey(room.roomTypeId, cell.date), { value: null, error: message || null });
  for (const cell of cells) held.set(cellKey(cell.roomTypeId, cell.date), { value: cell.channel ?? null, error: cell.error ?? null });
  return held;
}

/** Kết cục của một ô sau lượt đẩy. `quantity` = số đã gửi đi: ô đổi sang số khác thì kết cục này hết giá trị. */
export type CellState = ChannelSyncPushState;
export interface CellOutcome { state: CellState; message: string; quantity: number; }

/** Số của một ô: số tay còn giữ, không có thì LUÔN là số mặc định mới nhất của PMS. */
export const cellValue = (typed: ReadonlyMap<string, number | null>, key: string, base: number): number | null => (typed.has(key) ? typed.get(key)! : base);

export interface PaintInput {
  rooms: readonly ChannelSyncRoomDTO[];
  /** Số đang nằm trong ô nhập. */
  valueOf: (key: string) => number | null;
  invalidOf: (key: string) => boolean;
  optionsOf: (key: string) => ChannelSyncCell['options'];
  held: ReadonlyMap<string, HeldCell>;
  outcomes: ReadonlyMap<string, CellOutcome>;
  /** Đêm cuối được đẩy (ISO); trống = không giới hạn. */
  pushUntil?: string | null;
  /** Câu riêng của ô: kết quả lượt đẩy. */
  noteOf: (key: string) => string;
}

/** Đêm nằm sau ngày cuối được đẩy: ô khoá, không tính lệch, không gửi. */
export const isLocked = (date: string, pushUntil: string | null | undefined): boolean => !!pushUntil && date.slice(0, 10) > pushUntil.slice(0, 10);

/** Dựng hàng của lịch từ số PMS, số trong ô và số Hotel Link. */
export function paintRooms(input: PaintInput): ChannelSyncRoom[] {
  return input.rooms.map((room) => {
    const cells = room.cells.map((source): ChannelSyncCell => {
      const key = cellKey(room.roomTypeId, source.date);
      const push = input.valueOf(key) as number;
      const invalid = input.invalidOf(key);
      const held = input.held.get(key);
      const channel = held?.value ?? null;
      const locked = isLocked(source.date, input.pushUntil);
      return {
        locked, date: source.date.slice(0, 10), free: source.free, total: room.total, base: source.base, push,
        options: input.optionsOf(key), channel, invalid, failed: input.outcomes.get(key)?.state === 'rejected',
        tone: invalid || locked ? null : toneOf(channel ?? source.base, push),
        note: input.noteOf(key) || held?.error || '',
      };
    });
    const drift = cells.filter(isDrift);
    return {
      roomTypeId: room.roomTypeId, roomTypeName: room.roomTypeName, channelName: room.channelName, total: room.total, reserve: room.reserve,
      drift: drift.length, over: drift.filter((c) => c.tone === 'over').length, cells,
    };
  });
}

/** Ghi lại ô vừa đổi: bằng số mặc định thì không còn là «sửa tay». */
export function keepTyped(typed: Map<string, number | null>, key: string, value: number | null, base: number): void {
  if (value === base) typed.delete(key);
  else typed.set(key, value);
}

export interface PushTarget { key: string; roomTypeId: number; date: string; quantity: number; base: number; }

/** Ô sẽ gửi: đúng những ô khác số Hotel Link đang giữ. Ô chưa biết số kênh không gửi. */
export function pushTargets(rooms: readonly ChannelSyncRoom[]): PushTarget[] {
  return rooms.flatMap((room) => room.cells.filter(isDrift).map((cell) => ({
    key: cellKey(room.roomTypeId, cell.date), roomTypeId: room.roomTypeId, date: cell.date, quantity: cell.push, base: cell.base,
  })));
}

export const pushCellsOf = (targets: readonly PushTarget[]): ChannelSyncPushCell[] => targets.map((t) => ({ roomTypeId: t.roomTypeId, date: t.date, quantity: t.quantity }));

/** Khoá câu về việc nhận đơn: lượt gần nhất lỗi thì nói lỗi trước, kèm lần nhận được gần nhất nếu có (R-16-05-11). */
export function pullLineKey(status: Pick<ChannelSyncStatusDTO, 'pullAt' | 'pullOk'> | null | undefined): string {
  if (status?.pullOk === false) return status.pullAt ? 'channel-sync.kpiPullFailed' : 'channel-sync.kpiPullFailedNever';
  return status?.pullAt ? 'channel-sync.kpiPull' : 'channel-sync.kpiPullNever';
}

export interface ConfirmLine { key: string; params: Record<string, unknown>; }

/** Các câu của hộp xác nhận: số ô và khoảng ngày · số ô sửa tay và chu kỳ đẩy tự động · chưa nhận được đơn mới (R-16-05-5, R-16-05-8). */
export function confirmLines(targets: readonly PushTarget[], options: { test: boolean; autoMinutes: number | null; pullStale: boolean; pullAt: string }): ConfirmLine[] {
  const dates = targets.map((t) => t.date).sort();
  const lines: ConfirmLine[] = [{
    key: options.test ? 'confirmTest' : 'confirmPush',
    params: { n: targets.length, rooms: new Set(targets.map((t) => t.roomTypeId)).size, from: dayMonth(dates[0] ?? ''), to: dayMonth(dates[dates.length - 1] ?? '') },
  }];
  const manual = targets.filter((t) => t.quantity !== t.base).length;
  if (manual && !options.test) {
    lines.push(options.autoMinutes ? { key: 'confirmManual', params: { n: manual, minutes: options.autoMinutes } } : { key: 'confirmManualNoAuto', params: { n: manual } });
  }
  // Đẩy cao hơn số PMS còn bán được (gõ tay 4, PMS tụt còn 2): nói riêng, đây là đường dẫn tới bán trùng.
  const above = targets.filter((t) => t.quantity > t.base).length;
  if (above) lines.push({ key: 'confirmOver', params: { n: above } });
  if (options.pullStale) lines.push(options.pullAt ? { key: 'confirmPullStale', params: { time: options.pullAt } } : { key: 'confirmPullNever', params: {} });
  return lines;
}

export interface PushSummary {
  pushed: number;
  matched: number;
  rejected: number;
  notSent: number;
  tested: number;
  /** Một phần hỏng (bị từ chối hoặc chưa gửi) ⇒ KHÔNG báo thành công chung. */
  partial: boolean;
}

/**
 * Ghi kết quả TỪNG ô. Ô đã đẩy / đã khớp bỏ số tay (về số mặc định của PMS); ô bị từ chối, chưa gửi, chạy thử giữ số đang gõ.
 * Số kênh lấy theo máy chủ (ô không gửi được thì là số vừa đọc ở Hotel Link).
 */
export function applyPush(
  cells: readonly ChannelSyncPushCellDTO[],
  targets: readonly PushTarget[],
  book: { held: Map<string, HeldCell>; typed: Map<string, number | null>; outcomes: Map<string, CellOutcome> },
): PushSummary {
  const quantities = new Map(targets.map((t) => [t.key, t.quantity]));
  const summary: PushSummary = { pushed: 0, matched: 0, rejected: 0, notSent: 0, tested: 0, partial: false };
  for (const cell of cells) {
    const key = cellKey(cell.roomTypeId, cell.date);
    const state = cell.state;
    const quantity = quantities.get(key) ?? 0;
    summary[state]++;
    book.outcomes.set(key, { state, message: cell.message ?? '', quantity });
    if (cell.channel !== null && cell.channel !== undefined) book.held.set(key, { value: cell.channel, error: null });
    if ((state === 'pushed' || state === 'matched') && book.typed.get(key) === quantity) book.typed.delete(key);
  }
  summary.partial = summary.rejected + summary.notSent > 0;
  return summary;
}

export interface FailureLine { roomTypeId: number; roomTypeName: string; state: CellState; message: string; dates: string[]; }

/** Ô bị từ chối / chưa gửi gom theo loại phòng và câu; chỉ `maxLines` dòng đầu, mỗi dòng `maxDates` ngày, còn lại đếm vào `more`. */
export function failureLines(rooms: readonly ChannelSyncRoom[], outcomes: ReadonlyMap<string, CellOutcome>, maxLines = 3, maxDates = 8): { lines: FailureLine[]; more: number } {
  const groups = new Map<string, FailureLine>();
  for (const room of rooms) {
    for (const cell of room.cells) {
      const outcome = outcomes.get(cellKey(room.roomTypeId, cell.date));
      if (!outcome || (outcome.state !== 'rejected' && outcome.state !== 'notSent')) continue;
      const id = `${room.roomTypeId}|${outcome.state}|${outcome.message}`;
      const line = groups.get(id) ?? { roomTypeId: room.roomTypeId, roomTypeName: room.roomTypeName, state: outcome.state, message: outcome.message, dates: [] };
      line.dates.push(cell.date);
      groups.set(id, line);
    }
  }
  const all = [...groups.values()];
  const lines = all.slice(0, maxLines).map((line) => ({ ...line, dates: line.dates.slice(0, maxDates) }));
  const count = (list: readonly FailureLine[]): number => list.reduce((sum, line) => sum + line.dates.length, 0);
  return { lines, more: count(all) - count(lines) };
}

/** Những ô trong `keys` có số PMS đổi (hoặc không còn) giữa hai bản bảng, theo thứ tự của `keys`. */
export function changedKeys(before: readonly ChannelSyncRoomDTO[], after: readonly ChannelSyncRoomDTO[], keys: readonly string[]): string[] {
  const basesOf = (rooms: readonly ChannelSyncRoomDTO[]) => new Map(rooms.flatMap((r) => r.cells.map((c) => [cellKey(r.roomTypeId, c.date), c.base] as const)));
  const old = basesOf(before);
  const fresh = basesOf(after);
  return [...new Set(keys)].filter((key) => old.get(key) !== fresh.get(key));
}

/** Loại phòng không còn trong bảng mới (bị bỏ ghép): bỏ số tay và kết cục của nó, kẻo còn mãi mà không thấy. */
export function dropGoneRooms(book: ReadonlyArray<Map<string, unknown>>, rooms: readonly ChannelSyncRoomDTO[]): void {
  const kept = new Set(rooms.map((r) => String(r.roomTypeId)));
  for (const map of book) for (const key of [...map.keys()]) if (!kept.has(key.split(':')[0])) map.delete(key);
}

/** Dòng tổng của lượt đẩy hỏng một phần theo các ô CÒN hỏng; hết ô hỏng ⇒ null (ẩn dải). Không đổi thì trả đúng đối tượng cũ. */
export function remainingSummary(summary: PushSummary | null, outcomes: ReadonlyMap<string, CellOutcome>): PushSummary | null {
  if (!summary?.partial) return summary;
  const count = (state: CellState): number => [...outcomes.values()].filter((o) => o.state === state).length;
  const rejected = count('rejected');
  const notSent = count('notSent');
  if (!rejected && !notSent) return null;
  return rejected === summary.rejected && notSent === summary.notSent ? summary : { ...summary, rejected, notSent };
}

/** Các mục của dòng tổng, bỏ mục bằng 0. */
export function summaryParts(summary: PushSummary): { key: string; n: number }[] {
  return [
    { key: 'sumTested', n: summary.tested }, { key: 'sumPushed', n: summary.pushed }, { key: 'sumMatched', n: summary.matched },
    { key: 'sumRejected', n: summary.rejected }, { key: 'sumNotSent', n: summary.notSent },
  ].filter((part) => part.n > 0);
}

/** Dòng giữ chỗ của máy chủ ⇒ dòng của khung «vì sao còn N phòng». */
export function holdRows(rows: readonly ChannelSyncHoldDTO[]): ChannelSyncHold[] {
  return rows.map((row) => ({
    id: row.id, room: row.room, code: row.code, guest: row.guest ?? '',
    stay: `${dayMonth(row.from)} – ${row.to ? dayMonth(row.to) : ''}`, status: row.status, channelOrder: row.channelOrder,
  }));
}

/** Số phút đã qua từ mốc `at` (giờ máy chủ, không múi giờ). */
export const minutesSince = (at: string, now: number): number => Math.max(0, Math.floor((now - Date.parse(at)) / 60_000));

/** Tham số tìm của lưới ⇒ thân `SearchLogs`: bỏ ô lọc trống (chuỗi rỗng làm hỏng ô số / enum ở máy chủ); người chạy 0 = Tự động phải giữ. */
export function logQueryOf(params: Record<string, unknown>): Record<string, unknown> {
  const body: Record<string, unknown> = {};
  for (const key of ['pageIndex', 'pageSize', 'atFrom', 'atTo', 'op', 'user', 'result', 'range', 'message']) {
    const value = params[key];
    if (value !== null && value !== undefined && value !== '') body[key] = value;
  }
  return body;
}

/** JSON thì dàn dòng cho dễ đọc, dạng khác giữ nguyên văn. */
export function prettyPayload(text: string | null | undefined): string {
  if (!text) return '';
  try {
    return JSON.stringify(JSON.parse(text), null, 2);
  } catch {
    return text;
  }
}
