// room-plan-counts.util.ts — MỘT HÀM ĐẾM DÙNG CHUNG của «Sơ đồ phòng» (ui-review R-02 / R-10 / R-12 / R-20 / R-23, lượt 5 bản mẫu):
// chip Bảng phòng, chip Lịch phòng và cửa sổ «Trạng thái» của Lịch đều lấy số từ đây — không nơi nào tự đếm lại.
// Quy tắc đếm (dev mặc định chờ chốt — Q2 của lượt 5): đếm trên MỌI phòng TRONG tập cho thuê khớp bộ lọc chung TRƯỚC khi áp Mã đặt phòng (Mã đặt phòng chỉ là
// bộ lọc hiển thị của Bảng, không đổi số đếm); BỎ phòng ngoài tập cho thuê; phòng Hỏng chỉ vào chip «Hỏng» — không vào Tổng, không vào chip buồng phòng
// (ô Hỏng không hiện huy hiệu buồng phòng — Q1). Nhờ đó «Trống = Tổng − Đang ở − Đã đặt − Sắp trả».
// Không Angular / DOM: chỉ import kiểu tương đối (bộ nạp test node). Test node: scripts/tests/room-plan-counts.util.test.mjs.

import type { RoomPlanCountsDTO, RoomPlanRoomDTO } from '../room-plan.model';

/** Phần phòng mà hàm đếm cần. */
export type CountableRoom = Pick<RoomPlanRoomDTO, 'status' | 'displayStatus' | 'housekeepingStatus' | 'urgentClean'> & { outOfSetReason?: number | null };

/** Mã trạng thái nền «Hỏng» (ERoomPlanStatus.OutOfOrder) và trạng thái hiển thị «Hỏng» (ERoomPlanDisplayStatus 0). */
const OUT_OF_ORDER_STATUS = 3;
const OUT_OF_ORDER_DISPLAY = 0;
/** Chín mã trạng thái hiển thị (0 Hỏng · 1 Sắp trả · 2 Đang ở · 3 Đã đặt · 4…8 Trống + buồng phòng). */
const DISPLAY_CODES: readonly number[] = [0, 1, 2, 3, 4, 5, 6, 7, 8];

/** Phòng ngoài tập cho thuê (không vào bất kỳ số đếm nào). */
export function isOutOfSet(room: Pick<CountableRoom, 'outOfSetReason'>): boolean {
  return room.outOfSetReason !== null && room.outOfSetReason !== undefined;
}

/** Phòng Hỏng (không hiện huy hiệu buồng phòng, không vào Tổng). */
export function isOutOfOrder(room: Pick<CountableRoom, 'status' | 'displayStatus'>): boolean {
  return room.status === OUT_OF_ORDER_STATUS || room.displayStatus === OUT_OF_ORDER_DISPLAY;
}

/**
 * Hàm làm gì: đếm MƯỜI HAI ô của thanh chip (Tổng · năm nền · năm buồng phòng · Cần dọn gấp) trên tập phòng đã chọn.
 * @param rooms phòng khớp bộ lọc chung (loại / khu / tầng), CHƯA áp Mã đặt phòng; phòng ngoài tập tự bị bỏ.
 * @returns DTO đếm: `total` không gồm Hỏng; `outOfOrder` đếm Hỏng; ô buồng phòng + Cần dọn gấp không gồm Hỏng. Tác dụng phụ: không.
 */
export function countRooms(rooms: readonly CountableRoom[]): RoomPlanCountsDTO {
  const c: RoomPlanCountsDTO = { vacant: 0, occupied: 0, reserved: 0, outOfOrder: 0, dueOut: 0, total: 0, dirty: 0, cleaning: 0, clean: 0, inspected: 0, doNotDisturb: 0, urgentClean: 0 };
  for (const r of rooms) {
    if (isOutOfSet(r)) continue;
    if (isOutOfOrder(r)) { c.outOfOrder++; continue; }
    c.total++;
    if (r.status === 0) c.vacant++; else if (r.status === 1) c.occupied++; else if (r.status === 2) c.reserved++; else if (r.status === 4) c.dueOut++;
    if (r.housekeepingStatus === 0) c.dirty++; else if (r.housekeepingStatus === 1) c.cleaning++; else if (r.housekeepingStatus === 2) c.clean++;
    else if (r.housekeepingStatus === 3) c.inspected++; else if (r.housekeepingStatus === 4) c.doNotDisturb++;
    if (r.urgentClean) c.urgentClean++;
  }
  return c;
}

/**
 * Hàm làm gì: đếm theo TRẠNG THÁI HIỂN THỊ (chín mã, 0 phòng vẫn có khoá) — số ở cửa sổ «Trạng thái» của Lịch; cùng tập phòng + cùng quy tắc bỏ phòng ngoài tập với `countRooms`.
 * @param rooms phòng khớp bộ lọc chung. @returns bảng mã → số phòng. Tác dụng phụ: không.
 */
export function displayStatusTotals(rooms: readonly CountableRoom[]): Record<number, number> {
  const out: Record<number, number> = Object.fromEntries(DISPLAY_CODES.map((s) => [s, 0]));
  for (const r of rooms) if (!isOutOfSet(r) && r.displayStatus in out) out[r.displayStatus]++;
  return out;
}

/**
 * Hàm làm gì: kiểm số đếm có tự nhất quán không — Trống = Tổng − Đang ở − Đã đặt − Sắp trả (dùng ở test + cảnh báo khi dựng bản mẫu).
 * @param c số đếm. @returns true khi khớp. Tác dụng phụ: không.
 */
export function countsConsistent(c: RoomPlanCountsDTO): boolean {
  return c.vacant === c.total - c.occupied - c.reserved - c.dueOut;
}

/**
 * Hàm làm gì: dịch MỘT phòng từ trạng thái hiển thị `from` sang `to` trong bảng số theo trạng thái (sau khi đổi buồng phòng một phòng) — trả bản MỚI, hoặc CHÍNH bảng cũ khi không đổi.
 * @param totals bảng mã → số; @param from mã cũ; @param to mã mới. @returns bảng mới (không âm). Tác dụng phụ: không.
 */
export function shiftDisplayTotals(totals: Record<number, number>, from: number, to: number): Record<number, number> {
  if (from === to || !(from in totals) || !(to in totals)) return totals;
  return { ...totals, [from]: Math.max(0, totals[from] - 1), [to]: totals[to] + 1 };
}
