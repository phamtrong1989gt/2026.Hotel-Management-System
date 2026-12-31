// reservation.create.util.ts — hàm THUẦN của hộp «Tạo đơn đặt phòng» (F-06-02; bố cục khối theo canvas dev duyệt 2026-12-03, decisions #73 / #75 — A-146; review độc lập 2026-12-04).
// Kiểu thuê (khoá «Theo giờ» khi khách sạn chưa gán Tiền phòng theo giờ), cặp ngày + giờ, số đêm, tham số tải lại tồn / giá, BẢNG loại phòng (giữ số lượng theo RoomTypeId khi tải lại;
// người mặc định = số phòng × sức chứa; trần Số phòng = còn trống THẬT ∧ CF-10; ≤ 100 người MỖI PHÒNG; khoá ô qua options.disabled; lỗi dòng câu NGẮN + câu đủ), giá + tổng ước tính,
// gộp bảng thành dòng lệnh K01, ánh xạ trường lỗi máy chủ ⇒ ô (Lines[i].* ⇒ dòng), luật ô (validator), đặt cọc. Không tác dụng phụ. Test hành vi: scripts/tests/reservation-create*.test.mjs.
import { CreateDraft, cleaned, emailError, lineTotal, phoneError } from './reservation.form.util';
import { defaultStay, nightsBetween } from './reservation.util';
import { ordererPrefillAllowed } from './reservation.ui.util';

/** Hình thức thuê (ERentalType): 0 = Theo ngày, 1 = Theo giờ. */
export const RENTAL = { Day: 0, Hour: 1 } as const;

/** Trần KỸ THUẬT của ô Số giờ (chống tràn ngày giờ) — không phải luật nghiệp vụ; máy chủ vẫn kiểm độ dài lưu trú. [AI-PROPOSED] */
export const MAX_STAY_HOURS = 999;

// ───────────────────────────── ① Thuê ─────────────────────────────

/**
 * Kiểu thuê ĐƯỢC dùng: «Theo giờ» khi khách sạn chưa gán dịch vụ Tiền phòng theo giờ (`HasRoomHourBinding` = false) ⇒ về «Theo ngày» (ô chọn khoá «Theo giờ» kèm chú thích).
 * Giá trị lạ ⇒ «Theo ngày». «Theo ngày» không khoá theo `HasRoomDayBinding` (luật cũ: vẫn tạo được đơn, chỉ Check-in bị chặn — chú thích noBinding).
 */
export function allowedRental(requested: unknown, hasRoomHourBinding: boolean): 0 | 1 {
  return requested === RENTAL.Hour && hasRoomHourBinding ? RENTAL.Hour : RENTAL.Day;
}

/** Số giờ hợp lệ: số nguyên 1…MAX_STAY_HOURS (chuỗi rỗng / null / số lẻ ⇒ sai). */
export function validHours(hours: unknown): boolean {
  if (hours === null || hours === undefined || hours === '') return false;
  const n = Number(hours);
  return Number.isInteger(n) && n >= 1 && n <= MAX_STAY_HOURS;
}

/** «yyyy-MM-ddTHH:mm» + số giờ ⇒ «yyyy-MM-ddTHH:mm» (tính theo lịch, không theo múi giờ máy); mốc / số giờ sai ⇒ null. */
export function addHours(stamp: string | null | undefined, hours: unknown): string | null {
  if (!stamp || !/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/.test(stamp) || !validHours(hours)) return null;
  const [d, t] = stamp.split('T');
  const [y, m, day] = d.split('-').map(Number);
  const [h, mi] = t.split(':').map(Number);
  const at = new Date(Date.UTC(y, m - 1, day, h, mi) + Number(hours) * 3_600_000);
  const p = (n: number) => String(n).padStart(2, '0');
  return `${at.getUTCFullYear()}-${p(at.getUTCMonth() + 1)}-${p(at.getUTCDate())}T${p(at.getUTCHours())}:${p(at.getUTCMinutes())}`;
}

/** Khung lưu trú GỬI cho lệnh: Theo ngày = nhận / trả người dùng nhập; Theo giờ = nhận + số giờ (giờ trả tự tính, ô Ngày giờ trả ẩn). */
export function effectiveStay(rentalType: unknown, checkIn: string | null, checkOut: string | null, hours: unknown): { checkIn: string | null; checkOut: string | null } {
  return rentalType === RENTAL.Hour ? { checkIn, checkOut: addHours(checkIn, hours) } : { checkIn, checkOut };
}

/** Độ dài lưu trú hiển thị: Theo ngày = số đêm (chỉ phần ngày); Theo giờ = số giờ. Thiếu mốc / số giờ sai ⇒ null. */
export function stayLength(rentalType: unknown, checkIn: string | null, checkOut: string | null, hours: unknown): { unit: 'night' | 'hour'; n: number } | null {
  if (rentalType === RENTAL.Hour) return validHours(hours) ? { unit: 'hour', n: Number(hours) } : null;
  if (!checkIn || !checkOut) return null;
  return { unit: 'night', n: nightsBetween(RENTAL.Day, checkIn, checkOut) };
}

/** Tham số một lượt tải lại: tồn (GetAvailability) và giá (GetPriceQuote theo NGUỒN KHÁCH = nhóm nguồn khách, khoá sơ đồ giá; null = chưa chọn nguồn khách ⇒ không gọi). */
export interface CreateStockQuery {
  availability: { from: string; to: string };
  quote: { partnerGroupId: number; rentalType: 0 | 1; from: string; to: string } | null;
}

/** Id dương thật (số nguyên > 0; chuỗi số không nhận) — Id chọn từ ô tra cứu. */
export function positiveId(value: unknown): value is number {
  return typeof value === 'number' && Number.isInteger(value) && value > 0;
}

/** Dựng tham số tải lại tồn + giá theo khung đang nhập (phần ngày); thiếu mốc / ngày trả trước ngày nhận ⇒ null (không gọi). Chưa chọn nguồn khách ⇒ chỉ tồn (bổ sung dev 2026-12-03). */
export function stockQuery(rentalType: unknown, checkIn: string | null, checkOut: string | null, partnerGroupId: unknown): CreateStockQuery | null {
  if (!checkIn || !checkOut) return null;
  const from = checkIn.slice(0, 10);
  const to = checkOut.slice(0, 10);
  if (to < from) return null;
  const rental = rentalType === RENTAL.Hour ? RENTAL.Hour : RENTAL.Day;
  // ĐỔI 2026-12-04 theo dev (decisions #104): Tồn theo KHOẢNG THỜI GIAN ⇒ gửi đủ NGÀY + GIỜ nhận / trả (nhận sớm / trả muộn đổi Tồn); báo giá vẫn theo ngày.
  return { availability: { from: checkIn.slice(0, 16), to: checkOut.slice(0, 16) }, quote: positiveId(partnerGroupId) ? { partnerGroupId, rentalType: rental, from, to } : null };
}

// ───────────────────────────── ② Bảng loại phòng ─────────────────────────────

/**
 * Thứ tự dòng sau mỗi lần tải lại tồn: MỌI loại trong `stocks` (bỏ trùng Id) — loại CÒN phòng trống (`available` > 0) trước, loại hết phòng xuống cuối (bổ sung 2 dev 2026-12-03),
 * trong mỗi nhóm giữ thứ tự máy chủ (Order, tên) — rồi các loại ĐANG CHỌN (số phòng > 0) không còn trong `stocks` (`stock` = null —
 * giữ để người dùng thấy và tự bỏ; máy chủ chặn loại Ngừng khi lưu). Loại KHÔNG có phòng nào dùng được (`totalRooms` = 0) không lên bảng, trừ khi đang chọn (dev 2026-12-31). Số lượng đã chọn GIỮ theo RoomTypeId (nơi gọi dùng lại dòng cũ cùng Id).
 */
export function planStockRows<S extends { roomTypeId: number; available: number; totalRooms?: number }>(stocks: readonly S[] | null | undefined, selected: readonly { roomTypeId: number; count: unknown }[]): { roomTypeId: number; stock: S | null }[] {
  const seen = new Set<number>();
  const picked = new Set(selected.filter((r) => Number(r.count) > 0).map((r) => r.roomTypeId));
  const open: { roomTypeId: number; stock: S | null }[] = [];
  const full: { roomTypeId: number; stock: S | null }[] = [];
  for (const s of stocks ?? []) {
    if (!s || seen.has(s.roomTypeId) || (s.totalRooms === 0 && !picked.has(s.roomTypeId))) continue;
    seen.add(s.roomTypeId);
    (s.available > 0 ? open : full).push({ roomTypeId: s.roomTypeId, stock: s });
  }

  const out = [...open, ...full];
  for (const r of selected) {
    if (seen.has(r.roomTypeId) || !(Number(r.count) > 0)) continue;
    seen.add(r.roomTypeId);
    out.push({ roomTypeId: r.roomTypeId, stock: null });
  }

  return out;
}

/** Số phòng của dòng ở dạng số nguyên ≥ 0 (ô trống / sai ⇒ 0) — dùng cho tổng, trần, bộ tăng / giảm. */
export function countOf(value: unknown): number {
  const n = Number(value);
  return value !== null && value !== '' && Number.isInteger(n) && n > 0 ? n : 0;
}

/**
 * Số người của dòng sau khi số phòng đổi: chưa sửa tay ⇒ số phòng × sức chứa (`GuestNumber`); đã sửa tay ⇒ giữ; số phòng về 0 ⇒ 0 và bỏ cờ sửa tay.
 * @returns `guests` giá trị mới của ô Người, `edited` cờ «người dùng đã sửa tay».
 */
export function guestsAfterCount(count: unknown, capacity: number, current: unknown, edited: boolean): { guests: unknown; edited: boolean } {
  const c = countOf(count);
  if (c === 0) return { guests: 0, edited: false };
  if (!edited) return { guests: c * Math.max(Number(capacity) || 0, 0), edited: false };
  return { guests: current, edited: true };
}

/**
 * Trần số phòng của một dòng (dev chốt 2026-12-04 «phòng nào không đủ thì KHÔNG THỂ tạo đơn»): số còn trống THẬT của loại (không cộng giới hạn đặt vượt CF-16; tồn âm ⇒ 0)
 * VÀ CF-10 (`maxRooms`) trừ số phòng các dòng khác. Loại không còn trong tồn (`available` null) ⇒ 0 (không đặt được).
 */
export function rowRoomMax(available: number | null, maxRooms: number, othersTotal: number): number {
  const byLimit = Math.max((Number(maxRooms) || 0) - othersTotal, 0);
  return available === null ? 0 : Math.min(byLimit, Math.max(available, 0));
}

/** Ô Số phòng vượt số còn trống THẬT ⇒ lỗi trên ô «Chỉ còn n phòng» (`countOver`, n ≥ 0); trong trần / chưa có tồn ⇒ null. */
export function rowCountOverIssue(count: unknown, available: number | null): CreateFieldError | null {
  if (available === null) return null;
  const c = countOf(count);
  const left = Math.max(available, 0);
  return c > left ? createFieldError(left === 0 ? 'countNone' : 'countOver', left === 0 ? 'countNone' : 'countOver', { n: left }) : null;
}

/** Một đêm của báo giá (khớp ReservationPriceNightDTO). */
export interface CreateNightPrice { date: string; price?: number | null }

/** Cách hiện ô Giá: chưa chọn nguồn khách · theo giờ · thiếu giá · chưa có báo giá · một giá · «từ x» (đêm khác giá). */
export type CreatePriceView =
  | { kind: 'noGroup' } | { kind: 'hour' } | { kind: 'missing' } | { kind: 'none' } | { kind: 'flat'; price: number } | { kind: 'from'; price: number };

/**
 * Ô Giá của một loại phòng theo báo giá (`missing` = máy chủ trả mã / câu thiếu giá). Chưa chọn nguồn khách ⇒ «Chọn nguồn khách để xem giá» (không tra giá). Theo giờ: máy chủ chỉ kiểm
 * bảng giá giờ (không trả giá) ⇒ «theo bảng giá giờ» hoặc «thiếu giá».
 */
export function priceView(rentalType: unknown, nights: readonly CreateNightPrice[], missing: boolean, hasGroup: boolean): CreatePriceView {
  if (!hasGroup) return { kind: 'noGroup' };
  if (rentalType === RENTAL.Hour) return missing ? { kind: 'missing' } : { kind: 'hour' };
  if (missing || nights.some((n) => n.price === null || n.price === undefined)) return { kind: 'missing' };
  if (nights.length === 0) return { kind: 'none' };
  const prices = nights.map((n) => n.price as number);
  const min = Math.min(...prices);
  return prices.every((p) => p === min) ? { kind: 'flat', price: min } : { kind: 'from', price: min };
}

/** Chữ gợi ý (tooltip) giá từng đêm: «dd/MM/yyyy: giá» nối « · »; đêm thiếu giá dùng `missingText`. `format` định dạng số (nơi gọi truyền theo ngôn ngữ). */
export function nightsTip(nights: readonly CreateNightPrice[], format: (n: number) => string, missingText: string): string {
  return nights.map((n) => {
    const [y, m, d] = String(n.date).slice(0, 10).split('-');
    const price = n.price === null || n.price === undefined ? missingText : format(n.price);
    return `${d}/${m}/${y}: ${price}`;
  }).join(' · ');
}

/** Giá nhập tay hợp lệ để TÍNH tổng (số nguyên 0…9.999.999.999.999; máy chủ vẫn kiểm). */
function manualPriceOf(value: unknown): number | null {
  if (value === null || value === undefined || value === '') return null;
  const n = Number(value);
  return Number.isInteger(n) && n >= 0 && n <= 9_999_999_999_999 ? n : null;
}

/**
 * Tổng ước tính của một dòng (giá NET đã gồm thuế phí — chốt 5 A-146): giá tay đang mở ⇒ giá tay × số đêm × số phòng (MỘT giá cho mọi đêm — `ManualPrice`);
 * còn lại Σ giá đêm × số phòng. Số phòng 0 ⇒ 0. Theo giờ / thiếu giá / chưa có báo giá / giá tay sai ⇒ null (chưa tính được).
 */
export function rowEstimate(rentalType: unknown, nights: readonly CreateNightPrice[], nightCount: number, count: unknown, manual: { open: boolean; price: unknown }): number | null {
  const c = countOf(count);
  if (c === 0) return 0;
  if (rentalType === RENTAL.Hour) return null;
  if (manual.open) {
    const price = manualPriceOf(manual.price);
    return price === null || nightCount <= 0 ? null : price * nightCount * c;
  }

  return lineTotal([...nights], c);
}

/** Tổng ở chân hộp: số phòng, số người (ô sai tính 0), tổng ước tính (null khi một dòng ĐANG CHỌN chưa tính được giá). */
export function createSummary(rows: readonly { count: unknown; guests: unknown; estimate: number | null }[]): { rooms: number; guests: number; total: number | null } {
  let rooms = 0;
  let guests = 0;
  let total: number | null = 0;
  for (const r of rows) {
    const c = countOf(r.count);
    if (c === 0) continue;
    rooms += c;
    guests += countOf(r.guests);
    total = total === null || r.estimate === null ? null : total + r.estimate;
  }

  return { rooms, guests, total };
}

/** Trạng thái thuần của một dòng bảng (đọc từ nhóm control của dòng). */
export interface CreateRowState {
  roomTypeId: number; count: unknown; guests: unknown; manualOpen: boolean; manualPrice: unknown; manualPriceReason: unknown;
}

/**
 * Gộp BẢNG thành dòng lệnh K01 (`CreateReservationCommand.Lines` — KHÔNG đổi BE): mỗi loại có số phòng ≠ 0 (ô trống / 0 bỏ qua; số âm / lẻ giữ để `firstCreateError` báo `count`).
 * `Adults` của máy chủ là số người MỖI PHÒNG ⇒ tổng người chia đều cho các phòng; chia không hết ⇒ HAI dòng cùng loại (phần dư +1 người) để tổng người gửi đi đúng bằng ô Người
 * (máy chủ cộng dồn tồn theo loại trên mọi dòng — A-109). Ô Người sai ⇒ một dòng, `adults` = giá trị thô (để `firstCreateError` báo `adults`). Giá tay chỉ khi đang mở VÀ thuê ngày.
 */
export function rowsToDraftLines(rows: readonly CreateRowState[], rentalType: unknown = RENTAL.Day): CreateDraft['lines'] {
  const out: CreateDraft['lines'] = [];
  for (const r of rows) {
    if (r.count === null || r.count === undefined || r.count === '' || Number(r.count) === 0) continue;
    // Thuê giờ: khối Giá tay ẩn ⇒ giá tay đã nhập coi là TẮT (giữ trong form, không gửi — ui-design 2.7, R-06-02-11).
    const manual = r.manualOpen === true && rentalType !== RENTAL.Hour;
    const base = { roomTypeId: r.roomTypeId, checkInTime: null, checkOutTime: null, useManualPrice: manual, manualPrice: manual ? r.manualPrice : null, manualPriceReason: manual ? r.manualPriceReason : null };
    const count = Number(r.count);
    const guests = r.guests === null || r.guests === undefined || r.guests === '' ? null : Number(r.guests);
    if (!Number.isInteger(count) || count < 1 || guests === null || !Number.isInteger(guests) || guests < 0) {
      out.push({ ...base, count: r.count, adults: r.guests });
      continue;
    }

    const each = Math.floor(guests / count);
    const extra = guests % count;
    if (extra > 0) out.push({ ...base, count: extra, adults: each + 1 });
    if (count - extra > 0) out.push({ ...base, count: count - extra, adults: each });
  }

  return out;
}

// ───────────────────────────── Lỗi, người đặt ─────────────────────────────

/**
 * Khối của hộp = `data-section` của mẫu (bố cục #120, KHÔNG số thứ tự — dev 2026-12-04): `stay` Thời gian lưu trú · `source` Đối tác và nguồn đặt · `rooms` Chọn phòng (kể cả 3 công tắc của đơn)
 * · `note` Ghi chú (không luật nào gây lỗi) · `orderer` Người đặt (kể cả Thanh toán) · `deposit` Đặt cọc.
 */
export type CreateSection = 'stay' | 'source' | 'rooms' | 'note' | 'orderer' | 'deposit';

/** Tìm khối chứa ô gây lỗi (khoá `reservation.create.err.*`); khoá lạ ⇒ null. */
export function errorSection(key: string | null | undefined): CreateSection | null {
  switch (key) {
    case 'rental': case 'dates': case 'stayOrder': case 'hours': case 'checkInPast': return 'stay';
    case 'partnerGroup': case 'partner': case 'onlineCode': return 'source';
    case 'lines': case 'count': case 'adults': case 'limit': case 'manualReason': case 'manualPrice': case 'manualHour': case 'overbookLimit': case 'holdPast': return 'rooms';   // #120: «Giữ phòng đến» ở đầu khối Chọn phòng
    case 'name': case 'contact': case 'phone': case 'email': case 'payment': return 'orderer';
    case 'depositAmount': case 'depositService': case 'depositNoService': case 'depositRef': return 'deposit';   // vòng 7: thẻ Đặt cọc ở cột phải (giữa khối Người đặt và Tóm tắt)
    default: return null;
  }
}

/** Đối tác trả về từ SearchPartners (`ReservationPartnerOptionDTO`: kèm nhóm nguồn khách mặc định). */
export interface CreatePartnerOption { id: number; partnerGroupId?: number | null; partnerGroupName?: string | null }

/**
 * Nhóm của đối tác vừa chọn (dev chốt 2026-12-03: nhóm đối tác chọn TRƯỚC, thay R-06-02-5 — KHÔNG còn tự đặt nhóm): form nhớ để biết khi đổi nhóm thì đối tác còn thuộc nhóm không
 * (`partnerAfterGroupChange`). Không thấy mục / đối tác không có nhóm / bỏ chọn ⇒ null.
 */
export function groupOfPartner(id: unknown, items: readonly CreatePartnerOption[] | null | undefined): { id: number; name: string | null } | null {
  if (id === null || id === undefined || id === '') return null;
  const item = (items ?? []).find((x) => x && String(x.id) === String(id));
  return item && positiveId(item.partnerGroupId) ? { id: item.partnerGroupId, name: cleaned(item.partnerGroupName) } : null;
}

/** Khách có hồ sơ trả về từ SearchCustomers (`{ id, fullName, phone, email }`). */
export interface CreateCustomerOption { id: number; fullName?: string | null; phone?: string | null; email?: string | null }

/**
 * Điền người đặt khi chọn khách có hồ sơ: lấy họ tên / điện thoại / email của mục vừa chọn; trường mục không có ⇒ GIỮ chữ đang nhập. Không thấy mục / hồ sơ đã ẩn danh
 * (`ordererPrefillAllowed` — một chỗ so) ⇒ null (không điền). Không tác dụng phụ.
 */
export function customerFill(
  id: unknown, items: readonly CreateCustomerOption[] | null | undefined, current: { ordererFullName: unknown; ordererPhone: unknown; ordererEmail: unknown },
): { ordererFullName: unknown; ordererPhone: unknown; ordererEmail: unknown } | null {
  if (id === null || id === undefined || id === '') return null;
  const item = (items ?? []).find((x) => x && String(x.id) === String(id));
  if (!item || !ordererPrefillAllowed({ ordererFullName: item.fullName ?? null })) return null;
  return {
    ordererFullName: cleaned(item.fullName) ?? current.ordererFullName,
    ordererPhone: cleaned(item.phone) ?? current.ordererPhone,
    ordererEmail: cleaned(item.email) ?? current.ordererEmail,
  };
}

// ───────────────────────────── Dễ nhập (bổ sung 2 dev 2026-12-03) ─────────────────────────────

/**
 * MỘT thứ tự Tab = thứ tự DOM = thứ tự mắt đọc: cột trái từ trên xuống rồi cột phải (bố cục #120 — bản mẫu dev chốt 2026-12-09): Thời gian lưu trú (Kiểu thuê · Nhận · Trả / Số giờ)
 * → Đối tác và nguồn đặt (Nhóm đối tác · Đối tác · Nguồn đặt phòng · Mã đặt phòng trực tuyến) → Chọn phòng (công tắc Khách đoàn → Tên đặt phòng; công tắc Tạm giữ → Giữ phòng đến;
 * rồi Số phòng của bảng) → Ghi chú → CỘT PHẢI Người đặt (Họ tên · Điện thoại · Email · Thanh toán) → Đặt cọc. Công tắc không gây lỗi nên không có trong mảng. Con trỏ khi bấm Lưu còn lỗi
 * do lõi chọn theo DOM; test so thứ tự `data-field` trong mẫu với mảng này.
 */
export const CREATE_FIELD_ORDER = [
  'rentalHour', 'stayFrom', 'timeIn', 'stayTo', 'timeOut', 'stayHours',   // Thời gian lưu trú: công tắc «Thuê theo giờ» (D10, 2026-12-24) rồi MỘT hàng 4 ô (thuê giờ: Ngày nhận · Giờ nhận · Số giờ)
  'partnerGroupId', 'partnerId', 'bookingStatusId', 'onlineCode',   // Đối tác và nguồn đặt: một hàng, cùng khuôn cột
  'bookingName', 'holdUntil', 'count',   // Chọn phòng: ô phụ thuộc dưới công tắc (Khách đoàn trước Tạm giữ), rồi bảng loại phòng
  'note',   // Ghi chú (cuối cột trái)
  'ordererFullName', 'ordererPhone', 'ordererEmail', 'paymentId',   // cột phải: Người đặt
  'depositAmount', 'depositServiceId', 'depositPaymentRef',   // cột phải: Đặt cọc (giữa Người đặt và Tóm tắt)
] as const;

/**
 * Bề rộng cột của bảng chọn phòng (g-simple-table `fixed`; bản 2 bỏ cột Sức chứa — thành dòng phụ dưới tên):
 * Còn trống 6rem («n / tổng» + thanh %; hết hoặc đặt vượt thì chữ NGẮN «Hết phòng» / «Vượt n», tổng số ở tooltip — câu dài hơn là đè sang cột Giá), Giá 9rem (giá + chỗ ✎ LUÔN có), Số phòng 11.5rem (ct-stepper sm ~89 px + câu lỗi NGẮN cùng hàng ≤ ~65 px «Chỉ còn n» / «Chưa có giá» — review #8: lỗi KHÔNG
 * chèn dòng dưới stepper), Số người 9.5rem (ct-stepper sm + chỗ icon vượt sức chứa / lỗi luôn có); Loại phòng lấy phần còn lại (≥ 200 px). Dòng 21: bề rộng cố định — đổi trạng thái không đổi kích thước.
 */
export const CREATE_COLUMN_WIDTHS = { available: '6rem', price: '9rem', count: '11.5rem', guests: '9.5rem' } as const;

/** Tổng bề rộng (px, 1rem = 16px) các cột cố định — phải chừa ≥ 200 px cho cột Loại phòng trong cột trái của hộp `dialog-3xl` (1440 px — dev 2026-12-04; trước `dialog-2xl` ≈ 780 px cột trái, nay rộng hơn) (không cuộn ngang). */
export function fixedColumnsPx(widths: Readonly<Record<string, string>>): number {
  return Object.values(widths).reduce((sum, w) => sum + (w.endsWith('rem') ? parseFloat(w) * 16 : parseFloat(w)), 0);
}

/** Ô ĐẦU TIÊN theo thứ tự Tab — công tắc «Thuê theo giờ» (UI-06-02-12, E10; D10 2026-12-24). Mở hộp KHÔNG tự đặt con trỏ vào ô nào (form-dialog.md «Validate = CHỈ lõi»). */
export const CREATE_FIRST_FIELD = 'rentalHour';

/** Ô nhận con trỏ + phần cần cuộn tới khi bấm Lưu còn lỗi `key` (`field` = `data-field` trong mẫu; null = chỉ cuộn tới phần). Lỗi ngày / thứ tự ⇒ đúng ô của cặp ngày + giờ (`stayErrorField`). */
export function errorFocus(key: string | null | undefined, rentalType: unknown, parts?: Partial<StayParts>): { section: CreateSection | null; field: string | null } {
  const stay = key === 'dates' || key === 'stayOrder' ? stayErrorField(key, rentalType, parts ?? {}) : null;
  if (stay) return { section: errorSection(key), field: stay };
  const field: Record<string, string> = {
    partnerGroup: 'partnerGroupId', partner: 'partnerId', rental: 'rentalHour', hours: 'stayHours', checkInPast: 'stayFrom',
    lines: 'count', count: 'count', adults: 'guests', limit: 'count', overbookLimit: 'count',
    name: 'ordererFullName', contact: 'ordererPhone', phone: 'ordererPhone', email: 'ordererEmail', payment: 'paymentId', holdPast: 'holdUntil', onlineCode: 'onlineCode',
    depositAmount: 'depositAmount', depositService: 'depositServiceId', depositNoService: 'depositServiceId', depositRef: 'depositPaymentRef',
  };
  return { section: errorSection(key), field: key ? field[key] ?? null : null };
}

/**
 * Ô CHỮ một dòng mà Enter được phép lưu đơn (dev 2026-12-24, review UX D3): Họ tên · Điện thoại · Email người đặt, Tên đặt phòng, Mã OTA, Ghi chú ngắn, Mã giao dịch của cọc.
 * KHÔNG gồm ô số / bước tăng giảm (`count`, `guests`, `stayHours`, `depositAmount`), ô ngày / giờ, ô tìm (nhóm đối tác, đối tác) — Enter của chúng chốt giá trị đang gõ / chọn gợi ý, không phải lưu.
 */
export const ENTER_SAVE_FIELDS: readonly string[] = ['ordererFullName', 'ordererPhone', 'ordererEmail', 'bookingName', 'onlineCode', 'note', 'depositPaymentRef'];

/**
 * Enter trong hộp ⇒ «Đặt phòng» khi: phím ở một ô NHẬP một dòng (không ô ghi chú nhiều dòng, không nút / ô chọn — Enter của chúng giữ nghĩa riêng), ô đó là ô CHỮ
 * của {@link ENTER_SAVE_FIELDS} (ô số / ngày / tìm: không) VÀ form hợp lệ. `field` = `data-field` của ô chứa phím; thiếu ⇒ không lưu.
 */
export function enterSaves(tagName: string | null | undefined, valid: boolean, field?: string | null): boolean {
  return valid && String(tagName ?? '').toUpperCase() === 'INPUT' && !!field && ENTER_SAVE_FIELDS.includes(field);
}

/**
 * Từ khoá tìm hồ sơ khách theo CHÍNH ô người đặt (một ô tìm theo tên HOẶC điện thoại): đã gắn hồ sơ ⇒ không tìm; điện thoại có ≥ 4 chữ số ⇒ tìm theo điện thoại (gõ SĐT trước cũng tìm
 * được); còn lại họ tên ≥ 2 ký tự (luật máy chủ A-109). Không thấy ⇒ chữ đã gõ GIỮ làm người đặt mới (không phải xoá gõ lại).
 */
export function customerKey(name: unknown, phone: unknown, linkedCustomerId: unknown): string | null {
  if (linkedCustomerId !== null && linkedCustomerId !== undefined && linkedCustomerId !== '') return null;
  const p = cleaned(phone);
  if (p !== null && p.replace(/\D/g, '').length >= 4) return p.slice(0, 100);
  const n = cleaned(name);
  return n !== null && n.length >= 2 ? n.slice(0, 100) : null;
}

// ───────────────────────────── Ghi chú dưới ô / lỗi máy chủ (ui-design 2.7, 2.8) ─────────────────────────────

// Nhóm đối tác chọn TRƯỚC, đối tác lọc theo nhóm (dev chốt 2026-12-03, thay R-06-02-5 «chọn đối tác ⇒ điền nhóm»; ui-design 9.1 dòng 28).

/**
 * Tham số tìm của ô Đối tác (`queryParams` của ct-select-for-api → SearchPartners?partnerGroupId=&activeOnly=true — BE mới 2026-12-03): chưa có nhóm ⇒ null (ô khoá, không tìm).
 * Lõi so theo NỘI DUNG: tham số đổi ⇒ bỏ danh sách đang hiện + lượt tìm cũ đang bay, tìm lại theo nhóm mới.
 */
export function partnerQueryOf(groupId: unknown): Record<string, string> | null {
  return positiveId(groupId) ? { partnerGroupId: String(groupId), activeOnly: 'true' } : null;
}

/**
 * Nguồn của ô Đối tác theo nhóm: tham số tìm + danh sách BAN ĐẦU (≤ 20 đối tác đang Sử dụng của nhóm — mở ô thấy ngay). Gọi lại MỖI lần đổi nhóm (Observable mới ⇒ lõi nhận
 * `[filteredOptions]` mới cùng lượt với `[queryParams]`). Chưa có nhóm ⇒ `empty()`, KHÔNG gọi `fetch`. Thuần — `fetch` / `empty` do component truyền (HTTP / `of([])`).
 */
export function partnerSourceOf<T>(groupId: unknown, fetch: (groupId: number) => T, empty: () => T): { query: Record<string, string> | null; initial: T } {
  return positiveId(groupId) ? { query: partnerQueryOf(groupId), initial: fetch(groupId) } : { query: null, initial: empty() };
}

/**
 * Đổi nhóm đối tác: đối tác đang chọn THUỘC nhóm mới ⇒ giữ (trả id); không thuộc / không rõ nhóm của đối tác / nhóm mới trống ⇒ null (form xoá đối tác — máy chủ cũng chặn
 * PARTNER_NOT_IN_GROUP). `partnerGroupId` = nhóm của đối tác đang chọn (`groupOfPartner` / đối tác mặc định).
 */
export function partnerAfterGroupChange(partnerId: unknown, partnerGroupId: number | null | undefined, newGroupId: unknown): number | null {
  if (!positiveId(partnerId) || !positiveId(newGroupId)) return null;
  return partnerGroupId === newGroupId ? partnerId : null;
}

/**
 * Nhóm đang chọn KHÔNG có đối tác đang Sử dụng nào (danh sách ban đầu của nhóm về RỖNG — không phải lỗi tra cứu) ⇒ câu «Nhóm này chưa có đối tác đang sử dụng — thêm ở màn Đối tác»
 * (box cảnh báo khối 1 + câu lỗi ô Đối tác khi Lưu) để người dùng không tưởng lỗi. `emptyGroupId` = nhóm có danh sách rỗng gần nhất; khác nhóm đang chọn ⇒ false (kết quả cũ).
 */
export function partnerGroupEmpty(groupId: unknown, emptyGroupId: number | null | undefined): boolean {
  return positiveId(groupId) && emptyGroupId === groupId;
}

/** Đối tác mặc định «Khách lẻ» của khách sạn (GetFormContext.defaultPartner — máy chủ chỉ trả khi đối tác và nhóm đang Sử dụng). */
export interface CreateDefaultPartner { id: number; name?: string | null; partnerGroupId: number }

/** Mở hộp: có đối tác mặc định ⇒ điền sẵn nhóm = nhóm của nó + đối tác = nó (bảng giá hiện ngay); thiếu / id hỏng ⇒ null (để trống, người dùng chọn nhóm trước). */
export function defaultPartnerFill(p: CreateDefaultPartner | null | undefined): { partnerGroupId: number; partnerId: number; name: string | null } | null {
  if (!p || !positiveId(p.id) || !positiveId(p.partnerGroupId)) return null;
  return { partnerGroupId: p.partnerGroupId, partnerId: p.id, name: cleaned(p.name) };
}

// ───────────── Rút gọn form Tạo đơn (DEV CHỐT 2026-12-04, decisions #105 — «dùng cái sẵn có, người dùng cuối càng đơn giản càng tốt») ─────────────

/** Mã hình thức thanh toán chọn sẵn khi mở form Tạo đơn (S1 — danh mục MOD-01 `Payment.Code`, không thêm cột / cấu hình). */
export const DEFAULT_PAYMENT_CODE = 'TIEN_MAT';

/**
 * S1 (decisions #105): ô Thanh toán còn TRỐNG ⇒ id của mục có `code === 'TIEN_MAT'` trong danh sách đang Sử dụng (GetFormContext.payments) để chọn sẵn; ô đã có giá trị
 * (người dùng đã chọn) hoặc danh mục KHÔNG có mã đó (khách sạn khác) ⇒ null = không đổi (để trống như cũ — ô vẫn bắt buộc, vẫn đổi được). Thuần.
 */
export function defaultPaymentId(payments: readonly { id: number; code?: string | null }[] | null | undefined, current: unknown): number | null {
  if (positiveId(current)) return null;
  const hit = (payments ?? []).find((p) => p?.code === DEFAULT_PAYMENT_CODE && positiveId(p.id));
  return hit ? hit.id : null;
}

// ĐỔI 2026-12-04 theo dev (decisions #107 mục 8): bỏ `otaGroupOf` (#105 S2) — ô «Mã đặt phòng trực tuyến» LUÔN hiện, không phụ thuộc nhóm OTA.

/** S3 (decisions #105): ô chỉ hiện theo điều kiện (Tên đặt phòng theo Khách đoàn) — đang ẨN mà còn giá trị ⇒ true (form xoá giá trị). Thuần. */
export function mustClearHidden(shown: boolean, value: unknown): boolean {
  return !shown && value !== null && value !== undefined && value !== '';
}

/**
 * L1 (decisions #105): danh sách ban đầu của ô Đối tác (SearchPartners theo nhóm, activeOnly — lọc TRƯỚC khi cắt 20) có ĐÚNG MỘT đối tác ⇒ trả đối tác đó để chọn sẵn.
 * Không chọn khi: 0 / ≥ 2 đối tác · danh sách thuộc nhóm CŨ (`listGroupId` ≠ nhóm đang chọn — đổi nhóm khi đang tải) · ô Đối tác đã có giá trị (người dùng / đối tác mặc định). Thuần.
 */
export function solePartnerPick<T extends { id: number }>(list: readonly T[] | null | undefined, listGroupId: number, currentGroupId: unknown, currentPartnerId: unknown): T | null {
  if (!list || list.length !== 1 || !positiveId(list[0]?.id)) return null;
  if (currentGroupId !== listGroupId || positiveId(currentPartnerId)) return null;
  return list[0];
}

/** Người MỖI phòng vượt sức chứa của loại (cảnh báo mềm — máy chủ cũng chỉ cảnh báo, R-06-02-26); số phòng 0 / ô sai ⇒ false. */
export function overCapacity(count: unknown, guests: unknown, capacity: number): boolean {
  const c = countOf(count);
  return c > 0 && capacity > 0 && countOf(guests) > c * capacity;
}

/** Đích của lỗi máy chủ trong hộp Tạo đơn: ô của FORM · ô của MỘT dòng bảng (theo loại phòng) · «chưa chọn phòng» (dòng Tóm tắt) · không gắn ô (dải chân hộp). */
export type CreateServerTarget =
  | { kind: 'form'; field: string } | { kind: 'row'; roomTypeId: number; control: 'count' | 'guests' | 'manualPrice' } | { kind: 'lines' } | null;

/**
 * Ánh xạ trường lỗi máy chủ ⇒ ô của hộp Tạo đơn (review #5 / #6 — trước đây rơi lên dải đầu hộp vì form không có control cùng tên):
 * `CheckInTime` ⇒ Ngày nhận · `CheckOutTime` ⇒ Ngày trả (thuê giờ: Số giờ) · `Lines[i].Count` / `RoomTypeId` ⇒ Số phòng của dòng có loại phòng của DÒNG LỆNH i
 * (`lines` = đúng mảng dòng đã gửi — một dòng bảng có thể thành hai dòng lệnh, `rowsToDraftLines`) · `Lines[i].Adults` ⇒ Số người · `Lines[i].ManualPrice*` /
 * `UseManualPrice` ⇒ giá tay của dòng (ô Giá + nút ✎) · `Lines` / chỉ số ngoài mảng ⇒ «chưa chọn phòng» · mã trùng `ONLINE_CODE_DUPLICATE` (máy chủ chưa trả field) ⇒ Mã OTA ·
 * còn lại camelCase. Không có field ⇒ null.
 */
export function createServerTarget(code: string | null | undefined, field: string | null | undefined, rentalType: unknown, lines: readonly { roomTypeId: unknown }[]): CreateServerTarget {
  if (code === 'ONLINE_CODE_DUPLICATE') return { kind: 'form', field: 'onlineCode' };
  if (!field) return null;
  const m = /^Lines\[(\d+)\]\.(\w+)$/.exec(field);
  if (m) {
    const line = lines[Number(m[1])];
    if (!line || !positiveId(line.roomTypeId)) return { kind: 'lines' };
    const property = m[2];
    const control = property === 'Adults' ? 'guests' : /^(UseManualPrice|ManualPrice|ManualPrices|ManualPriceReason)$/.test(property) ? 'manualPrice' : 'count';
    return { kind: 'row', roomTypeId: line.roomTypeId, control };
  }
  if (field === 'Lines') return { kind: 'lines' };
  if (field === 'CheckInTime') return { kind: 'form', field: 'stayFrom' };
  if (field === 'CheckOutTime') return { kind: 'form', field: rentalType === RENTAL.Hour ? 'stayHours' : 'stayTo' };
  return { kind: 'form', field: field.charAt(0).toLowerCase() + field.slice(1) };
}

// ───────────────────────────── Khoá ô của dòng · lỗi dòng NGẮN (review Tạo đơn 2026-12-04 #4 / #6 / #8) ─────────────────────────────

/**
 * Khoá ô của MỘT dòng bảng: Số phòng khoá khi loại hết phòng trống (≤ 0 / không còn trong tồn) VÀ chưa chọn (còn số đã chọn ⇒ mở để giảm); Số người khoá khi Số phòng = 0
 * (dev 2026-12-04 ảnh 29). Khoá đi qua `options.disabled` (đối tượng options MỚI — `withDisabled`): ct-* lõi đặt lại trạng thái control theo options ở ngOnInit / ngOnChanges
 * nên `control.disable()` gọi tay bị bật lại (review #4).
 */
export function rowLocks(count: unknown, available: number | null): { count: boolean; guests: boolean } {
  const c = countOf(count);
  return { count: (available === null || available <= 0) && c === 0, guests: c === 0 };
}

/**
 * Dòng ĐANG CHỌN (số phòng > 0) mà loại chưa có giá khi thuê ngày và KHÔNG dùng giá tay ⇒ lỗi `priceMissing` trên ô Số phòng của dòng (review #6 — trước đây chỉ biết khi bấm Lưu,
 * THIEU_GIA lên dải đầu hộp). `priceKind` = `priceView(...).kind`. Thuê giờ / chưa chọn / có giá / giá tay ⇒ null.
 */
export function rowPriceIssue(count: unknown, rentalType: unknown, priceKind: CreatePriceView['kind'], manualOpen: boolean): CreateFieldError | null {
  if (countOf(count) === 0 || rentalType === RENTAL.Hour || manualOpen) return null;
  return priceKind === 'missing' ? createFieldError('priceMissing') : null;
}

// ───────────────────────────── Luật ô bổ sung (review #16 / #17 / #21) ─────────────────────────────

/** Khoảng lưu trú quá 366 ngày (`ReservationRules.StayTooLong` — so PHẦN NGÀY) ⇒ lỗi trên ô Ngày trả (review #16: trước chỉ máy chủ chặn). Thiếu ngày ⇒ false. */
export function stayTooLong(from: unknown, to: unknown): boolean {
  const a = dateKey(from);
  const b = dateKey(to);
  if (!a || !b) return false;
  const days = (Date.UTC(+b.slice(0, 4), +b.slice(5, 7) - 1, +b.slice(8, 10)) - Date.UTC(+a.slice(0, 4), +a.slice(5, 7) - 1, +a.slice(8, 10))) / 86_400_000;
  return days > MAX_STAY_NIGHTS;
}

/** Trần số đêm một khoảng lưu trú — khớp `ReservationRules.MaxStayNights` (366). */
export const MAX_STAY_NIGHTS = 366;

/** «Giữ phòng đến» SAU ngày nhận (R-06-02-23 «NÊN không sau ngày nhận» — cảnh báo MỀM, vẫn lưu; review #17). So phần ngày; không tạm giữ / thiếu mốc ⇒ false. */
export function holdAfterCheckIn(isHold: unknown, holdUntil: unknown, checkIn: string | null | undefined): boolean {
  const hold = dateKey(holdUntil);
  const day = dateKey(checkIn);
  return isHold === true && !!hold && !!day && hold > day;
}

/** Mọi đêm có giá của các dòng ĐANG CHỌN đều là giá NET (đã gồm thuế phí — `isNET` của báo giá; giá tay luôn NET, R-06-02-13). Một đêm `isNET` = false ⇒ false (review #21). */
export function selectedNightsNet(rows: readonly { count: unknown; manualOpen: boolean; nights: readonly { isNET?: boolean | null }[] }[]): boolean {
  return rows.every((r) => countOf(r.count) === 0 || r.manualOpen || r.nights.every((n) => n.isNET !== false));
}

// ───────────────────────────── Lỗi TRÊN Ô (dev 2026-12-04 «LUÔN ƯU TIÊN validate CHUẨN FORM») ─────────────────────────────
// Mỗi luật gắn được vào ô = VALIDATOR của control (hàm thuần dưới đây — CÙNG luật máy chủ R-06-02-18…20 / firstCreateError); ct-* của lõi hiện câu `messageKey` dưới ô
// (mat-error) khi ô đã chạm HOẶC sau khi bấm Lưu (markAllAsTouched). KHÔNG hộp g-note--error cho lỗi thuộc ô.

/** Lỗi trên ô dạng hợp đồng `{ <khoá>: { messageKey, params? } }` của ct-* lõi — câu `reservation.create.err.<khoá>`. */
export type CreateFieldError = Record<string, { messageKey: string; params?: Record<string, unknown> }>;

/** Dựng lỗi trên ô với câu `reservation.create.err.<key>` (khoá lỗi = `key`; `as` đổi khoá lỗi — vd ô chọn / ngày-giờ của lõi chỉ hiện khoá `required`). */
export function createFieldError(key: string, as: string = key, params?: Record<string, unknown>): CreateFieldError {
  return { [as]: { messageKey: `reservation.create.err.${key}`, ...(params ? { params } : {}) } };
}

/** Người đặt chưa có cả điện thoại lẫn email (R-06-02-18 — một trong hai bắt buộc). */
export function contactMissing(phone: unknown, email: unknown): boolean { return cleaned(phone) === null && cleaned(email) === null; }

/** Ô Điện thoại: sai ký tự / quá 20 ⇒ `phone`; trống mà Email cũng trống ⇒ `contact` (lỗi đặt trên CẢ HAI ô — gõ một ô ⇒ ô kia hết lỗi). */
export function ordererPhoneIssue(phone: unknown, email: unknown): CreateFieldError | null {
  if (phoneError(phone)) return createFieldError('phone');
  return contactMissing(phone, email) ? createFieldError('contact') : null;
}

/** Ô Email: sai định dạng / quá 100 ⇒ `email`; trống mà Điện thoại cũng trống ⇒ `contact`. */
export function ordererEmailIssue(email: unknown, phone: unknown): CreateFieldError | null {
  if (emailError(email)) return createFieldError('email');
  return contactMissing(phone, email) ? createFieldError('contact') : null;
}

/**
 * Ô «Giữ phòng đến»: đang Tạm giữ mà hạn < thời điểm hiện tại ⇒ `holdPast` (cùng luật firstCreateError). Khoá lỗi là `required` vì ct-datetime của lõi chỉ hiện câu của
 * `required` / min / max / server (chưa có `messageKey` tuỳ biến như ct-date — GAP lõi); không có dấu * (validator không phải Validators.required).
 */
export function holdUntilIssue(isHold: unknown, holdStamp: string | null, nowStamp: string): CreateFieldError | null {
  return isHold === true && !!holdStamp && holdStamp < nowStamp ? createFieldError('holdPast', 'required') : null;
}

/** Ô Số giờ (chỉ khi thuê giờ): số nguyên 1…999 (validHours) ⇒ ngược lại `hours`. */
export function hoursIssue(rentalType: unknown, hours: unknown): CreateFieldError | null {
  return rentalType === RENTAL.Hour && !validHours(hours) ? createFieldError('hours') : null;
}

/** Ô Số phòng của một dòng bảng: trống / 0 hợp lệ; số âm / lẻ ⇒ `count` (máy chủ: số nguyên ≥ 1 cho dòng được gửi). */
export function rowCountIssue(value: unknown): CreateFieldError | null {
  if (value === null || value === undefined || value === '') return null;
  const n = Number(value);
  return Number.isInteger(n) && n >= 0 ? null : createFieldError('count');
}

/** Trần số người MỖI PHÒNG (R-06-02-26 — `Adults` 0…100 là số người của MỘT phòng-đơn; khớp `ReservationService.ValidateCreate`). */
export const MAX_GUESTS_PER_ROOM = 100;

/**
 * Ô Số người của một dòng bảng (review Tạo đơn #2 — luật MỖI PHÒNG, không phải tổng dòng): số nguyên ≥ 0 mà `ceil(người / số phòng) ≤ 100` — đúng phần chia của
 * `rowsToDraftLines` (phòng nhiều người nhất nhận `ceil`); số phòng 0 / sai ⇒ chia cho 1. Trống hợp lệ. Sai ⇒ `adults` (câu «Số người mỗi phòng từ 0 đến 100»).
 */
export function rowGuestsIssue(value: unknown, count: unknown): CreateFieldError | null {
  if (value === null || value === undefined || value === '') return null;
  const n = Number(value);
  if (!Number.isInteger(n) || n < 0) return createFieldError('adults');
  return Math.ceil(n / Math.max(countOf(count), 1)) <= MAX_GUESTS_PER_ROOM ? null : createFieldError('adults');
}

/** Trần ↑ của ô Số người của MỘT dòng = số phòng × 100 (mỗi phòng tối đa 100 — R-06-02-26); số phòng 0 ⇒ 100 (ô khoá). */
export function guestsRowMax(count: unknown): number {
  return Math.max(countOf(count), 1) * MAX_GUESTS_PER_ROOM;
}

/** Ô lỗi ĐẦU theo thứ tự Tab (`CREATE_FIELD_ORDER`) — để bấm Lưu đặt con trỏ đúng ô; không ô nào lỗi ⇒ null. */
export function firstInvalidField(order: readonly string[], isInvalid: (field: string) => boolean): string | null {
  return order.find((field) => isInvalid(field)) ?? null;
}

/**
 * Lỗi KHÔNG gắn được vào MỘT ô (còn hiện ở dạng khác — không hộp lỗi theo khối): chưa có ngày hệ thống (dải đầu hộp) · chưa chọn phòng nào (dòng Tóm tắt tông lỗi)
 * · vượt trần phòng-đơn CF-10 (hộp dưới bảng — mô tả dài, không thuộc một ô). Vượt phòng trống KHÔNG còn ở đây: là lỗi trên ô Số phòng (rowCountOverIssue — dev 2026-12-04). Thứ tự = thứ tự kiểm khi bấm Lưu.
 */
export function createFormLevelError(state: { systemDate: unknown; totalRooms: number; maxRooms: number }): 'noSystemDate' | 'lines' | 'limit' | null {
  if (!state.systemDate) return 'noSystemDate';
  if (state.totalRooms <= 0) return 'lines';
  return state.totalRooms > state.maxRooms ? 'limit' : null;
}

/** Mã máy chủ khi loại phòng không đủ phòng trống THẬT (decisions #95 — không lưu theo RequestId; gửi lại cùng RequestId được). */
export const NO_ROOMS_CODE = 'HET_PHONG';

/** Một loại phòng thiếu của lệnh tạo đơn (`ReservationStockShortageDTO`). */
export interface CreateStockShortage { lineIndex?: number | null; field?: string | null; roomTypeId: number; roomTypeName?: string | null; requested: number; available: number; from?: string; to?: string; message: string }

/**
 * `HET_PHONG` của CreateReservation ⇒ lỗi máy chủ TRÊN ô Số phòng của MỌI dòng thiếu (khớp `roomTypeId` — mỗi loại một dòng bảng), câu = `message` của mục đó.
 * Trả [chỉ số dòng bảng, câu]; mục không khớp dòng nào bị bỏ (bảng sẽ làm mới tồn).
 */
export function stockShortageTargets(shortages: readonly CreateStockShortage[] | null | undefined, rows: readonly { roomTypeId: number }[]): { row: number; message: string }[] {
  const out: { row: number; message: string }[] = [];
  for (const s of shortages ?? []) {
    const row = rows.findIndex((r) => r.roomTypeId === s.roomTypeId);
    if (row >= 0 && !out.some((x) => x.row === row)) out.push({ row, message: s.message });
  }
  return out;
}

/** Trường máy chủ của EditRoom / AddRoom ⇒ ô của hộp phòng-đơn (vòng 10): `CheckInTime` ⇒ Ngày nhận; `CheckOutTime` ⇒ Ngày trả (thuê giờ: Số giờ); còn lại giữ (RoomTypeId ⇒ roomTypeId). */
export function roomServerField(field: string, hourly: boolean): string {
  if (field === 'CheckInTime') return 'stayFrom';
  if (field === 'CheckOutTime') return hourly ? 'stayHours' : 'stayTo';
  return field;
}

/** Trường máy chủ của ChangeRoomType / ChangePartner ⇒ ô «mới» DUY NHẤT của hộp nhạy cảm (`target`). */
export function sensitiveServerField(field: string): string {
  return field === 'RoomTypeId' || field === 'PartnerId' || field === 'PartnerGroupId' ? 'target' : field;
}

/** Cột «Còn trống» (dev 2026-12-04): tồn âm khi đã đặt vượt ⇒ «0 / tổng · vượt n» (không số âm khó hiểu); hết (0) ⇒ «0 / tổng · hết phòng»; thanh 0 %. */
export function availableView(available: number, total: number): { shown: number; total: number; over: number; none: boolean } {
  return { shown: Math.max(0, available), total, over: available < 0 ? -available : 0, none: available <= 0 };
}

/**
 * Tooltip «số trống TỪNG ĐÊM» của cột «Còn trống» (THÊM 2026-12-04 theo dev, decisions #102 mục 1; dữ liệu `ReservationAvailabilityDTO.nights` của GetAvailability):
 * «Trống từng đêm: 01/02: 3 · ▼02/02: 1». Đêm ít trống nhất (thắt cổ chai — giới hạn số phòng đặt được) đánh dấu «▼» [GAP: lõi chưa có tooltip định dạng ⇒ không in ĐẬM được];
 * một đêm hoặc mọi đêm bằng nhau ⇒ không đánh dấu. Quá `max` đêm ⇒ liệt kê các đêm thắt cổ chai (tối đa `max`) + «… và n đêm khác». Số âm (đặt vượt cũ) hiện 0. Không có đêm ⇒ ''.
 */
export function nightlyStockTip(
  nights: readonly { night: string; available: number }[] | null | undefined,
  t: (key: string, params?: Record<string, unknown>) => string,
  max = 14,
): string {
  const rows = (nights ?? []).filter((x) => typeof x?.night === 'string' && /^\d{4}-\d{2}-\d{2}/.test(x.night));
  if (rows.length === 0) return '';
  const free = rows.map((x) => Math.max(0, Number(x.available) || 0));
  const low = Math.min(...free);
  const marked = rows.length > 1 && free.some((n) => n !== low);
  const label = (i: number) => `${marked && free[i] === low ? '▼' : ''}${rows[i].night.slice(8, 10)}/${rows[i].night.slice(5, 7)}: ${free[i]}`;
  const shown = rows.length <= max ? rows.map((_, i) => i) : rows.map((_, i) => i).filter((i) => free[i] === low).slice(0, max);
  const more = rows.length - shown.length;
  const list = shown.map(label).join(' · ') + (more > 0 ? ` ${t('reservation.create.nightlyMore', { n: more })}` : '');
  return t('reservation.create.nightlyTip', { list }) + (marked ? ` (${t('reservation.create.nightlyMark')})` : '');
}

/** Máy chủ chặn vì thiếu giá (`THIEU_GIA`, R-06-02-10) khi thuê ngày ⇒ nối câu «Bấm ✎ ở dòng để nhập giá tay» vào dải lỗi. */
export function missingPriceHint(code: string | null | undefined, rentalType: unknown): boolean {
  return code === 'THIEU_GIA' && rentalType !== RENTAL.Hour;
}

// ───────────────────────────── Bản 2 — khối theo canvas (tóm tắt, dải thiếu giá) ─────────────────────────────

/** Tổng phòng còn trống của các loại (Available > 0; loại hết phòng / không còn trong tồn tính 0) — dòng tóm ở đầu khối «Chọn phòng». */
export function availableTotal(rows: readonly { available: number | null }[]): number {
  return rows.reduce((sum, r) => sum + (r.available !== null && r.available > 0 ? r.available : 0), 0);
}

/**
 * «dd/MM – dd/MM» của khung lưu trú (phần ngày); thiếu mốc ⇒ ''. `sep` = dấu nối (đầu khối « – », tóm tắt đơn « → »). Ngày nhận và ngày trả KHÁC NĂM ⇒ cả hai ghi đủ «dd/MM/yyyy»
 * (cùng quy tắc ô «Lưu trú» của dải đầu hộp đơn — `stayBand`; dev 2026-12-09 «phải có cả năm nhỡ có trường hợp năm mới», #121 A5).
 */
export function shortRange(checkIn: string | null | undefined, checkOut: string | null | undefined, sep = ' – '): string {
  const ok = (s: string | null | undefined): s is string => !!s && /^\d{4}-\d{2}-\d{2}/.test(s);
  if (!ok(checkIn) || !ok(checkOut)) return '';
  const crossYear = checkIn.slice(0, 4) !== checkOut.slice(0, 4);
  const day = (s: string): string => `${s.slice(8, 10)}/${s.slice(5, 7)}${crossYear ? `/${s.slice(0, 4)}` : ''}`;
  return `${day(checkIn)}${sep}${day(checkOut)}`;
}

/**
 * Dải cảnh báo MỘT lần khi có loại phòng chưa có giá (thay chip «Thiếu giá» lặp ở mọi dòng — canvas dev duyệt): số loại thiếu giá. Không còn nhánh «nhóm khác nhóm của đối tác»
 * (đối tác lọc theo nhóm — dev chốt 2026-12-03). Không loại nào thiếu ⇒ null. `views` = cách hiện ô giá từng dòng (`priceView`).
 */
export function missingPriceBanner(views: readonly CreatePriceView[]): { count: number } | null {
  const count = views.filter((v) => v.kind === 'missing').length;
  return count === 0 ? null : { count };
}

/** Tên đặt phòng gửi lệnh: ô trống ⇒ theo họ tên người đặt (ghi chú «mặc định theo người đặt» của canvas) [AI-PROPOSED — BE không tự điền]. */
export function bookingNameOf(bookingName: unknown, ordererFullName: unknown): string | null {
  return cleaned(bookingName) ?? cleaned(ordererFullName);
}

// ───────────────────────────── Ngày + giờ là MỘT cặp (dev 2026-12-03, dòng 17) ─────────────────────────────

/** Phần NGÀY «yyyy-MM-dd» của giá trị ô ngày (Date của ct-date / ct-date-range, hoặc chuỗi «yyyy-MM-dd…»); không đọc được ⇒ null. */
export function dateKey(value: unknown): string | null {
  if (value instanceof Date && !Number.isNaN(value.getTime())) {
    const p = (n: number) => String(n).padStart(2, '0');
    return `${value.getFullYear()}-${p(value.getMonth() + 1)}-${p(value.getDate())}`;
  }
  return typeof value === 'string' && /^\d{4}-\d{2}-\d{2}/.test(value) ? value.slice(0, 10) : null;
}

/** Giờ «HH:mm» của ô giờ (ct-time trả chuỗi «HH:mm»; nhận cả «H:mm» / «HH:mm:ss»); sai ⇒ null. */
export function timeKey(value: unknown): string | null {
  const m = typeof value === 'string' ? /^(\d{1,2}):(\d{2})/.exec(value.trim()) : null;
  if (!m) return null;
  const h = Number(m[1]);
  const mi = Number(m[2]);
  return h <= 23 && mi <= 59 ? `${String(h).padStart(2, '0')}:${m[2]}` : null;
}

/** Các phần nhập của khung lưu trú: ngày nhận / ngày trả (khoảng ngày), giờ nhận / giờ trả, số giờ. */
export interface StayParts { from: unknown; to: unknown; timeIn: unknown; timeOut: unknown; hours: unknown }

/**
 * GHÉP cặp ngày + giờ thành mốc gửi lệnh (`checkInTime` / `checkOutTime` «yyyy-MM-ddTHH:mm» — KHÔNG đổi BE): Theo ngày = ngày nhận + giờ nhận → ngày trả + giờ trả;
 * Theo giờ = ngày nhận + giờ nhận → + số giờ. Thiếu phần nào ⇒ mốc đó null (`firstCreateError` báo `dates`).
 */
export function composeStay(rentalType: unknown, parts: StayParts): { checkIn: string | null; checkOut: string | null } {
  const from = dateKey(parts.from);
  const tin = timeKey(parts.timeIn);
  const checkIn = from && tin ? `${from}T${tin}` : null;
  if (rentalType === RENTAL.Hour) return { checkIn, checkOut: addHours(checkIn, parts.hours) };
  const to = dateKey(parts.to);
  const tout = timeKey(parts.timeOut);
  return { checkIn, checkOut: to && tout ? `${to}T${tout}` : null };
}

/** Giá trị mặc định của cặp ngày + giờ: nhận = ngày hệ thống + giờ nhận chuẩn, trả = hôm sau + giờ trả chuẩn (CF-07; thiếu ⇒ 14:00 / 12:00 như `defaultStay`). */
export function defaultStayParts(systemDate: string, standardIn: string | null | undefined, standardOut: string | null | undefined): { from: string; to: string; timeIn: string; timeOut: string } {
  const s = defaultStay(systemDate, standardIn, standardOut);
  return { from: s.checkIn.slice(0, 10), to: s.checkOut.slice(0, 10), timeIn: timeKey(s.checkIn.slice(11)) ?? '14:00', timeOut: timeKey(s.checkOut.slice(11)) ?? '12:00' };
}

// ───────────────────────────── Thuê NGÀY: giờ MẶC ĐỊNH lấy từ CẤU HÌNH, CHO CHỌN TAY (ĐỔI 2026-12-04 theo dev, decisions #103 — thay #98 «không nhập») ─────────────────────────────

/** Giờ nhận / trả CHUẨN của khách sạn (CF-07 «HH:mm» — GetFormContext); trống / sai ⇒ 14:00 / 12:00 (khớp BE `ReservationRules.StandardTimes`). */
export function standardTimes(standardIn: unknown, standardOut: unknown): { timeIn: string; timeOut: string } {
  return { timeIn: timeKey(standardIn) ?? '14:00', timeOut: timeKey(standardOut) ?? '12:00' };
}

/**
 * Khoá ô của cặp ngày + giờ (qua options.disabled — lessons review #4). ĐỔI 2026-12-04 theo dev (decisions #103): Giờ nhận / Giờ trả MỞ cả khi THUÊ NGÀY (mặc định giờ chuẩn của khách sạn,
 * chỉnh khi khách báo nhận sớm / trả muộn); thuê GIỜ ⇒ Giờ nhận nhập được (Giờ trả = nhận + số giờ, ô ẩn). Phòng-đơn ĐÃ Check-in (hộp Sửa phòng-đơn) ⇒ Ngày nhận + Giờ nhận khoá.
 */
export function stayTimeLocks(_rentalType: unknown, checkedIn = false): { stayFrom: boolean; timeIn: boolean; timeOut: boolean } {
  return { stayFrom: checkedIn, timeIn: checkedIn, timeOut: false };
}

/**
 * Mốc «yyyy-MM-ddTHH:mm» gửi máy chủ của hộp LÔ «Thêm phòng» (ĐỔI 2026-12-04 theo dev, decisions #103 — thay #98): GIỮ giờ người dùng chọn; mốc CHỈ có ngày (thuê ngày) ⇒ ngày + giờ CHUẨN
 * (khớp BE `ReservationRules.StayStamp`); thuê giờ / mốc sai dạng ⇒ giữ nguyên; trống ⇒ null. Không tác dụng phụ.
 */
export function stayStampOf(rentalType: unknown, stamp: string | null | undefined, standard: string): string | null {
  if (!stamp) return null;
  return rentalType !== RENTAL.Hour && /^\d{4}-\d{2}-\d{2}$/.test(stamp) ? `${stamp}T${standard}` : stamp;
}

/**
 * Giờ ĐIỀN khi SỬA phòng-đơn thuê NGÀY (ĐỔI 2026-12-04 theo dev, decisions #103): ô giờ đang có giá trị (người dùng đã chọn / giờ đang lưu) ⇒ GIỮ (null — không ghi đè khi chỉ đổi ngày);
 * ô TRỐNG ⇒ ngày trùng mốc đang lưu thì giờ đang lưu, khác thì giờ CHUẨN. Thuê giờ / thiếu ngày ⇒ null. Tham số: kiểu thuê; ngày đang nhập; giờ đang ở ô; mốc đang lưu; giờ chuẩn.
 * Trả về: «HH:mm» cần điền hoặc null. Không tác dụng phụ.
 */
export function editDayTime(rentalType: unknown, day: unknown, current: unknown, stored: string | null | undefined, standard: string): string | null {
  if (rentalType === RENTAL.Hour || timeKey(current)) return null;
  const d = dateKey(day);
  if (!d) return null;
  return stored && stored.slice(0, 10) === d ? timeKey(stored.slice(11)) ?? standard : standard;
}

/**
 * Ô của cặp ngày + giờ nhận lỗi `dates` / `stayOrder` (lỗi hiện DƯỚI đúng ô — dev 2026-12-03): `dates` ⇒ ô ĐẦU TIÊN còn trống theo thứ tự Ngày nhận → Giờ nhận → Ngày trả → Giờ trả
 * (Theo giờ: Ngày nhận → Giờ nhận); `stayOrder` ⇒ Theo ngày: Ngày trả (máy chủ so PHẦN NGÀY — R-06-02-6), Theo giờ: Số giờ. Khoá khác / không thấy ô trống ⇒ null.
 */
export function stayErrorField(key: string | null | undefined, rentalType: unknown, parts: Partial<StayParts>): 'stayFrom' | 'timeIn' | 'stayTo' | 'timeOut' | 'stayHours' | null {
  if (key === 'stayOrder') return rentalType === RENTAL.Hour ? 'stayHours' : 'stayTo';
  if (key !== 'dates') return null;
  if (!dateKey(parts.from)) return 'stayFrom';
  if (!timeKey(parts.timeIn)) return 'timeIn';
  if (rentalType === RENTAL.Hour) return null;
  if (!dateKey(parts.to)) return 'stayTo';
  return timeKey(parts.timeOut) ? null : 'timeOut';
}

// ───────────────────────────── Không nhảy bố cục (dòng 21) + thanh % còn trống (dòng 22) ─────────────────────────────

/** Trần CHUNG của cột Số phòng (bề rộng ô số ct-stepper tính theo số chữ số của `max` ⇒ mọi dòng cùng trần = cùng bề rộng): CF-10 (≥ 1). Trần RIÊNG của dòng kẹp bằng mã (`clampRowCount`). */
export function countColumnMax(maxRooms: number | null | undefined): number {
  return Math.max(Number(maxRooms) || 0, 1);
}

/**
 * Số chữ số CHUNG của ô Số người (ct-stepper `[digits]` — mọi dòng cùng bề rộng, dòng 21): theo trần lớn nhất có thể = 100 người × CF-10. Trần RIÊNG của dòng
 * (`guestsRowMax`) mới là `[max]` (review #2: trước đây trần chung sức chứa × CF-10 cho bấm + quá 100 người / phòng).
 */
export function guestsColumnDigits(maxRooms: number | null | undefined): number {
  return Math.min(String(MAX_GUESTS_PER_ROOM * countColumnMax(maxRooms)).length, GUESTS_DIGITS_CAP);
}

/**
 * Trần bề rộng ô Số người = 3 chữ số (ảnh 1920 2026-12-04: 4 chữ số làm stepper + chỗ icon vượt 9.5rem ⇒ icon xuống dòng, dòng bảng cao lên). Dòng ≥ 1000 người hiếm:
 * ô vẫn nhận số (trần ↑ thật = `guestsRowMax`), chỉ bề rộng hiển thị theo 3 chữ số. [AI-PROPOSED]
 */
export const GUESTS_DIGITS_CAP = 3;

/** Kẹp số phòng của MỘT dòng về trần riêng (CF-10 trừ dòng khác, CF-16 khi khách sạn đặt — `rowMaxCount`): vượt ⇒ trả trần; không vượt / ô sai ⇒ null (giữ nguyên). */
export function clampRowCount(value: unknown, rowMax: number): number | null {
  const c = countOf(value);
  return c > rowMax ? Math.max(rowMax, 0) : null;
}

/** Phần trăm phòng còn trống của loại (thanh % cột «Còn trống»): Available / TotalRooms × 100, làm tròn, kẹp 0…100; tổng 0 ⇒ 0 (không chia 0); hết phòng ⇒ 0. */
export function availablePercent(available: number | null | undefined, total: number | null | undefined): number {
  const t = Number(total) || 0;
  const a = Number(available) || 0;
  if (t <= 0 || a <= 0) return 0;
  return Math.min(100, Math.round((a / t) * 100));
}

/** Tông thanh %: ≤ 20% ⇒ `warn` (sắp hết), còn lại `primary` — màu KHÔNG là tín hiệu duy nhất (chữ «n phòng» + icon khi hết). */
export function availableTone(percent: number): 'warn' | 'primary' {
  return percent <= 20 ? 'warn' : 'primary';
}

// ───────────────────────────── Giá tay trong hộp popup (dev 2026-12-03, dòng 23) ─────────────────────────────

/** Kết quả hộp «Giá tay — ‹loại phòng›»: Áp dụng (giá + lý do) · Bỏ giá tay · Huỷ (null — không đổi gì). */
export type ManualPriceResult = { action: 'apply'; price: number; reason: string } | { action: 'remove' } | null;

/**
 * Lỗi giá tay kiểm NGAY trong hộp (cùng luật \`firstCreateError\` — R-06-02-12/13): lý do trống ⇒ \`manualReason\`; giá không phải số nguyên 0…9.999.999.999.999 ⇒ \`manualPrice\`
 * (giá 0 vẫn được kèm lý do — luật hiện có); hợp lệ ⇒ null. Lưu form chính vẫn kiểm lại.
 */
export function manualPriceError(price: unknown, reason: unknown): 'manualPrice' | 'manualReason' | null {
  const n = Number(price);
  if (price === null || price === undefined || price === '' || !Number.isInteger(n) || n < 0 || n > 9_999_999_999_999) return 'manualPrice';
  return cleaned(reason) === null ? 'manualReason' : null;
}

/** Áp kết quả hộp vào trạng thái giá tay của dòng: Áp dụng ⇒ mở giá tay với giá + lý do (cắt khoảng trắng); Bỏ ⇒ tắt + xoá; Huỷ (null) ⇒ giữ nguyên. Không tác dụng phụ. */
export function applyManualResult(
  current: { manualOpen: boolean; manualPrice: unknown; manualPriceReason: unknown }, result: ManualPriceResult,
): { manualOpen: boolean; manualPrice: unknown; manualPriceReason: unknown } {
  if (!result) return current;
  if (result.action === 'remove') return { manualOpen: false, manualPrice: null, manualPriceReason: '' };
  return { manualOpen: true, manualPrice: result.price, manualPriceReason: cleaned(result.reason) ?? '' };
}

/** Ngày nhận TRƯỚC ngày hệ thống của khách sạn (cảnh báo ở vùng cảnh báo cuối khối 1 — dev 2026-12-03: «Từ ngày hệ thống» chỉ hiện khi có vấn đề). Thiếu ngày ⇒ false. */
export function beforeSystemDate(from: unknown, systemDate: unknown): boolean {
  const a = dateKey(from);
  const b = dateKey(systemDate);
  return !!a && !!b && a < b;
}

// ───────────────────────────── Quy tắc ngày theo NGÀY HỆ THỐNG (dev 2026-12-03, dòng 26; R-06-02-6) ─────────────────────────────

/** Cộng `n` ngày vào «yyyy-MM-dd» (theo lịch, không theo múi giờ máy); sai ⇒ null. */
export function addDays(day: string | null | undefined, n: number): string | null {
  if (!day || !/^\d{4}-\d{2}-\d{2}$/.test(day)) return null;
  const [y, m, d] = day.split('-').map(Number);
  const at = new Date(Date.UTC(y, m - 1, d) + n * 86_400_000);
  const p = (x: number) => String(x).padStart(2, '0');
  return `${at.getUTCFullYear()}-${p(at.getUTCMonth() + 1)}-${p(at.getUTCDate())}`;
}

/** Ngày trả nhỏ nhất (thuê ngày) = ngày nhận + 1 — tối thiểu một đêm (R-06-02-6). Thiếu ngày nhận ⇒ null. */
export function checkOutMinDay(from: unknown): string | null {
  return addDays(dateKey(from), 1);
}

/**
 * Đổi Ngày nhận (thuê ngày): Ngày trả trống hoặc ≤ Ngày nhận ⇒ TỰ đẩy Ngày trả = Ngày nhận + 1 (giữ Giờ trả — chỉ đổi phần ngày); còn lại null (giữ nguyên).
 * Dev 2026-12-03: «luôn tối thiểu 1 đêm».
 */
export function pushCheckOut(from: unknown, to: unknown): string | null {
  const a = dateKey(from);
  if (!a) return null;
  const b = dateKey(to);
  return !b || b <= a ? addDays(a, 1) : null;
}

/** Ngày trả ≤ ngày nhận (thuê ngày) ⇒ lỗi trên ô Ngày trả (gõ tay — datepicker đã chặn bằng minDate). Thuê giờ / thiếu ngày ⇒ false. */
export function checkOutNotAfter(rentalType: unknown, from: unknown, to: unknown): boolean {
  if (rentalType === RENTAL.Hour) return false;
  const a = dateKey(from);
  const b = dateKey(to);
  return !!a && !!b && b <= a;
}

// ───────────────────────────── Đặt cọc lúc tạo đơn (R-06-02-36…39, dev chốt 2026-12-03; ui-design 9.1 dòng 30) ─────────────────────────────

/** Trần số tiền cọc — khớp BE `FolioRules.MaxPrice` / `ReservationRules.MaxPrice`. */
export const DEPOSIT_MAX = 9_999_999_999_999;

/** Mục «Phương thức cọc» tối thiểu mà hàm thuần cần. */
export interface DepositChoice { id: number; requirePaymentRef?: boolean | null }

/** Kết quả đọc ô tiền (cùng dạng `readMoney` của reservation.edit.util — lessons #18). */
export type DepositMoneyRead = { kind: 'blank' } | { kind: 'bad' } | { kind: 'ok'; value: number };

/** Khoá lỗi của hàng Đặt cọc (`reservation.create.err.*`) — lỗi đỏ trên ĐÚNG ô (dòng 25 / 30). */
export type DepositErrorKey = 'depositAmount' | 'depositService' | 'depositNoService' | 'depositRef';

/**
 * Dịch vụ CHỌN SẴN của ô «Phương thức cọc» (R-06-02-37): Id máy chủ chọn (HSB DEPOSIT) nếu còn trong danh sách; không ⇒ danh sách đúng một mục thì mục đó; còn lại null (người dùng chọn).
 * Tham số: danh sách + Id máy chủ gợi ý. Trả về: Id hoặc null. Tác dụng phụ: không.
 */
export function depositChoice(services: readonly DepositChoice[] | null | undefined, preferred: number | null | undefined): number | null {
  const list = services ?? [];
  if (positiveId(preferred) && list.some((x) => x.id === preferred)) return preferred;
  return list.length === 1 ? list[0].id : null;
}

/** Ô Mã tham chiếu HIỆN (và bắt buộc) khi dịch vụ đang chọn đòi mã (R-08-03-17). Đặt CÙNG hàng nên ẩn / hiện không đổi chiều cao (dòng 27 / 30). */
export function depositRefShown(services: readonly DepositChoice[] | null | undefined, serviceId: unknown): boolean {
  return !!(services ?? []).find((x) => x.id === serviceId)?.requirePaymentRef;
}

/**
 * Lỗi đầu tiên của hàng Đặt cọc (R-06-02-36): ô tiền trống ⇒ không cọc, KHÔNG lỗi (phương thức / mã không bắt buộc); có tiền ⇒ số nguyên đồng > 0, ≤ trần;
 * khách sạn chưa có dịch vụ đặt cọc ⇒ `depositNoService`; chưa chọn phương thức ⇒ `depositService`; dịch vụ đòi mã mà mã trống ⇒ `depositRef`. Trả về: khoá hoặc null. Tác dụng phụ: không.
 */
export function depositIssue(amount: DepositMoneyRead, services: readonly DepositChoice[] | null | undefined, serviceId: unknown, paymentRef: unknown): DepositErrorKey | null {
  if (amount.kind === 'blank') return null;
  if (amount.kind === 'bad' || !Number.isInteger(amount.value) || amount.value <= 0 || amount.value > DEPOSIT_MAX) return 'depositAmount';
  if (!(services ?? []).length) return 'depositNoService';
  if (!positiveId(serviceId)) return 'depositService';
  if (depositRefShown(services, serviceId) && cleaned(paymentRef) === null) return 'depositRef';
  return null;
}

/**
 * Dòng «Đặt cọc» / «Còn lại» của thẻ Tóm tắt (brief 2026-12-03): chỉ khi có số tiền hợp lệ; Còn lại = tổng ước tính − cọc (tổng chưa tính được ⇒ null — hiện «—»).
 * Trả về: { deposit, remaining } hoặc null khi không cọc. Tác dụng phụ: không.
 */
export function depositSummary(total: number | null, amount: DepositMoneyRead): { deposit: number; remaining: number | null } | null {
  if (amount.kind !== 'ok' || !Number.isInteger(amount.value) || amount.value <= 0) return null;
  return { deposit: amount.value, remaining: total === null ? null : total - amount.value };
}
