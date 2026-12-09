// features/shared/rate-price.util — HÀM THUẦN dùng chung của các màn BẢNG GIÁ gồm tiêu đề (loại phòng × nhóm nguồn khách, tối đa một tiêu đề đang bật) + mốc giờ bảy giá theo thứ:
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

/**
 * Thân lệnh SỬA tiêu đề: LUÔN gửi đủ `isActive` (bỏ trường thì máy chủ từ chối — không bao giờ lặng lẽ tắt) và loại phòng / nhóm ĐÃ LƯU của bản ghi (R-04-02-8, R-04-03-8), không lấy từ ô trên màn.
 */
export function buildEditPayload(
  value: { name?: string | null; isActive?: boolean | null },
  dto: { id: number; roomTypeId: number; partnerGroupId: number },
): { id: number; name: string; isActive: boolean; roomTypeId: number; partnerGroupId: number } {
  return { id: dto.id, name: (value.name ?? '').trim(), isActive: value.isActive === true, roomTypeId: dto.roomTypeId, partnerGroupId: dto.partnerGroupId };
}

/**
 * Công tắc Hoạt động có bị KHOÁ không: khoá khi đang Thêm; khoá khi tiêu đề ĐANG TẮT mà chưa có mốc hoặc chưa biết số mốc (`itemTotal` null — fail-closed).
 * Tiêu đề đang BẬT luôn mở (tắt không cần điều kiện, kể cả khi đã xoá hết mốc).
 */
export function isActiveLocked(isCreate: boolean, dto: { isActive?: boolean | null } | null | undefined, itemTotal: number | null): boolean {
  if (isCreate || !dto) return true;
  if (dto.isActive === true) return false;
  return itemTotal === null || itemTotal === 0;
}

/** Quyết định khi lưu phần cha của tiêu đề ĐÃ LƯU. */
export interface ActiveDecision {
  /** Giá trị `isActive` sẽ gửi. */
  isActive: boolean;
  /** Phải tìm tiêu đề đang bật khác cùng (loại phòng, nhóm) để hỏi trước khi ghi. */
  askOther: boolean;
}

/**
 * Chọn `isActive` sẽ gửi và việc phải hỏi (R-04-02-11, R-04-03-11) trên bản VỪA ĐỌC LẠI từ máy chủ, không trên bản lúc mở hộp:
 * người dùng CHƯA chạm công tắc ⇒ giữ đúng giá trị đang lưu (không bật lại tiêu đề người khác vừa tắt, không tắt tiêu đề người khác vừa bật); đã chạm ⇒ theo người dùng.
 * Giá trị sắp gửi là `true` thì LUÔN phải tìm tiêu đề bật khác (không suy từ «đang tắt → bật»).
 */
export function decideActive(switchValue: unknown, switchTouched: boolean, fresh: { isActive?: boolean | null }): ActiveDecision {
  const isActive = switchTouched ? switchValue === true : fresh.isActive === true;
  return { isActive, askOther: isActive };
}

/**
 * Giá trị công tắc sau khi áp một bản chi tiết vừa đọc: đang khoá ⇒ tắt và bỏ dấu «đã chạm»; người dùng chưa chạm ⇒ theo bản đọc; đã chạm ⇒ giữ lựa chọn của người dùng.
 */
export function syncActiveSwitch(
  locked: boolean, touched: boolean, current: unknown, dto: { isActive?: boolean | null } | null | undefined,
): { value: boolean; touched: boolean } {
  if (locked) return { value: false, touched: false };
  return touched ? { value: current === true, touched: true } : { value: dto?.isActive === true, touched: false };
}

/**
 * Chữ ô Tên sẽ hiện và sẽ gửi sau khi áp một bản chi tiết vừa đọc (R-04-02-48, R-04-03-47): người dùng CHƯA sửa ô ⇒ tên VỪA ĐỌC (không ghi đè tên người khác vừa đổi bằng tên lúc mở hộp);
 * đã sửa ⇒ giữ chữ của người dùng. Bản đọc không mang tên (không biết) ⇒ giữ chữ đang có, không xoá trắng ô.
 */
export function decideName(current: unknown, edited: boolean, fresh: { name?: string | null } | null | undefined): string | null {
  const kept = typeof current === 'string' ? current : null;
  if (edited) return kept;
  return typeof fresh?.name === 'string' ? fresh.name : kept;
}

/** Tiêu đề đang bật KHÁC (cùng bộ ba) trong kết quả tìm; không có ⇒ null; phản hồi không phải mảng ⇒ undefined (không biết ⇒ KHÔNG ghi). */
export function findOtherActive<T extends { id: number; isActive?: boolean | null }>(rows: unknown, currentId: number): T | null | undefined {
  if (!Array.isArray(rows)) return undefined;
  return (rows as T[]).find((r) => r && r.id !== currentId && r.isActive === true) ?? null;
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

// ─── Khoá lạc quan của MỐC (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03) ───────────────────────────

/** Bản chụp giờ + bảy giá của một mốc LÚC MỞ hộp Sửa (BE `TicketPriceItemExpected`). */
export type RateTierSnapshot = { hour: number | null } & Record<RatePriceField, number | null>;

/**
 * Bản chụp giờ + bảy giá của mốc đang sửa (đọc từ `data.dto` — GetById lúc mở hộp; «Lưu» giữ hộp thì lõi thay `data.dto` bằng phản hồi nên đọc ở LÚC GỬI). Bảng mốc không có `updatedDate`:
 * máy chủ so tám cột này với giá trị đang lưu, lệch ⇒ ERR-STATE (`field: 'ExpectedUpdatedDate'`, nhận bằng `isStaleReply`). Không có `dto` ⇒ null (máy chủ từ chối «thiếu mốc»).
 */
export function tierSnapshot(dto: RateTierValue | null | undefined): RateTierSnapshot | null {
  if (!dto) return null;
  const snapshot = { hour: numOrNull(dto.hour) } as RateTierSnapshot;
  for (const field of RATE_PRICE_FIELDS) snapshot[field] = numOrNull(dto[field]);
  return snapshot;
}

/** Thân lệnh Sửa mốc kèm bản chụp lúc mở (`expected`) — xem `tierSnapshot`. Không đổi `value`. */
export function withTierStamp<T extends object>(value: T, dto: RateTierValue | null | undefined): T & { expected: RateTierSnapshot | null } {
  return { ...value, expected: tierSnapshot(dto) };
}
