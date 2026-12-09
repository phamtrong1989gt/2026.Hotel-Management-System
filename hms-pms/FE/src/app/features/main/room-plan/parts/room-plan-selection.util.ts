// room-plan-selection.util.ts — MÔ HÌNH CHỌN NGÀY TRỐNG của «Lịch phòng» (UI đã chốt 2026-12-06, ui-design.md 0b #9): lựa chọn = theo TỪNG PHÒNG một TẬP ngày (mỗi ô = MỘT đêm); thay mô hình «ô đầu → ô cuối» cũ (đã gỡ khỏi `room-plan.util.ts`).
// HÀM THUẦN (không Angular / DOM; chỉ import tương đối): bấm tích / bỏ tích, kéo đoạn, Shift+bấm đoạn, «liền nhau» (một lượt ở), tóm tắt, khung nhận / trả của từng phòng. Hộp M5 nhận khoảng ngày CHUNG của các phòng
// (`summarize(sel).common`; F-05-04: nhận = ngày đầu + giờ chuẩn nhận, trả = ngày SAU ngày cuối + giờ chuẩn trả). Test node: `scripts/tests/room-plan-selection.util.test.mjs`.
// Chỉ số ngày = vị trí trong dải ngày của Lịch (0 … n-1).

import { addDays, cellOf } from '../room-plan.util';
import type { RoomPlanRoomDTO } from '../room-plan.model';

/** Tập ngày đã tích của MỘT phòng (chỉ số ngày tăng dần, không trùng). */
export interface RoomPick { roomId: number; days: readonly number[]; }

/** Lựa chọn của Lịch: các phòng theo thứ tự tích đầu tiên (null ở màn = chưa chọn gì). */
export interface DaySelection { picks: readonly RoomPick[]; }

/** Lỗi của một thao tác chọn: quá số phòng tối đa của một đơn (ROOM_LIMIT) · ô không đặt được (CELL_NOT_BOOKABLE). */
export type PickError = 'roomLimit' | 'notBookable' | null;

/** Kết quả một thao tác chọn: lựa chọn mới (null = rỗng), lỗi, ngày bị chặn khi kéo / Shift dừng giữa chừng (thanh đơn / khoá / ô không đặt được). */
export interface PickResult { selection: DaySelection | null; error: PickError; stoppedAt: number | null; }

/** Dấu của một ô ở dòng phòng: '' không · 'on' đã tích · 'drag' đang kéo (sẽ thêm) · 'off' đang kéo (sẽ bỏ). */
export type CellMark = '' | 'on' | 'drag' | 'off';

/** Xem trước lúc kéo chuột: phòng + các ngày trong đoạn + chế độ (thêm / bỏ tích). */
export interface DragPreview { roomId: number; days: readonly number[]; mode: 'add' | 'remove'; }

/** Một đoạn ngày liền nhau [from, to] (cả hai đầu tính). */
export interface Run { from: number; to: number; }

/** Đoạn kéo / Shift: các ngày được chọn (gồm ô gốc) và ngày bị chặn đầu tiên trên đường (null = tới được ô đích). */
export interface Extent { days: number[]; stoppedAt: number | null; }

/** Tóm tắt lựa chọn: số phòng, tổng số đêm, đoạn chung (mọi phòng cùng MỘT đoạn liền, giống hệt nhau), các phòng có ngày rời nhau. */
export interface PickSummary { rooms: number; nights: number; common: Run | null; gaps: { roomId: number; runs: Run[] }[]; }

/** Khung nhận / trả của một phòng khi ngày tích liền nhau: ngày nhận 'yyyy-MM-dd', ngày trả = ngày SAU ngày cuối, số đêm. */
export interface PickStay { checkIn: string; checkOut: string; nights: number; }

/**
 * Hàm làm gì: sắp xếp tăng dần, bỏ trùng, bỏ chỉ số không hợp lệ.
 * @param days chỉ số ngày bất kỳ.
 * @returns mảng mới. Tác dụng phụ: không.
 */
function normalize(days: readonly number[]): number[] {
  return [...new Set(days.filter((d) => Number.isInteger(d) && d >= 0))].sort((a, b) => a - b);
}

/**
 * Hàm làm gì: đổi danh sách phòng thành lựa chọn (rỗng ⇒ null — màn dùng null cho «chưa chọn»).
 * @param picks các phòng.
 * @returns lựa chọn hoặc null. Tác dụng phụ: không.
 */
function selectionOf(picks: readonly RoomPick[]): DaySelection | null {
  const kept = picks.filter((p) => p.days.length > 0);
  return kept.length ? { picks: kept } : null;
}

/**
 * Hàm làm gì: các ngày đã tích của một phòng.
 * @param sel lựa chọn; @param roomId Id phòng.
 * @returns mảng chỉ số ngày (rỗng khi chưa tích). Tác dụng phụ: không.
 */
export function picksOf(sel: DaySelection | null, roomId: number): readonly number[] {
  return sel?.picks.find((p) => p.roomId === roomId)?.days ?? [];
}

/**
 * Hàm làm gì: ô (phòng, ngày) đã tích chưa.
 * @param sel lựa chọn; @param roomId Id phòng; @param day chỉ số ngày.
 * @returns true khi đã tích. Tác dụng phụ: không.
 */
export function isPicked(sel: DaySelection | null, roomId: number, day: number): boolean {
  return picksOf(sel, roomId).includes(day);
}

/**
 * Hàm làm gì: THÊM các ngày vào tập của một phòng (hợp tập). Phòng mới mà đã đủ `maxRooms` phòng ⇒ giữ nguyên, lỗi `roomLimit` (một đơn tối đa CF-10 phòng).
 * @param sel lựa chọn hiện tại; @param roomId Id phòng; @param days ngày cần thêm; @param maxRooms số phòng tối đa của một đơn.
 * @returns kết quả (lựa chọn mới). Tác dụng phụ: không.
 */
export function addPicks(sel: DaySelection | null, roomId: number, days: readonly number[], maxRooms: number): PickResult {
  const add = normalize(days);
  if (!add.length) return { selection: sel, error: null, stoppedAt: null };
  const picks = sel?.picks ?? [];
  const has = picks.some((p) => p.roomId === roomId);
  if (!has && picks.length >= Math.max(1, maxRooms)) return { selection: sel, error: 'roomLimit', stoppedAt: null };
  const next = has ? picks.map((p) => (p.roomId === roomId ? { roomId, days: normalize([...p.days, ...add]) } : p)) : [...picks, { roomId, days: add }];
  return { selection: selectionOf(next), error: null, stoppedAt: null };
}

/**
 * Hàm làm gì: BỎ các ngày khỏi tập của một phòng (phòng hết ngày ⇒ rời khỏi lựa chọn; hết phòng ⇒ null).
 * @param sel lựa chọn hiện tại; @param roomId Id phòng; @param days ngày cần bỏ.
 * @returns lựa chọn mới hoặc null. Tác dụng phụ: không.
 */
export function removePicks(sel: DaySelection | null, roomId: number, days: readonly number[]): DaySelection | null {
  if (!sel) return null;
  const drop = new Set(days);
  return selectionOf(sel.picks.map((p) => (p.roomId === roomId ? { roomId, days: p.days.filter((d) => !drop.has(d)) } : p)));
}

/**
 * Hàm làm gì: MỘT lần bấm ô trống (không Shift): đã tích ⇒ bỏ tích; chưa tích ⇒ tích (phòng khác ⇒ thêm phòng, quá `maxRooms` ⇒ `roomLimit`). Ô không đặt được ⇒ `notBookable`, giữ nguyên.
 * KHÔNG còn trạng thái «chờ ô cuối».
 * @param sel lựa chọn hiện tại; @param roomId Id phòng; @param day chỉ số ngày; @param bookable ô trống đặt được; @param maxRooms số phòng tối đa của một đơn.
 * @returns kết quả. Tác dụng phụ: không.
 */
export function togglePick(sel: DaySelection | null, roomId: number, day: number, bookable: boolean, maxRooms: number): PickResult {
  if (isPicked(sel, roomId, day)) return { selection: removePicks(sel, roomId, [day]), error: null, stoppedAt: null };
  if (!bookable) return { selection: sel, error: 'notBookable', stoppedAt: null };
  return addPicks(sel, roomId, [day], maxRooms);
}

/**
 * Hàm làm gì: đoạn ngày đi từ ô GỐC tới ô ĐÍCH (cả hai chiều), dừng TRƯỚC ô đầu tiên không chọn được (thanh đơn / khoá / quá khứ / ngoài tập) — không nhảy qua thanh.
 * Ô gốc cũng phải chọn được, nếu không ⇒ rỗng và `stoppedAt` = ô gốc.
 * @param origin ô gốc (nơi nhấn chuột / ô đã tích gần nhất); @param target ô đích; @param canPick ô có chọn được không.
 * @returns `{ days (theo thứ tự đi), stoppedAt }`. Tác dụng phụ: không.
 */
export function extentBetween(origin: number, target: number, canPick: (day: number) => boolean): Extent {
  const step = target >= origin ? 1 : -1;
  const days: number[] = [];
  for (let d = origin; step > 0 ? d <= target : d >= target; d += step) {
    if (!canPick(d)) return { days, stoppedAt: d };
    days.push(d);
  }
  return { days, stoppedAt: null };
}

/**
 * Hàm làm gì: ô ĐÃ TÍCH gần nhất của một phòng so với một ngày (khoảng cách nhỏ nhất; bằng nhau ⇒ lấy ô đứng trước) — gốc của Shift+bấm.
 * @param sel lựa chọn; @param roomId Id phòng; @param day chỉ số ngày.
 * @returns chỉ số ngày hoặc null (phòng chưa tích ô nào). Tác dụng phụ: không.
 */
export function nearestPicked(sel: DaySelection | null, roomId: number, day: number): number | null {
  let best: number | null = null;
  for (const d of picksOf(sel, roomId)) if (best === null || Math.abs(d - day) < Math.abs(best - day)) best = d;
  return best;
}

/**
 * Hàm làm gì: Shift+bấm một ô trống: chọn cả đoạn từ ô đã tích gần nhất CÙNG phòng tới ô bấm (chỉ ô trống; gặp thanh đơn / khoá giữa chừng ⇒ dừng trước nó, `stoppedAt` = ô chặn).
 * Phòng chưa tích ô nào ⇒ như bấm thường (tích ô đó). Bấm ô đã tích ⇒ bỏ tích.
 * @param sel lựa chọn; @param roomId Id phòng; @param day ô bấm; @param canPick ô của phòng này có chọn được không; @param maxRooms số phòng tối đa.
 * @returns kết quả. Tác dụng phụ: không.
 */
export function shiftPick(sel: DaySelection | null, roomId: number, day: number, canPick: (day: number) => boolean, maxRooms: number): PickResult {
  const from = nearestPicked(sel, roomId, day);
  if (from === null || from === day) return togglePick(sel, roomId, day, canPick(day), maxRooms);
  const ext = extentBetween(from, day, (d) => d === from || canPick(d));
  const r = addPicks(sel, roomId, ext.days, maxRooms);
  return { ...r, stoppedAt: r.error ? null : ext.stoppedAt };
}

/**
 * Hàm làm gì: chia các ngày đã tích thành các ĐOẠN liền nhau.
 * @param days chỉ số ngày (bất kỳ thứ tự).
 * @returns các đoạn tăng dần (rỗng khi không có ngày). Tác dụng phụ: không.
 */
export function runsOf(days: readonly number[]): Run[] {
  const out: Run[] = [];
  for (const d of normalize(days)) {
    const last = out[out.length - 1];
    if (last && d === last.to + 1) last.to = d; else out.push({ from: d, to: d });
  }
  return out;
}

/**
 * Hàm làm gì: tóm tắt lựa chọn — số phòng, tổng số đêm, đoạn chung (mọi phòng đều MỘT đoạn liền và cùng đoạn), phòng có ngày rời nhau.
 * @param sel lựa chọn (null ⇒ 0 phòng).
 * @returns tóm tắt. Tác dụng phụ: không.
 */
export function summarize(sel: DaySelection | null): PickSummary {
  const picks = sel?.picks ?? [];
  const runs = picks.map((p) => ({ roomId: p.roomId, runs: runsOf(p.days) }));
  const gaps = runs.filter((r) => r.runs.length > 1);
  const first = runs[0]?.runs[0] ?? null;
  const same = !gaps.length && first !== null && runs.every((r) => r.runs[0].from === first.from && r.runs[0].to === first.to);
  return { rooms: picks.length, nights: picks.reduce((n, p) => n + p.days.length, 0), common: same ? first : null, gaps };
}

/**
 * Hàm làm gì: lựa chọn đủ điều kiện TẠO ĐƠN: có ít nhất một phòng và ngày tích của MỖI phòng là MỘT đoạn liền (một lượt ở).
 * @param sel lựa chọn.
 * @returns true khi tạo được. Tác dụng phụ: không.
 */
export function canCreate(sel: DaySelection | null): boolean {
  const s = summarize(sel);
  return s.rooms > 0 && s.gaps.length === 0;
}

/** Lý do KHÔNG tạo được đơn từ lựa chọn: chưa chọn · có phòng ngày rời nhau · các phòng KHÁC khoảng ngày (một đơn chỉ có MỘT khoảng nhận / trả — R-05-04-7) · '' = tạo được. */
export type CreateBlock = '' | 'empty' | 'gap' | 'differ';

/**
 * Hàm làm gì: lựa chọn có tạo đơn được không — mỗi phòng MỘT đoạn liền VÀ mọi phòng cùng đoạn ấy (R-05-04-7); nếu không thì lý do chặn (hiện ở dải chọn).
 * @param sel lựa chọn. @returns lý do ('' = tạo được). Tác dụng phụ: không.
 */
export function createBlock(sel: DaySelection | null): CreateBlock {
  const s = summarize(sel);
  if (!s.rooms) return 'empty';
  if (s.gaps.length) return 'gap';
  return s.common ? '' : 'differ';
}

/**
 * Hàm làm gì: khung nhận / trả của một phòng đã tích LIỀN NHAU: nhận = ngày đầu, trả = ngày SAU ngày cuối (mỗi ô = một đêm; F-05-04 luồng bước 3).
 * @param pick phòng + ngày tích; @param days dải ngày 'yyyy-MM-dd' của Lịch.
 * @returns khung hoặc null (ngày rời nhau / chỉ số ngoài dải). Tác dụng phụ: không.
 */
export function stayOfPick(pick: RoomPick, days: readonly string[]): PickStay | null {
  const runs = runsOf(pick.days);
  if (runs.length !== 1) return null;
  const first = days[runs[0].from];
  const last = days[runs[0].to];
  if (!first || !last) return null;
  return { checkIn: first, checkOut: addDays(last, 1), nights: pick.days.length };
}

/**
 * Hàm làm gì: hàm «ô của phòng này có chọn được không» cho {@link extentBetween} — ô trống, không khoá, ngày ≥ ngày hệ thống, phòng trong tập cho thuê (`cellOf(...).bookable`).
 * @param room phòng; @param days dải ngày 'yyyy-MM-dd'; @param systemDate ngày hệ thống.
 * @returns hàm theo chỉ số ngày. Tác dụng phụ: không.
 */
export function canPickFor(room: Pick<RoomPlanRoomDTO, 'bars' | 'blockSpans' | 'outOfSetReason'>, days: readonly string[], systemDate: string | null | undefined): (day: number) => boolean {
  return (day) => !!days[day] && cellOf(room, days[day], systemDate).bookable;
}

/**
 * Hàm làm gì: dấu của MỌI ô một dòng phòng (đã tích + xem trước lúc kéo) theo thứ tự ngày.
 * @param sel lựa chọn; @param preview xem trước lúc kéo (null = không kéo); @param roomId Id phòng; @param n số cột ngày.
 * @returns mảng dấu dài `n`. Tác dụng phụ: không.
 */
export function marksOf(sel: DaySelection | null, preview: DragPreview | null, roomId: number, n: number): CellMark[] {
  const picked = new Set(picksOf(sel, roomId));
  const drag = preview && preview.roomId === roomId ? new Set(preview.days) : null;
  return Array.from({ length: n }, (_, d): CellMark => {
    const on = picked.has(d);
    if (drag?.has(d)) return preview!.mode === 'add' ? (on ? 'on' : 'drag') : (on ? 'off' : '');
    return on ? 'on' : '';
  });
}
