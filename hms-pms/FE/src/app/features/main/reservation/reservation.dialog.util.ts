// reservation.dialog.util.ts — HÀM THUẦN của các hộp vệ tinh NHÓM A (dev chốt 2026-12-03, decisions #92; `ui-review-ve-tinh-A.md` mẫu C1–C8): kiểu dữ liệu phòng-đơn dùng chung (ngữ cảnh đầu hộp nay ở
// tệp band.util cùng thư mục — đợt 2 UI 2026-12-09), lựa chọn phòng trống, «Cách tính giá» chỉ khi khác loại (A3-1), khối tiền Check-out / Huỷ (tổng, cọc — A5-1, A6-4), các bước Huỷ (A6-3), chặn NoShow trước ngày nhận (A6-2), hạn hoàn tác (A7-3),
// tông pill kết quả lô (C6). Không Angular, không gọi BE (test node: reservation-dialog-a.test.mjs). Ngày giờ do component truyền formatter LÕI (`formatDateTime(v, 'dd/MM/yyyy HH:mm')` — chốt 7).

/** Dịch một khoá i18n (component truyền `translate.instant`). */
export type DialogTranslate = (key: string, params?: Record<string, unknown>) => string;
/** Định dạng một mốc ngày giờ (component truyền formatter lõi). */
export type DialogFormat = (value: string) => string;

/** Định dạng ngày giờ MỘT kiểu cho mọi hộp nhóm A (chốt 7). */
export const DIALOG_STAMP = 'dd/MM/yyyy HH:mm';
/** Định dạng ngày (Ngày HT, ngày trả). */
export const DIALOG_DAY = 'dd/MM/yyyy';

/** Dữ liệu tối thiểu của một phòng-đơn để dựng khối ngữ cảnh. */
export interface DialogRoomLike {
  roomCode?: string | null; roomTypeName?: string | null; checkInTime?: string | null; checkOutTime?: string | null; nights?: number | null;
}

/** Phòng trống tối thiểu (GetEmptyRooms / GetMoveRooms). */
export interface DialogEmptyRoom { roomId: number; code: string; floorName?: string | null; zoneName?: string | null; housekeepingStatus: number; isConnected: boolean; roomTypeId?: number | null }

/** Tên lựa chọn phòng: «203 · Tầng 2 · Khu A · Đã dọn · thông nhau» — MÃ ĐẦU (gõ tìm theo số phòng — A1-6), «thông nhau» thành hậu tố. */
export function roomOptionName(room: DialogEmptyRoom, housekeeping: (status: number) => string, connected: string): string {
  return [room.code, room.floorName, room.zoneName, housekeeping(room.housekeepingStatus), room.isConnected ? connected : ''].filter((x) => !!x).join(' · ');
}

/** Phòng mặc định của hộp Xếp phòng: đổi phòng đã xếp ⇒ phòng HIỆN TẠI nếu còn trong danh sách (F-06-03 M1); xếp lần đầu ⇒ trống. */
export function assignDefault(rooms: readonly { roomId: number }[], currentRoomId: number | null | undefined): number | null {
  return currentRoomId && rooms.some((r) => r.roomId === currentRoomId) ? currentRoomId : null;
}

/** Nút Gán khoá khi CHƯA chọn hoặc chọn ĐÚNG phòng đang gán (F-06-03 M1: «khoá khi trùng» — A1-2). */
export function assignPickBlocked(roomId: number | null | undefined, currentRoomId: number | null | undefined): boolean {
  return !roomId || (!!currentRoomId && roomId === currentRoomId);
}

/**
 * «Cách tính giá» chỉ áp dụng khi thuê NGÀY và phòng mới KHÁC loại phòng hiện tại (F-06-06 M2 — A3-1). Máy chủ cũ chưa trả loại (`roomTypeId` trống / 0) ⇒ coi như có thể khác
 * (hiện ô, an toàn — máy chủ vẫn quyết).
 */
export function movePriceApplies(dayRental: boolean, currentTypeId: number | null | undefined, picked: { roomTypeId?: number | null } | null): boolean {
  if (!dayRental || !picked) return false;
  if (!picked.roomTypeId) return true;
  return picked.roomTypeId !== currentTypeId;
}

/** Một bill còn số dư (VW-22). */
export interface DialogBill { balance: number; hasDeposit: boolean; folioReservationRoomId?: number | null }

/** Tổng số dư các bill khác 0 (khối tiền — A5-1): lễ tân không tự cộng. */
export function billTotal(bills: readonly DialogBill[] | null | undefined): number {
  return (bills ?? []).reduce((sum, b) => sum + (Number.isFinite(b.balance) ? b.balance : 0), 0);
}

/** Số tiền khách ĐÃ CỌC còn nằm ở bill (dòng `hasDeposit`, số dư âm ⇒ giá trị dương — A6-4). */
export function depositTotal(bills: readonly DialogBill[] | null | undefined): number {
  return (bills ?? []).filter((b) => b.hasDeposit && b.balance < 0).reduce((sum, b) => sum - b.balance, 0);
}

/**
 * Kiểu Check-out theo bản đọc (dev chốt 2026-12-03 #1 — GỘP một bước): rời sớm (cắt đêm) biết NGAY lúc mở ⇒ hậu quả + ô «Lý do rút ngày trả» hiện từ đầu; bật «0 đêm» thắng rời sớm.
 * Trả loại + số đêm bị bỏ (chữ nút chính «Check-out rời sớm · bỏ n đêm»).
 */
export function checkOutKind(pre: { isEarlyDeparture: boolean; earlyCutNights: number } | null | undefined, sameDay: boolean): { kind: 'normal' | 'early' | 'sameDay'; nights: number } {
  if (!pre) return { kind: 'normal', nights: 0 };
  if (sameDay) return { kind: 'sameDay', nights: 0 };
  return pre.isEarlyDeparture ? { kind: 'early', nights: Math.max(0, pre.earlyCutNights) } : { kind: 'normal', nights: 0 };
}

/** Kết luận khối tiền Check-out (A5-1): đủ điều kiện khi mọi bill của phòng về 0 VÀ không còn vướng chặn GATE-03 VÀ (Folio trả được) đã đủ tiền phòng. */
export function checkOutEligible(bills: readonly DialogBill[] | null | undefined, blocks: readonly string[] | null | undefined, roomFeeEnough: boolean | null | undefined): boolean {
  return (bills ?? []).every((b) => Number(b.balance) === 0) && (blocks ?? []).length === 0 && roomFeeEnough !== false;
}

/** Một bước của luồng Huỷ có phí (A6-3, dev chốt Q5 mặc định): xong · đang chờ · chưa tới · bỏ (không áp dụng). */
export type CancelStepState = 'done' | 'current' | 'todo' | 'skip';
export interface CancelStep { key: 'fee' | 'collect' | 'cancel'; state: CancelStepState }

/**
 * Ba bước Ghi phí huỷ › Thu / hoàn ở Folio › Huỷ. `feeOpen` = khối phí có ô (quyền + đã cấu hình + không tạm giữ); `feePosted` = đã ghi ở hộp này; `billsBlocking` = còn bill của CHÍNH phòng-đơn ≠ 0.
 * Trả rỗng khi không có gì để dẫn (không phí, không bill chặn) — hộp không vẽ danh sách.
 */
export function cancelSteps(feeOpen: boolean, feePosted: boolean, billsBlocking: boolean): CancelStep[] {
  if (!feeOpen && !feePosted && !billsBlocking) return [];
  // Phí huỷ là TUỲ CHỌN (để trống = không thu): chưa ghi mà ô phí mở ⇒ bước 1 «đang chờ»; bill chặn (vd cọc âm) mà chưa ghi phí ⇒ bước 2 chờ sau bước 1.
  const fee: CancelStepState = feePosted ? 'done' : feeOpen ? 'current' : 'skip';
  const collect: CancelStepState = billsBlocking ? (fee === 'current' ? 'todo' : 'current') : feePosted ? 'done' : 'skip';
  const cancel: CancelStepState = billsBlocking ? 'todo' : 'current';
  return [{ key: 'fee', state: fee }, { key: 'collect', state: collect }, { key: 'cancel', state: cancel }];
}

/** NoShow trước ngày nhận phòng ⇒ hộp ở TRẠNG THÁI CHẶN (chỉ ngữ cảnh + một note lỗi + «Đóng»; nút chính không có — A6-2). */
export function noShowBlocked(mode: string, precheck: { noShowAllowed?: boolean | null } | null | undefined): boolean {
  return mode === 'noShow' && !!precheck && precheck.noShowAllowed !== true;
}

/**
 * Hạn hoàn tác Check-in (UI-06-10-4): mốc = `statusChangedAt` + `minutes` phút; còn lại tính theo `now` (phút, làm tròn lên, ≥ 0). Không đủ dữ liệu ⇒ null (không hiện dòng).
 * Chuỗi mốc dạng `yyyy-MM-ddTHH:mm[:ss]` (giờ khách sạn, không múi) — đọc theo thành phần để không lệch múi giờ của trình duyệt.
 */
export function undoDeadline(statusChangedAt: string | null | undefined, minutes: number | null | undefined, now: Date): { until: Date; left: number } | null {
  if (!statusChangedAt || !minutes || minutes <= 0) return null;
  const m = /^(\d{4})-(\d{2})-(\d{2})[T ](\d{2}):(\d{2})(?::(\d{2}))?/.exec(statusChangedAt);
  if (!m) return null;
  const at = new Date(Number(m[1]), Number(m[2]) - 1, Number(m[3]), Number(m[4]), Number(m[5]), Number(m[6] ?? 0));
  const until = new Date(at.getTime() + minutes * 60_000);
  const left = Math.max(0, Math.ceil((until.getTime() - now.getTime()) / 60_000));
  return { until, left };
}

// ───────────── GIỜ NGHIỆP VỤ theo NGÀY HỆ THỐNG (ĐỔI 2026-12-04 theo dev, decisions #102 mục 4–5, lessons #34) ─────────────
// «NHẬT KÝ theo giờ thật, XỬ LÝ GIAO DỊCH theo NGÀY HỆ THỐNG»: ngày của mọi mốc nghiệp vụ (giờ nhận / trả thực tế, giờ vào / rời của khách, hạn tạm giữ) = ngày hệ thống,
// giờ = giờ hiện tại của máy khách. CÙNG luật máy chủ `ReservationActualTimeRules.DefaultStamp` / `BusinessNow` (máy chủ kiểm lại khi ghi).

/** «yyyy-MM-ddTHH:mm» của đồng hồ máy khách. */
function clientStamp(now: Date): string {
  const p = (n: number) => String(n).padStart(2, '0');
  return `${now.getFullYear()}-${p(now.getMonth() + 1)}-${p(now.getDate())}T${p(now.getHours())}:${p(now.getMinutes())}`;
}

/** Phần «yyyy-MM-dd» của ngày hệ thống (chuỗi ngày / mốc); thiếu / sai ⇒ null. */
function systemDayOf(systemDate: string | null | undefined): string | null {
  return typeof systemDate === 'string' && /^\d{4}-\d{2}-\d{2}/.test(systemDate) ? systemDate.slice(0, 10) : null;
}

/** Mốc MẶC ĐỊNH «yyyy-MM-ddTHH:mm» = NGÀY HỆ THỐNG + giờ hiện tại của máy khách; chưa biết ngày hệ thống ⇒ giờ máy khách (máy chủ quyết khi ghi). */
export function businessStamp(systemDate: string | null | undefined, now: Date): string {
  const client = clientStamp(now);
  const day = systemDayOf(systemDate);
  return day ? `${day}${client.slice(10)}` : client;
}

/**
 * «Bây giờ» theo NGÀY HỆ THỐNG để SO (giờ thực tế không được sau, hạn tạm giữ đã qua): ngày máy khách đã QUA ngày hệ thống ⇒ «<ngày HT>T23:59» (cả ngày đó đã là quá khứ —
 * Check-in muộn qua nửa đêm nhập 23:50 được, #102 mục 7); còn lại ⇒ ngày hệ thống + giờ hiện tại. Chưa biết ngày hệ thống ⇒ giờ máy khách.
 */
export function businessNow(systemDate: string | null | undefined, now: Date): string {
  const client = clientStamp(now);
  const day = systemDayOf(systemDate);
  if (!day) return client;
  return client.slice(0, 10) > day ? `${day}T23:59` : `${day}${client.slice(10)}`;
}

// ───────────── Giờ nhận / trả THỰC TẾ (dev chốt 2026-12-04, decisions #101) ─────────────
// ĐỔI 2026-12-11 theo dev (sửa #102 mục 4): đồng hồ CHƯA tới ngày hệ thống (đóng ngày trước nửa đêm) ⇒ giờ thực tế = ĐỒNG HỒ THẬT, không ghép ngày hệ thống (ghép là mốc nằm ở tương lai).
// CÙNG luật máy chủ `ReservationActualTimeRules.ActualStamp` / `ActualNow` / `ActualMinDate`. Hạn tạm giữ vẫn dùng businessStamp / businessNow.

/** Đồng hồ máy khách CHƯA tới ngày hệ thống. Chưa biết ngày hệ thống ⇒ false. */
export function clockBehind(systemDate: string | null | undefined, now: Date): boolean {
  const day = systemDayOf(systemDate);
  return !!day && clientStamp(now).slice(0, 10) < day;
}

/** Mốc mặc định của giờ THỰC TẾ: đồng hồ chưa tới ngày hệ thống ⇒ giờ máy khách; còn lại ⇒ businessStamp. */
export function actualDefaultStamp(systemDate: string | null | undefined, now: Date): string {
  return clockBehind(systemDate, now) ? clientStamp(now) : businessStamp(systemDate, now);
}

/** «Bây giờ» để chặn trên giờ THỰC TẾ: đồng hồ chưa tới ngày hệ thống ⇒ giờ máy khách; còn lại ⇒ businessNow. */
export function actualNow(systemDate: string | null | undefined, now: Date): string {
  return clockBehind(systemDate, now) ? clientStamp(now) : businessNow(systemDate, now);
}

/** Chặn dưới của giờ nhận thực tế: 00:00 ngày hệ thống; đồng hồ chưa tới ngày hệ thống ⇒ 00:00 ngày máy khách. Chưa biết ngày hệ thống ⇒ null. */
export function actualMinStamp(systemDate: string | null | undefined, now: Date): string | null {
  const day = systemDayOf(systemDate);
  return day ? `${clockBehind(systemDate, now) ? clientStamp(now).slice(0, 10) : day}T00:00` : null;
}


/** Mốc «yyyy-MM-ddTHH:mm» = phần NGÀY của `dayOf` (mốc mặc định của máy chủ) + giờ «HH:mm» người dùng chọn; thiếu / sai ⇒ null. */
export function composeActual(dayOf: string | null | undefined, time: unknown): string | null {
  const day = typeof dayOf === 'string' && /^\d{4}-\d{2}-\d{2}/.test(dayOf) ? dayOf.slice(0, 10) : null;
  const m = typeof time === 'string' ? /^(\d{1,2}):(\d{2})/.exec(time.trim()) : null;
  if (!day || !m || Number(m[1]) > 23 || Number(m[2]) > 59) return null;
  return `${day}T${m[1].padStart(2, '0')}:${m[2]}`;
}

/** Giờ «HH:mm» của một mốc «yyyy-MM-ddTHH:mm[:ss]»; sai ⇒ null. */
export function timeOfStamp(stamp: string | null | undefined): string | null {
  const m = typeof stamp === 'string' ? /^\d{4}-\d{2}-\d{2}[T ](\d{2}):(\d{2})/.exec(stamp) : null;
  return m ? `${m[1]}:${m[2]}` : null;
}

/**
 * Lỗi giờ thực tế (so theo PHÚT, chuỗi «yyyy-MM-ddTHH:mm» so được): `future` = sau `now`; `before` = trước `min`
 * (Check-in: đầu ngày hệ thống; Check-out: giờ nhận thực tế — R-06-07-7). Máy chủ kiểm lại cùng luật (ReservationActualTimeRules).
 */
export function actualIssue(actual: string | null, now: string | null, min: string | null): 'required' | 'future' | 'before' | null {
  if (!actual) return 'required';
  if (now && actual.slice(0, 16) > now.slice(0, 16)) return 'future';
  return min && actual.slice(0, 16) < min.slice(0, 16) ? 'before' : null;
}

/**
 * So giờ thực tế với giờ chuẩn «HH:mm» của khách sạn (cùng ngày của mốc): Check-in sớm hơn chuẩn ⇒ `early` (phụ thu nhận sớm EAL_IN — Folio, luật hiện có);
 * Check-out muộn hơn chuẩn ⇒ `late` (phụ thu về muộn EAL_OUT); còn lại `normal`. `minutes` = độ lệch tuyệt đối (phút). Thiếu dữ liệu ⇒ null.
 */
export function vsStandard(actual: string | null, standard: string | null | undefined, kind: 'in' | 'out'): { tone: 'early' | 'late' | 'normal'; minutes: number } | null {
  const a = timeOfStamp(actual);
  const s = typeof standard === 'string' ? /^(\d{1,2}):(\d{2})/.exec(standard.trim()) : null;
  if (!a || !s) return null;
  const diff = (Number(a.slice(0, 2)) * 60 + Number(a.slice(3, 5))) - (Number(s[1]) * 60 + Number(s[2]));
  if (kind === 'in' && diff < 0) return { tone: 'early', minutes: -diff };
  if (kind === 'out' && diff > 0) return { tone: 'late', minutes: diff };
  return { tone: 'normal', minutes: Math.abs(diff) };
}

/** «3 giờ 10 phút» / «45 phút» / «2 giờ» (khoá i18n `reservation.dlg.hm` / `.h` / `.m`). */
export function durationText(minutes: number, t: DialogTranslate): string {
  const h = Math.floor(minutes / 60);
  const m = minutes % 60;
  if (h > 0 && m > 0) return t('reservation.dlg.hm', { h, m });
  return h > 0 ? t('reservation.dlg.h', { h }) : t('reservation.dlg.m', { m });
}

/** Tông pill `g-status--*` cho kết quả MỘT dòng lô (khoá từ `itemKey`) — C6 / A9-3. */
export function itemTone(key: string): 'success' | 'neutral' | 'info' | 'error' | 'warn' {
  if (key === 'processed') return 'success';
  if (key === 'error') return 'error';
  if (key === 'held') return 'info';
  if (key === 'dayStopped') return 'warn';
  return 'neutral';
}

/** Tông pill cho mức một dòng xem trước lô (0 Hợp lệ · 1 Cảnh báo · 2 Chặn · 3 Bỏ qua). */
export function levelTone(level: number): 'success' | 'warn' | 'error' | 'neutral' {
  return level === 0 ? 'success' : level === 1 ? 'warn' : level === 2 ? 'error' : 'neutral';
}

