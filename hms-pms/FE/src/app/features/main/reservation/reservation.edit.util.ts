// reservation.edit.util.ts — hàm THUẦN của ĐỢT 2 (A-113): điều kiện hiện nút theo trạng thái, kiểm ô (lý do, ghi chú, số khách, phí huỷ), dựng thân lệnh ĐỦ trường (lessons #13),
// rút ngày trả cần ShortenStay, Check-out (giờ rời thực chỉ gửi khi sửa, rời sớm / 0 đêm), Huỷ / NoShow (lý do bắt buộc, đơn tạm giữ của người khác), bill còn số dư. Test: reservation-edit-util.test.mjs.
import { RESERVATION_STATUS, ReservationDetailDTO, ReservationRoomDTO } from './reservation.model';
import {
  AddReservationRoomPayload, CancelRoomPayload, ChangePartnerPayload, ChangePriceGroupPayload, ChangeRoomPayload, ChangeRoomTypePayload, ChargeCancelFeePayload, CheckOutPayload,
  ConfirmHoldPayload, EditReservationRoomPayload, RESERVATION_FEE_MAX, RESERVATION_GUEST_MAX, RESERVATION_PRICE_MODE, RESERVATION_REASON_MAX, ReservationBillDTO,
  ReservationCancelPrecheckDTO, ReservationCheckOutPrecheckDTO, UpdateReservationPayload,
} from './reservation.edit.model';

type RoomState = Pick<ReservationRoomDTO, 'status'>;

/** Chuỗi đã cắt; trống sau khi cắt ⇒ null (D85). */
export function clean(value: unknown): string | null {
  if (typeof value !== 'string') return null;
  const text = value.trim();
  return text === '' ? null : text;
}

/** Ngày yyyy-MM-dd của ngày hệ thống đã đọc (ExpectedDate của lệnh — ERR-DAY khi lệch, R-06-04-8); không có ⇒ null (khoá lưu). */
export function dayOf(systemDate: string | null | undefined): string | null {
  return typeof systemDate === 'string' && /^\d{4}-\d{2}-\d{2}/.test(systemDate) ? systemDate.slice(0, 10) : null;
}

// ───────────────────────────── Điều kiện hiện nút (cùng điều kiện trạng thái với máy chủ; quyền kiểm riêng ở component) ─────────────────────────────

/** Sửa đơn / thêm phòng / đổi nhóm / đổi đối tác: đơn không chỉ đọc (Booked / Checkin — R-06-01-12, R-06-04-4). */
export function canEditReservation(readOnly: boolean): boolean { return !readOnly; }
/** Xác nhận đặt phòng chỉ khi đơn đang tạm giữ (R-06-04-24). */
export function canConfirmHold(reservation: Pick<ReservationDetailDTO, 'isHold'> | null, readOnly: boolean): boolean { return !readOnly && !!reservation?.isHold; }
/** Cập nhật phòng-đơn: Booked hoặc Checkin (R-06-04-3). */
export function canEditRoom(room: RoomState, readOnly: boolean): boolean {
  return !readOnly && (room.status === RESERVATION_STATUS.Booked || room.status === RESERVATION_STATUS.Checkin);
}
/** Đổi loại phòng: CHỈ phòng-đơn Booked (R-06-04-20). */
export function canChangeRoomType(room: RoomState, readOnly: boolean): boolean { return !readOnly && room.status === RESERVATION_STATUS.Booked; }
/** Đổi phòng: phòng-đơn Checkin đã có phòng (R-06-06-3). */
export function canChangeRoom(room: Pick<ReservationRoomDTO, 'status' | 'roomId'>, readOnly: boolean): boolean {
  return !readOnly && room.status === RESERVATION_STATUS.Checkin && !!room.roomId;
}
/** Check-out: phòng-đơn Checkin (R-06-07-1). */
export function canCheckOut(room: RoomState, readOnly: boolean): boolean { return !readOnly && room.status === RESERVATION_STATUS.Checkin; }
/** Huỷ / NoShow: phòng-đơn Booked (R-06-08-1); NoShow chưa tới ngày nhận do máy chủ chặn (UI-06-08-6). */
export function canCloseRoom(room: RoomState, readOnly: boolean): boolean { return !readOnly && room.status === RESERVATION_STATUS.Booked; }

// ───────────────────────────── Kiểm ô ─────────────────────────────

/** Lỗi lý do: trống khi bắt buộc / quá 500 ký tự sau khi cắt (khớp ReservationEditRules.CheckReason). */
export function reasonIssue(value: unknown, required: boolean): 'required' | 'tooLong' | null {
  const text = clean(value);
  if (text === null) return required ? 'required' : null;
  return text.length > RESERVATION_REASON_MAX ? 'tooLong' : null;
}

/** Ô ghi chú quá giới hạn (đếm sau khi cắt). */
export function tooLong(value: unknown, max: number): boolean {
  const text = clean(value);
  return text !== null && text.length > max;
}

/** Số khách 0…100, số nguyên; trống ⇒ lỗi khi bắt buộc (R-06-04-26). */
export function guestCountIssue(value: unknown, required: boolean): boolean {
  if (value === null || value === undefined || value === '') return required;
  const n = Number(value);
  return !Number.isInteger(n) || n < 0 || n > RESERVATION_GUEST_MAX;
}

/** Số nguyên hoặc null (ô số rỗng không thành 0). */
export function intOrNull(value: unknown): number | null {
  if (value === null || value === undefined || value === '') return null;
  const n = Number(value);
  return Number.isFinite(n) ? n : null;
}

/** Hai mốc «yyyy-MM-ddTHH:mm» khác nhau tới phút (so giờ người dùng chọn với giờ mặc định). */
export function stampChanged(a: string | null, b: string | null): boolean {
  return (a ?? '').slice(0, 16) !== (b ?? '').slice(0, 16);
}

/** Rút ngày trả của phòng-đơn Checkin (ngày trả mới SỚM hơn ngày trả hiện tại — so phần ngày) ⇒ cần quyền ShortenStay + lý do (R-06-04-23, UI-06-04-5). */
export function isShortening(room: Pick<ReservationRoomDTO, 'status' | 'checkOutTime'>, newCheckOut: string | null): boolean {
  if (room.status !== RESERVATION_STATUS.Checkin || !newCheckOut) return false;
  return newCheckOut.slice(0, 10) < String(room.checkOutTime).slice(0, 10);
}

export type MoneyRead = { kind: 'blank' } | { kind: 'bad' } | { kind: 'ok'; value: number };

/** Đọc ô tiền: ô giữ chuỗi bị từ chối (mô hình null + lỗi `moneyInput`) KHÔNG phải ô trống (lessons #18) — xét hợp lệ TRƯỚC khi đọc giá trị. */
export function readMoney(value: unknown, errors: Record<string, unknown> | null | undefined): MoneyRead {
  if (errors && errors['moneyInput']) return { kind: 'bad' };
  if (value === null || value === undefined || value === '') return { kind: 'blank' };
  return typeof value === 'number' && Number.isFinite(value) ? { kind: 'ok', value } : { kind: 'bad' };
}

/** Phí huỷ: số nguyên đồng DƯƠNG, ≤ trần (R-06-08-11); trả khoá lỗi hoặc null. */
export function feeIssue(read: MoneyRead): 'required' | 'bad' | 'amount' | null {
  if (read.kind === 'blank') return 'required';
  if (read.kind === 'bad') return 'bad';
  return Number.isInteger(read.value) && read.value > 0 && read.value <= RESERVATION_FEE_MAX ? null : 'amount';
}

/** Ô trống thật (chưa nhập / đã xoá): null, undefined hoặc chuỗi rỗng. */
function isBlank(value: unknown): boolean {
  return value === null || value === undefined || value === '';
}

/**
 * Luật ĐỊNH DẠNG của ô Phí huỷ (validator trên chính ô — #117): ô TRỐNG không lỗi (nút chính «Huỷ» không cần phí; việc «đủ phí» do `cancelFeePostable` khoá nút phụ «Ghi phí huỷ»);
 * có giá trị mà không là số nguyên đồng dương ≤ trần (R-06-08-11) ⇒ 'amount'. Chuỗi bị ô tiền từ chối (mô hình null + lỗi moneyInput) do validator của lõi báo, không phải ở đây.
 */
export function cancelFeeFormat(value: unknown): 'amount' | null {
  return isBlank(value) || feeIssue(readMoney(value, null)) === null ? null : 'amount';
}

/** Luật ĐỊNH DẠNG của ô Trang đích (validator trên chính ô — #117): trống không lỗi; có giá trị phải là số nguyên ≥ 1, ngược lại 'page'. */
export function cancelPageFormat(value: unknown): 'page' | null {
  if (isBlank(value)) return null;
  const n = Number(value);
  return Number.isInteger(n) && n >= 1 ? null : 'page';
}

/** Trần phí huỷ viết dạng nhóm phẩy «9,999,999,999,999» — lấy từ hằng `RESERVATION_FEE_MAX` (không gõ cứng), cùng chữ với thông điệp máy chủ (R-06-08-13). */
export const CANCEL_FEE_MAX_TEXT = String(RESERVATION_FEE_MAX).replace(/\B(?=(\d{3})+(?!\d))/g, ',');

/** Validator trên ô Phí huỷ (#117; câu theo R-06-08-13): sai ĐỊNH DẠNG ⇒ `{ feeAmount: { messageKey, params: { max } } }` — ô lõi tự đỏ và mang câu «Phí huỷ phải là số nguyên đồng từ 1 đến {{max}}»; trống / hợp lệ ⇒ null. Nhận bất kỳ ô có `value`. */
export function cancelFeeValidator(control: { value: unknown }): { feeAmount: { messageKey: string; params: { max: string } } } | null {
  return cancelFeeFormat(control.value) ? { feeAmount: { messageKey: 'reservation.cancelRoom.feeErr.amount', params: { max: CANCEL_FEE_MAX_TEXT } } } : null;
}

/** Validator trên ô Trang đích (#117): sai ĐỊNH DẠNG ⇒ `{ page: { messageKey } }` («Trang phải từ 1»); trống / hợp lệ ⇒ null. */
export function cancelPageValidator(control: { value: unknown }): { page: { messageKey: string } } | null {
  return cancelPageFormat(control.value) ? { page: { messageKey: 'reservation.cancelRoom.feeErr.page' } } : null;
}

/**
 * Nút PHỤ «Ghi phí huỷ» mở khi Phí + Trang ĐỦ và hợp lệ (#117; thay lỗi «Nhập phí huỷ» khi bấm với phí trống): phí đọc được là số nguyên đồng dương ≤ trần
 * (`feeErrors` = lỗi hiện có của ô để nhận ra chuỗi bị ô tiền từ chối) và trang là số nguyên ≥ 1. Tham số: giá trị + lỗi ô Phí, giá trị ô Trang. Trả về: true = bấm được.
 */
export function cancelFeePostable(fee: unknown, feeErrors: Record<string, unknown> | null | undefined, page: unknown): boolean {
  return feeIssue(readMoney(fee, feeErrors)) === null && !isBlank(page) && cancelPageFormat(page) === null;
}

/**
 * Giá trị ĐIỀN SẴN của ô Phí / Trang ở lần đọc đầu hộp Huỷ (#117 — review lần 8 W1): máy chủ gợi ý phí = -số dư (decimal, có thể lẻ / quá trần) và trang mặc định.
 * Phí chỉ điền khi khối Phí HIỆN (`feeVisible`) VÀ gợi ý là số nguyên đồng dương ≤ trần (cùng luật `cancelFeeFormat`) — khối ẩn hoặc gợi ý không hợp lệ ⇒ ô trống (hợp lệ), nên ô người dùng
 * không thấy KHÔNG BAO GIỜ làm `form.invalid` mà khoá nút chính «Huỷ». Trang: số nguyên ≥ 1 của máy chủ, ngược lại 1.
 * Tham số: khối Phí có hiện, phí gợi ý (BE `suggestedFee`), trang mặc định (BE `defaultPage`). Trả về: { feeAmount: số | null, page: số ≥ 1 }.
 */
export function cancelPrefill(feeVisible: boolean, suggestedFee: unknown, defaultPage: unknown): { feeAmount: number | null; page: number } {
  const fee = typeof suggestedFee === 'number' && feeIssue(readMoney(suggestedFee, null)) === null ? suggestedFee : null;
  const page = typeof defaultPage === 'number' && cancelPageFormat(defaultPage) === null ? defaultPage : 1;
  return { feeAmount: feeVisible ? fee : null, page };
}

/** Bill còn số dư (khác 0) — chỉ các dòng này hiện ở hộp Check-out / Huỷ (R-06-07-4, R-06-08-5). */
export function nonZeroBills(bills: ReservationBillDTO[] | null | undefined): ReservationBillDTO[] {
  return (bills ?? []).filter((b) => Number(b.balance) !== 0);
}

/**
 * Bill CHẶN Huỷ / NoShow MỘT phòng-đơn: chỉ bill khác 0 của Folio CHÍNH phòng-đơn đó (R-06-08-8). Bill của SỔ QUỸ CHUNG (folioReservationRoomId trống — vd cọc cấp đơn) và của phòng khác
 * KHÔNG chặn ở đây: điều kiện «phòng cuối của đơn» (DC-16) do GATE-04 của Folio quyết và trả về `blocks` (review #28 đợt 2 — blocker).
 */
export function blockingBills(bills: ReservationBillDTO[] | null | undefined, reservationRoomId: number): ReservationBillDTO[] {
  return nonZeroBills(bills).filter((b) => b.folioReservationRoomId === reservationRoomId);
}

/** Ô chọn Folio đích của phí huỷ: mỗi Folio một lựa chọn (theo bill đã đọc + đích mặc định DC-17). Khoá `0` = Folio chung (null ở máy chủ). */
export function feeTargets(pre: Pick<ReservationCancelPrecheckDTO, 'bills' | 'defaultFolioReservationRoomId'>, fallbackName: string): { id: number; name: string }[] {
  const seen = new Map<number, string>();
  for (const b of pre.bills ?? []) if (!seen.has(b.folioReservationRoomId ?? 0)) seen.set(b.folioReservationRoomId ?? 0, b.folioName);
  const def = pre.defaultFolioReservationRoomId ?? 0;
  if (!seen.has(def)) seen.set(def, fallbackName);
  return [...seen.entries()].map(([id, name]) => ({ id, name }));
}

/**
 * Nạp lại bản ghi sau ERR-STATE / Tải lại (lessons #20): ô người dùng ĐÃ sửa giữ giá trị đang gõ, ô chưa chạm lấy giá trị của BẢN ĐỌC LẠI (không gửi cờ bật / tắt theo bản cũ).
 * Trả bản giá trị mới để `patchValue`.
 */
export function mergeReloaded(current: Record<string, unknown>, reloaded: Record<string, unknown>, dirty: ReadonlySet<string>): Record<string, unknown> {
  const out: Record<string, unknown> = {};
  for (const key of Object.keys(reloaded)) out[key] = dirty.has(key) && key in current ? current[key] : reloaded[key];
  return out;
}

// ───────────────────────────── Check-out / Huỷ ─────────────────────────────

/** Rời sớm hoặc Ra trong ngày nhận phòng ⇒ cần quyền ShortenStay và lý do (R-06-07-21, -26, -30). */
export function needsEarlyReason(pre: Pick<ReservationCheckOutPrecheckDTO, 'isEarlyDeparture'>, sameDay: boolean): boolean {
  return pre.isEarlyDeparture || sameDay;
}

/** Lý do Huỷ / NoShow bắt buộc: phòng-đơn từng hoàn tác Check-in, hoặc HUỶ đơn tạm giữ do người khác tạo (R-06-08-22, -29). */
export function cancelReasonRequired(pre: Pick<ReservationCancelPrecheckDTO, 'reasonRequired' | 'isHold' | 'isCreator'>, mode: 'cancel' | 'noShow'): boolean {
  return pre.reasonRequired || (mode === 'cancel' && pre.isHold && !pre.isCreator);
}

/** Huỷ đơn tạm giữ do người khác tạo mà không có CancelHoldAny ⇒ khoá nút (máy chủ trả CHI_NGUOI_TAO_HUY). */
export function cancelHoldBlocked(pre: Pick<ReservationCancelPrecheckDTO, 'isHold' | 'isCreator'>, mode: 'cancel' | 'noShow', canCancelHoldAny: boolean): boolean {
  return mode === 'cancel' && pre.isHold && !pre.isCreator && !canCancelHoldAny;
}

/** Phí huỷ ghi được: đã gán CANCEL_FEE và đơn không tạm giữ (UI-06-08-7, R-06-08-12). */
export function feeAllowed(pre: Pick<ReservationCancelPrecheckDTO, 'hasCancelFeeBinding' | 'isHold'>): boolean {
  return pre.hasCancelFeeBinding && !pre.isHold;
}

// ───────────────────────────── Dựng thân lệnh (ĐỦ trường, requestId gắn lúc gửi) ─────────────────────────────

/** Sửa đơn: mọi ô gửi lại (cả ô không đổi) vì máy chủ ghi đè TẤT CẢ cột của lệnh; ExpectedUpdatedDate nguyên văn bản đọc. */
export function buildUpdate(dto: Pick<ReservationDetailDTO, 'id' | 'status' | 'updatedDate' | 'isHold' | 'holdUntil'>, v: Record<string, unknown>, holdUntil: string | null, requestId: string): UpdateReservationPayload {
  return {
    reservationId: dto.id, expectedStatus: dto.status, expectedUpdatedDate: dto.updatedDate ?? null,
    ordererFullName: clean(v['ordererFullName']), ordererPhone: clean(v['ordererPhone']), ordererEmail: clean(v['ordererEmail']), ordererCustomerId: intOrNull(v['ordererCustomerId']),
    paymentId: intOrNull(v['paymentId']), bookingStatusId: intOrNull(v['bookingStatusId']), onlineCode: clean(v['onlineCode']), isVisitors: v['isVisitors'] === true,
    bookingName: clean(v['bookingName']), colorVisitors: clean(v['colorVisitors']), isBreakfast: v['isBreakfast'] === true, autoMoveToMain: v['autoMoveToMain'] === true,
    holdUntil: dto.isHold ? holdUntil : (dto.holdUntil ?? null), note: clean(v['note']), requestId,
  };
}

/** Xác nhận đặt phòng. */
export function buildConfirmHold(dto: Pick<ReservationDetailDTO, 'id' | 'status' | 'updatedDate'>, requestId: string): ConfirmHoldPayload {
  return { reservationId: dto.id, expectedStatus: dto.status, expectedUpdatedDate: dto.updatedDate ?? null, requestId };
}

/** Thêm phòng: giá theo bảng giá (giá tay sau tạo HOÃN — decisions #32); phòng xếp sau (roomId trống). */
export function buildAddRoom(
  dto: Pick<ReservationDetailDTO, 'id' | 'status' | 'updatedDate'>, v: Record<string, unknown>, checkIn: string | null, checkOut: string | null, systemDay: string | null, requestId: string,
): AddReservationRoomPayload {
  return {
    reservationId: dto.id, expectedStatus: dto.status, expectedUpdatedDate: dto.updatedDate ?? null, expectedDate: systemDay, roomTypeId: intOrNull(v['roomTypeId']), roomId: null,
    checkInTime: checkIn, checkOutTime: checkOut, adults: intOrNull(v['adults']), childrens: intOrNull(v['childrens']), babies: intOrNull(v['babies']), isBreakfast: v['isBreakfast'] === true,
    // Giá tay khi thêm phòng (dev chốt 2026-12-03 Q5 / Q7 — hộp giá tay của Tạo đơn): chỉ gửi giá + lý do khi bật; còn lại null (lệnh luôn đủ trường — lessons #13).
    note: clean(v['note']), useManualPrice: v['useManualPrice'] === true, manualPrice: v['useManualPrice'] === true ? intOrNull(v['manualPrice']) : null,
    manualPriceReason: v['useManualPrice'] === true ? clean(v['manualPriceReason']) : null, requestId,
  };
}

/** Cập nhật phòng-đơn: phòng giữ nguyên (đổi phòng Checkin đi qua ChangeRoom); lý do rút ngày chỉ gửi khi đang rút ngắn. */
export function buildEditRoom(
  room: Pick<ReservationRoomDTO, 'id' | 'status' | 'updatedDate' | 'roomId' | 'checkOutTime'>, v: Record<string, unknown>, checkIn: string | null, checkOut: string | null, systemDay: string | null, requestId: string,
): EditReservationRoomPayload {
  return {
    reservationRoomId: room.id, expectedStatus: room.status, expectedUpdatedDate: room.updatedDate ?? null, expectedDate: systemDay, checkInTime: checkIn, checkOutTime: checkOut,
    roomId: room.roomId ?? null, adults: intOrNull(v['adults']), childrens: intOrNull(v['childrens']), babies: intOrNull(v['babies']), isBreakfast: v['isBreakfast'] === true,
    note: clean(v['note']), shortenStayReason: isShortening(room, checkOut) ? clean(v['shortenStayReason']) : null, requestId,
  };
}

/** Đổi nhóm nguồn khách. */
export function buildPriceGroup(dto: Pick<ReservationDetailDTO, 'id' | 'status' | 'updatedDate'>, partnerGroupId: unknown, reason: unknown, systemDay: string | null, requestId: string): ChangePriceGroupPayload {
  return { reservationId: dto.id, partnerGroupId: intOrNull(partnerGroupId), reason: clean(reason), expectedStatus: dto.status, expectedUpdatedDate: dto.updatedDate ?? null, expectedDate: systemDay, requestId };
}

/** Đổi đối tác — GỘP đổi nhóm (dev 2026-12-04, decisions #100): gửi kèm nhóm đã chọn ở ô 1 (máy chủ chặn đối tác ngoài nhóm — PARTNER_NOT_IN_GROUP). */
export function buildPartner(dto: Pick<ReservationDetailDTO, 'id' | 'status' | 'updatedDate'>, partnerId: unknown, partnerGroupId: unknown, reason: unknown, systemDay: string | null, requestId: string): ChangePartnerPayload {
  return {
    reservationId: dto.id, partnerId: intOrNull(partnerId), partnerGroupId: intOrNull(partnerGroupId), reason: clean(reason), expectedStatus: dto.status, expectedUpdatedDate: dto.updatedDate ?? null,
    expectedDate: systemDay, requestId,
  };
}

/** Đổi loại phòng: priceMode LUÔN gửi (0 / 1). */
export function buildRoomType(room: Pick<ReservationRoomDTO, 'id' | 'status' | 'updatedDate'>, roomTypeId: unknown, priceMode: unknown, reason: unknown, systemDay: string | null, requestId: string): ChangeRoomTypePayload {
  return {
    reservationRoomId: room.id, roomTypeId: intOrNull(roomTypeId), priceMode: Number(priceMode) === RESERVATION_PRICE_MODE.Recalculate ? 1 : 0, reason: clean(reason),
    expectedStatus: room.status, expectedUpdatedDate: room.updatedDate ?? null, expectedDate: systemDay, requestId,
  };
}

/** Đổi phòng: ExpectedStatus Checkin + ExpectedRoomId phòng đang ở; thuê giờ ⇒ priceMode 0 (nhóm Giá ẩn — F-06-06 M2). */
export function buildChangeRoom(room: Pick<ReservationRoomDTO, 'id' | 'roomId' | 'rentalType'>, roomId: unknown, priceMode: unknown, reason: unknown, requestId: string): ChangeRoomPayload {
  return {
    reservationRoomId: room.id, roomId: intOrNull(roomId), expectedStatus: RESERVATION_STATUS.Checkin, expectedRoomId: room.roomId ?? null,
    priceMode: room.rentalType === 0 && Number(priceMode) === RESERVATION_PRICE_MODE.Recalculate ? 1 : 0, reason: clean(reason), requestId,
  };
}

/** Check-out: giờ rời thực + lý do sửa giờ CHỈ khi người dùng đổi giờ (R-06-07-6, -7); lý do rời sớm chỉ khi rời sớm / 0 đêm. */
export function buildCheckOut(
  pre: Pick<ReservationCheckOutPrecheckDTO, 'reservationRoomId' | 'expectedRoomId' | 'systemDate' | 'isEarlyDeparture'>,
  edit: { actual: string | null; defaultActual: string | null; actualReason: unknown; sameDay: boolean; earlyReason: unknown }, requestId: string,
): CheckOutPayload {
  const edited = edit.actual !== null && stampChanged(edit.actual, edit.defaultActual);
  return {
    reservationRoomId: pre.reservationRoomId, expectedStatus: RESERVATION_STATUS.Checkin, expectedRoomId: pre.expectedRoomId ?? null, expectedDate: dayOf(pre.systemDate),
    actualCheckOutTime: edited ? edit.actual : null, actualCheckOutChangeReason: edited ? clean(edit.actualReason) : null, sameDayCheckout: edit.sameDay,
    earlyDepartureReason: needsEarlyReason(pre, edit.sameDay) ? clean(edit.earlyReason) : null, requestId,
  };
}

/** Huỷ / NoShow một phòng-đơn Booked. */
export function buildCancel(pre: Pick<ReservationCancelPrecheckDTO, 'reservationRoomId' | 'systemDate'>, reason: unknown, requestId: string): CancelRoomPayload {
  return { reservationRoomId: pre.reservationRoomId, expectedStatus: RESERVATION_STATUS.Booked, expectedDate: dayOf(pre.systemDate), reason: clean(reason), requestId };
}

/** Ghi phí huỷ: đích `0` (Folio chung) gửi null; ngày hệ thống nguyên văn bản đọc. */
export function buildChargeFee(pre: Pick<ReservationCancelPrecheckDTO, 'reservationRoomId' | 'systemDate'>, fee: number, folioId: unknown, page: unknown, requestId: string): ChargeCancelFeePayload {
  const folio = intOrNull(folioId);
  return { reservationRoomId: pre.reservationRoomId, feeAmount: fee, folioReservationRoomId: folio === 0 ? null : folio, page: intOrNull(page), expectedDate: pre.systemDate ?? null, requestId };
}
