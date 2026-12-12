// reservation.all-rooms.util.ts — HÀM THUẦN của cửa sổ «Check-in toàn đơn» / «Check-out toàn đơn» (dev CHỐT 2026-12-11, decisions #141): phòng nào được xét, phòng làm được / chưa được và VÌ SAO
// (nhóm lý do theo MÃ chặn của máy chủ + câu của máy chủ), cách gỡ. Không thêm luật mới ở giao diện: mức và lý do lấy từ BatchPreview. Không gọi API, không Angular — test node.
import { RESERVATION_STATUS, ReservationRoomDTO } from './reservation.model';
import { BATCH_LEVEL, BATCH_OP, BatchOp, BatchPreviewDTO } from './reservation.batch.model';

/** Cách gỡ một phòng chưa làm được (nút ở cột «Xử lý»). */
export type AllRoomsFix = 'guest' | 'doc' | 'assign' | 'reassign' | 'folio' | 'date' | 'hold';

/** Mã chặn của máy chủ ⇒ nhóm lý do (khoá i18n `reservation.allRooms.group.<key>`) + cách gỡ. Mã lạ ⇒ nhóm `other`, không nút. */
const BLOCKS: Record<string, { group: string; fix: AllRoomsFix | null }> = {
  THIEU_KHACH: { group: 'noGuest', fix: 'guest' },
  THIEU_GIAY_TO: { group: 'noDocument', fix: 'doc' },
  ROOM_REQUIRED: { group: 'noRoom', fix: 'assign' },
  ROOM_UNUSABLE: { group: 'roomUnusable', fix: 'reassign' },
  CHECKIN_DATE_MISMATCH: { group: 'dateMismatch', fix: 'date' },
  THIEU_GAN_TIEN_PHONG: { group: 'noRoomCharge', fix: null },
  DON_TAM_GIU: { group: 'hold', fix: 'hold' },
  NO_SYSTEM_DATE: { group: 'noSystemDate', fix: null },
  FOLIO_CHUA_TAT_TOAN: { group: 'folio', fix: 'folio' },
  FOLIO_CHUNG_CHUA_TAT_TOAN: { group: 'folio', fix: 'folio' },
  RETURN_DATE_PAST: { group: 'returnPast', fix: 'date' },
  SHORTEN_FORBIDDEN: { group: 'shorten', fix: null },
  ACTUAL_BEFORE_CHECKIN: { group: 'beforeCheckIn', fix: null },
};

/** Nhóm của phòng làm được và của phòng còn Booked khi Check-out. */
export const ALL_ROOMS_READY = 'ready';
export const ALL_ROOMS_NOT_IN = 'notCheckedIn';
/** Máy chủ chặn CHỈ vì chọn hết thì đơn không còn phòng mở mà Folio chung còn số dư. */
const LAST_ROOM_CODE = 'FOLIO_CHUNG_CHUA_TAT_TOAN';

/** Một dòng của bảng. `reason` = câu máy chủ (phòng chặn) hoặc cảnh báo (phòng làm được); rỗng ⇒ không có dòng phụ. */
export interface AllRoomsRow {
  id: number; room: ReservationRoomDTO; ok: boolean; group: string; reason: string; fix: AllRoomsFix | null;
  /** Cảnh báo của phòng làm được, MỖI CÂU MỘT PHẦN TỬ (vẽ mỗi câu một dòng); `reason` là bản ghép của chúng. */
  warnings: string[];
  /** Khác rỗng = phòng trả được nếu GIỮ LẠI một phòng khác; chọn hết thì vướng câu này. */
  allOut: string;
}

/** Phòng-đơn được XÉT: Check-in = Booked · Check-out = In-house và cả phòng còn Booked (chính nó là lý do đơn chưa trả hết được). Giữ thứ tự của đơn. */
export function allRoomsTargets(op: BatchOp, rooms: readonly ReservationRoomDTO[]): ReservationRoomDTO[] {
  return rooms.filter((r) => op === BATCH_OP.CheckIn ? r.status === RESERVATION_STATUS.Booked
    : r.status === RESERVATION_STATUS.Checkin || r.status === RESERVATION_STATUS.Booked);
}

/** Id gửi xem trước: chỉ phòng đúng trạng thái đầu vào của thao tác (Check-in: Booked · Check-out: In-house), tăng dần. */
export function allRoomsPreviewIds(op: BatchOp, targets: readonly ReservationRoomDTO[]): number[] {
  const want = op === BATCH_OP.CheckIn ? RESERVATION_STATUS.Booked : RESERVATION_STATUS.Checkin;
  return targets.filter((r) => r.status === want).map((r) => r.id).sort((a, b) => a - b);
}

/**
 * Dòng bảng từ bản xem trước: mức Hợp lệ / Cảnh báo ⇒ làm được (kèm cảnh báo); Chặn / Bỏ qua / thiếu dòng ⇒ chưa được, ghi nhóm lý do + câu máy chủ.
 * Check-out: phòng còn Booked không gửi xem trước — dòng «Chưa Check-in».
 */
export function allRoomsRows(op: BatchOp, targets: readonly ReservationRoomDTO[], preview: Pick<BatchPreviewDTO, 'rows'> | null): AllRoomsRow[] {
  const byId = new Map((preview?.rows ?? []).map((r) => [r.reservationRoomId, r] as const));
  const rows = targets.map((room): AllRoomsRow => {
    if (op === BATCH_OP.CheckOut && room.status === RESERVATION_STATUS.Booked) return { id: room.id, room, ok: false, group: ALL_ROOMS_NOT_IN, reason: '', warnings: [], fix: null, allOut: '' };
    const row = byId.get(room.id);
    if (row && (row.level === BATCH_LEVEL.Valid || row.level === BATCH_LEVEL.Warning)) {
      return { id: room.id, room, ok: true, group: ALL_ROOMS_READY, reason: row.warnings.join(' · '), warnings: row.warnings, fix: null, allOut: '' };
    }
    const block = BLOCKS[row?.code ?? ''];
    return { id: room.id, room, ok: false, group: block?.group ?? 'other', reason: row?.message ?? '', warnings: [], fix: block?.fix ?? null, allOut: '' };
  });
  // Còn phòng khác làm được ⇒ phòng «chỉ chặn khi chọn hết» vẫn tick được (máy chủ gắn nó lên một phòng bất kỳ theo thứ tự — không khoá cứng phòng đó)
  if (!rows.some((r) => r.ok)) return rows;
  return rows.map((r) => {
    const row = byId.get(r.id);
    if (r.ok || row?.code !== LAST_ROOM_CODE) return r;
    return { ...r, ok: true, group: ALL_ROOMS_READY, reason: row.warnings.join(' · '), warnings: row.warnings, allOut: row.message ?? '' };
  });
}

/** Id phòng làm được. */
export function allRoomsReadyIds(rows: readonly AllRoomsRow[]): number[] { return rows.filter((r) => r.ok).map((r) => r.id); }

/**
 * Giữ lựa chọn qua một lượt xem trước lại: phòng đã tick mà vẫn làm được ⇒ giữ; phòng MỚI làm được ⇒ tick; phòng người dùng đã bỏ tick ⇒ vẫn bỏ.
 * `previous` null (lượt đầu) ⇒ tick mọi phòng làm được. Phòng «chỉ chặn khi chọn hết» không tự tick (để các phòng còn lại chạy được ngay).
 */
export function allRoomsSelection(rows: readonly AllRoomsRow[], previous: { ready: ReadonlySet<number>; selected: ReadonlySet<number> } | null): Set<number> {
  const ready = rows.filter((r) => r.ok);
  if (!previous) return new Set(ready.filter((r) => !r.allOut).map((r) => r.id));
  return new Set(ready.filter((r) => previous.selected.has(r.id) || (!r.allOut && !previous.ready.has(r.id))).map((r) => r.id));
}

/** Đang tick HẾT mà có phòng «chỉ chặn khi chọn hết» ⇒ câu vướng (khoá nút chạy); ngược lại rỗng. */
export function allRoomsAllOut(rows: readonly AllRoomsRow[], selected: ReadonlySet<number>): string {
  const ready = rows.filter((r) => r.ok);
  return ready.every((r) => selected.has(r.id)) ? ready.find((r) => r.allOut)?.allOut ?? '' : '';
}

/** Số phòng đang tick có cảnh báo (ô «Tôi đã đọc» + lý do chung chỉ tính trên phòng đang tick). */
export function allRoomsWarned(rows: readonly AllRoomsRow[], selected: ReadonlySet<number>): number {
  return rows.filter((r) => r.ok && !!r.reason && selected.has(r.id)).length;
}

/** Id gửi lệnh Chạy: CHỈ phòng làm được và đang tick, tăng dần. */
export function allRoomsRunIds(rows: readonly AllRoomsRow[], selected: ReadonlySet<number>): number[] {
  return rows.filter((r) => r.ok && selected.has(r.id)).map((r) => r.id).sort((a, b) => a - b);
}

/** Các nhóm theo thứ tự chip: làm được trước, rồi từng lý do theo thứ tự xuất hiện; kèm số phòng. */
export function allRoomsGroups(rows: readonly AllRoomsRow[]): { group: string; count: number }[] {
  const order = [ALL_ROOMS_READY, ...new Set(rows.filter((r) => !r.ok).map((r) => r.group))];
  return order.map((group) => ({ group, count: rows.filter((r) => r.group === group).length }));
}
