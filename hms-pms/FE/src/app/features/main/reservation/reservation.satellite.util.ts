// reservation.satellite.util.ts — HÀM THUẦN của các hộp vệ tinh NHÓM B (dev chốt 2026-12-03, `_contracts/modules/Reservation/ui-review-ve-tinh-B.md`):
// Sửa đơn (E1 kiểm ĐT / Email chỉ khi ô ĐỔI — R-06-04-6; E4 chỉ có điện thoại; Q6 màu lịch), Thêm / Sửa phòng-đơn (R1 đêm thêm / bỏ; R2 ngày theo ngày hệ thống; R3 rút ngày trả),
// ba hộp nhạy cảm (khối «Ảnh hưởng khi lưu» từ PreviewChange), Khách (G2 giờ rời mặc định — R-06-09-18; Q9 quốc tịch mặc định), Nhập tệp (I1 số khách nhập).
// KHÔNG Angular lúc chạy (chỉ `import type`) ⇒ nạp được vào `node --test` (scripts/tests/reservation-satellite.test.mjs).
import { emailError, phoneError, cleaned } from './reservation.form.util';

const BOOKED = 1;
const CHECKIN = 3;
const RENTAL_DAY = 0;

// ───────────────────────────── Sửa đơn ─────────────────────────────

/**
 * E1 (R-06-04-6): lỗi định dạng điện thoại / email CHỈ khi giá trị KHÁC giá trị đang lưu (so sau khi cắt khoảng trắng) — đơn từ kênh bán có số sai mẫu vẫn lưu được khi chỉ sửa ghi chú.
 * `kind` loại ô; `value` giá trị đang nhập; `original` giá trị đã đọc. Trả về: true = báo lỗi trên ô.
 */
export function contactFieldError(kind: 'phone' | 'email', value: unknown, original: unknown): boolean {
  if (cleaned(value) === cleaned(original)) return false;
  return kind === 'phone' ? phoneError(value) : emailError(value);
}

/** R-06-04-6: bản đọc có điện thoại hoặc email mà sau khi sửa trống CẢ HAI ⇒ lỗi trên ô Điện thoại. Bản đọc vốn trống cả hai ⇒ không báo (không bắt người dùng bổ sung khi chỉ sửa ghi chú). */
export function contactCleared(phone: unknown, email: unknown, originalPhone: unknown, originalEmail: unknown): boolean {
  const had = cleaned(originalPhone) !== null || cleaned(originalEmail) !== null;
  return had && cleaned(phone) === null && cleaned(email) === null;
}

/** E4 (R-06-04-6, BR-M06-222): chỉ có điện thoại, chưa có email ⇒ cảnh báo mềm trên ô Email (không chặn lưu). */
export function phoneOnly(phone: unknown, email: unknown): boolean {
  return cleaned(phone) !== null && cleaned(email) === null;
}

/** Q6: giá trị là mã màu `#RRGGBB` (bảng màu g-color-swatches). */
export function isHexColor(value: unknown): boolean {
  return typeof value === 'string' && /^#[0-9A-Fa-f]{6}$/.test(value.trim());
}

/** Q6: giá trị cũ KHÔNG phải mã màu (dữ liệu trước khi có bảng màu) ⇒ giữ nguyên và hiện thành chữ; trống / là mã màu ⇒ null. */
export function legacyColorText(value: unknown): string | null {
  const text = cleaned(value);
  return text !== null && !isHexColor(text) ? text : null;
}

// ───────────────────────────── Thêm / Sửa phòng-đơn ─────────────────────────────

/** Ngày «yyyy-MM-dd» cộng n ngày (theo lịch). */
function plusDays(day: string, n: number): string {
  const [y, m, d] = day.split('-').map(Number);
  const at = new Date(Date.UTC(y, m - 1, d) + n * 86_400_000);
  const p = (x: number) => String(x).padStart(2, '0');
  return `${at.getUTCFullYear()}-${p(at.getUTCMonth() + 1)}-${p(at.getUTCDate())}`;
}

/** Các đêm [ngày nhận, ngày trả) của thuê ngày («yyyy-MM-dd»); thuê giờ / thiếu / ngược ⇒ rỗng. Trần 400 đêm (chặn vòng lặp khi ngày gõ sai). */
export function stayNights(rentalType: unknown, checkIn: string | null | undefined, checkOut: string | null | undefined): string[] {
  if (rentalType !== RENTAL_DAY && rentalType !== null && rentalType !== undefined) return [];
  const a = checkIn?.slice(0, 10);
  const b = checkOut?.slice(0, 10);
  if (!a || !b || !/^\d{4}-\d{2}-\d{2}$/.test(a) || !/^\d{4}-\d{2}-\d{2}$/.test(b) || b <= a) return [];
  const nights: string[] = [];
  for (let d = a; d < b && nights.length < 400; d = plusDays(d, 1)) nights.push(d);
  return nights;
}

/** R1 (R-06-04-13 / -14): đêm THÊM (có ở khoảng mới, không ở khoảng cũ) và đêm BỎ (ngược lại) khi đổi khoảng ngày của phòng-đơn thuê ngày. */
export function stayNightDiff(rentalType: unknown, oldIn: string | null, oldOut: string | null, newIn: string | null, newOut: string | null): { added: string[]; removed: string[] } {
  const before = new Set(stayNights(rentalType, oldIn, oldOut));
  const after = stayNights(rentalType, newIn, newOut);
  const afterSet = new Set(after);
  return { added: after.filter((d) => !before.has(d)), removed: [...before].filter((d) => !afterSet.has(d)) };
}

/** R1 / R-06-04-14: đêm bị bỏ mà đã có giao dịch tiền phòng (danh sách `posted` «yyyy-MM-dd») — máy chủ chặn; FE báo trước. */
export function postedRemoved(removed: readonly string[], posted: readonly string[]): string[] {
  const set = new Set(posted.map((d) => d.slice(0, 10)));
  return removed.filter((d) => set.has(d));
}

/** R2 (R-06-04-3): phòng-đơn Booked ĐỔI ngày nhận về trước ngày hệ thống ⇒ lỗi trên ô Ngày nhận; ngày nhận cũ đã qua mà KHÔNG đổi ⇒ không báo. */
export function bookedCheckInPast(status: unknown, changed: boolean, day: string | null | undefined, systemDay: string | null | undefined): boolean {
  return status === BOOKED && changed && !!day && !!systemDay && day.slice(0, 10) < systemDay.slice(0, 10);
}

/** R2 (R-06-04-11): phòng-đơn Checkin thuê ngày phải trả ≥ ngày hệ thống + 1. */
export function checkinCheckOutTooEarly(status: unknown, rentalType: unknown, outDay: string | null | undefined, systemDay: string | null | undefined): boolean {
  if (status !== CHECKIN || rentalType !== RENTAL_DAY || !outDay || !systemDay) return false;
  return outDay.slice(0, 10) < plusDays(systemDay.slice(0, 10), 1);
}

/** R3 (UI-06-04-5): KHÔNG có quyền rút ngày trả ⇒ ngày trả nhỏ nhất của ô = ngày trả hiện tại của phòng-đơn Checkin (chặn ngay từ ô); có quyền / không Checkin ⇒ null. */
export function shortenFloor(status: unknown, canShorten: boolean, currentCheckOut: string | null | undefined): string | null {
  return status === CHECKIN && !canShorten && currentCheckOut ? currentCheckOut.slice(0, 10) : null;
}

/** R5 / R-06-04-26: người lớn + trẻ em vượt sức chứa của loại ⇒ cảnh báo mềm (không chặn). Sức chứa ≤ 0 / không biết ⇒ false. */
export function overRoomCapacity(adults: unknown, childrens: unknown, capacity: number | null | undefined): boolean {
  const cap = Number(capacity) || 0;
  return cap > 0 && (Number(adults) || 0) + (Number(childrens) || 0) > cap;
}

// ───────────────────────────── Ba hộp nhạy cảm — khối «Ảnh hưởng khi lưu» ─────────────────────────────

export interface PreviewNight { reservationRoomId: number; roomCode?: string | null; date: string; oldPrice: number; newPrice?: number | null; reason?: string | null }

/**
 * Gom đêm GIỮ NGUYÊN theo lý do (Posted · Manual · Past) — mỗi lý do: số đêm + tối đa `max` nhãn «dd/MM (‹phòng›)», phần còn lại «+n».
 * `roomText` = nhãn phòng do màn dịch (khoá i18n `reservation.label.room` — #110 C4: hết chuỗi cứng «P.»).
 */
export function keptGroups(kept: readonly PreviewNight[] | null | undefined, roomText: (code: string) => string, max = 5): { reason: string; count: number; labels: string[]; more: number }[] {
  const order = ['Posted', 'Manual', 'Past'];
  const groups = new Map<string, PreviewNight[]>();
  for (const night of kept ?? []) {
    const key = night.reason ?? 'Past';
    groups.set(key, [...(groups.get(key) ?? []), night]);
  }
  return [...groups.entries()].sort((a, b) => order.indexOf(a[0]) - order.indexOf(b[0])).map(([reason, list]) => ({
    reason, count: list.length, labels: list.slice(0, max).map((n) => nightLabel(n, roomText)), more: Math.max(0, list.length - max),
  }));
}

/** Nhãn ngắn của một đêm: «dd/MM» kèm «(‹nhãn phòng›)» khi phòng-đơn đã xếp — nhãn phòng do `roomText` dịch (#110 C4; vắng ⇒ chỉ mã). */
export function nightLabel(n: Pick<PreviewNight, 'date' | 'roomCode'>, roomText?: (code: string) => string): string {
  const day = String(n.date ?? '').slice(0, 10);
  const short = /^\d{4}-\d{2}-\d{2}$/.test(day) ? `${day.slice(8, 10)}/${day.slice(5, 7)}` : day;
  return n.roomCode ? `${short} (${roomText ? roomText(n.roomCode) : n.roomCode})` : short;
}

/** Danh sách ngày «dd/MM» (tối đa `max`, phần còn lại «+n»). */
export function shortDays(days: readonly string[] | null | undefined, max = 5): string {
  const list = (days ?? []).map((d) => nightLabel({ date: String(d), roomCode: null }));
  return list.length > max ? `${list.slice(0, max).join(', ')} +${list.length - max}` : list.join(', ');
}

// ───────────────────────────── Khách trong phòng ─────────────────────────────

/**
 * G2 (R-06-09-18): giờ rời MẶC ĐỊNH của hộp Gỡ khách — giờ vào của dòng khách còn SAU «bây giờ» ⇒ giờ vào của dòng; còn lại ⇒ bây giờ.
 * ĐỔI 2026-12-04 theo dev (decisions #102 mục 5): «bây giờ» = NGÀY HỆ THỐNG + giờ hiện tại; ĐỔI 2026-12-11: đồng hồ chưa tới ngày hệ thống thì = giờ thật (mốc `TimeMarks` của máy chủ, A-233) — ngày hệ thống trễ ngày đồng hồ thì mốc này có thể TRƯỚC giờ vào của khách
 * ĐANG Ở ⇒ áp «không trước giờ vào» cho MỌI trạng thái (trước: chỉ Booked) — cùng máy chủ `NotBefore` [AI-PROPOSED]. Tham số dạng «yyyy-MM-ddTHH:mm». Trả về: mốc mặc định.
 */
export function removeDefaultOut(_roomStatus: unknown, guestCheckIn: string | null | undefined, now: string): string {
  return guestCheckIn && guestCheckIn.slice(0, 16) > now.slice(0, 16) ? guestCheckIn.slice(0, 16) : now.slice(0, 16);
}

/** Q9: quốc tịch mặc định «Việt Nam» khi thêm khách mới — mục đang Sử dụng có mã VN / VNM hoặc tên «Việt Nam»; không có ⇒ null. */
export function defaultNationalityId(list: readonly { id?: unknown; code?: unknown; name?: unknown; status?: unknown }[] | null | undefined): number | null {
  const hit = (list ?? []).find((x) => x?.status !== false && (['VN', 'VNM'].includes(String(x?.code ?? '').toUpperCase()) || /^vi[eệ]t\s*nam$/i.test(String(x?.name ?? '').trim())));
  const id = Number(hit?.id);
  return hit && Number.isInteger(id) && id > 0 ? id : null;
}

/** Ngày sinh hợp lệ (G3): không sau hôm nay, không trước 01/01/1900. Trống ⇒ hợp lệ. */
export function birthdayOutOfRange(day: string | null | undefined, today: string): boolean {
  if (!day) return false;
  const d = day.slice(0, 10);
  return d > today.slice(0, 10) || d < '1900-01-01';
}

// ───────────────────────────── Nhập khách từ tệp ─────────────────────────────

/** I1 (F-06-13 M2): số khách sẽ nhập = Hợp lệ + Cảnh báo; số dòng Lỗi bị bỏ. */
export function importCounts(p: { validCount: number; warningCount: number; errorCount: number } | null | undefined): { apply: number; skipped: number } {
  return { apply: (p?.validCount ?? 0) + (p?.warningCount ?? 0), skipped: p?.errorCount ?? 0 };
}

// ───────────────────────────── Hộp Khách cũ / Khách mới (#110 — ui-design-guest.md G-9, G-10, G-11) ─────────────────────────────

/** Mã loại giấy tờ của PMS (EIdentificationType): 0 CCCD · 1 CMND · 2 Hộ chiếu · 3 GPLX · 9 Khác. */
export const GUEST_ID_TYPE = { CitizenId: 0, IdentityCard: 1, Passport: 2, DrivingLicense: 3, Other: 9 } as const;

/**
 * G-9 (UI-06-09-12 — dev chốt 2026-12-05 theo MẶC ĐỊNH): Loại giấy tờ TỰ ĐIỀN theo Số + Quốc tịch — Việt Nam + 12 chữ số ⇒ CCCD (0); Việt Nam + 9 chữ số ⇒ CMND (1); quốc tịch KHÁC
 * Việt Nam (đã chọn) ⇒ Hộ chiếu (2); không khớp / Số trống / chưa biết Việt Nam ⇒ null (để trống — vẫn lỗi «Hãy chọn loại giấy tờ», R-06-09-13 giữ nguyên). Số bỏ khoảng trắng / gạch
 * trước khi đếm (như ô `kind="idNumber"` của lõi). KHÔNG quyết việc đè — màn chỉ gọi khi Loại đang trống hoặc do chính màn tự điền. Thuần.
 */
export function autoIdType(nationalityId: unknown, vietnamId: number | null | undefined, card: unknown): number | null {
  const digits = String(card ?? '').replace(/[\s-]/g, '');
  if (digits === '' || vietnamId === null || vietnamId === undefined) return null;
  const nat = nationalityId === null || nationalityId === undefined || nationalityId === '' ? null : Number(nationalityId);
  if (nat === null || Number.isNaN(nat)) return null;
  if (nat !== vietnamId) return GUEST_ID_TYPE.Passport;
  if (!/^\d+$/.test(digits)) return null;
  return digits.length === 12 ? GUEST_ID_TYPE.CitizenId : digits.length === 9 ? GUEST_ID_TYPE.IdentityCard : null;
}

/** Mã loại giấy tờ PMS ⇒ tên loại của lõi cho `ct-field kind="idNumber" [idType]` (cảnh báo mềm định dạng số); lạ / trống ⇒ null (không kiểm). Thuần. */
export function idDocTypeOf(typeId: unknown): 'CitizenId' | 'IdentityCard' | 'Passport' | 'DrivingLicense' | 'Other' | null {
  if (typeId === null || typeId === undefined || typeId === '') return null;
  const hit = Object.entries(GUEST_ID_TYPE).find(([, v]) => v === Number(typeId));
  return hit ? (hit[0] as 'CitizenId' | 'IdentityCard' | 'Passport' | 'DrivingLicense' | 'Other') : null;
}

/**
 * G-10: khoá tìm gợi ý «Khách có hồ sơ (n)» của hộp Khách mới — Số giấy tờ (≥ 4 ký tự sau khi bỏ trắng / gạch) ▸ không thì Điện thoại (≥ 4 chữ số) ▸ không thì Họ tên (≥ 2 ký tự);
 * không đủ ⇒ null (không gọi máy chủ). Cắt 100 ký tự (MaxKeywordLength). Thuần — khuôn `customerKey` của Tạo đơn.
 */
export function guestHitKey(card: unknown, phone: unknown, name: unknown): string | null {
  const c = String(card ?? '').replace(/[\s-]/g, '');
  if (c.length >= 4) return c.slice(0, 100);
  const p = cleaned(phone);
  if (p !== null && p.replace(/\D/g, '').length >= 4) return p.slice(0, 100);
  const n = cleaned(name);
  return n !== null && n.length >= 2 ? n.slice(0, 100) : null;
}

/**
 * G-11 (UI-06-09-13 — đúng R-06-09-14): điền sẵn người đặt vào hộp Khách mới CHỈ khi CẢ ĐƠN chưa có khách — số đếm GetRoomCounts của CẢ đơn (`noGuest` = số phòng-đơn chưa có khách
 * bằng `total`) VÀ mọi dòng phòng-đơn đã nạp có `guestCount` 0 VÀ danh sách khách của phòng-đơn đang chọn rỗng (số đếm có thể cũ hơn thao tác vừa xong). Chưa có số đếm ⇒ chỉ dựa
 * trên dòng đã nạp + phòng đang chọn. Thuần.
 */
export function orderHasNoGuests(counts: { total?: number | null; noGuest?: number | null } | null | undefined, rooms: readonly { guestCount?: number | null }[] | null | undefined,
  roomGuests: readonly unknown[] | null | undefined): boolean {
  if ((roomGuests?.length ?? 0) > 0) return false;
  if ((rooms ?? []).some((r) => (r?.guestCount ?? 0) > 0)) return false;
  if (!counts) return true;
  return (counts.noGuest ?? 0) >= (counts.total ?? 0);
}

// ───────────────────────────── Dải đầu hộp chi tiết — ô «Trạng thái đơn» (dev chốt 2026-12-04, decisions #100 B) ─────────────────────────────

/** Đếm phòng-đơn theo trạng thái (GetRoomCounts) cho dòng phụ của ô Trạng thái: thứ tự Đang ở · Đã đặt · Đã trả · Huỷ / Không đến, BỎ số 0. */
export function roomStatusCounts(counts: { booked?: number | null; checkin?: number | null; checkout?: number | null; cancelOrNoShow?: number | null } | null | undefined): { key: 'checkin' | 'booked' | 'checkout' | 'cancel'; n: number }[] {
  if (!counts) return [];
  const all: { key: 'checkin' | 'booked' | 'checkout' | 'cancel'; n: number }[] = [
    { key: 'checkin', n: Number(counts.checkin) || 0 }, { key: 'booked', n: Number(counts.booked) || 0 },
    { key: 'checkout', n: Number(counts.checkout) || 0 }, { key: 'cancel', n: Number(counts.cancelOrNoShow) || 0 },
  ];
  return all.filter((x) => x.n > 0);
}
