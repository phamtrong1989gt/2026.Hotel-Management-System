// =============================================================================
// room-plan-hk.util.ts — hàm THUẦN cho «đổi trạng thái buồng phòng ngay trên sơ đồ» (dev góp ý #15; F-05-03 R-05-03-4/6/8/14/15/17/19): trạng thái hiển thị sau khi đổi,
//   quyền / khoá có lý do, đổi cho MỘT hoặc NHIỀU phòng (kết quả từng phòng + tổng), cập nhật số đếm.
//   Lịch và Bảng phòng dùng CHUNG các hàm này (một bộ xử lý ở trang). Không Angular, không DOM — test `room-plan-hk.util.test.mjs` cạnh tệp.
// =============================================================================

import { HK_CLEAN, HK_CLEANING, HK_DIRTY, HK_DND, HK_INSPECTED, HK_QUICK_ORDER } from '../../housekeeping/housekeeping.model';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import type { RoomPlanCountsDTO, RoomPlanRoomDTO } from '../room-plan.model';

/** Trạng thái hiển thị của phòng TRỐNG = 4 + trạng thái buồng phòng (Bẩn 4 · Đang dọn 5 · Sạch 6 · Đã kiểm 7 · Không làm phiền 8 — ROOM_PLAN_DISPLAY_KEYS). */
export const HK_DISPLAY_BASE = 4;

/** Lý do khoá nút buồng phòng ('' = được sửa). */
export type HkLockReason = '' | 'noPermission' | 'outOfSet' | 'outOfOrder';
/** Mã lỗi một phòng của lô (F-05-03 «Ngoại lệ & mã lỗi»). */
export type HkErrorCode = '' | 'ERR-BUSY' | 'ERR-STATE' | 'ERR-DAY' | 'NOT_FOUND' | 'ERR-ROW';
/** Lý do bỏ qua một phòng của lô. `outOfSet` = phòng đã ngừng sử dụng / ngoài tập; `notFound` = phòng không còn. */
export type HkSkipReason = '' | 'noChange' | 'outOfSet' | 'notFound';
/** Kết quả một phòng của lô. */
/** `pending` = CHƯA XỬ LÝ: lô dừng giữa chừng vì ERR-DAY (ngày hệ thống đổi) — dòng chưa gửi, «Tiếp tục» sau khi xác nhận (ui-review R-19). */
/** `changed` = bảng máy chủ ghi đã xử lý / đã đúng sẵn nhưng phòng NAY không còn ở đích (bảng của lần gửi trước) — không được nói «đã đổi». */
export type HkOutcome = 'done' | 'skipped' | 'error' | 'pending' | 'changed';

/** Sự kiện «chọn một trạng thái buồng phòng cho một phòng» từ menu của nút (Lịch / Bảng phòng / bảng gọn). */
export interface RoomPlanHkPick { room: RoomPlanRoomDTO; value: number; }

/** Khả năng sửa buồng phòng của một phòng. */
export interface HkEditability { ok: boolean; reason: HkLockReason; }

/** Kết quả MỘT phòng của lô. */
export interface HkRowResult {
  roomId: number;
  code: string;
  outcome: HkOutcome;
  /** Chỉ khi `skipped`. */
  skipReason: HkSkipReason;
  /** Chỉ khi `error`. */
  errorCode: HkErrorCode;
  /** Giá trị trước / sau (sau = trước khi bỏ qua hoặc lỗi). */
  from: number;
  to: number;
  /** Dòng của lô thật (Housekeeping BatchUpdate): Lô + STT để «Thử lại» / «Tiếp tục» gửi đúng dòng (R-05-03-19, 21). Vắng ở đổi một phòng. */
  batchId?: number;
  itemNo?: number;
}

/** Phần của phòng mà hộp «Cập nhật buồng phòng» đọc — cả ô phòng của sơ đồ lẫn bản đọc của hộp Chi tiết phòng đều có đủ. */
export type RoomPlanHkRoom = Pick<RoomPlanRoomDTO, 'id' | 'code' | 'status' | 'displayStatus' | 'housekeepingStatus' | 'arrivalToday' | 'advancedNoteNames' | 'outOfSetReason'>;

/** Chi tiết buồng phòng của MỘT phòng cho hộp «kèm ghi chú»: phòng (trạng thái buồng phòng + nhãn nâng cao mới nhất), ghi chú, «Cập nhật lần cuối». */
export interface RoomPlanHkDetail { room: RoomPlanHkRoom; note: string; updatedAt: string | null; }

/** Lượt đọc chi tiết cho biết phòng KHÔNG CÒN (khác «không đọc được»: thử lại cũng vậy). `gone` = câu của máy chủ. */
export interface RoomPlanHkGone { gone: string; }

/** Hai giá trị sửa được của hộp «kèm ghi chú». */
export interface HkDialogValue { status: number; note: string; }

/**
 * Hàm làm gì: đọc lại chi tiết khi hộp đang mở — ô người dùng CHƯA sửa lấy giá trị mới của máy chủ, ô ĐÃ sửa giữ nội dung của họ (lessons #19).
 * Trạng thái chỉ giữ lựa chọn của người dùng khi máy chủ KHÔNG đổi trạng thái; người khác vừa đổi ⇒ lấy giá trị mới để người dùng chọn lại (R-05-03-8).
 * @param typed đang có trên ô; @param base giá trị đã đọc lần trước (ghi chú đã cắt đầu cuối); @param server giá trị vừa đọc.
 * @returns `form` = giá trị đổ vào ô; `base` = mốc mới để so «có thay đổi không». Tác dụng phụ: không.
 */
export function mergeHkDetail(typed: HkDialogValue, base: HkDialogValue, server: HkDialogValue): { form: HkDialogValue; base: HkDialogValue } {
  const status = typed.status !== base.status && server.status === base.status ? typed.status : server.status;
  const note = typed.note.trim() !== base.note ? typed.note : server.note;
  return { form: { status, note }, base: { status: server.status, note: server.note.trim() } };
}

/** Chủ của một lượt việc: khách sạn (đơn vị của vai trò) + tài khoản lúc bắt đầu. */
export interface HkOwner { department: number | null | undefined; account: unknown; }

/**
 * Hàm làm gì: chụp chủ hiện tại từ ngữ cảnh vai trò.
 * @param context ngữ cảnh vai trò. @returns khách sạn + tài khoản. Tác dụng phụ: không.
 */
export function ownerOf(context: { currentDepartment?: number | null; accountInfo?: { id?: unknown } | null }): HkOwner {
  return { department: context.currentDepartment, account: context.accountInfo?.id };
}

/**
 * Hàm làm gì: còn cùng khách sạn và cùng tài khoản không (tài khoản chưa biết ⇒ không tính) — khác ⇒ dữ liệu đang giữ thuộc nơi khác (lessons #25, A-145).
 * @param opened chủ lúc bắt đầu; @param now chủ hiện tại. @returns còn đúng hay không. Tác dụng phụ: không.
 */
export function sameOwner(opened: HkOwner, now: HkOwner): boolean {
  const sameAccount = opened.account === undefined || now.account === undefined || opened.account === now.account;
  return sameAccount && sameHotel(opened.department, now.department);
}

/** Ba tổng của kết quả lô. */
export interface HkSummary { total: number; done: number; skipped: number; error: number; }

/** Kết quả đổi cho nhiều phòng: danh sách phòng MỚI (phòng không đổi giữ nguyên tham chiếu) + kết quả theo thứ tự `ids`. */
export interface HkApplyResult { rooms: RoomPlanRoomDTO[]; results: HkRowResult[]; }

/** Thứ tự năm giá trị trong menu / hàng nút (R-05-03-14). */
export const HK_VALUES: readonly number[] = HK_QUICK_ORDER;

/** Khoá tên trạng thái buồng phòng (0..4) ở i18n `room-plan.tile.<khoá>` (Bẩn · Đang dọn · Sạch · Đã kiểm · Không làm phiền). */
export const HK_NAME_KEYS: readonly string[] = ['dirty', 'cleaning', 'clean', 'inspected', 'doNotDisturb'];

/**
 * Hàm làm gì: phòng có sửa được buồng phòng không — thiếu quyền `Housekeeping/Update` ⇒ khoá; phòng NGOÀI tập cho thuê ⇒ khoá (R-05-03-6). Phòng đang ở / đã đặt / hỏng / sắp trả vẫn sửa được (R-05-03-8).
 * @param room phòng; @param hasPermission có quyền cập nhật buồng phòng.
 * @returns `{ ok, reason }` (thiếu quyền được xét trước). Tác dụng phụ: không.
 */
export function canEditHousekeeping(room: Pick<RoomPlanRoomDTO, 'outOfSetReason'> & Partial<Pick<RoomPlanRoomDTO, 'status' | 'displayStatus'>>, hasPermission: boolean): HkEditability {
  if (!hasPermission) return { ok: false, reason: 'noPermission' };
  if (room.outOfSetReason !== null && room.outOfSetReason !== undefined) return { ok: false, reason: 'outOfSet' };
  // Phòng Hỏng: ô / dòng KHÔNG hiện huy hiệu + nút buồng phòng — đổi ở hộp chi tiết (dev mặc định chờ chốt Q1).
  if (room.status === 3 || room.displayStatus === 0) return { ok: false, reason: 'outOfOrder' };
  return { ok: true, reason: '' };
}

/**
 * Hàm làm gì: trạng thái HIỂN THỊ sau khi đổi buồng phòng — phòng trống (hiển thị ≥ 4) đi theo buồng phòng mới; Đang ở / Đã đặt / Hỏng / Sắp trả giữ nguyên (chỉ nhãn buồng phòng đổi).
 * @param room phòng hiện tại; @param target trạng thái buồng phòng mới (0–4).
 * @returns trạng thái hiển thị mới. Tác dụng phụ: không.
 */
export function displayAfterHousekeeping(room: Pick<RoomPlanRoomDTO, 'displayStatus'>, target: number): number {
  return room.displayStatus >= HK_DISPLAY_BASE ? HK_DISPLAY_BASE + target : room.displayStatus;
}

/**
 * Hàm làm gì: «Cần dọn gấp» sau khi đổi (suy ra, không sửa tay — R-05-02-19): phòng không Hỏng, có đơn nhận hôm nay, và Sắp trả hoặc buồng phòng Bẩn. Chỉ tính lại khi THẬT SỰ đổi giá trị.
 * @param room phòng hiện tại; @param target buồng phòng mới.
 * @returns cờ mới. Tác dụng phụ: không.
 */
export function urgentAfterHousekeeping(room: Pick<RoomPlanRoomDTO, 'status' | 'arrivalToday' | 'urgentClean' | 'housekeepingStatus'>, target: number): boolean {
  if (target === room.housekeepingStatus) return room.urgentClean;
  return room.status !== 3 && room.arrivalToday && (room.status === 4 || target === HK_DIRTY);
}

/**
 * Hàm làm gì: bản phòng MỚI sau khi đổi buồng phòng (không sửa phòng gốc): trạng thái buồng phòng, trạng thái hiển thị, «Cần dọn gấp».
 * @param room phòng hiện tại; @param target buồng phòng mới.
 * @returns phòng mới; cùng tham chiếu `room` khi giá trị không đổi. Tác dụng phụ: không.
 */
export function roomAfterHousekeeping(room: RoomPlanRoomDTO, target: number): RoomPlanRoomDTO {
  if (room.housekeepingStatus === target) return room;
  return { ...room, housekeepingStatus: target, displayStatus: displayAfterHousekeeping(room, target), urgentClean: urgentAfterHousekeeping(room, target) };
}

/**
 * Hàm làm gì: đổi buồng phòng cho nhiều phòng (một phòng = `ids` một phần tử) — kết quả TỪNG phòng theo thứ tự `ids`: «done» (đã đổi), «skipped» (đã đúng giá trị = «Không có thay đổi»; ngoài tập cho thuê = «Phòng ngoài tập cho thuê»), «error» (mã lỗi giả lập `errors[roomId]`, hoặc NOT_FOUND khi không có phòng).
 * @param rooms mọi phòng đang biết (trong và ngoài tập); @param ids mã phòng cần đổi; @param target buồng phòng mới; @param errors lỗi giả lập theo mã phòng (phòng lỗi KHÔNG đổi).
 * @returns `{ rooms, results }`: `rooms` là mảng mới, chỉ phòng `done` bị thay (còn lại giữ tham chiếu). Tác dụng phụ: không.
 */
export function applyHousekeeping(rooms: readonly RoomPlanRoomDTO[], ids: readonly number[], target: number, errors: Readonly<Record<number, HkErrorCode>> = {}): HkApplyResult {
  const byId = new Map(rooms.map((r) => [r.id, r]));
  const changed = new Map<number, RoomPlanRoomDTO>();
  const results: HkRowResult[] = [];
  for (const id of ids) {
    const room = byId.get(id);
    if (!room) {
      results.push({ roomId: id, code: String(id), outcome: 'error', skipReason: '', errorCode: 'NOT_FOUND', from: target, to: target });
      continue;
    }
    const base = { roomId: id, code: room.code, from: room.housekeepingStatus, to: room.housekeepingStatus };
    if (room.outOfSetReason !== null && room.outOfSetReason !== undefined) {
      results.push({ ...base, outcome: 'skipped', skipReason: 'outOfSet', errorCode: '' });
    } else if (room.housekeepingStatus === target) {
      results.push({ ...base, outcome: 'skipped', skipReason: 'noChange', errorCode: '' });
    } else if (errors[id]) {
      results.push({ ...base, outcome: 'error', skipReason: '', errorCode: errors[id] });
    } else {
      changed.set(id, roomAfterHousekeeping(room, target));
      results.push({ ...base, to: target, outcome: 'done', skipReason: '', errorCode: '' });
    }
  }
  return { rooms: changed.size ? rooms.map((r) => changed.get(r.id) ?? r) : [...rooms], results };
}

/**
 * Hàm làm gì: ba tổng của kết quả lô (đã xử lý / bỏ qua / lỗi) + tổng số dòng.
 * @param results kết quả từng phòng.
 * @returns các tổng. Tác dụng phụ: không.
 */
export function summarizeHousekeeping(results: readonly HkRowResult[]): HkSummary {
  const count = (o: HkOutcome) => results.filter((r) => r.outcome === o).length;
  return { total: results.length, done: count('done'), skipped: count('skipped'), error: count('error') };
}

/**
 * Hàm làm gì: dựng các dòng «CHƯA XỬ LÝ (ERR-DAY)» cho những phòng lô chưa gửi vì ngày hệ thống đã đổi giữa chừng (phòng không có trong kho ⇒ NOT_FOUND).
 * @param rooms mọi phòng đang biết; @param ids mã phòng chưa xử lý (đúng thứ tự). @returns các dòng `pending` (giá trị buồng phòng giữ nguyên). Tác dụng phụ: không.
 */
export function pendingRows(rooms: readonly RoomPlanRoomDTO[], ids: readonly number[]): HkRowResult[] {
  const byId = new Map(rooms.map((r) => [r.id, r]));
  return ids.map((id): HkRowResult => {
    const r = byId.get(id);
    return { roomId: id, code: r?.code ?? String(id), outcome: 'pending', skipReason: '', errorCode: 'ERR-DAY', from: r?.housekeepingStatus ?? 0, to: r?.housekeepingStatus ?? 0 };
  });
}

/**
 * Hàm làm gì: mã phòng của các dòng CHƯA XỬ LÝ — để «Tiếp tục» chỉ gửi những dòng này.
 * @param results kết quả từng phòng. @returns mã phòng theo thứ tự dòng. Tác dụng phụ: không.
 */
export function pendingRoomIds(results: readonly HkRowResult[]): number[] {
  return results.filter((r) => r.outcome === 'pending').map((r) => r.roomId);
}

/**
 * Hàm làm gì: mã phòng của các dòng LỖI — để «Thử lại dòng lỗi» chỉ gửi lại những dòng này.
 * @param results kết quả từng phòng.
 * @returns mã phòng theo thứ tự dòng. Tác dụng phụ: không.
 */
export function errorRoomIds(results: readonly HkRowResult[]): number[] {
  return results.filter((r) => r.outcome === 'error').map((r) => r.roomId);
}

/**
 * Hàm làm gì: gộp kết quả thử lại vào kết quả cũ — dòng cùng mã phòng được thay đúng chỗ, thứ tự giữ nguyên.
 * @param previous kết quả lần trước; @param retry kết quả lần thử lại.
 * @returns kết quả hợp nhất. Tác dụng phụ: không.
 */
export function mergeHousekeepingResults(previous: readonly HkRowResult[], retry: readonly HkRowResult[]): HkRowResult[] {
  const next = new Map(retry.map((r) => [r.roomId, r]));
  return previous.map((r) => next.get(r.roomId) ?? r);
}

/**
 * Hàm làm gì: số đếm sau khi MỘT phòng đổi buồng phòng — giảm ô cũ, tăng ô mới, cộng / trừ «Cần dọn gấp» (số đếm chip cập nhật ngay, không chờ máy chủ). Ô trạng thái nền và Tổng không đổi.
 * @param counts số đếm hiện tại; @param before phòng trước khi đổi; @param after phòng sau khi đổi.
 * @returns số đếm MỚI (cùng tham chiếu khi không đổi). Tác dụng phụ: không.
 */
export function countsAfterHousekeeping(counts: RoomPlanCountsDTO, before: RoomPlanRoomDTO, after: RoomPlanRoomDTO): RoomPlanCountsDTO {
  if (before.housekeepingStatus === after.housekeepingStatus && before.urgentClean === after.urgentClean) return counts;
  // Phòng Hỏng không vào chip buồng phòng (hàm đếm chung `countRooms`) — đổi buồng phòng của phòng Hỏng KHÔNG đổi số chip (ui-review R-02).
  if (before.status === 3 || before.displayStatus === 0) return counts;
  const next: RoomPlanCountsDTO = { ...counts };
  const slot = (hk: number): keyof RoomPlanCountsDTO | null => ({ [HK_DIRTY]: 'dirty', [HK_CLEANING]: 'cleaning', [HK_CLEAN]: 'clean', [HK_INSPECTED]: 'inspected', [HK_DND]: 'doNotDisturb' } as Record<number, keyof RoomPlanCountsDTO>)[hk] ?? null;
  const from = slot(before.housekeepingStatus);
  const to = slot(after.housekeepingStatus);
  if (from && to && from !== to) { next[from] = Math.max(0, next[from] - 1); next[to] = next[to] + 1; }
  if (before.urgentClean !== after.urgentClean) next.urgentClean = Math.max(0, next.urgentClean + (after.urgentClean ? 1 : -1));
  return next;
}

/**
 * Hàm làm gì: trạng thái buồng phòng có trong năm giá trị hợp lệ không (lọc đầu vào trước khi ghi).
 * @param value giá trị.
 * @returns true nếu hợp lệ. Tác dụng phụ: không.
 */
export function isHousekeepingValue(value: number): boolean {
  return HK_VALUES.includes(value);
}
