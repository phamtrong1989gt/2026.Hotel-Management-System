// =============================================================================
// room-plan-data.util.ts — HÀM THUẦN nối DỮ LIỆU THẬT của máy chủ vào phần trình bày `parts/` (không Angular, không DOM; test `scripts/tests/room-plan-data.util.test.mjs`):
//   · `GetSummary.DisplayTotals` (danh sách chín dòng) ⇒ bảng mã → số của popover «Trạng thái» (thiếu ⇒ null, KHÔNG tự đếm lại — decisions #17, #24);
//   · mã kết quả lọc Mã đặt phòng: máy chủ trả null khi khớp / không lọc, bản mẫu dùng 'OK' (decisions #24 mục 2);
//   · nhóm tầng hiển thị khi lọc Mã đặt phòng (không khớp ⇒ không nhóm nào, kể cả «ngoài tập»; có khớp ⇒ tầng không có đơn khớp ẩn đi);
//   · đếm LẠC QUAN sau khi đổi buồng phòng (chỉ chip buồng phòng / Cần dọn gấp và bảng trạng thái hiển thị — Tổng và chip nền do máy chủ);
//   · «Chọn tất cả theo bộ lọc» = phòng ĐỔI ĐƯỢC buồng phòng trong các trang GetRooms đã gom (bỏ Hỏng / ngoài tập — decisions #16, #24 mục 4).
// =============================================================================

import { ROOM_PLAN_CODES } from './room-plan.model';
import type { RoomPlanCalendarDTO, RoomPlanDisplayCountDTO, RoomPlanFilterQuery, RoomPlanGroupDTO, RoomPlanRoomDTO, RoomPlanSummaryDTO } from './room-plan.model';
import { buildRoomsQuery, isoDate } from './room-plan.util';
import type { RoomPlanZoneView, TileState } from './room-plan.util';
import type { RoomPlanGroupView } from './parts/room-plan-calendar.util';
import { shiftDisplayTotals } from './parts/room-plan-counts.util';
import { canEditHousekeeping, countsAfterHousekeeping } from './parts/room-plan-hk.util';
import { DISPLAY_STATUSES } from './parts/room-plan-status-filter.util';

/** Dữ liệu của MỘT lượt nạp (một chế độ xem): tóm tắt + bảng trạng thái hiển thị + Khu ▸ Tầng + phòng từng tầng + (Lịch) dải ngày và dữ liệu Lịch. */
export interface RoomPlanViewData {
  summary: RoomPlanSummaryDTO;
  displayTotals: Record<number, number> | null;
  zones: RoomPlanZoneView[];
  groups: Record<string, RoomPlanGroupView>;
  outGroup: RoomPlanGroupView | null;
  days: string[];
  calendar: RoomPlanCalendarDTO | null;
}

/**
 * Hàm làm gì: có tầng nào đang giữ phòng CŨ vì lượt nạp mới lỗi không (RP-01) ⇒ dải «Không làm mới được».
 * @param d dữ liệu một lượt. @returns true khi có nhóm `stale`. Tác dụng phụ: không.
 */
export function hasStaleGroup(d: Pick<RoomPlanViewData, 'groups' | 'outGroup'>): boolean {
  return Object.values(d.groups).some((g) => !!g.stale) || !!d.outGroup?.stale;
}

/**
 * Hàm làm gì: 'yyyy-MM-dd' ⇒ Date 00:00 giờ máy (giá trị của ô ngày lõi).
 * @param value ngày. @returns Date hoặc undefined khi trống / sai. Tác dụng phụ: không.
 */
export function localDate(value: unknown): Date | undefined {
  const d = isoDate(value);
  return d ? new Date(Number(d.slice(0, 4)), Number(d.slice(5, 7)) - 1, Number(d.slice(8, 10))) : undefined;
}

/**
 * Một phòng chọn được ở «Chọn nhiều phòng» (mã + buồng phòng lúc tích — giá trị mong đợi của lô, R-05-03-16).
 * `floorId` / `shown` do trang ghi thêm lúc tích: tầng của phòng và phòng đã từng hiện trên lưới chưa (`visiblePicks`).
 */
export interface RoomPlanPickedHk { id: number; code: string; housekeepingStatus: number; floorId?: number | null; shown?: boolean; }

/**
 * Hàm làm gì: `GetSummary.DisplayTotals` (ĐÚNG chín dòng {displayStatus, count}) ⇒ bảng mã → số cho popover lọc trạng thái.
 * @param list danh sách của máy chủ (vắng khi API chạy bản cũ).
 * @returns bảng đủ chín mã; null khi vắng / thiếu mã nào (FE hiện «—», không tự đếm lại). Tác dụng phụ: không.
 */
export function displayTotalsOf(list: readonly RoomPlanDisplayCountDTO[] | null | undefined): Record<number, number> | null {
  if (!Array.isArray(list)) return null;
  const out: Record<number, number> = {};
  for (const row of list) {
    const code = Number(row?.displayStatus);
    const count = Number(row?.count);
    if (DISPLAY_STATUSES.includes(code) && Number.isFinite(count)) out[code] = Math.max(0, Math.trunc(count));
  }
  return DISPLAY_STATUSES.every((code) => code in out) ? out : null;
}

/** Mã kết quả lọc Mã đặt phòng KHỚP (hoặc không lọc): máy chủ trả null; bản mẫu 'OK'. */
export function bookingMatched(code: string | null | undefined): boolean {
  return !code || code === 'OK';
}

/** Mã đặt phòng không khớp đơn nào (⇒ «Không có đơn khớp», ẩn cả nhóm «Ngoài tập cho thuê» — R-05-02-29). */
export function bookingNoMatch(code: string | null | undefined): boolean {
  return code === ROOM_PLAN_CODES.NoBookingMatch;
}

/**
 * Hàm làm gì: các nhóm tầng của tóm tắt SAU lọc Mã đặt phòng: không khớp ⇒ rỗng; có khớp ⇒ bỏ tầng có số đơn khớp = 0 (máy chủ vẫn liệt kê mọi tầng, kèm số khớp).
 * @param summary tóm tắt. @returns nhóm hiển thị. Tác dụng phụ: không.
 */
export function visibleGroups(summary: Pick<RoomPlanSummaryDTO, 'groups' | 'bookingResultCode'>): RoomPlanGroupDTO[] {
  if (bookingNoMatch(summary.bookingResultCode)) return [];
  return (summary.groups ?? []).filter((g) => g.bookingMatchCount === null || g.bookingMatchCount === undefined || g.bookingMatchCount > 0);
}

/**
 * Hàm làm gì: phòng có còn khớp ô lọc phía máy chủ (chip) đang bật không — phòng vừa đổi buồng phòng có thể rời tập đang xem (ghi chú «x/y phòng» giảm theo).
 * @param filter bộ lọc chung; @param tiles chip; @param range khoảng xem Lịch (null = Bảng phòng); @param pageSize cỡ trang; @param room phòng sau khi đổi.
 * @returns true nếu còn hiện. Tác dụng phụ: không.
 */
export function keepsRoom(filter: RoomPlanFilterQuery, tiles: TileState, range: { fromDate: string; days: number } | null, pageSize: number, room: RoomPlanRoomDTO): boolean {
  const q = buildRoomsQuery(filter, tiles, { floorId: room.floorId, outOfSet: false }, 1, pageSize, range);
  if (!q) return false;
  return (!q.baseStatuses || q.baseStatuses.includes(room.status)) && (!q.housekeepingStatuses.length || q.housekeepingStatuses.includes(room.housekeepingStatus))
    && (!q.urgentOnly || room.urgentClean);
}

/**
 * Hàm làm gì: bản dữ liệu MỚI trong đó phòng `id` được thay bằng `next` (hoặc rời nhóm khi `keep` = false) + số đếm buồng phòng / cần dọn gấp và bảng trạng thái hiển thị điều chỉnh theo. Không sửa dữ liệu gốc.
 * @param d dữ liệu một chế độ xem; @param id mã phòng; @param next phòng mới; @param keep còn hiện trong nhóm.
 * @returns dữ liệu mới (cùng `d` nếu không có phòng đó). Tác dụng phụ: không.
 */
export function mapRoomInView(d: RoomPlanViewData, id: number, next: RoomPlanRoomDTO, keep: boolean): RoomPlanViewData {
  let prev: RoomPlanRoomDTO | null = null;
  const groups: Record<string, RoomPlanGroupView> = {};
  for (const [key, g] of Object.entries(d.groups)) {
    const found = g.rooms.find((r) => r.id === id);
    if (!found) { groups[key] = g; continue; }
    prev = found;
    groups[key] = keep ? { ...g, rooms: g.rooms.map((r) => (r.id === id ? next : r)) } : { ...g, rooms: g.rooms.filter((r) => r.id !== id), total: Math.max(0, g.total - 1) };
  }
  if (!prev) return d;
  const counts = countsAfterHousekeeping(d.summary.counts, prev, next);
  const displayTotals = d.displayTotals ? shiftDisplayTotals(d.displayTotals, prev.displayStatus, next.displayStatus) : null;
  return { ...d, groups, displayTotals, summary: counts === d.summary.counts ? d.summary : { ...d.summary, counts } };
}

/**
 * Hàm làm gì: phủ lại các giá trị buồng phòng ĐANG CHỜ GHI lên dữ liệu vừa nạp (làm mới ngầm trả giá trị CŨ của máy chủ — không được ghi đè thay đổi chưa xong).
 * @param d dữ liệu vừa nạp; @param pending mã phòng → giá trị đang chờ; @param apply hàm đổi phòng (đặt buồng phòng mới + cho biết còn khớp chip).
 * @returns dữ liệu đã phủ (cùng `d` nếu không có gì chờ). Tác dụng phụ: không.
 */
export function overlayPending(d: RoomPlanViewData, pending: ReadonlyMap<number, number>, apply: (room: RoomPlanRoomDTO, value: number) => { next: RoomPlanRoomDTO; keep: boolean }): RoomPlanViewData {
  let out = d;
  for (const [id, value] of pending) {
    const room = Object.values(out.groups).flatMap((g) => g.rooms).find((r) => r.id === id);
    if (!room || room.housekeepingStatus === value) continue;
    const { next, keep } = apply(room, value);
    out = mapRoomInView(out, id, next, keep);
  }
  return out;
}

/**
 * Hàm làm gì: «Chọn tất cả theo bộ lọc» có vượt trần MỘT lô không (máy chủ từ chối lô > `max` phòng) — hỏi TRƯỚC khi gom để khỏi đọc hàng trăm trang rồi mới thất bại.
 * @param groupTotals số phòng theo bộ lọc của từng tầng (cận TRÊN của số phòng chọn được — phòng Hỏng chưa bị loại); @param max trần một lô.
 * @returns true khi tổng > `max`. Tác dụng phụ: không.
 */
export function exceedsBatchMax(groupTotals: readonly number[], max: number): boolean {
  return groupTotals.reduce((sum, n) => sum + Math.max(0, Math.trunc(n) || 0), 0) > max;
}

/**
 * Hàm làm gì: các phòng đã tích CÒN thuộc tập đang hiển thị sau một lượt nạp CÙNG bộ lọc (lô chỉ gồm phòng đang hiển thị):
 *   phòng đang nạp ⇒ giữ khi còn đổi được buồng phòng; phòng đã từng hiện mà nay không còn ⇒ bỏ;
 *   phòng chưa từng hiện (trang sau, do «Chọn tất cả») ⇒ giữ khi tầng của nó còn hiện, không lỗi và còn phòng chưa nạp.
 * @param selected mã phòng đã tích; @param info thông tin lúc tích; @param groups các tầng đang hiện; @param hasPermission có quyền `Housekeeping/Update`.
 * @returns mã phòng được giữ (đúng thứ tự). Tác dụng phụ: không.
 */
export function visiblePicks(selected: Iterable<number>, info: ReadonlyMap<number, RoomPlanPickedHk>, groups: Record<string, RoomPlanGroupView>, hasPermission: boolean): number[] {
  const list = Object.values(groups);
  const loaded = new Map(list.flatMap((g) => g.rooms).map((r) => [r.id, r]));
  const partial = new Set(list.filter((g) => !g.error && g.rooms.length < g.total).map((g) => g.floorId));
  return [...selected].filter((id) => {
    const room = loaded.get(id);
    if (room) return canEditHousekeeping(room, hasPermission).ok;
    const pick = info.get(id);
    return !!pick && !pick.shown && pick.floorId !== null && pick.floorId !== undefined && partial.has(pick.floorId);
  });
}

/**
 * Hàm làm gì: phòng chọn được ở «Chọn tất cả theo bộ lọc» từ các phòng GetRooms đã gom: bỏ trùng, bỏ phòng KHÔNG đổi được buồng phòng (Hỏng / ngoài tập — Q1, R-05-03-6).
 * @param rooms phòng của mọi trang đã gom; @param hasPermission có quyền `Housekeeping/Update`.
 * @returns danh sách theo thứ tự gặp. Tác dụng phụ: không.
 */
export function selectableOf(rooms: readonly RoomPlanRoomDTO[], hasPermission: boolean): RoomPlanPickedHk[] {
  const seen = new Set<number>();
  const out: RoomPlanPickedHk[] = [];
  for (const r of rooms) {
    if (seen.has(r.id) || !canEditHousekeeping(r, hasPermission).ok) continue;
    seen.add(r.id);
    out.push({ id: r.id, code: r.code, housekeepingStatus: r.housekeepingStatus });
  }
  return out;
}
