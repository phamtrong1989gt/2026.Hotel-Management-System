// ticket-price-for-day.util.ts — hàm THUẦN của màn «Giá theo ngày» (F-04-01 M1): ngày UTC+7, kiểm điều kiện Tìm kiếm, Lưu tạm (R-04-01-20, 21), giá bất thường (R-04-01-10),
// dựng lệnh Áp dụng / Xoá giá theo NGỮ CẢNH lần Tìm kiếm và đúng tập hàng lưới (R-04-01-19). KHÔNG import Angular (chỉ hàm thuần fMoney của lõi) — test node nạp trực tiếp (scripts/tests/ticket-price-for-day-*.test.mjs).

import { fMoney } from '@core/utils/money.util';
import type { ApplyDayPriceCommand, DayPriceContextCommand, DayPriceGridDTO, DayPriceGroupOptionDTO, DeleteDayPriceCommand } from './ticket-price-for-day.model';

/** Số ngày tối đa một lần Tìm kiếm, tính cả hai đầu (R-04-01-15). */
export const DAY_PRICE_MAX_DAYS = 92;
/** Giá lớn nhất hợp lệ (R-04-01-8). */
export const DAY_PRICE_MAX = 9_999_999_999_999;
/** Ngưỡng giá bất thường tuyệt đối — lớn hơn (đúng bằng thì không) (R-04-01-10a). */
export const DAY_PRICE_ABNORMAL_ABOVE = 50_000_000;
/** Bội số giá bất thường so với giá hiện có (R-04-01-10b). */
export const DAY_PRICE_ABNORMAL_RATIO = 3;
/** Bảy thứ theo thứ tự hiển thị Thứ hai … Chủ nhật, giá trị 0 = Chủ nhật. */
export const DAY_PRICE_WEEKDAYS: readonly number[] = [1, 2, 3, 4, 5, 6, 0];

const PREFIX = 'ticket-price-for-day';
const DAY_MS = 86_400_000;

/** Ô giá nguyên đồng 0..trần (R-04-01-8). */
export function isValidDayPrice(value: unknown): value is number {
  return typeof value === 'number' && Number.isInteger(value) && value >= 0 && value <= DAY_PRICE_MAX;
}

/** 'yyyy-MM-dd' từ các thành phần ĐỊA PHƯƠNG của Date (giá trị ct-date trả 00:00 giờ máy). */
export function toIsoDate(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${String(date.getFullYear()).padStart(4, '0')}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

/** Giá trị của ô ngày (Date hoặc chuỗi bắt đầu 'yyyy-MM-dd') ⇒ 'yyyy-MM-dd'; trống / hỏng ⇒ null. */
export function dateValueToIso(value: unknown): string | null {
  if (value instanceof Date) return Number.isNaN(value.getTime()) ? null : toIsoDate(value);
  const match = typeof value === 'string' ? /^(\d{4}-\d{2}-\d{2})/.exec(value) : null;
  return match ? match[1] : null;
}

/** Ngày hiện tại giờ Việt Nam (UTC+7) dưới dạng Date 00:00 giờ máy — mốc tính tháng điền sẵn của hàng lọc (R-04-01-16). */
export function todayVn(now: Date = new Date()): Date {
  const vn = new Date(now.getTime() + 7 * 3_600_000);
  return new Date(vn.getUTCFullYear(), vn.getUTCMonth(), vn.getUTCDate());
}

/** Khoảng điền sẵn của hàng lọc: ngày đầu → ngày cuối của tháng chứa `today` (R-04-01-16). */
export function monthRange(today: Date = todayVn()): { fromDate: Date; toDate: Date } {
  return { fromDate: new Date(today.getFullYear(), today.getMonth(), 1), toDate: new Date(today.getFullYear(), today.getMonth() + 1, 0) };
}

/** Các ngày yyyy-MM-dd của khoảng — đầu bảng lúc chưa Tìm kiếm; thiếu, ngược hoặc quá DAY_PRICE_MAX_DAYS ngày ⇒ []. */
export function datesInRange(from: string | null, to: string | null): string[] {
  if (!from || !to) return [];
  const days = inclusiveDays(from, to);
  return days < 1 || days > DAY_PRICE_MAX_DAYS ? [] : Array.from({ length: days }, (_, i) => addDaysIso(from, i));
}

/** Mốc UTC của chuỗi yyyy-MM-dd (cộng trừ ngày không lệch múi giờ). */
function utcOf(iso: string): number {
  const [y, m, d] = iso.split('-').map(Number);
  return Date.UTC(y, m - 1, d);
}

/** Số ngày của khoảng, tính cả hai đầu (âm / 0 khi ngược). */
export function inclusiveDays(fromIso: string, toIso: string): number {
  return Math.round((utcOf(toIso) - utcOf(fromIso)) / DAY_MS) + 1;
}

/** Cộng số ngày vào một ngày yyyy-MM-dd. */
export function addDaysIso(iso: string, days: number): string {
  return new Date(utcOf(iso) + days * DAY_MS).toISOString().slice(0, 10);
}

/** 0 = Chủ nhật … 6 = Thứ bảy (khớp DayOfWeek của máy chủ). */
export function weekdayOf(iso: string): number {
  return new Date(utcOf(iso)).getUTCDay();
}

/** Ngày là Thứ bảy hoặc Chủ nhật. */
export function isWeekend(iso: string): boolean {
  const day = weekdayOf(iso);
  return day === 0 || day === 6;
}

/** dd/MM của tiêu đề cột. */
export function shortDate(iso: string): string {
  return `${iso.slice(8, 10)}/${iso.slice(5, 7)}`;
}

/** dd/MM/yyyy. */
export function displayDate(iso: string): string {
  return `${shortDate(iso)}/${iso.slice(0, 4)}`;
}

/** Giá có phân tách nghìn theo định dạng vi-VN của lõi (fMoney, như ô tiền ct-money: «700.000»); trống ⇒ «—» (khác giá 0 — R-04-01-16). */
export function priceText(price: number | null | undefined): string {
  return price === null || price === undefined ? '—' : fMoney(price);
}

/** Giá trị đang có ở hàng lọc. */
export interface DayPriceFilterValue {
  fromDate: unknown;
  toDate: unknown;
  roomTypeIds: number[] | null | undefined;
  partnerGroupId: number | null | undefined;
}

/**
 * Kiểm điều kiện Tìm kiếm ở giao diện (R-04-01-14, 15) — thiếu thì KHÔNG gọi máy chủ.
 * @returns `{ context }` khi đủ, hoặc `{ errorKey }` = khoá i18n của câu báo.
 */
export function readSearch(value: DayPriceFilterValue): { context: DayPriceContextCommand; errorKey?: undefined } | { context?: undefined; errorKey: string } {
  const roomTypeIds = (value.roomTypeIds ?? []).filter((id) => Number(id) > 0).map(Number);
  if (!roomTypeIds.length) return { errorKey: `${PREFIX}.err.noRoomType` };
  const partnerGroupId = Number(value.partnerGroupId ?? 0);
  if (!(partnerGroupId > 0)) return { errorKey: `${PREFIX}.err.noGroup` };
  const fromDate = dateValueToIso(value.fromDate);
  const toDate = dateValueToIso(value.toDate);
  if (!fromDate || !toDate) return { errorKey: `${PREFIX}.err.noDateRange` };
  const days = inclusiveDays(fromDate, toDate);
  if (days < 1) return { errorKey: `${PREFIX}.err.dateRangeInvalid` };
  if (days > DAY_PRICE_MAX_DAYS) return { errorKey: `${PREFIX}.err.rangeTooLarge` };
  return { context: { fromDate, toDate, roomTypeIds, partnerGroupId } };
}

/**
 * Lỗi trên ô «Đến ngày» của hàng lọc (validator — Validate = CHỈ lõi, UL34): khoảng ngược (`dateRangeInvalid`) / quá DAY_PRICE_MAX_DAYS (92) ngày (`rangeTooLarge`) — CÙNG luật `readSearch`
 * (R-04-01-14, 15). Thiếu một ngày ⇒ null (`required` lo). Dạng `{ dateRange: { messageKey } }` — ct-date của lõi hiện câu `messageKey` dưới ô.
 */
export function dayRangeIssue(from: unknown, to: unknown): { dateRange: { messageKey: string } } | null {
  const fromDate = dateValueToIso(from);
  const toDate = dateValueToIso(to);
  if (!fromDate || !toDate) return null;
  const days = inclusiveDays(fromDate, toDate);
  if (days < 1) return { dateRange: { messageKey: `${PREFIX}.err.dateRangeInvalid` } };
  return days > DAY_PRICE_MAX_DAYS ? { dateRange: { messageKey: `${PREFIX}.err.rangeTooLarge` } } : null;
}

/** Ô chọn có còn đúng ngữ cảnh lần Tìm kiếm không; đổi một ô ⇒ giao diện xoá lưới + Lưu tạm (R-04-01-19). Thứ tự chọn loại phòng không tính. */
export function sameContext(context: DayPriceContextCommand, value: DayPriceFilterValue): boolean {
  const ids = (value.roomTypeIds ?? []).map(Number).sort((a, b) => a - b);
  const wanted = [...context.roomTypeIds].sort((a, b) => a - b);
  return dateValueToIso(value.fromDate) === context.fromDate
    && dateValueToIso(value.toDate) === context.toDate
    && Number(value.partnerGroupId ?? 0) === context.partnerGroupId
    && ids.length === wanted.length
    && ids.every((id, i) => id === wanted[i]);
}

/** Nhãn nhóm trong ô chọn: thêm hậu tố «(chưa có giá)» khi nhóm chưa có bản ghi nào (R-04-01-39a). */
export function groupChoices(groups: readonly DayPriceGroupOptionDTO[], noPriceSuffix: string): { id: number; name: string }[] {
  return groups.map((g) => ({ id: g.id, name: g.hasPrice ? g.name : `${g.name} ${noPriceSuffix}` }));
}

/** Máy chủ gắn trường `RoomTypeIds` vào câu từ chối lệnh ghi / sao chép gửi loại phòng không còn đang Sử dụng (R-04-01-51); lỗi khác không mang trường này. */
export function isRoomTypeRejection(field: string | null | undefined): boolean {
  return (field ?? '').toLowerCase() === 'roomtypeids';
}

/** Loại phòng còn được chọn sau khi nạp lại ô chọn: bỏ Id không còn trong danh sách đang Sử dụng, giữ thứ tự đã chọn (R-04-01-3, 51). */
export function keepOfferedRoomTypes(selected: readonly number[] | null | undefined, offered: readonly { id: number }[]): number[] {
  const ids = new Set(offered.map((x) => x.id));
  return (selected ?? []).filter((id) => ids.has(id));
}

/** Lưu tạm chỉ khi lưới đã tải và còn ít nhất một hàng loại phòng (R-04-01-18). */
export function isGridLoaded(grid: DayPriceGridDTO | null | undefined): boolean {
  return !!grid && grid.rows.length > 0;
}

/** Cờ bất thường của một ô SẼ ĐỔI: (a) giá mới > 50,000,000; (b) giá hiện có > 0 và giá mới > 3 lần hoặc 3 lần giá mới < giá hiện có (đúng biên không tính — R-04-01-10). */
export function isAbnormalPrice(newPrice: number, current: number | null): boolean {
  if (newPrice > DAY_PRICE_ABNORMAL_ABOVE) return true;
  if (current === null || !(current > 0)) return false;
  return newPrice > current * DAY_PRICE_ABNORMAL_RATIO || newPrice * DAY_PRICE_ABNORMAL_RATIO < current;
}

/** Một ô đã đánh dấu đổi sau Lưu tạm. */
export interface DayPriceStagedCell {
  roomTypeId: number;
  roomCode: string;
  date: string;
  oldPrice: number | null;
  newPrice: number;
  abnormal: boolean;
}

export interface DayPriceStageInput {
  grid: DayPriceGridDTO | null;
  /** Giá mới theo Id loại phòng; trống ⇒ loại đó không đổi. */
  roomPrices: Record<number, number | null | undefined>;
  weekdays: readonly number[];
  groupSelected: boolean;
  /** Một trong hai form giá đang KHÔNG hợp lệ. Ô tiền chế độ từ chối đẩy `null` ra mô hình ⇒ chỉ đọc giá thì ô bị từ chối trông như ô TRỐNG. */
  invalidPrice: boolean;
  /** «Chỉ điền ô trống hoặc giá 0»: ô đang có giá > 0 giữ nguyên. */
  onlyMissing?: boolean;
}

export type DayPriceStageResult =
  | { errorKey: string; discardStaged?: boolean; cells?: undefined }
  | { errorKey?: undefined; cells: DayPriceStagedCell[]; abnormalCount: number };

const hasValue = (v: unknown) => v !== null && v !== undefined && v !== '';

/**
 * Tính các ô sẽ đổi — TRÊN MÀN HÌNH từ giá lúc Tìm kiếm (không cộng dồn lần trước), không gọi máy chủ (R-04-01-20, 21).
 * Có ô giá không hợp lệ ⇒ báo giá không hợp lệ TRƯỚC mọi điều kiện, không tính ô nào (`discardStaged`);
 * sau đó thiếu điều kiện theo thứ tự: lưới đã tải → có giá → đã chọn nhóm → có thứ; giá sai miền ⇒ báo giá không hợp lệ.
 */
export function stagePrices(input: DayPriceStageInput): DayPriceStageResult {
  // Xét TRƯỚC khi đọc giá: ô bị từ chối mang null, nếu không sẽ bị bỏ lặng lẽ (R-04-01-8, 21).
  if (input.invalidPrice) return { errorKey: `${PREFIX}.err.priceInvalid`, discardStaged: true };
  if (!isGridLoaded(input.grid)) return { errorKey: `${PREFIX}.err.noData` };
  const rows = input.grid!.rows;
  const entered = rows.map((r) => input.roomPrices[r.roomTypeId]).filter(hasValue);
  if (!entered.length) return { errorKey: `${PREFIX}.err.noPrice` };
  if (!input.groupSelected) return { errorKey: `${PREFIX}.err.noGroup` };
  if (!input.weekdays.length) return { errorKey: `${PREFIX}.err.noWeekday` };
  if (!entered.every(isValidDayPrice)) return { errorKey: `${PREFIX}.err.priceInvalid` };

  const weekdays = new Set(input.weekdays);
  const cells: DayPriceStagedCell[] = [];
  const dates = input.grid!.dates;
  for (const row of rows) {
    const price = input.roomPrices[row.roomTypeId];
    if (!hasValue(price)) continue;
    dates.forEach((date, index) => {
      const current = row.prices[index] ?? null;
      if (!weekdays.has(weekdayOf(date)) || current === price) return;
      if (input.onlyMissing && current !== null && current > 0) return;
      cells.push({ roomTypeId: row.roomTypeId, roomCode: row.code, date, oldPrice: current, newPrice: price as number, abnormal: isAbnormalPrice(price as number, current) });
    });
  }
  return { cells, abnormalCount: cells.filter((c) => c.abnormal).length };
}

/** Ba ô bất thường đầu để nhắc ở hộp xác nhận Áp dụng (R-04-01-11). */
export function firstAbnormal(cells: readonly DayPriceStagedCell[], limit = 3): DayPriceStagedCell[] {
  return cells.filter((c) => c.abnormal).slice(0, limit);
}

/** Khoá một ô theo loại phòng và ngày. */
export function cellKey(roomTypeId: number, date: string): string {
  return `${roomTypeId}|${date}`;
}

/**
 * Ngữ cảnh của LỆNH GHI: chỉ loại phòng đang là HÀNG của lưới (R-04-01-3, 19, 27). Loại đã chọn ở hàng lọc nhưng máy chủ ẩn khỏi lưới (đã Ngừng sử dụng) KHÔNG được gửi — lệnh không chạm ô người dùng không thấy.
 */
export function writeContext(context: DayPriceContextCommand, grid: DayPriceGridDTO | null): DayPriceContextCommand {
  const rows = new Set((grid?.rows ?? []).map((row) => row.roomTypeId));
  return { ...context, roomTypeIds: context.roomTypeIds.filter((id) => rows.has(id)) };
}

/** Lệnh Áp dụng: ngữ cảnh lần Tìm kiếm (theo hàng lưới) + giá lúc Tìm kiếm của từng ô đã đánh dấu (R-04-01-19, 25). */
export function buildApplyCommand(context: DayPriceContextCommand, grid: DayPriceGridDTO | null, cells: readonly DayPriceStagedCell[]): ApplyDayPriceCommand {
  return {
    ...writeContext(context, grid),
    cells: cells.map((c) => ({ roomTypeId: c.roomTypeId, date: c.date, oldPrice: c.oldPrice, newPrice: c.newPrice })),
  };
}

/** Số ô ĐANG CÓ giá khớp thứ đã tick trong lưới — số nêu ở hộp xác nhận Xoá giá (R-04-01-27). */
export function countDeletable(grid: DayPriceGridDTO | null, weekdays: readonly number[]): number {
  if (!grid) return 0;
  const wanted = new Set(weekdays);
  return grid.rows.reduce(
    (total, row) => total + grid.dates.filter((date, i) => wanted.has(weekdayOf(date)) && row.prices[i] !== null && row.prices[i] !== undefined).length,
    0,
  );
}

/** Kiểm Xoá giá ở giao diện: chưa tick thứ / không có ô khớp ⇒ báo, không gọi máy chủ. */
export function deleteBlockKey(grid: DayPriceGridDTO | null, weekdays: readonly number[]): string | null {
  if (!weekdays.length) return `${PREFIX}.err.noWeekday`;
  return countDeletable(grid, weekdays) === 0 ? `${PREFIX}.err.nothingToDelete` : null;
}

/** Lệnh Xoá giá: ngữ cảnh lần Tìm kiếm (theo hàng lưới), các thứ đã tick và số ô người dùng được hỏi. */
export function buildDeleteCommand(context: DayPriceContextCommand, grid: DayPriceGridDTO | null, weekdays: readonly number[]): DeleteDayPriceCommand {
  return { ...writeContext(context, grid), weekdays: [...weekdays], expectedCount: countDeletable(grid, weekdays) };
}

/** Một ô đã dựng cho bảng. */
export interface DayPriceCellView {
  price: number | null;
  /** Chữ hiện: giá mới khi đã đánh dấu, không thì giá hiện có / «—». */
  text: string;
  oldText: string;
  changed: boolean;
  abnormal: boolean;
  zero: boolean;
  weekend: boolean;
}

export interface DayPriceRowView {
  roomTypeId: number;
  room: string;
  cells: DayPriceCellView[];
}

/** Dựng hàng bảng từ lưới + các ô Lưu tạm (mảng MỚI mỗi lần — g-simple-table chỉ vẽ lại khi đổi tham chiếu). */
export function buildRows(grid: DayPriceGridDTO | null, staged: readonly DayPriceStagedCell[]): DayPriceRowView[] {
  if (!grid) return [];
  const byKey = new Map(staged.map((c) => [cellKey(c.roomTypeId, c.date), c] as const));
  return grid.rows.map((row) => ({
    roomTypeId: row.roomTypeId,
    room: `${row.code} — ${row.name}`,
    cells: grid.dates.map((date, i) => {
      const price = row.prices[i] ?? null;
      const change = byKey.get(cellKey(row.roomTypeId, date));
      const shown = change ? change.newPrice : price;
      return {
        price: shown,
        text: priceText(shown),
        oldText: priceText(price),
        changed: !!change,
        abnormal: change?.abnormal ?? false,
        zero: shown === 0,
        weekend: isWeekend(date),
      };
    }),
  }));
}

// ── ĐỔI KHÁCH SẠN KHI MÀN ĐANG MỞ (A-145, khuôn floor / notification-setting) ──

/**
 * Hàm làm gì: sự kiện `account` có làm màn đổi khách sạn không — đơn vị của vai trò lúc nạp `loadedDepartment` khác đơn vị hiện tại `currentDepartment` ⇒ true.
 * Chỉ khi true mới bỏ lưới, bản Lưu tạm, giá đã gõ và ô chọn của khách sạn cũ; làm mới tài khoản / quyền CÙNG khách sạn ⇒ false (giữ nguyên). Không tác dụng phụ.
 */
export function isHotelSwitch(loadedDepartment: number | null | undefined, currentDepartment: number | null | undefined): boolean {
  return (loadedDepartment ?? 0) !== (currentDepartment ?? 0);
}

/** Việc cần làm sau hộp xác nhận M3 / M4: gửi lệnh, bỏ im lặng, hay bỏ lệnh và báo `hotelChanged`. */
export type DayPriceConfirmOutcome = 'send' | 'skip' | 'hotelChanged';

/**
 * Hàm làm gì: quyết định sau khi hộp xác nhận Áp dụng (M3) / Xoá giá (M4) đóng. Người dùng huỷ ⇒ `skip`; khách sạn đã đổi trong lúc hộp mở (lượt `turnBefore` ≠ `turnNow`)
 * ⇒ `hotelChanged` (bỏ lệnh, báo toast — không bỏ IM LẶNG); ngữ cảnh / bản Lưu tạm đã đổi (cùng khách sạn) ⇒ `skip`; còn lại ⇒ `send`. Không tác dụng phụ.
 */
export function confirmOutcome(input: { ok: boolean; turnBefore: number; turnNow: number; sameState: boolean }): DayPriceConfirmOutcome {
  if (!input.ok) return 'skip';
  if (input.turnBefore !== input.turnNow) return 'hotelChanged';
  return input.sameState ? 'send' : 'skip';
}
