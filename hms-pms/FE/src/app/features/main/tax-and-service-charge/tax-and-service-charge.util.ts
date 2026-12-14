// tax-and-service-charge.util.ts — HÀM THUẦN (không Angular / DOM / import) của màn Mức thuế phí: miền Mức THEO Loại, nhận ra mức mặc định của khách sạn, đổi Loại ⇒ Mức làm trống, dựng thân Thêm / Sửa ĐỦ trường, nhãn pill + tên dòng.
// Vì sao tách: khung giao diện KHÔNG có khoá cho ô PHỤ THUỘC (ô Mức đổi kiểu theo Loại) và cho hành vi theo DỮ LIỆU DÒNG (khoá ô + pill theo mức mặc định của khách sạn) nên FE tự làm (fe-patterns B25); gom luật vào hàm thuần để
// test node nạp được (scripts/tests/tax-and-service-charge.util.test.mjs) và máy chủ vẫn là nơi chặn thật (R-02-13-3/4/10/11 — BE `TaxAndServiceChargeRules`).
//   • Miền Mức: Loại = Thuế ⇒ chỉ 0 / 5 / 8 / 10 (ô chọn); Loại = Phí dịch vụ ⇒ số 0–100, tối đa 2 chữ số thập phân (ô số) — R-02-13-3/4, D92. Chưa chọn Loại ⇒ ô Mức KHOÁ.
//   • Đổi Loại ⇒ ô Mức làm trống (UI-02-13; giá trị cũ không còn hợp lệ ở miền mới).
//   • Mức mặc định của khách sạn: DTO mang `isHotelDefault` (máy chủ tính) ⇒ ô Loại + Mức + Trạng thái KHOÁ THẬT, nút Xoá ẩn, pill «Mặc định của khách sạn» (R-02-13-10; prep-prompt mục 3, 4).
//   • Thân Thêm / Sửa: KHÔNG có `hotelId` (A-83); `type` / `percentage` luôn là SỐ hoặc `null` (không bao giờ `undefined` — JSON.stringify bỏ khoá `undefined` ⇒ lệnh thiếu trường ⇒ BE từ chối), `status` luôn là bool THẬT (lessons #13).
// Mọi giá trị lạ (không phải số / chuỗi số) được xử lý an toàn, không ném lỗi.

/** Loại = Thuế (enum `ETaxServiceChargeType.Tax`, R-02-13-2). */
export const TYPE_TAX = 0;
/** Loại = Phí dịch vụ (enum `ETaxServiceChargeType.ServiceCharge`). */
export const TYPE_SERVICE_CHARGE = 1;
/** Các mức thuế được nhận (R-02-13-3, D92 — trùng `HotelDefaults.AllowedTaxRates` của BE). */
export const TAX_RATES: readonly number[] = [0, 5, 8, 10];
/** Mức phí dịch vụ tối đa (R-02-13-4). */
export const SERVICE_CHARGE_MAX = 100;
/** Số chữ số thập phân tối đa của mức phí dịch vụ (R-02-13-4, OQ-M02-005). */
export const MAX_DECIMALS = 2;

/** Miền của ô Mức theo Loại: `tax` = ô chọn 4 giá trị; `service` = ô số 0–100; `none` = chưa chọn Loại (ô Mức khoá). */
export type PercentageDomain = 'tax' | 'service' | 'none';

/** Mã lỗi kiểm ô Mức ở giao diện (khớp câu của máy chủ): `taxRate` = «Thuế suất chỉ nhận 0, 5, 8 hoặc 10»; `range` = «Mức phần trăm phải từ 0 đến 100, tối đa 2 chữ số thập phân». */
export type PercentageError = 'taxRate' | 'range';

/** Một mục của ô chọn mức thuế. */
export interface TaxRateOption { id: number; name: string; }

/** Chuyển giá trị bất kỳ sang SỐ hữu hạn: số ⇒ chính nó; chuỗi số (cả dấu phẩy thập phân) ⇒ số; còn lại (null / rỗng / NaN / lạ) ⇒ null. Tham số: `value`. Trả về: số hoặc null. */
export function toNumber(value: unknown): number | null {
  if (typeof value === 'number') return Number.isFinite(value) ? value : null;
  if (typeof value === 'string') {
    const text = value.trim().replace(',', '.');
    if (text === '') return null;
    const n = Number(text);
    return Number.isFinite(n) ? n : null;
  }
  return null;
}

/** Loại này là Thuế? Nhận số HOẶC chuỗi số (giá trị từ URL / ô chọn); giá trị lạ ⇒ false. Tham số: `type`. */
export function isTaxType(type: unknown): boolean {
  return toNumber(type) === TYPE_TAX;
}

/** Loại này là Phí dịch vụ? Nhận số HOẶC chuỗi số; giá trị lạ ⇒ false. Tham số: `type`. */
export function isServiceChargeType(type: unknown): boolean {
  return toNumber(type) === TYPE_SERVICE_CHARGE;
}

/** Miền của ô Mức theo Loại đang chọn (R-02-13-3/4): Thuế ⇒ `tax`; Phí dịch vụ ⇒ `service`; chưa chọn / giá trị lạ ⇒ `none`. Tham số: `type`. */
export function percentageDomain(type: unknown): PercentageDomain {
  if (isTaxType(type)) return 'tax';
  if (isServiceChargeType(type)) return 'service';
  return 'none';
}

/** Hiện số phần trăm cho nhãn (tối đa 2 chữ số thập phân, bỏ số 0 thừa): 5 ⇒ «5», 7.5 ⇒ «7,5». Tham số: `value`. Trả về: chuỗi ('' khi không phải số). */
export function formatPercentage(value: unknown): string {
  const n = toNumber(value);
  return n === null ? '' : String(Math.round(n * 100) / 100).replace('.', ',');
}

/** Danh sách ô chọn mức thuế: «0%», «5%», «8%», «10%» (id = số phần trăm). Trả về: mảng mới mỗi lần gọi (không dùng chung tham chiếu). */
export function taxRateOptions(): TaxRateOption[] {
  return TAX_RATES.map((rate) => ({ id: rate, name: `${rate}%` }));
}

/** Số này có đúng ≤ 2 chữ số thập phân (so trên số nhân 100 để tránh sai số dấu phẩy động: 7.55 × 100 = 755.0000000000001 ⇒ làm tròn 12 chữ số trước khi so). Tham số: `n`. */
function hasAtMostTwoDecimals(n: number): boolean {
  const scaled = Math.round(n * 100 * 1e6) / 1e6;
  return Math.abs(scaled - Math.round(scaled)) < 1e-9;
}

/**
 * Kiểm ô Mức THEO Loại, giống luật máy chủ (R-02-13-3/4/11): Thuế ⇒ chỉ 0 / 5 / 8 / 10; Phí dịch vụ ⇒ 0–100 và ≤ 2 chữ số thập phân. Ô trống / Loại chưa chọn ⇒ null (lỗi «bắt buộc» là việc của `Validators.required`).
 * Tham số: `type` Loại; `percentage` giá trị ô Mức. Trả về: mã lỗi hoặc null khi hợp lệ / chưa đủ dữ liệu để kiểm.
 */
export function percentageError(type: unknown, percentage: unknown): PercentageError | null {
  const n = toNumber(percentage);
  if (n === null) return null;
  const domain = percentageDomain(type);
  if (domain === 'tax') return TAX_RATES.includes(n) ? null : 'taxRate';
  if (domain === 'service') return n >= 0 && n <= SERVICE_CHARGE_MAX && hasAtMostTwoDecimals(n) ? null : 'range';
  return null;
}

/**
 * Người dùng ĐỔI Loại ⇒ ô Mức làm trống (UI-02-13; giá trị cũ không còn thuộc miền mới). Tham số: `prev` giá trị Mức đang có. Trả về: `{ percentage: null }` — chỉ khi Loại thật sự đổi nơi gọi mới gọi hàm này.
 * (Hàm thuần để test «đổi Loại ⇒ trống» không cần dựng form.)
 */
export function applyTypeChange(_prev: { percentage: unknown }): { percentage: null } {
  return { percentage: null };
}

/**
 * Mức này có phải mức mặc định của khách sạn không (R-02-13-10): DTO / dòng lưới mang `isHotelDefault === true` (máy chủ tính theo cặp Loại + Mức với Hotel.DefaultTaxRate / DefaultServiceCharge).
 * Chỉ `true` thật mới tính (chuỗi 'true' / 1 / thiếu ⇒ false). Tham số: `row` phần tử bất kỳ. Trả về: true khi là mức mặc định.
 */
export function isHotelDefaultRow(row: unknown): boolean {
  return row !== null && typeof row === 'object' && (row as { isHotelDefault?: unknown }).isHotelDefault === true;
}

/**
 * Khoá i18n của ghi chú khoá theo Loại của mức mặc định: Thuế ⇒ `…defaultLocked.tax`; Phí dịch vụ ⇒ `…defaultLocked.serviceCharge` (R-02-13-10 «mức thuế mặc định» / «mức phí dịch vụ mặc định»).
 * Mức mặc định ĐANG Ngừng sử dụng (dữ liệu cũ; `status === false` thật) ⇒ `…defaultLockedStopped.*`: câu KHÔNG nói «không ngừng sử dụng» cho mức vốn đã ngừng và chỉ lối bật lại («Đặt Sử dụng» ở danh sách) — chỉ đổi CHỮ, không đổi hành vi hộp (decisions #24).
 * Tham số: `type` Loại; `status` Trạng thái của bản ghi (thiếu / khác `false` ⇒ coi là đang Sử dụng).
 */
export function defaultLockedNoteKey(type: unknown, status?: unknown): 'defaultLocked.tax' | 'defaultLocked.serviceCharge' | 'defaultLockedStopped.tax' | 'defaultLockedStopped.serviceCharge' {
  const service = isServiceChargeType(type);
  if (status === false) return service ? 'defaultLockedStopped.serviceCharge' : 'defaultLockedStopped.tax';
  return service ? 'defaultLocked.serviceCharge' : 'defaultLocked.tax';
}

/**
 * Gắn nhãn «Mặc định của khách sạn» cho các dòng lưới là mức mặc định để cột Mức vẽ pill sau chữ (`cellName(undefined, { suffixText: { field: 'defaultLabel' } })` của lõi — đọc trường chuỗi trên dòng):
 * dòng mặc định nhận `label`, dòng khác nhận chuỗi rỗng (không vẽ gì). Sửa TẠI CHỖ rồi trả về chính mảng đó. Tham số: `rows` các dòng lưới (không phải mảng ⇒ trả nguyên); `label` chữ đã dịch.
 */
export function withDefaultLabel<T>(rows: T, label: string): T {
  if (!Array.isArray(rows)) return rows;
  for (const row of rows) {
    if (row === null || typeof row !== 'object') continue;
    (row as { defaultLabel?: string }).defaultLabel = isHotelDefaultRow(row) ? label : '';
    (row as { percentageText?: string }).percentageText = formatPercentage((row as { percentage?: unknown }).percentage);   // cột Mức hiện số kiểu Việt «7,5»
  }
  return rows;
}

/** Tên hiển thị một mức trong hộp xác nhận / bảng kết quả từng dòng: «Thuế 10%», «Phí dịch vụ 7,5%». Tham số: `row` dòng (type, percentage); `labels` nhãn Loại đã dịch. Trả về: chuỗi ('' khi thiếu dữ liệu). */
export function levelName(row: unknown, labels: { tax: string; serviceCharge: string }): string {
  if (row === null || typeof row !== 'object') return '';
  const r = row as { type?: unknown; percentage?: unknown };
  const percent = formatPercentage(r.percentage);
  if (percent === '') return '';
  const typeLabel = isTaxType(r.type) ? labels.tax : isServiceChargeType(r.type) ? labels.serviceCharge : '';
  return typeLabel ? `${typeLabel} ${percent}%` : `${percent}%`;
}

/** Thân THÊM gửi máy chủ — ĐỦ trường (`type`, `percentage` là số hoặc null, `status` bool thật), KHÔNG `hotelId` / `id`. Tham số: `raw` giá trị thô của form (`getRawValue()`). */
export function buildCreatePayload(raw: unknown): { type: number | null; percentage: number | null; status: boolean } {
  const r = (raw ?? {}) as { type?: unknown; percentage?: unknown; status?: unknown };
  return { type: toNumber(r.type), percentage: toNumber(r.percentage), status: r.status !== false };
}

/** Thân SỬA gửi máy chủ — ĐỦ trường `id` + `type` + `percentage` + `status` (lệnh Sửa không có giá trị mặc định — lessons #13); `status` là bool THẬT. Tham số: `raw` giá trị thô của form; `id` Id mức đang sửa. */
export function buildEditPayload(raw: unknown, id: number): { id: number; type: number | null; percentage: number | null; status: boolean } {
  const r = (raw ?? {}) as { type?: unknown; percentage?: unknown; status?: unknown };
  return { id, type: toNumber(r.type), percentage: toNumber(r.percentage), status: r.status === true };
}
