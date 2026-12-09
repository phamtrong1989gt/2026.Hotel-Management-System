// reservation.util.ts — hàm THUẦN của module Đặt phòng (đợt 1): kiểm ô lọc, dựng tham số / lệnh, điều kiện hiện nút, tính khung ngày / tồn, kết cục lệnh ghi. Có test node (reservation-util.test.mjs).
import { isSameDuplicate, type RequestAttempt } from '../../shared/request-intent.util';
import {
  AssignRoomPayload, CheckInPayload, RESERVATION_KEYWORD_MAX, RESERVATION_KEYWORD_MIN, RESERVATION_MAX_RANGE_DAYS, RESERVATION_STATUS, RESERVATION_STATUS_KEYS, ReservationRoomDTO,
} from './reservation.model';

export const RESERVATION_CODES = { Dup: 'ERR-DUP', State: 'ERR-STATE', Busy: 'ERR-BUSY', Day: 'ERR-DAY', Room: 'ERR-ROOM', Limit: 'ERR-LIMIT' } as const;

/** Ô Tìm kiếm: chỉ tìm khi từ 2 ký tự sau khi cắt (R-06-01-5); đúng 1 ký tự ⇒ chưa tìm (null), danh sách giữ nguyên; quá 100 ⇒ lỗi. */
export function checkKeyword(raw: string | null | undefined): { keyword: string | null; error: 'tooLong' | null } {
  const text = (raw ?? '').trim();
  if (text.length > RESERVATION_KEYWORD_MAX) return { keyword: null, error: 'tooLong' };
  return { keyword: text.length >= RESERVATION_KEYWORD_MIN ? text : null, error: null };
}

/** Khoảng ngày yyyy-MM-dd: trống cả hai hoặc đủ hai đầu, không đảo, ≤ 366 ngày tính cả hai đầu (R-06-01-7). Trả khoá lỗi hoặc null. */
export function checkRange(from: string | null | undefined, to: string | null | undefined): 'incomplete' | 'reversed' | 'tooLong' | null {
  if (!from && !to) return null;
  if (!from || !to) return 'incomplete';
  const a = Date.parse(from + 'T00:00:00Z');
  const b = Date.parse(to + 'T00:00:00Z');
  if (Number.isNaN(a) || Number.isNaN(b)) return 'incomplete';
  if (b < a) return 'reversed';
  return Math.round((b - a) / 86400000) + 1 > RESERVATION_MAX_RANGE_DAYS ? 'tooLong' : null;
}

/** Khoá dịch của trạng thái đơn / phòng-đơn. */
export function statusKey(status: number | null | undefined): string {
  return RESERVATION_STATUS_KEYS[status ?? -1] ?? 'unknown';
}

/** Đơn chỉ xem khi không còn Booked / Checkin (R-06-01-12). */
export function isReadOnlyStatus(status: number): boolean {
  return status !== RESERVATION_STATUS.Booked && status !== RESERVATION_STATUS.Checkin;
}

/** Nút «Xếp phòng» chỉ trên phòng-đơn Booked (R-06-03-3). */
export function canAssign(room: Pick<ReservationRoomDTO, 'status'>, readOnly: boolean): boolean {
  return !readOnly && room.status === RESERVATION_STATUS.Booked;
}

/** Nút «Khách đã Check-in» chỉ trên phòng-đơn Booked (R-06-05-3). */
export function canCheckIn(room: Pick<ReservationRoomDTO, 'status'>, readOnly: boolean): boolean {
  return !readOnly && room.status === RESERVATION_STATUS.Booked;
}

/** Ghi / sửa khách chỉ ở phòng-đơn Booked hoặc Checkin (R-06-09-4). */
export function canManageGuests(room: Pick<ReservationRoomDTO, 'status'>, readOnly: boolean): boolean {
  return !readOnly && (room.status === RESERVATION_STATUS.Booked || room.status === RESERVATION_STATUS.Checkin);
}

/** Lệnh gán phòng: LUÔN gửi đủ ExpectedStatus (Booked) và ExpectedRoomId (trống khi gán lần đầu) — R-06-03-10. */
export function buildAssignPayload(room: Pick<ReservationRoomDTO, 'id' | 'roomId'>, roomId: number, requestId: string): AssignRoomPayload {
  return { reservationRoomId: room.id, roomId, expectedStatus: RESERVATION_STATUS.Booked, expectedRoomId: room.roomId ?? null, requestId };
}

/** Lệnh Check-in: LUÔN gửi đủ trường (kể cả bool acknowledgedWarnings và danh sách đồng ý), không bỏ trường nào (lessons #13). */
export function buildCheckInPayload(
  room: Pick<ReservationRoomDTO, 'id' | 'roomId'>, systemDate: string, acknowledgedWarnings: boolean, consentCustomerIds: number[], requestId: string, actualCheckInTime: string | null = null,
): CheckInPayload {
  return {
    reservationRoomId: room.id, expectedStatus: RESERVATION_STATUS.Booked, expectedRoomId: room.roomId ?? null, expectedDate: systemDate,
    acknowledgedWarnings, consentCustomerIds: [...new Set(consentCustomerIds)], actualCheckInTime, requestId,   // giờ nhận thực tế người dùng xác nhận (decisions #101)
  };
}

/** Dấu nội dung của một lệnh (bỏ requestId, khoá sắp ổn định) — mã chờ chỉ tái dùng khi dấu trùng (lessons #22). */
export function fingerprintOf(payload: object): string {
  const copy = { ...(payload as Record<string, unknown>) };
  delete copy['requestId'];
  // Dấu được GHI vào sessionStorage cùng lần chờ: lệnh mang họ tên / số giấy tờ / điện thoại / email / địa chỉ / ngày sinh ⇒ KHÔNG lưu nguyên văn, chỉ lưu BĂM (A-109, D90).
  return 'fp:' + hash53(JSON.stringify(Object.keys(copy).sort().map((k) => [k, copy[k] ?? null])));
}

/** Băm 53 bit (cyrb53) — đủ để phân biệt nội dung lệnh trong một lần chờ; KHÔNG dùng cho bảo mật. */
export function hash53(text: string): string {
  let h1 = 0xdeadbeef;
  let h2 = 0x41c6ce57;
  for (let i = 0; i < text.length; i++) {
    const ch = text.charCodeAt(i);
    h1 = Math.imul(h1 ^ ch, 2654435761);
    h2 = Math.imul(h2 ^ ch, 1597334677);
  }
  h1 = Math.imul(h1 ^ (h1 >>> 16), 2246822507) ^ Math.imul(h2 ^ (h2 >>> 13), 3266489909);
  h2 = Math.imul(h2 ^ (h2 >>> 16), 2246822507) ^ Math.imul(h1 ^ (h1 >>> 13), 3266489909);
  return (4294967296 * (2097151 & h2) + (h1 >>> 0)).toString(16).padStart(14, '0');
}

/** Kết quả CŨ (ERR-DUP) chỉ được coi là «đúng lần đang làm» khi mã do chính hộp gửi, cùng nội dung, lệnh không mang bí mật mới và bản ghi trả khớp lựa chọn (lessons #22). */
export function dupAccepted(attempt: RequestAttempt, itemMatches: boolean): boolean {
  return isSameDuplicate(attempt, false, itemMatches);
}

export type OutcomeKind = 'ok' | 'dup' | 'state' | 'busy' | 'day' | 'room' | 'field' | 'blocked' | 'other';

/** Phân loại phản hồi lệnh ghi: giữ hộp + giữ giá trị ở mọi lỗi; state / day ⇒ tải lại; room ⇒ chọn phòng khác. */
export function outcomeKind(ok: boolean, code: string, field: string): OutcomeKind {
  if (ok) return code === RESERVATION_CODES.Dup ? 'dup' : 'ok';
  if (code === RESERVATION_CODES.State) return 'state';
  if (code === RESERVATION_CODES.Busy) return 'busy';
  if (code === RESERVATION_CODES.Day) return 'day';
  if (code === RESERVATION_CODES.Room) return 'room';
  if (field) return 'field';
  return code ? 'blocked' : 'other';
}

/** Dừng sau mỗi await: màn đã huỷ, hộp «bỏ thay đổi» của lõi đang mở, hoặc khách sạn đổi giữa chừng (lessons #25). */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown, unsavedDialogOpen: boolean): boolean {
  return destroyed || unsavedDialogOpen || turnBefore !== turnNow;
}

/** Số đêm TÍNH RA (thuê ngày = số ngày giữa hai ngày; thuê giờ = 0), không lưu cột Nights (Q-63). */
export function nightsBetween(rentalType: number, checkIn: string, checkOut: string): number {
  if (rentalType !== 0) return 0;
  const a = Date.parse(checkIn.slice(0, 10) + 'T00:00:00Z');
  const b = Date.parse(checkOut.slice(0, 10) + 'T00:00:00Z');
  return Number.isNaN(a) || Number.isNaN(b) ? 0 : Math.max(Math.round((b - a) / 86400000), 0);
}

/** Khung ngày mặc định của form tạo đơn: nhận = ngày hệ thống + giờ chuẩn nhận, trả = +1 ngày + giờ chuẩn trả (R-06-02 luồng bước 1). */
export function defaultStay(systemDate: string, standardIn: string | null | undefined, standardOut: string | null | undefined): { checkIn: string; checkOut: string } {
  const day = Date.parse(systemDate.slice(0, 10) + 'T00:00:00Z');
  const next = new Date(day + 86400000).toISOString().slice(0, 10);
  return { checkIn: `${systemDate.slice(0, 10)}T${standardIn || '14:00'}`, checkOut: `${next}T${standardOut || '12:00'}` };
}

/** Cảnh báo mềm «Vượt N phòng trống» khi Count > Tồn (R-06-02-8); null khi không vượt. */
export function overbookCount(count: number, available: number): number | null {
  const over = count - available;
  return over > 0 ? over : null;
}

/** Tổng số phòng-đơn của đơn có vượt CF-10 không (R-06-02-4): đúng bằng CF-10 vẫn tạo được. */
export function exceedsRoomLimit(total: number, limit: number): boolean {
  return total > limit;
}
