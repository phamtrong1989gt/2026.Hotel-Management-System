// =============================================================================
// room-plan-load.util.ts — hàm THUẦN cho NẠP MƯỢT (dev góp ý #16 «ko có loading nên thấy giật»): so dữ liệu mới / cũ để KHÔNG thay mảng khi bằng nhau (khỏi vẽ lại, mất hover / tooltip)
//   và chỉ thay những phần thật sự đổi; gom tập số trang đã nạp. Không Angular, không DOM — test `room-plan-load.util.test.mjs` cạnh tệp.
// =============================================================================

import type { RoomPlanGroupView } from './room-plan-calendar.util';

/**
 * Hàm làm gì: giữ GIÁ TRỊ CŨ (cùng tham chiếu) khi giá trị mới bằng nhau theo nội dung — nơi dùng gán lại thì OnPush / bảng lõi không thấy thay đổi.
 * @param prev giá trị đang hiện (null / undefined ⇒ lấy mới); @param next giá trị vừa nạp.
 * @returns `prev` nếu bằng nội dung, ngược lại `next`. Tác dụng phụ: không.
 */
export function keepEqual<T>(prev: T | null | undefined, next: T): T {
  return prev !== null && prev !== undefined && (prev === next || JSON.stringify(prev) === JSON.stringify(next)) ? prev : next;
}

/**
 * Hàm làm gì: ổn định MỘT nhóm (tầng): bằng nhau ⇒ nhóm cũ; khác ⇒ nhóm mới nhưng từng PHÒNG bằng nhau vẫn giữ đối tượng cũ (chỉ phòng đổi mới là đối tượng mới).
 * @param prev nhóm đang hiện; @param next nhóm vừa nạp.
 * @returns nhóm đã ổn định. Tác dụng phụ: không.
 */
export function stableGroup(prev: RoomPlanGroupView | null | undefined, next: RoomPlanGroupView): RoomPlanGroupView {
  if (!prev) return next;
  if (JSON.stringify(prev) === JSON.stringify(next)) return prev;
  const byId = new Map(prev.rooms.map((r) => [r.id, r]));
  return { ...next, rooms: next.rooms.map((r) => keepEqual(byId.get(r.id), r)) };
}

/**
 * Hàm làm gì: ổn định TẬP nhóm theo khoá: mọi nhóm bằng nhau và đủ cùng khoá ⇒ trả CHÍNH tập cũ (không thay mảng); ngược lại tập mới nhưng nhóm bằng nhau giữ tham chiếu cũ.
 * @param prev tập đang hiện; @param next tập vừa nạp.
 * @returns tập đã ổn định. Tác dụng phụ: không.
 */
export function stableGroups(prev: Record<string, RoomPlanGroupView>, next: Record<string, RoomPlanGroupView>): Record<string, RoomPlanGroupView> {
  const out: Record<string, RoomPlanGroupView> = {};
  let same = Object.keys(prev).length === Object.keys(next).length;
  for (const [key, g] of Object.entries(next)) {
    out[key] = stableGroup(prev[key], g);
    if (out[key] !== prev[key]) same = false;
  }
  return same ? prev : out;
}

/**
 * Hàm làm gì: phòng ĐẦU TIÊN của đợt vừa nạp thêm («Xem thêm») — để tự đưa vào tầm nhìn.
 * @param before số phòng của nhóm TRƯỚC khi nạp thêm; @param after phòng của nhóm SAU khi nạp thêm.
 * @returns mã phòng đầu đợt mới hoặc null (không có phòng mới). Tác dụng phụ: không.
 */
export function firstNewRoomId(before: number, after: readonly { id: number }[]): number | null {
  return after.length > before ? after[before].id : null;
}
