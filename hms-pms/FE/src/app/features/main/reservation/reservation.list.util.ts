// reservation.list.util.ts — HÀM THUẦN của trang DANH SÁCH đơn (F-06-01 M1; dev chốt 2026-12-03 — decisions #94 / #94.1 / #94.2): pill trạng thái (MỘT nguồn icon / tông cho danh sách và hộp
// chi tiết), lối tắt nghiệp vụ (hàng chip của lõi), cột gộp «Người đặt» / «Đối tác» / «Lưu trú», «Phòng · Khách», tiền / số dư (màu + dấu trừ chuẩn — dùng chung với dải đầu hộp chi tiết),
// nút chính của dòng theo tình huống. Không Angular / DOM ⇒ test node nạp thẳng.
import { formatMoneyVi } from '@core/utils/money.util';
import type { CellColor } from '@ui/table/g-cell/cell.model';
import { RESERVATION_KEYWORD_MAX, RESERVATION_KEYWORD_MIN, RESERVATION_STATUS, RESERVATION_STATUS_KEYS, type ReservationDTO } from './reservation.model';
import { listQuery } from './reservation.ui.util';

// ───────────────────────────── Trạng thái: pill + ô chọn ở cột ─────────────────────────────

/** Thứ tự trạng thái ở ô chọn của cột: Đã đặt · Đang ở · Đã trả · Huỷ · Không đến. */
export const RESERVATION_STATUS_ORDER: readonly number[] = [RESERVATION_STATUS.Booked, RESERVATION_STATUS.Checkin, RESERVATION_STATUS.Checkout, RESERVATION_STATUS.Cancel, RESERVATION_STATUS.NoShow];

/** Một mục pill trạng thái (dạng `CellMapEntry` của lõi: icon + chữ + khoá i18n + tông). */
export interface ReservationStatusPill { icon: string; text: string; textKey: string; color: CellColor }

/**
 * Pill trạng thái đơn / phòng-đơn — MỘT nguồn cho cột Trạng thái của danh sách (`cellPill` của lõi) và pill ở hộp chi tiết (`statusTone` / `statusIcon`): Đã đặt info · Đang ở success · Đã trả trung tính ·
 * Huỷ / Không đến error. Chữ = nhãn NGẮN (`reservation.chip.*`) [AI-PROPOSED decisions #94 a — cột hẹp]; `text` = chữ Việt mặc định khi khoá chưa nạp.
 */
export const RESERVATION_STATUS_PILL: Readonly<Record<number, ReservationStatusPill>> = {
  [RESERVATION_STATUS.Booked]: { icon: 'event_available', text: 'Đã đặt', textKey: 'reservation.chip.booked', color: 'info' },
  [RESERVATION_STATUS.Checkin]: { icon: 'hotel', text: 'Đang ở', textKey: 'reservation.chip.checkin', color: 'success' },
  [RESERVATION_STATUS.Checkout]: { icon: 'logout', text: 'Đã trả', textKey: 'reservation.chip.checkout', color: '' },
  [RESERVATION_STATUS.Cancel]: { icon: 'cancel', text: 'Huỷ', textKey: 'reservation.chip.cancel', color: 'error' },
  [RESERVATION_STATUS.NoShow]: { icon: 'person_off', text: 'Không đến', textKey: 'reservation.chip.noShow', color: 'error' },
};

/** Lớp tông của pill `.g-status` (vd `g-status--info`); trạng thái trung tính / lạ ⇒ chuỗi rỗng. */
export function statusToneClass(status: number | null | undefined): string {
  const color = RESERVATION_STATUS_PILL[status ?? -1]?.color;
  return color ? `g-status--${color}` : '';
}

/** Icon Material của pill trạng thái; trạng thái lạ ⇒ chuỗi rỗng. */
export function statusIconName(status: number | null | undefined): string {
  return RESERVATION_STATUS_PILL[status ?? -1]?.icon ?? '';
}

/** Danh sách của ô chọn Trạng thái ở tiêu đề cột (`{ id, name }`, nhãn ngắn, thứ tự {@link RESERVATION_STATUS_ORDER}). Tham số: `t` hàm dịch. Tác dụng phụ: không. */
export function statusOptions(t: (key: string) => string): { id: number; name: string }[] {
  return RESERVATION_STATUS_ORDER.map((id) => ({ id, name: t(`reservation.chip.${RESERVATION_STATUS_KEYS[id]}`) }));
}

// ───────────────────────────── Lối tắt nghiệp vụ (hàng chip của lõi — decisions #94.2) ─────────────────────────────

/** Lối tắt (khớp `EReservationShortcut` của BE — so SỐ): Đến hôm nay · Đi hôm nay · Đang ở · Tạm giữ quá hạn · Còn nợ. */
export const RESERVATION_SHORTCUTS: readonly { id: number; key: string }[] = [
  { id: 1, key: 'arrivalToday' }, { id: 2, key: 'departureToday' }, { id: 3, key: 'inHouse' }, { id: 4, key: 'overdueHold' }, { id: 5, key: 'owing' },
];

/** Danh mục cho hàng chip lối tắt (`initStatusChips` → `StatusOption[]`), nhãn `reservation.list.shortcut.<khoá>`. Tham số: `t` hàm dịch. Tác dụng phụ: không. */
export function shortcutOptions(t: (key: string) => string): { id: number; name: string }[] {
  return RESERVATION_SHORTCUTS.map((s) => ({ id: s.id, name: t(`reservation.list.shortcut.${s.key}`) }));
}

/**
 * Tham số gửi GET Count từ tham số hàng chip đưa sang (lõi đã bỏ trang / sắp / khoá chip): CHUẨN HOÁ y như lượt tìm danh sách (`listQuery` — từ khoá cắt, đủ hai đầu khoảng ngày) để số chip khớp lưới.
 * Lỗi ô lọc / từ khoá 1 ký tự ⇒ bỏ `keyword` (lưới cũng không tìm theo nó). Tác dụng phụ: không (bản sao).
 */
export function countQuery(params: Record<string, unknown>): Record<string, unknown> {
  const checked = listQuery(params);
  if (checked.query) return checked.query;
  const rest = { ...params };
  delete rest['keyword'];
  return rest;
}

/** Từ khoá ở ngăn «Bộ lọc» (R-06-01-5): rỗng ⇒ `empty`; dưới 2 ký tự sau khi cắt ⇒ `hint`; quá 100 ⇒ `tooLong`; còn lại `ok` kèm từ khoá đã cắt. Tác dụng phụ: không. */
export function keywordState(text: string | null | undefined): { state: 'empty' | 'hint' | 'tooLong' | 'ok'; keyword: string | null } {
  const word = (text ?? '').trim();
  if (!word) return { state: 'empty', keyword: null };
  if (word.length > RESERVATION_KEYWORD_MAX) return { state: 'tooLong', keyword: null };
  return word.length < RESERVATION_KEYWORD_MIN ? { state: 'hint', keyword: null } : { state: 'ok', keyword: word };
}

// ───────────────────────────── Cột gộp / cột số ─────────────────────────────

/** Chuẩn hoá tên để so: cắt hai đầu, gộp khoảng trắng, chữ thường (giữ dấu — «Nguyen» khác «Nguyễn»). */
function nameKey(text: string | null | undefined): string {
  return (text ?? '').trim().replace(/\s+/g, ' ').toLocaleLowerCase('vi');
}

/** Dòng phụ của cột «Người đặt»: Tên đặt phòng CHỈ khi có và KHÁC họ tên người đặt (bỏ hoa thường / khoảng trắng thừa). Trả về chữ đã cắt hoặc null. */
export function bookingNameLine(row: Pick<ReservationDTO, 'ordererFullName' | 'bookingName'>): string | null {
  const name = (row.bookingName ?? '').trim();
  return name && nameKey(name) !== nameKey(row.ordererFullName) ? name : null;
}

/** Dòng phụ của cột «Đối tác»: Nhóm đối tác CHỈ khi có và KHÁC tên đối tác (đối tác «Khách lẻ» thường thuộc nhóm cùng tên). Trả về chữ đã cắt hoặc null. */
export function partnerGroupLine(row: Pick<ReservationDTO, 'partnerName' | 'partnerGroupName'>): string | null {
  const group = (row.partnerGroupName ?? '').trim();
  return group && nameKey(group) !== nameKey(row.partnerName) ? group : null;
}

/** Tham số dịch của ô «Phòng · Khách» (`reservation.list.roomsGuests`); API cũ chưa trả số ⇒ null (ô hiện «—»). */
export function roomsGuestsParams(row: Pick<ReservationDTO, 'roomCount' | 'guestCount'>): { rooms: number; guests: number } | null {
  return typeof row.roomCount === 'number' ? { rooms: row.roomCount, guests: row.guestCount ?? 0 } : null;
}

/** Đọc chuỗi ngày giờ của API (giờ địa phương, không «Z») thành Date; sai ⇒ null. */
function toDate(value: string | null | undefined): Date | null {
  if (!value) return null;
  const d = new Date(value);
  return Number.isNaN(d.getTime()) ? null : d;
}

const two = (n: number): string => String(n).padStart(2, '0');

/**
 * Ô gộp «Lưu trú» (decisions #94.2 mục B — thay Nhận / Trả / Đêm): thuê ngày ⇒ khoá `reservation.list.stayDay` «01/12 → 31/12 · 30 đêm» (số đêm = chênh PHẦN NGÀY, R-06-01-14 không lưu cột đêm);
 * thuê giờ ⇒ `reservation.list.stayHour` «01/12 13:00 · 3 giờ» (làm tròn lên). Thiếu ngày ⇒ null (ô «—»). Tác dụng phụ: không.
 */
export function stayParams(row: Pick<ReservationDTO, 'arrival' | 'departure' | 'rentalType'>): { key: string; params: Record<string, string | number> } | null {
  const from = toDate(row.arrival);
  const to = toDate(row.departure);
  if (!from || !to) return null;
  const day = (d: Date) => `${two(d.getDate())}/${two(d.getMonth() + 1)}`;
  if (row.rentalType === 1) {
    const hours = Math.max(1, Math.ceil((to.getTime() - from.getTime()) / 3_600_000));
    return { key: 'reservation.list.stayHour', params: { from: `${day(from)} ${two(from.getHours())}:${two(from.getMinutes())}`, n: hours } };
  }
  const nights = Math.max(0, Math.round((Date.UTC(to.getFullYear(), to.getMonth(), to.getDate()) - Date.UTC(from.getFullYear(), from.getMonth(), from.getDate())) / 86_400_000));
  return { key: 'reservation.list.stayDay', params: { from: day(from), to: day(to), n: nights } };
}

/** Chữ tiền nguyên đồng theo bộ định dạng tiền của LÕI (`formatMoneyVi` «1.250.000» — cùng cách hiện với hộp chi tiết); không có số ⇒ «—». */
export function moneyText(value: number | null | undefined): string {
  return typeof value === 'number' && Number.isFinite(value) ? formatMoneyVi(value, { maxDecimals: 0 }) : '—';
}

/** Cách hiện số dư Folio: chữ (dấu trừ chuẩn «−»), lớp tông và khoá i18n tooltip. */
export interface BalanceView { text: string; cls: string; tipKey: string | null }

/**
 * Số dư Folio (dev chốt 2026-12-03 — DÙNG CHUNG cho cột Số dư của danh sách và ô Số dư Folio ở dải đầu hộp chi tiết): &gt; 0 (khách còn nợ) tông warn + «Khách còn nợ»; &lt; 0 (khách đang dư — đã cọc / trả trước)
 * tông success, dấu trừ chuẩn «−» (U+2212) + «Khách đang dư (đã cọc / trả trước)»; = 0 tông muted, không tooltip; không có số ⇒ «—». Tác dụng phụ: không.
 */
export function balanceView(value: number | null | undefined, owingTipKey = 'reservation.list.balanceOwing'): BalanceView {
  if (typeof value !== 'number' || !Number.isFinite(value)) return { text: '—', cls: '', tipKey: null };
  if (value > 0) return { text: moneyText(value), cls: 'g-text--warn', tipKey: owingTipKey };
  if (value < 0) return { text: `−${moneyText(-value)}`, cls: 'g-text--success', tipKey: 'reservation.list.balanceCredit' };
  return { text: moneyText(0), cls: 'g-text--muted', tipKey: null };
}

/** Chữ tiền CÓ DẤU (dấu trừ chuẩn «−» U+2212) — cột «Tổng tiền đã thu» giữ dấu sổ Transaction (thu âm, hoàn dương; decisions #94.6). */
export function signedMoneyText(value: number | null | undefined): string {
  return typeof value === 'number' && Number.isFinite(value) && value < 0 ? '−' + moneyText(-value) : moneyText(value);
}

/** «Đã thu» / cọc / công nợ ở dòng phụ «Số dư Folio» (decisions #119): hiện SỐ DƯƠNG (sổ Transaction ghi tiền thu là âm); hoàn nhiều hơn thu ⇒ có dấu «−»; không có số ⇒ «—». */
export function collectedText(value: number | null | undefined): string {
  return signedMoneyText(typeof value === 'number' ? -value || 0 : value);
}

/** Cột «Tổng» của khối tiền (decisions #94.6 — số MÁY CHỦ tính: Tổng tiền dịch vụ + Tổng tiền đã thu = số dư Folio): CÙNG màu / dấu trừ với {@link balanceView}, tooltip dương «Khách còn phải trả»; dải đầu hộp chi tiết dùng CÙNG hàm. */
export function totalView(value: number | null | undefined): BalanceView {
  return balanceView(value, 'reservation.list.remainingOwe');
}

/** Dòng phụ của cột «Người đặt» (decisions #94.4): điện thoại (cột riêng đã gộp vào đây) · Tên đặt phòng khi khác tên; không có gì ⇒ null. */
export function ordererLine(row: Pick<ReservationDTO, 'ordererFullName' | 'bookingName' | 'ordererPhone'>): string | null {
  const parts = [(row.ordererPhone ?? '').trim(), bookingNameLine(row) ?? ''].filter((x) => x);
  return parts.length ? parts.join(' · ') : null;
}

// ───────────────────────────── Nút chính của dòng (decisions #94.2 mục D) ─────────────────────────────

/**
 * Nút chính (ngoài) của dòng theo tình huống: đơn ĐẾN HÔM NAY + quyền Check-in ⇒ `checkIn`; còn nợ (số dư &gt; 0) + quyền Folio ⇒ `collect` («Thu tiền»); còn lại ⇒ `view`.
 * Tham số: `row` dòng; `can` quyền (`checkIn`, `folio`). Trả về: loại nút. Tác dụng phụ: không.
 */
export function rowPrimary(row: Pick<ReservationDTO, 'isArrivalToday' | 'folioBalance'>, can: { checkIn: boolean; folio: boolean }): 'checkIn' | 'collect' | 'view' {
  if (row.isArrivalToday && can.checkIn) return 'checkIn';
  if ((row.folioBalance ?? 0) > 0 && can.folio) return 'collect';
  return 'view';
}
