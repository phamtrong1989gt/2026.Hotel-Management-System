// features/shared/rate-price.util — HÀM THUẦN dùng chung của các màn BẢNG GIÁ gồm bảng (loại phòng × nhóm nguồn khách, tối đa một bảng đang bật) + mốc giờ bảy giá theo thứ:
// «Giá theo giờ» (F-04-02, features/main/ticket-price-for-hour) và «Phụ phí đến sớm và về muộn» (F-04-03, features/main/ticket-price-early-late).
// Không phụ thuộc Angular / DOM (nạp được trong node --test). Hai module KHÔNG import chéo nhau: phần chung đặt ở đây (R-fe.24 — `features/shared`).

/** Bảy ô giá theo ĐÚNG thứ tự màn: Chủ nhật, Thứ hai … Thứ bảy (UI-04-02-9, UI-04-03-10). */
export const RATE_PRICE_FIELDS = ['priceSunday', 'priceMonday', 'priceTuesday', 'priceWednesday', 'priceThursday', 'priceFriday', 'priceSaturday'] as const;

/** Tên một ô giá. */
export type RatePriceField = typeof RATE_PRICE_FIELDS[number];

/** Miền giá: số nguyên đồng (R-04-02-17, R-04-03-18). */
export const RATE_PRICE_MIN = 0;
export const RATE_PRICE_MAX = 9999999999999;

/** Ngưỡng cảnh báo mềm «giá lớn hơn» (R-04-02-18, R-04-03-19: ĐÚNG ngưỡng không cảnh báo). */
export const RATE_PRICE_WARN_ABOVE = 50000000;

/** Đổi giá trị bất kỳ thành số hữu hạn; trống / không phải số ⇒ null (KHÔNG biến trống thành 0). */
export function numOrNull(value: unknown): number | null {
  if (value === null || value === undefined || value === '') return null;
  const n = Number(value);
  return Number.isFinite(n) ? n : null;
}

/**
 * Dựng validator một ô giá với câu lỗi của module: số nguyên đồng trong [0, trần]; số lẻ, âm, quá trần ⇒ lỗi mang câu — TỪ CHỐI, không làm tròn ngầm. Ô trống ⇒ hợp lệ (bắt buộc do `Validators.required`).
 * Ô giá khai 2 chữ số lẻ + cho gõ số âm để số lẻ / số âm HIỆN RA rồi bị chặn bằng câu của module.
 * Chuỗi dễ hiểu nhầm («80,000», sai dạng, ký tự lạ) do ô tiền của lõi từ chối (PMS bật `CT_MONEY_STRICT_INPUT` ở `app.config.ts`): mô hình null + lỗi `moneyInput` ⇒ nơi đọc `.value` ngoài đường Lưu phải xét hợp lệ.
 */
export function ratePriceValidator(messageKey: string): (control: { value: unknown }) => Record<string, unknown> | null {
  return (control) => {
    if (control.value === null || control.value === undefined || control.value === '') return null;
    const n = numOrNull(control.value);
    const ok = n !== null && Number.isInteger(n) && n >= RATE_PRICE_MIN && n <= RATE_PRICE_MAX;
    return ok ? null : { priceRange: { messageKey } };
  };
}

/** Giá của một mốc: giờ + bảy giá (ô trống được). */
export type RateTierValue = { hour?: number | null } & Partial<Record<RatePriceField, number | null>>;

/** Mốc đã lưu dùng để so. */
export type RateTier = { id: number; hour: number } & Record<RatePriceField, number>;

/** Một điểm bất thường của giá mốc. `over`: giá lớn hơn ngưỡng; `lower`: mốc giờ LỚN hơn có giá THẤP hơn mốc giờ nhỏ hơn ở cùng thứ. */
export type RatePriceWarning =
  | { kind: 'over'; field: RatePriceField; hour: number; price: number }
  | { kind: 'lower'; field: RatePriceField; higherHour: number; higherPrice: number; lowerHour: number; lowerPrice: number };

/**
 * Tìm giá bất thường của mốc SẮP LƯU (R-04-02-18, R-04-03-19; cảnh báo mềm): (a) mỗi thứ có giá LỚN HƠN 50,000,000 (đúng ngưỡng không tính); (c) so với từng mốc khác (`siblings` — bên gọi đã lọc đúng nhóm mốc cần so; chính mốc bị bỏ theo `id`):
 * giá của mốc giờ lớn hơn THẤP HƠN giá cùng thứ của mốc giờ nhỏ hơn — cả khi mốc đang lưu là mốc lớn hơn lẫn mốc nhỏ hơn. Bằng nhau không cảnh báo. Mốc trùng giờ không so (máy chủ chặn trùng).
 */
export function findAbnormalPrices(candidate: RateTierValue & { id?: number | null }, siblings: ReadonlyArray<RateTier>): RatePriceWarning[] {
  const hour = numOrNull(candidate.hour);
  if (hour === null) return [];
  const warnings: RatePriceWarning[] = [];
  const others = siblings.filter((s) => s.id !== candidate.id && s.hour !== hour).sort((a, b) => a.hour - b.hour);
  for (const field of RATE_PRICE_FIELDS) {
    const price = numOrNull(candidate[field]);
    if (price === null) continue;
    if (price > RATE_PRICE_WARN_ABOVE) warnings.push({ kind: 'over', field, hour, price });
    for (const other of others) {
      if (other.hour < hour && price < other[field]) {
        warnings.push({ kind: 'lower', field, higherHour: hour, higherPrice: price, lowerHour: other.hour, lowerPrice: other[field] });
      } else if (other.hour > hour && other[field] < price) {
        warnings.push({ kind: 'lower', field, higherHour: other.hour, higherPrice: other[field], lowerHour: hour, lowerPrice: price });
      }
    }
  }
  return warnings;
}

/** Giá 0 là giá hợp lệ nhưng có cảnh báo mềm «Giá bằng 0» (R-04-02-17, R-04-03-18). */
export function isZeroPrice(value: unknown): boolean {
  return numOrNull(value) === 0;
}
