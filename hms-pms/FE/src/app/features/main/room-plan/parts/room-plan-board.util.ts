// room-plan-board.util.ts — HÀM THUẦN của thân «Bảng phòng» (lượt 2 bản mẫu — dev góp ý #6 / #7: «room rack» ĐẶC, mỗi tầng MỘT dòng, ô phòng tô MÀU theo trạng thái):
// cờ nhỏ của ô (icon + tooltip + aria — không chỉ màu), dòng cuối «người đặt · đối tác» HOẶC ghi chú, chú thích ghi chú, lớp nhãn / pill lõi cho bảng gọn (M4 STUB).
// Không Angular / DOM: chỉ `import type` + import tương đối (bộ nạp test node). Test node: scripts/tests/room-plan-board.util.test.mjs.

import type { RoomPlanRoomDTO } from '../room-plan.model';

/** Mã một cờ của ô phòng (thứ tự đọc cố định). */
export type BoardFlagId = 'arrival' | 'urgent' | 'reassign' | 'block' | 'overdue' | 'note';

/** Một cờ nhỏ của phòng: icon Material + tông (màu icon) + khoá i18n (tooltip + aria-label — không chỉ màu). Cờ `note` lấy chú thích từ {@link noteTip}. */
export interface BoardFlag { id: BoardFlagId; icon: string; tone: 'info' | 'warn' | 'error' | 'muted'; key: string; }

/** Hàm dịch mà các hàm ghép chữ nhận vào (component truyền `translate.instant`) — giữ tệp này thuần. */
export type BoardTranslate = (key: string, params?: Record<string, unknown>) => string;

/**
 * Hàm làm gì: lớp nhãn nhỏ lõi (`.g-badge` + biến thể) của một tông — lõi không có `g-badge--muted` ⇒ tông muted dùng `.g-badge` trơn (trung tính).
 * @param tone tông.
 * @returns chuỗi lớp. Tác dụng phụ: không.
 */
export function badgeClass(tone: string): string {
  return tone === 'muted' ? 'g-badge' : `g-badge g-badge--${tone}`;
}

/**
 * Hàm làm gì: lớp pill trạng thái lõi (`.g-status` + biến thể). Lõi KHÔNG có `g-status--muted` ⇒ tông muted dùng `.g-status` trơn (trung tính).
 * @param tone tông của `displayTone`.
 * @returns chuỗi lớp. Tác dụng phụ: không.
 */
export function statusPillClass(tone: string): string {
  return tone === 'muted' ? 'g-status' : `g-status g-status--${tone}`;
}

/**
 * Hàm làm gì: phòng có ghi chú không (ghi chú nâng cao HOẶC ghi chú buồng phòng).
 * @param room phòng.
 * @returns true khi có. Tác dụng phụ: không.
 */
export function hasAnyNote(room: RoomPlanRoomDTO): boolean {
  return room.hasHousekeepingNote || (room.advancedNoteNames?.length ?? 0) > 0;
}

/**
 * Hàm làm gì: các CỜ của một phòng theo thứ tự đọc (dev góp ý #7): Đến hôm nay · Cần dọn gấp · Cần xếp lại · Khoá (loại) · Quá hạn · Có ghi chú.
 * @param room phòng.
 * @returns danh sách cờ (rỗng ⇒ không cờ). Tác dụng phụ: không.
 */
export function boardFlags(room: RoomPlanRoomDTO): BoardFlag[] {
  const out: BoardFlag[] = [];
  if (room.arrivalToday) out.push({ id: 'arrival', icon: 'login', tone: 'info', key: 'room-plan.arrivalToday' });
  if (room.urgentClean) out.push({ id: 'urgent', icon: 'priority_high', tone: 'warn', key: 'room-plan.urgentClean' });
  if (room.needsReassign) out.push({ id: 'reassign', icon: 'warning', tone: 'warn', key: 'room-plan.needsReassign' });
  if (room.blockType !== null && room.blockType !== undefined) {
    out.push({ id: 'block', icon: 'block', tone: 'error', key: room.blockType === 1 ? 'room-plan.blockType.outOfService' : 'room-plan.blockType.outOfOrder' });
  }
  if (room.blockOverdue) out.push({ id: 'overdue', icon: 'event_busy', tone: 'error', key: 'room-plan.blockOverdue' });
  if (hasAnyNote(room)) out.push({ id: 'note', icon: 'sticky_note_2', tone: 'muted', key: 'room-plan.noteMark' });
  return out;
}

/**
 * Hàm làm gì: chú thích ghi chú của phòng — «Ghi chú: A, B» (ghi chú nâng cao) + «Có ghi chú buồng phòng» (DTO chỉ có cờ, KHÔNG có nội dung — GAP), mỗi phần một dòng.
 * @param room phòng; @param t hàm dịch.
 * @returns chữ nhiều dòng ('' khi không có ghi chú). Tác dụng phụ: không.
 */
export function noteTip(room: RoomPlanRoomDTO, t: BoardTranslate): string {
  const names = room.advancedNoteNames ?? [];
  return [names.length ? t('room-plan.board.notes', { list: names.join(', ') }) : '', room.hasHousekeepingNote ? t('room-plan.hasNote') : '']
    .filter((x) => !!x).join('\n');
}

/**
 * Hàm làm gì: «người đặt · đối tác» của phòng (bỏ phần trống). DTO không có tên khách lưu trú của phòng ⇒ dùng người đặt của đơn đang quyết định trạng thái.
 * @param room phòng.
 * @returns chữ ('' khi không có). Tác dụng phụ: không.
 */
export function cardWho(room: RoomPlanRoomDTO): string {
  return [room.decidingOrdererName, room.decidingPartnerName].map((x) => (x ?? '').trim()).filter((x) => !!x).join(' · ');
}

/**
 * Hàm làm gì: dòng CUỐI của ô phòng — người đặt (· đối tác) nếu có; không có ⇒ ghi chú nâng cao; không có ⇒ «Có ghi chú buồng phòng»; không gì ⇒ ''.
 * @param room phòng; @param t hàm dịch.
 * @returns `{ text, note }` — `note` = dòng là ghi chú (vẽ nghiêng / mờ). Tác dụng phụ: không.
 */
export function tileLine(room: RoomPlanRoomDTO, t: BoardTranslate): { text: string; note: boolean } {
  const who = cardWho(room);
  if (who) return { text: who, note: false };
  const names = room.advancedNoteNames ?? [];
  if (names.length) return { text: names.join(' · '), note: true };
  if (room.hasHousekeepingNote) return { text: t('room-plan.hasNote'), note: true };
  return { text: '', note: false };
}

/**
 * Hàm làm gì: các dòng chữ về KHOÁ của phòng Hỏng cho tooltip + aria (ui-review R-12 / R-23): loại khoá («Hỏng tạm thời» / «Ngừng phục vụ») · lý do · «Quá hạn dự kiến» khi quá hạn.
 * @param room phòng; @param t hàm dịch. @returns các dòng (rỗng khi phòng không bị khoá). Tác dụng phụ: không.
 */
export function blockLines(room: RoomPlanRoomDTO, t: BoardTranslate): string[] {
  if (room.blockType === null || room.blockType === undefined) return [];
  const type = t(room.blockType === 1 ? 'room-plan.blockType.outOfService' : 'room-plan.blockType.outOfOrder');
  return [type, (room.blockReason ?? '').trim(), room.blockOverdue ? t('room-plan.blockOverdue') : ''].filter((x) => !!x);
}

/**
 * Hàm làm gì: tooltip + tên truy cập của MỘT ô phòng với MỘT bộ tên buồng phòng (ui-review R-12 / R-20 / R-23): phòng TRỐNG đã mang buồng phòng trong tên trạng thái ⇒ KHÔNG nối thêm
 * (hết «Bẩn · Bẩn»); phòng Đang ở / Đã đặt / Sắp trả nối «· Sạch / Bẩn …» (đúng chữ ô hiện) cả ở tooltip lẫn aria; phòng Hỏng thay buồng phòng bằng loại khoá + lý do + «Quá hạn dự kiến».
 * @param p `room` phòng, `status` tên trạng thái hiển thị, `hk` tên buồng phòng (cùng bộ với chip), `vacant` phòng trống, `out` phòng Hỏng, `line` dòng người đặt / ghi chú, `noteLine` dòng là ghi chú,
 * `notes` chú thích ghi chú, `flagTexts` chữ các cờ (không gồm cờ ghi chú), `t` hàm dịch. @returns `{ tip, aria }`. Tác dụng phụ: không.
 */
export function tileTexts(p: {
  room: RoomPlanRoomDTO; status: string; hk: string; vacant: boolean; out: boolean; line: string; noteLine: boolean; notes: string; flagTexts: string[]; t: BoardTranslate;
}): { tip: string; aria: string } {
  const lock = p.out ? blockLines(p.room, p.t) : [];
  const stateLine = p.out || p.vacant ? p.status : `${p.status} · ${p.hk}`;
  const tip = [`${p.room.code} · ${p.room.roomTypeName ?? ''}`, stateLine, ...lock, p.noteLine ? '' : p.line, p.notes].filter((x) => !!x).join('\n');
  const flags = p.out ? p.flagTexts.filter((f) => !lock.includes(f)) : p.flagTexts;
  const aria = [p.t('room-plan.board.cardAria', { room: p.room.code, status: p.out || p.vacant ? p.status : `${p.status}, ${p.hk}` }), ...lock, p.line, ...flags, p.notes ? p.t('room-plan.noteMark') : '']
    .filter((x) => !!x).join(', ');
  return { tip, aria };
}
