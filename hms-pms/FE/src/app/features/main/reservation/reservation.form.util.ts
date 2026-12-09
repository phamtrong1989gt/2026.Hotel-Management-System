// reservation.form.util.ts — hàm THUẦN của form TẠO ĐƠN (F-06-02), khách trong phòng (F-06-09) và xuất (F-06-01): kiểm đầu vào cùng luật máy chủ, dựng lệnh LUÔN đủ trường, cận giờ khách, tổng tiền tham khảo.
// Có test node (reservation-form.test.mjs). Máy chủ vẫn kiểm lại tất cả (kể cả gọi thẳng API).
import {
  AddGuestPayload, AddNewGuestPayload, CreateReservationLinePayload, CreateReservationPayload, ExportRoomsPayload, RemoveGuestPayload, ToggleNoIdPayload, UpdateGuestTimePayload,
} from './reservation.command.model';
import { RESERVATION_STATUS } from './reservation.model';

const PHONE_CHARS = /^[0-9+ \-.()]+$/;
const MAX_PRICE = 9_999_999_999_999;

/** Chuỗi cắt hai đầu; trống ⇒ null. */
export function cleaned(value: unknown): string | null {
  if (typeof value !== 'string') return null;
  const text = value.trim();
  return text === '' ? null : text;
}

/** Điện thoại người đặt: chỉ chữ số, +, dấu cách, gạch ngang, chấm, ngoặc; ≤ 20; sau chuẩn hoá chỉ còn chữ số (R-06-02-19). Trống ⇒ hợp lệ. */
export function phoneError(value: unknown): boolean {
  const text = cleaned(value);
  if (text === null) return false;
  if (text.length > 20 || !PHONE_CHARS.test(text)) return true;
  let stripped = text.replace(/[ .\-()]/g, '');
  if (stripped.startsWith('+')) stripped = stripped.slice(1);
  else if (stripped.startsWith('00')) stripped = stripped.slice(2);
  else if (stripped.startsWith('0')) stripped = '84' + stripped.slice(1);
  return !/^\d+$/.test(stripped);
}

/** Số chữ số của điện thoại hợp lệ — ngoài 9…15 chỉ là cảnh báo mềm (R-06-02-19). */
export function phoneDigitWarning(value: unknown): number | null {
  const text = cleaned(value);
  if (text === null || phoneError(text)) return null;
  const n = text.replace(/\D/g, '').length;
  return n < 9 || n > 15 ? n : null;
}

/** Email: đúng một @, hai phía không trống, phần sau có dấu chấm không ở đầu / cuối, không khoảng trắng, ≤ 100. Trống ⇒ hợp lệ. */
export function emailError(value: unknown): boolean {
  const text = cleaned(value);
  if (text === null) return false;
  if (text.length > 100 || /\s/.test(text) || (text.match(/@/g) ?? []).length !== 1) return true;
  const [local, domain] = text.split('@');
  return !local || !domain || !domain.includes('.') || domain.startsWith('.') || domain.endsWith('.');
}

export interface CreateDraft {
  partnerId: unknown; paymentId: unknown; rentalType: unknown; ordererFullName: unknown; ordererPhone: unknown; ordererEmail: unknown;
  checkInTime: string | null; checkOutTime: string | null; isHold: boolean; holdUntil: string | null;
  lines: { roomTypeId: unknown; count: unknown; adults: unknown; checkInTime: string | null; checkOutTime: string | null; useManualPrice: boolean; manualPrice: unknown; manualPriceReason: unknown }[];
}

export type CreateErrorKey =
  | 'partner' | 'payment' | 'rental' | 'name' | 'contact' | 'phone' | 'email' | 'lines' | 'count' | 'adults' | 'dates' | 'stayOrder' | 'holdPast' | 'limit' | 'manualReason' | 'manualPrice' | 'manualHour';

/**
 * Lỗi ĐẦU TIÊN của form tạo đơn theo thứ tự máy chủ (R-06-02-3, -4, -6, -12, -18, -19, -24, -26); null = hợp lệ ⇒ nút lưu mở.
 * @param maxRooms CF-10 (đúng bằng vẫn tạo được); @param now thời điểm hiện tại cho HoldUntil (yyyy-MM-ddTHH:mm).
 */
export function firstCreateError(d: CreateDraft, maxRooms: number, now: string): CreateErrorKey | null {
  if (!positiveInt(d.partnerId)) return 'partner';
  if (!positiveInt(d.paymentId)) return 'payment';
  if (d.rentalType !== 0 && d.rentalType !== 1) return 'rental';
  if (cleaned(d.ordererFullName) === null) return 'name';
  if (phoneError(d.ordererPhone)) return 'phone';
  if (emailError(d.ordererEmail)) return 'email';
  if (cleaned(d.ordererPhone) === null && cleaned(d.ordererEmail) === null) return 'contact';
  if (d.lines.length === 0) return 'lines';
  let total = 0;
  for (const line of d.lines) {
    if (!positiveInt(line.roomTypeId)) return 'lines';
    const count = Number(line.count);
    if (!Number.isInteger(count) || count < 1) return 'count';
    total += count;
    if (line.adults !== null && line.adults !== undefined && line.adults !== '' && (!Number.isInteger(Number(line.adults)) || Number(line.adults) < 0 || Number(line.adults) > 100)) return 'adults';
    const checkIn = line.checkInTime ?? d.checkInTime;
    const checkOut = line.checkOutTime ?? d.checkOutTime;
    if (!checkIn || !checkOut) return 'dates';
    if (d.rentalType === 0 ? checkOut.slice(0, 10) <= checkIn.slice(0, 10) : checkOut <= checkIn) return 'stayOrder';
    if (line.useManualPrice) {
      if (d.rentalType === 1) return 'manualHour';
      if (cleaned(line.manualPriceReason) === null) return 'manualReason';
      const price = Number(line.manualPrice);
      if (line.manualPrice === null || line.manualPrice === '' || !Number.isInteger(price) || price < 0 || price > MAX_PRICE) return 'manualPrice';
    }
  }

  if (total > maxRooms) return 'limit';
  if (d.isHold && d.holdUntil && d.holdUntil < now) return 'holdPast';
  return null;
}

/** Giá trị là số nguyên dương thật (không chấp nhận chuỗi số) — dùng cho Id đối tác / thanh toán / loại phòng. */
function positiveInt(value: unknown): boolean {
  return typeof value === 'number' && Number.isInteger(value) && value > 0;
}

/** Tổng số phòng-đơn của đơn (R-06-02-4). */
export function totalRooms(lines: { count: unknown }[]): number {
  return lines.reduce((sum, l) => sum + (Number.isInteger(Number(l.count)) && Number(l.count) > 0 ? Number(l.count) : 0), 0);
}

/** Dựng lệnh tạo đơn: LUÔN đủ trường kể cả bool (lessons #13); khi không tạm giữ thì HoldUntil trống; `partnerGroupId` = nguồn khách đã chọn (trống ⇒ máy chủ lấy nhóm của đối tác); KHÔNG hotelId. */
export function buildCreatePayload(
  v: Record<string, unknown>, lines: CreateReservationLinePayload[], requestId: string,
): CreateReservationPayload {
  const isHold = v['isHold'] === true;
  const deposit = numOrNull(v['depositAmount']);
  const hasDeposit = deposit !== null && deposit > 0;   // R-06-02-36: không nhập tiền ⇒ phương thức / mã tham chiếu bỏ qua
  return {
    partnerId: numOrNull(v['partnerId']), partnerGroupId: numOrNull(v['partnerGroupId']), paymentId: numOrNull(v['paymentId']), bookingStatusId: numOrNull(v['bookingStatusId']), ordererCustomerId: numOrNull(v['ordererCustomerId']),
    ordererFullName: cleaned(v['ordererFullName']), ordererPhone: cleaned(v['ordererPhone']), ordererEmail: cleaned(v['ordererEmail']), isVisitors: v['isVisitors'] === true,
    bookingName: cleaned(v['bookingName']), colorVisitors: cleaned(v['colorVisitors']), onlineCode: cleaned(v['onlineCode']), rentalType: numOrNull(v['rentalType']),
    checkInTime: (v['checkInTime'] as string) || null, checkOutTime: (v['checkOutTime'] as string) || null, autoMoveToMain: v['autoMoveToMain'] === true, isHold,
    holdUntil: isHold ? ((v['holdUntil'] as string) || null) : null, isBreakfast: v['isBreakfast'] === true, note: cleaned(v['note']), lines, requestId,
    depositAmount: hasDeposit ? deposit : null, depositServiceId: hasDeposit ? numOrNull(v['depositServiceId']) : null, depositPaymentRef: hasDeposit ? cleaned(v['depositPaymentRef']) : null,
  };
}

/** Dòng loại phòng gửi lên: giá nhập tay chỉ khi bật; lý do cắt khoảng trắng. */
export function buildLine(l: CreateDraft['lines'][number]): CreateReservationLinePayload {
  return {
    roomTypeId: Number(l.roomTypeId), count: Number(l.count), adults: l.adults === null || l.adults === undefined || l.adults === '' ? null : Number(l.adults),
    checkInTime: l.checkInTime, checkOutTime: l.checkOutTime, useManualPrice: l.useManualPrice === true,
    manualPrice: l.useManualPrice ? numOrNull(l.manualPrice) : null, manualPriceReason: l.useManualPrice ? cleaned(l.manualPriceReason) : null,
  };
}

/** Đổi giá trị ô nhập sang số; trống hoặc không phải số hữu hạn ⇒ null (gửi null TƯỜNG MINH, không bỏ trường). */
function numOrNull(value: unknown): number | null {
  if (value === null || value === undefined || value === '') return null;
  const n = Number(value);
  return Number.isFinite(n) ? n : null;
}

/** Tổng chưa thuế phí / giá tham khảo của một dòng = Σ giá đêm × Count (đêm thiếu giá thì dòng chưa tính được ⇒ null). */
export function lineTotal(nights: { price?: number | null }[], count: number): number | null {
  if (nights.length === 0 || nights.some((n) => n.price === null || n.price === undefined)) return null;
  return nights.reduce((sum, n) => sum + (n.price ?? 0), 0) * count;
}

// ── Khách trong phòng (F-06-09) ──

export type GuestTimeError = 'inAfterNow' | 'inAfterPlanned' | 'inBeforeArrival' | 'outAfterNow' | 'outAfterPlanned' | 'outBeforeIn';

/** Cận giờ vào / rời của khách (R-06-09-17): đúng MỘT lỗi hoặc null. `now` / giờ dạng yyyy-MM-ddTHH:mm. */
export function guestTimeError(
  room: { status: number; checkInTime: string; checkOutTime: string; actualCheckInTime?: string | null }, checkIn: string, checkOut: string | null, now: string,
): GuestTimeError | null {
  const inRoom = room.status === RESERVATION_STATUS.Checkin;
  const planned = room.checkOutTime.slice(0, 16);
  if (inRoom ? checkIn > now : checkIn > planned) return inRoom ? 'inAfterNow' : 'inAfterPlanned';
  const floor = (inRoom ? (room.actualCheckInTime ?? room.checkInTime) : room.checkInTime).slice(0, 10);
  if (checkIn.slice(0, 10) < floor) return 'inBeforeArrival';
  if (checkOut === null) return null;
  if (inRoom ? checkOut > now : checkOut > planned) return inRoom ? 'outAfterNow' : 'outAfterPlanned';
  return checkOut < checkIn ? 'outBeforeIn' : null;
}

/** Gỡ / đặt giờ rời cho khách cuối của phòng-đơn Checkin bị chặn (R-06-09-19): đếm khách CHƯA rời khác dòng này. */
export function isLastGuest(guests: { id: number; checkOutTime?: string | null }[], lineId: number, roomStatus: number): boolean {
  return roomStatus === RESERVATION_STATUS.Checkin && guests.filter((g) => g.id !== lineId && !g.checkOutTime).length === 0;
}

/** Tick Không có giấy tờ chỉ bật được khi khách chưa Đủ giấy tờ (R-06-09-23). */
export function canToggleNoId(documentState: string, turningOn: boolean): boolean {
  return !turningOn || documentState !== 'Enough';
}

/** Lệnh gán khách có sẵn: đủ trường. */
export function buildAddGuest(roomId: number, customerId: number, checkInTime: string | null, expectedStatus: number, requestId: string): AddGuestPayload {
  return { reservationRoomId: roomId, customerId, checkInTime, expectedStatus, requestId };
}

/** Lệnh thêm khách mới: đủ trường kể cả bool; số giấy tờ trống thì loại giấy tờ PHẢI trống, có số thì PHẢI có loại (R-06-09-13). */
export function buildAddNewGuest(roomId: number, v: Record<string, unknown>, expectedStatus: number, forceCreate: boolean, requestId: string): AddNewGuestPayload {
  const card = cleaned(v['identificationCard']);
  return {
    reservationRoomId: roomId, forceCreate, grantEmailConsent: v['grantEmailConsent'] === true, grantSmsConsent: v['grantSmsConsent'] === true, checkInTime: (v['checkInTime'] as string) || null,
    expectedStatus, requestId, fullName: cleaned(v['fullName']) ?? '', sex: numOrNull(v['sex']), nationalityId: numOrNull(v['nationalityId']), identificationCard: card,
    identificationType: card === null ? null : numOrNull(v['identificationType']), phone: cleaned(v['phone']), email: cleaned(v['email']), address: cleaned(v['address']),
    // Hạng khách + Ghi chú (dev chốt 2026-12-03 Q8 — đặc tả M3; trước đây luôn null)
    birthday: (v['birthday'] as string) || null, guestClassId: numOrNull(v['guestClassId']), note: cleaned(v['note']),
  };
}

/** Thiếu loại giấy tờ khi có số giấy tờ (nút Lưu khoá — «Hãy chọn loại giấy tờ»). */
export function idTypeRequired(card: unknown, type: unknown): boolean {
  return cleaned(card) !== null && numOrNull(type) === null;
}

/** Lệnh sửa giờ. */
export function buildUpdateTime(lineId: number, checkIn: string | null, checkOut: string | null, expectedStatus: number, requestId: string): UpdateGuestTimePayload {
  return { reservationRoomCustomerId: lineId, checkInTime: checkIn, checkOutTime: checkOut, expectedStatus, requestId };
}

/** Lệnh gỡ khách. */
export function buildRemove(lineId: number, checkOut: string | null, expectedStatus: number, requestId: string): RemoveGuestPayload {
  return { reservationRoomCustomerId: lineId, checkOutTime: checkOut, expectedStatus, requestId };
}

/** Lệnh tick Không có giấy tờ: noIdDocument là bool THẬT, luôn có mặt (client bỏ trường bị từ chối — lessons #13). */
export function buildToggleNoId(lineId: number, value: boolean, reason: string | null, expectedStatus: number, requestId: string): ToggleNoIdPayload {
  return { reservationRoomCustomerId: lineId, noIdDocument: value === true, reason: cleaned(reason ?? ''), expectedStatus, requestId };
}

/** Lệnh xuất danh sách phòng-đơn: cùng bộ lọc đang chọn (hộp Chi tiết: `roomListFilter` — CÙNG tham số trang lưới, #116 W1) + lý do cắt (≤ 500). */
export function buildExport(reservationId: number, filter: Partial<ExportRoomsPayload>, reason: string | null): ExportRoomsPayload {
  return {
    reservationId, status: filter.status ?? null, roomTypeId: filter.roomTypeId ?? null, floorId: filter.floorId ?? null, keyword: cleaned(filter.keyword ?? ''),
    roomCode: cleaned(filter.roomCode ?? ''), guestName: cleaned(filter.guestName ?? ''),
    unassigned: filter.unassigned ?? null, noGuest: filter.noGuest ?? null, blockedRoom: filter.blockedRoom ?? null, reason: cleaned(reason ?? '')?.slice(0, 500) ?? null,
  };
}

/** Nút xuất khoá khi bộ lọc trả hơn CF-10 dòng (R-06-01-19). */
export function exportBlocked(total: number, limit: number): boolean {
  return total > limit || total === 0;
}

/** Giá trị ô datetime (Date hoặc «yyyy-MM-dd HH:mm:ss») ⇒ «yyyy-MM-ddTHH:mm» (so sánh chuỗi được); không đọc được ⇒ null. */
export function toStamp(value: unknown): string | null {
  if (value instanceof Date && !Number.isNaN(value.getTime())) {
    const p = (n: number) => String(n).padStart(2, '0');
    return `${value.getFullYear()}-${p(value.getMonth() + 1)}-${p(value.getDate())}T${p(value.getHours())}:${p(value.getMinutes())}`;
  }
  if (typeof value === 'string' && /^\d{4}-\d{2}-\d{2}[ T]\d{2}:\d{2}/.test(value)) return value.slice(0, 16).replace(' ', 'T');
  return null;
}

/** «yyyy-MM-ddTHH:mm» ⇒ Date địa phương (để nạp vào ct-datetime). */
export function stampToDate(stamp: string): Date {
  const [d, t] = stamp.split('T');
  const [y, m, day] = d.split('-').map(Number);
  const [h, mi] = (t ?? '00:00').split(':').map(Number);
  return new Date(y, m - 1, day, h, mi);
}
