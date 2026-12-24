// hotel-payload.util.ts — HÀM THUẦN dựng lệnh Thêm / Sửa khách sạn từ giá trị form (KHÔNG import Angular / DOM ⇒ nạp được vào `node --test`, xem scripts/tests/hotel-payload.util.test.mjs).
// Vì sao tách: Sửa là PUT thay TOÀN PHẦN (api.yaml EditHotelCommand) — thiếu MỘT khoá (hoặc để `undefined`, bị JSON.stringify bỏ mất) là cột nullable bị ghi NULL lặng lẽ (cùng họ lỗi F1 của BE, README BE «NỢ module Hotel» F6).
// Test canh: Sửa luôn gửi ĐỦ mọi khoá (null tường minh) · `reservationRetentionYears` nạp rồi gửi lại · Thêm KHÔNG có status / default* · Sửa KHÔNG có initialBusinessDate / channelSync* · ngày `yyyy-MM-dd` theo ngày địa phương.
// Chỉ import tương đối (`./hotel.model`) — loader test (`_ts-loader.mjs`) từ chối import không tương đối (`@angular/...`, `@core/...`, `date-fns`).

import { HOTEL_DEFAULTS } from './hotel.model';
import type { CreateHotelPayload, EditHotelPayload, HotelFormValue, HotelPayloadBase } from './hotel.model';

/**
 * Số hợp lệ của ô số: trống / chuỗi rỗng / không phải số hữu hạn ⇒ null (máy chủ lưu mặc định hoặc «không giới hạn», R-02-01-13, 15, 18); ngược lại số (0 là số hợp lệ, KHÔNG thành null).
 * Tham số: `v` giá trị ô (số, chuỗi hoặc trống). Trả về: số hoặc null.
 */
export function numOrNull(v: unknown): number | null {
  if (v === null || v === undefined || v === '') return null;
  const n = Number(v);
  return Number.isFinite(n) ? n : null;
}

/** Chuỗi cắt khoảng trắng đầu / cuối; null / không phải chuỗi ⇒ ''. Tham số: `v` giá trị ô. Trả về: chuỗi đã cắt. */
export function trimmed(v: unknown): string {
  return typeof v === 'string' ? v.trim() : '';
}

/**
 * Chuỗi tuỳ chọn (BE `string?`): trống / toàn khoảng trắng / xuống dòng ⇒ null; ngược lại GIỮ NGUYÊN (kể cả xuống dòng của Điều khoản — R-02-01-22; máy chủ tự chuẩn hoá khoảng trắng đầu / cuối).
 * Tham số: `v` giá trị ô. Trả về: chuỗi hoặc null.
 */
export function optText(v: unknown): string | null {
  return typeof v === 'string' && v.trim() !== '' ? v : null;
}

/**
 * Ảnh logo có loại máy chủ NHẬN không (R-02-01-9: chỉ PNG / JPEG nhúng): trống ⇒ true (không logo); ngược lại phải mở đầu `data:image/png;base64,` hoặc `data:image/jpeg;base64,` (không phân biệt hoa thường).
 * Vì sao ở FE: ô chọn ảnh của lõi còn nhận GIF / WEBP / SVG / ICO, mà máy chủ từ chối chúng — chặn sớm để người dùng thấy câu báo ngay cạnh ô thay vì lỗi vô hình (ô chọn ảnh không hiện khoá lỗi `server`).
 * Máy chủ vẫn là nơi kiểm cuối (chữ ký tệp, base64, cỡ). Tham số: `v` giá trị ô. Trả về: true khi nhận được.
 */
export function isSupportedLogoImage(v: unknown): boolean {
  if (v === null || v === undefined) return true;
  if (typeof v !== 'string') return false;
  if (v.trim() === '') return true;
  return /^data:image\/(png|jpeg);base64,/i.test(v.trim());
}

/** Công tắc tuỳ chọn: trống ⇒ null (BE `bool?`); ngược lại đúng `true` / `false`. Tham số: `v` giá trị công tắc. Trả về: boolean hoặc null. */
export function optBool(v: unknown): boolean | null {
  return v === null || v === undefined ? null : v === true;
}

/** Ngày dạng `yyyy-MM-dd` theo NGÀY ĐỊA PHƯƠNG của `d` (KHÔNG dùng ISO UTC để khỏi lệch ngày — máy chủ lấy phần ngày theo UTC+7, R-02-01-28). Tham số: `d` ngày. Trả về: chuỗi `yyyy-MM-dd`. */
export function formatLocalDate(d: Date): string {
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

/**
 * Giá trị ô «Ngày hệ thống bắt đầu» → chuỗi `yyyy-MM-dd` (ô ngày của form là `Date`; chuỗi ngày được chấp nhận phòng thủ). Trống / không phải ngày hợp lệ ⇒ '' (máy chủ báo «Ngày hệ thống bắt đầu là bắt buộc»).
 * Tham số: `v` giá trị ô. Trả về: chuỗi ngày hoặc ''.
 */
export function toStartDateString(v: Date | string | null | undefined): string {
  const d = v instanceof Date ? v : (typeof v === 'string' && v.trim() ? new Date(v) : null);
  return d && !Number.isNaN(d.getTime()) ? formatLocalDate(d) : '';
}

/**
 * Ngày HÔM NAY theo giờ Việt Nam (UTC+7) dưới dạng ngày địa phương 00:00 — để ô «Ngày hệ thống bắt đầu» điền sẵn đúng ngày bất kể múi giờ trình duyệt (R-02-01-27, 28).
 * Tham số: `nowMs` mốc hiện tại (mili giây từ epoch; mặc định `Date.now()` — test truyền mốc cố định). Trả về: Date.
 */
export function todayInVietnam(nowMs: number = Date.now()): Date {
  const t = new Date(nowMs + 7 * 3600 * 1000);
  return new Date(t.getUTCFullYear(), t.getUTCMonth(), t.getUTCDate());
}

/**
 * Dựng phần CHUNG của lệnh Thêm / Sửa từ giá trị form: chuỗi cắt khoảng trắng; chuỗi tuỳ chọn trống ⇒ null; số tuỳ chọn trống ⇒ null (máy chủ lưu mặc định, R-02-01-13); MỌI khoá luôn có mặt (không `undefined`).
 * `minutesBlock` bắt buộc (R-02-01-12, form đã chặn trống): nếu vẫn trống thì dùng mặc định 10 — đúng giá trị mặc định của lệnh Thêm — thay vì gửi null.
 * Tham số: `raw` giá trị thô của form; `confirmWarnings` cờ xác nhận cảnh báo mềm. Trả về: phần chung của lệnh.
 */
export function buildBase(raw: HotelFormValue, confirmWarnings: boolean): HotelPayloadBase {
  return {
    code: trimmed(raw.code),
    name: trimmed(raw.name),
    taxCode: trimmed(raw.taxCode),
    address: optText(raw.address),
    phone: optText(raw.phone),
    email: optText(raw.email),
    fax: optText(raw.fax),
    companyName: optText(raw.companyName),
    companyReportTitle1: optText(raw.companyReportTitle1),
    companyReportTitle2: optText(raw.companyReportTitle2),
    logo: optText(raw.logo),   // đường dẫn CŨ — ô nhập đã bỏ nhưng PUT toàn phần: nạp rồi gửi lại nguyên để không mất giá trị đang lưu
    logoImage: optText(raw.logoImage),   // ảnh logo nhúng; trống ⇒ null ⇒ máy chủ xoá logo (BE chuẩn hoá cả '' thành không logo)
    settingCheckInTime: trimmed(raw.settingCheckInTime),
    settingCheckOutTime: trimmed(raw.settingCheckOutTime),
    minutesBlock: numOrNull(raw.minutesBlock) ?? HOTEL_DEFAULTS.minutesBlock,
    maxRoomsPerReservation: numOrNull(raw.maxRoomsPerReservation),
    batchChunkSize: numOrNull(raw.batchChunkSize),
    gateCheckTimeoutSeconds: numOrNull(raw.gateCheckTimeoutSeconds),
    guestImportFileRetentionHours: numOrNull(raw.guestImportFileRetentionHours),
    overbookingLimit: numOrNull(raw.overbookingLimit),
    cleaningBufferMinutes: numOrNull(raw.cleaningBufferMinutes),
    resetHousekeepingOnDayClose: optBool(raw.resetHousekeepingOnDayClose),
    compensationRequiresComplaint: optBool(raw.compensationRequiresComplaint),
    reopenDayWithinHours: numOrNull(raw.reopenDayWithinHours),
    gateRunTimeoutSeconds: numOrNull(raw.gateRunTimeoutSeconds),
    dataScanMaxDays: numOrNull(raw.dataScanMaxDays),
    checkInUndoWithinMinutes: numOrNull(raw.checkInUndoWithinMinutes),
    bookingTerms: optText(raw.bookingTerms),
    reservationRetentionYears: numOrNull(raw.reservationRetentionYears),
    confirmWarnings,
  };
}

/**
 * Dựng CreateHotelCommand (K77): phần chung + ngày hệ thống bắt đầu `yyyy-MM-dd`. KHÔNG `status` / `defaultServiceCharge` / `defaultTaxRate` / `id` / `confirmDeactivate` / `channelSync*` (máy chủ đặt hoặc không thuộc lệnh Thêm — R-02-01-30, 31, 40).
 * Tham số: `raw` giá trị thô của form; `confirmWarnings` cờ xác nhận cảnh báo mềm. Trả về: lệnh Thêm.
 */
export function buildCreatePayload(raw: HotelFormValue, confirmWarnings: boolean): CreateHotelPayload {
  return { ...buildBase(raw, confirmWarnings), initialBusinessDate: toStartDateString(raw.initialBusinessDate) };
}

/**
 * Dựng EditHotelCommand (PUT thay TOÀN PHẦN): phần chung + `id` + `status` + hai mức mặc định + cờ ConfirmDeactivate — luôn gửi ĐỦ mọi khoá (kể cả công tắc / số có mặc định, `reservationRetentionYears` nạp từ bản ghi).
 * KHÔNG `initialBusinessDate`, KHÔNG `channelSync*` (R-02-01-27, 40). Tham số: `raw` giá trị thô của form; `id` Id khách sạn; `confirmWarnings` / `confirmDeactivate` cờ xác nhận. Trả về: lệnh Sửa.
 */
export function buildEditPayload(raw: HotelFormValue, id: number, confirmWarnings: boolean, confirmDeactivate: boolean, expectedUpdatedDate: string | null = null): EditHotelPayload {
  return {
    ...buildBase(raw, confirmWarnings),
    // CF-27 BẮT BUỘC ở lệnh Sửa (BE [Required], A-142): form luôn đổ từ bản ghi nên gửi true / false; ô THIẾU ⇒ null TƯỜNG MINH để máy chủ từ chối dưới ô — KHÔNG tự gán Bật (lessons #13, A-143).
    resetHousekeepingOnDayClose: optBool(raw.resetHousekeepingOnDayClose),
    id,
    status: raw.status === true,
    defaultServiceCharge: numOrNull(raw.defaultServiceCharge),
    defaultTaxRate: numOrNull(raw.defaultTaxRate),
    confirmDeactivate,
    // Mốc khoá lạc quan (A-142): `editStamp(dto)` = UpdatedDate ?? CreatedDate của bản ghi lúc mở / lần nạp gần nhất — luôn có khoá (null TƯỜNG MINH ⇒ máy chủ báo thiếu mốc, không bỏ qua kiểm).
    expectedUpdatedDate: typeof expectedUpdatedDate === 'string' && expectedUpdatedDate.trim() !== '' ? expectedUpdatedDate : null,
  };
}

/** Một dòng «bảng — số bản ghi» đã tách từ câu trả lời của máy chủ khi Ngừng sử dụng còn tham chiếu. */
export interface DeactivateRef { table: string; n: number; }

/**
 * Tách `message` của phong bì `Field = ConfirmDeactivate` (BE HotelService.Edit `InUseMessage`: dòng đầu «Khách sạn còn bản ghi tham chiếu, cần xác nhận Ngừng sử dụng:» rồi mỗi dòng «Bảng — n»).
 * Chỉ dòng KHỚP `^(.+?) — (\\d+)$` là dòng bảng; dòng đầu (và mọi dòng lạ) không khớp bị bỏ khỏi `rows` (nhưng vẫn nằm trong `rawLines` để nơi gọi hiện nguyên văn khi KHÔNG tách được dòng nào).
 * Tham số: `message` chuỗi nhiều dòng (có thể rỗng). Trả về: `{ rows, total, rawLines }`.
 */
export function parseDeactivateMessage(message: string | undefined | null): { rows: DeactivateRef[]; total: number; rawLines: string[] } {
  const rawLines = (message ?? '').split(/\r?\n/).map((s) => s.trim()).filter((s) => s !== '');
  const rows: DeactivateRef[] = [];
  for (const line of rawLines) {
    const m = /^(.+?) — (\d+)$/.exec(line);
    if (m) rows.push({ table: m[1], n: Number(m[2]) });
  }
  return { rows, total: rows.reduce((sum, r) => sum + r.n, 0), rawLines };
}
