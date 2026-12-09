// room-plan-status-filter.util.ts — HÀM THUẦN lọc phòng theo TRẠNG THÁI HIỂN THỊ ngay trên dữ liệu ĐÃ NẠP của Lịch phòng (lượt 3 bản mẫu — dev góp ý #12, ui-design.md 0b #12):
// ô lọc chọn một hoặc nhiều trong chín trạng thái (đúng bộ icon ở cột Phòng) đặt ở hàng lọc dưới tiêu đề cột Phòng (`column.find` của lõi); lọc phía MÀN, KHÔNG gọi máy chủ,
// KHÔNG khung xương. Chip trạng thái trên hàng công cụ (lọc phía máy chủ) giữ nguyên — hai bộ lọc là VÀ. Không Angular / DOM: chỉ import tương đối (bộ nạp test node).
// Test node: scripts/tests/room-plan-status-filter.util.test.mjs.

import { ROOM_PLAN_DISPLAY_KEYS } from '../room-plan.model';
import type { RoomPlanRoomDTO } from '../room-plan.model';

/** Mã trạng thái hiển thị hợp lệ (ERoomPlanDisplayStatus 0 … 8) theo thứ tự tăng. */
export const DISPLAY_STATUSES: readonly number[] = Object.keys(ROOM_PLAN_DISPLAY_KEYS).map(Number).sort((a, b) => a - b);

/**
 * Hàm làm gì: đọc tập trạng thái từ chuỗi «2,5» (tham số `?statuses=` / giá trị ô lọc nhiều lựa chọn của lõi) hoặc mảng; bỏ mã lạ / trùng, sắp tăng.
 * @param value chuỗi nối phẩy, mảng số / chuỗi, hoặc rỗng.
 * @returns mảng mã hợp lệ (rỗng = không lọc). Tác dụng phụ: không.
 */
export function parseStatuses(value: unknown): number[] {
  const parts = Array.isArray(value) ? value : typeof value === 'string' ? value.split(',') : typeof value === 'number' ? [value] : [];
  const ok = new Set<number>();
  for (const p of parts) {
    if (p === '' || p === null || p === undefined) continue;
    const n = Number(typeof p === 'string' ? p.trim() : p);
    if (Number.isInteger(n) && DISPLAY_STATUSES.includes(n)) ok.add(n);
  }
  return [...ok].sort((a, b) => a - b);
}

/**
 * Hàm làm gì: ghi tập trạng thái thành chuỗi nối phẩy cho ô lọc của lõi (`findValue`).
 * @param statuses tập trạng thái.
 * @returns «2,5» ('' khi rỗng). Tác dụng phụ: không.
 */
export function statusesText(statuses: readonly number[]): string {
  return parseStatuses([...statuses]).join(',');
}

/**
 * Hàm làm gì: chỉ giữ phòng có trạng thái hiển thị ∈ tập đã chọn. Tập rỗng = không lọc (trả CHÍNH mảng vào để giữ tham chiếu).
 * @param rooms phòng đã nạp; @param statuses tập trạng thái đã chọn.
 * @returns mảng phòng khớp (giữ thứ tự). Tác dụng phụ: không.
 */
export function filterRoomsByStatus<T extends Pick<RoomPlanRoomDTO, 'displayStatus'>>(rooms: readonly T[], statuses: readonly number[]): readonly T[] {
  if (!statuses.length) return rooms;
  const set = new Set(statuses);
  return rooms.filter((r) => set.has(r.displayStatus));
}

/**
 * Hàm làm gì: «hiện / tổng» của bộ lọc trạng thái. Bảng số của cả tập (`totals`) chỉ dùng khi chip KHÔNG thu hẹp lưới — nó không biết chip, dùng lúc đó thì «k/n» lớn hơn số phòng đang hiện.
 * @param rooms phòng đã nạp; @param chosen trạng thái đang lọc; @param totals bảng số cả tập (null = máy chủ không gửi); @param narrowed chip đang thu hẹp lưới.
 * @returns `shown` = số phòng khớp ô lọc (không lọc ⇒ bằng `total`); `total` = số phòng của tập. Tác dụng phụ: không.
 */
export function shownOfTotal(rooms: readonly Pick<RoomPlanRoomDTO, 'displayStatus'>[], chosen: readonly number[], totals: Record<number, number> | null, narrowed: boolean): { shown: number; total: number } {
  const table = narrowed ? null : totals;
  const sum = (ids: readonly number[]) => ids.reduce((n, id) => n + (table?.[id] ?? 0), 0);
  const total = table ? sum(DISPLAY_STATUSES) : rooms.length;
  if (!chosen.length) return { shown: total, total };
  return { shown: table ? sum(DISPLAY_STATUSES.filter((id) => chosen.includes(id))) : filterRoomsByStatus(rooms, chosen).length, total };
}

/**
 * Hàm làm gì: đếm phòng đã nạp theo từng trạng thái hiển thị (đủ chín mã, 0 phòng vẫn có khoá) — số hiện ở mỗi lựa chọn của ô lọc.
 * @param rooms phòng đã nạp (mọi tầng + ngoài tập cho thuê).
 * @returns bảng mã → số phòng. Tác dụng phụ: không.
 */
export function statusCounts(rooms: readonly Pick<RoomPlanRoomDTO, 'displayStatus'>[]): Record<number, number> {
  const out: Record<number, number> = Object.fromEntries(DISPLAY_STATUSES.map((s) => [s, 0]));
  for (const r of rooms) if (r.displayStatus in out) out[r.displayStatus]++;
  return out;
}
