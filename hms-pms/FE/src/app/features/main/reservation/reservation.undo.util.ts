// reservation.undo.util.ts — HÀM THUẦN của hoàn tác MỘT phòng-đơn (ĐỢT 3, A-127; F-06-10 / F-06-14 / F-06-15): loại theo trạng thái, mục hiện khi cùng ngày hệ thống (R-06-10-22, R-06-14-22,
// R-06-15-22 — KHÔNG ẩn theo CF-48, máy chủ báo QUA_THOI_HAN_HOAN_TAC), thân lệnh đủ trường, lỗi đầu tiên khoá nút Xác nhận. Không gọi BE, không Angular (test node: reservation-undo.test.mjs).
import { RESERVATION_STATUS } from './reservation.model';
import type { ReservationUndoKind, ReservationUndoPrecheckDTO, UndoRoomPayload } from './reservation.undo.model';

/** Lý do hoàn tác tối đa 500 ký tự (R-06-10-6, R-06-14-4, R-06-15-4). */
export const RESERVATION_UNDO_REASON_MAX = 500;

/** Loại hoàn tác theo trạng thái phòng-đơn: Checkin ⇒ UndoCheckIn, Checkout ⇒ UndoCheckOut, Cancel / NoShow ⇒ UndoCancel; Booked ⇒ null. */
export function undoKindOf(status: number): ReservationUndoKind | null {
  if (status === RESERVATION_STATUS.Checkin) return 'UndoCheckIn';
  if (status === RESERVATION_STATUS.Checkout) return 'UndoCheckOut';
  if (status === RESERVATION_STATUS.Cancel || status === RESERVATION_STATUS.NoShow) return 'UndoCancel';
  return null;
}

/** Phần ngày `yyyy-MM-dd` của chuỗi ngày / giờ; không hợp lệ ⇒ null. */
export function undoDay(value: string | null | undefined): string | null {
  return typeof value === 'string' && /^\d{4}-\d{2}-\d{2}/.test(value) ? value.slice(0, 10) : null;
}

/**
 * Mục hoàn tác hiện ở dòng phòng-đơn: có loại hoàn tác + `StatusDateSystem` bằng ngày hệ thống đã đọc. Chưa biết ngày hệ thống ⇒ ẩn (fail-closed).
 * KHÔNG xét «hộp chỉ đọc»: hoàn tác Check-out / Huỷ là ngoại lệ mở được ở hộp đơn chỉ đọc (BR-M06-016); quyền kiểm riêng ở component.
 */
export function canUndo(room: { status: number; statusDateSystem?: string | null }, systemDate: string | null | undefined): ReservationUndoKind | null {
  const kind = undoKindOf(room.status);
  const today = undoDay(systemDate);
  return kind && today && undoDay(room.statusDateSystem) === today ? kind : null;
}

/** Cắt khoảng trắng; rỗng ⇒ null. */
function clean(value: unknown): string | null {
  const text = typeof value === 'string' ? value.trim() : '';
  return text.length > 0 ? text : null;
}

/** Thân lệnh hoàn tác LUÔN đủ trường: trạng thái / phòng / ngày hệ thống của bản đọc (Expected*), lý do đã cắt khoảng trắng. */
export function buildUndo(pre: Pick<ReservationUndoPrecheckDTO, 'reservationRoomId' | 'status' | 'expectedRoomId' | 'systemDate'>, reason: unknown, requestId: string): UndoRoomPayload {
  return {
    reservationRoomId: pre.reservationRoomId, expectedStatus: pre.status, expectedRoomId: pre.expectedRoomId ?? null, expectedDate: undoDay(pre.systemDate),
    reason: clean(reason), requestId,
  };
}

/**
 * Vướng nghiệp vụ KHÔNG thuộc ô (khoá nút Xác nhận hoàn tác) hoặc null: chưa nạp · vướng chặn đã biết · chưa có ngày hệ thống · không còn cùng ngày.
 * Lỗi ô Lý do KHÔNG ở đây — validator của ô (Validate = CHỈ lõi, UL31).
 */
export function undoBlockKey(pre: ReservationUndoPrecheckDTO | null, loading: boolean): 'loading' | 'blocked' | 'noSystemDate' | 'notToday' | null {
  if (loading || !pre) return 'loading';
  if (pre.blockCode) return 'blocked';
  if (!undoDay(pre.systemDate)) return 'noSystemDate';
  if (!pre.available) return 'notToday';
  return null;
}

/** Kết quả trả về khớp lần đang làm (điều kiện để ERR-DUP được coi là thành công — lessons #22): đúng phòng-đơn và đã sang trạng thái đích của loại hoàn tác. */
export function undoMatches(kind: string, reservationRoomId: number, saved: { reservationRoomId?: number; status?: number } | null): boolean {
  const target = kind === 'UndoCheckOut' ? RESERVATION_STATUS.Checkin : RESERVATION_STATUS.Booked;
  return !!saved && saved.reservationRoomId === reservationRoomId && saved.status === target;
}
