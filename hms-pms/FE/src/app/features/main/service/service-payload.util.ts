// service-payload.util.ts — HÀM THUẦN của màn Dịch vụ (KHÔNG import Angular / DOM ⇒ nạp được vào `node --test`, xem scripts/tests/service-payload.util.test.mjs): luật phụ thuộc của hộp Thêm / Sửa (recipe fe-patterns §B25), dựng thân Thêm / Sửa /
// Đổi giá, kiểm miền Thuế suất / Phí / Giá, cảnh báo mềm M7 (thuế suất chưa có trong danh mục) · M8 (Đặt cọc / Hoàn tiền không tiền mặt), tóm tắt hộp «Đổi thuế suất / phí hàng loạt», nhãn trên dòng lưới.
// Vì sao tách: Thêm / Sửa là lệnh KHÁC nhau (Sửa KHÔNG mang loại, giá, thuế, phí, IsNET — R-02-10-5/15) và bool bắt buộc không được mặc định ngầm (bẫy falsy — lệnh BE dùng `bool?` + [Required]); luật theo `Nature` của loại dễ phá khi sửa mẫu HTML.
// Chỉ import tương đối (`./service.model`) — loader test (`_ts-loader.mjs`) từ chối import không tương đối (`@angular/...`, `@core/...`).

import {
  SERVICE_BILL_TYPE, SERVICE_NATURE, SERVICE_PAYMENT_KIND, SERVICE_PRICE_MAX, SERVICE_PRICE_MIN, SERVICE_RATE_MAX, SERVICE_RATE_MAX_DECIMALS, SERVICE_RATE_MIN,
} from './service.model';
import type {
  ChangePricingPayload, CreateServicePayload, EditServicePayload, ServiceCreateDefaultsDTO, ServiceDTO, ServiceFormValue, ServiceRateLevelDTO,
} from './service.model';

// ─── ĐỌC GIÁ TRỊ Ô ───────────────────────────────────────────────────────────────────────────────────────────

/**
 * Số hợp lệ của ô số: trống / chuỗi rỗng / không phải số hữu hạn ⇒ null; ngược lại số (0 là số hợp lệ, KHÔNG thành null). Tham số: `v` giá trị ô. Trả về: số hoặc null.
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
 * Bool THẬT của ô «Có / Không» bắt buộc chọn: CHỈ `true` / `false` mới là giá trị, mọi thứ khác (null · undefined · '' · chuỗi) ⇒ null — KHÔNG mặc định false (lệnh BE `bool?` + [Required]; recipe §B25 mục 6).
 * Tham số: `v` giá trị ô. Trả về: true · false · null.
 */
export function boolOrNull(v: unknown): boolean | null {
  return v === true || v === false ? v : null;
}

/**
 * Bản chất của loại dịch vụ dạng số: 0 (Revenue) · 1 (Payment) · null (chưa biết / giá trị lạ). Nhận số HOẶC chuỗi số (ô chọn có thể trả chuỗi). Tham số: `v` giá trị bất kỳ. Trả về: 0 · 1 · null.
 */
export function natureOf(v: unknown): number | null {
  const n = numOrNull(v);
  return n === SERVICE_NATURE.Revenue || n === SERVICE_NATURE.Payment ? n : null;
}

/** Bản chất = Doanh thu (0)? Tham số: `nature` giá trị bất kỳ. Trả về: true chỉ khi đúng Revenue. */
export function isRevenue(nature: unknown): boolean {
  return natureOf(nature) === SERVICE_NATURE.Revenue;
}

/** Bản chất = Thanh toán (1)? Tham số: `nature` giá trị bất kỳ. Trả về: true chỉ khi đúng Payment. */
export function isPayment(nature: unknown): boolean {
  return natureOf(nature) === SERVICE_NATURE.Payment;
}

/** Loại thanh toán dạng số 0…3 (null khi không phải Payment hoặc giá trị lạ). Tham số: `v` giá trị bất kỳ. Trả về: 0 · 1 · 2 · 3 · null. */
export function paymentKindOf(v: unknown): number | null {
  const n = numOrNull(v);
  return n !== null && Number.isInteger(n) && n >= SERVICE_PAYMENT_KIND.Payment && n <= SERVICE_PAYMENT_KIND.Receivable ? n : null;
}

/**
 * Ô «Vào tiền mặt của ca» BẮT BUỘC chọn? Chỉ ở dịch vụ Payment có loại thanh toán 0 · 1 · 2 (R-02-10-24); Receivable (3) ẩn ô và lưu false (R-02-10-25); Revenue không có ô.
 * Tham số: `nature`, `paymentKind` của loại cha. Trả về: true khi ô hiện và bắt buộc.
 */
export function cashRequired(nature: unknown, paymentKind: unknown): boolean {
  const kind = paymentKindOf(paymentKind);
  return isPayment(nature) && kind !== null && kind !== SERVICE_PAYMENT_KIND.Receivable;
}

/**
 * Ô «Bắt buộc mã tham chiếu thanh toán» HIỆN? Đủ điều kiện khi loại cha Payment VÀ (IsCash = Không HOẶC loại Ghi công nợ đối tác) — R-02-10-28/29. Chưa chọn Có / Không (isCash null) ⇒ chưa hiện.
 * Tham số: `nature`, `paymentKind` của loại cha; `isCash` giá trị ô «Vào tiền mặt». Trả về: true khi hiện.
 */
export function paymentRefVisible(nature: unknown, paymentKind: unknown, isCash: unknown): boolean {
  if (!isPayment(nature)) return false;
  if (paymentKindOf(paymentKind) === SERVICE_PAYMENT_KIND.Receivable) return true;
  return cashRequired(nature, paymentKind) && boolOrNull(isCash) === false;
}

// ─── MIỀN THUẾ / PHÍ / GIÁ ───────────────────────────────────────────────────────────────────────────────────

/**
 * Số chữ thập phân thật của một số (tính trên dạng chuỗi ngắn nhất, kể cả dạng khoa học `1e-7`). Tham số: `n` số hữu hạn. Trả về: số chữ thập phân (0 cho số nguyên); không phải số hữu hạn ⇒ 0.
 */
export function decimalPlaces(n: number): number {
  if (!Number.isFinite(n)) return 0;
  const s = String(n);
  const exp = /e-(\d+)$/i.exec(s);
  const mantissa = s.replace(/e[-+]?\d+$/i, '');
  const dot = mantissa.indexOf('.');
  const frac = dot < 0 ? 0 : mantissa.length - dot - 1;
  return frac + (exp ? Number(exp[1]) : 0);
}

/**
 * Thuế suất / Phí dịch vụ hợp lệ: số hữu hạn 0…100 và tối đa 2 chữ số thập phân (R-02-10-10/11; A-87). Tham số: `v` giá trị bất kỳ (số hoặc chuỗi số). Trả về: true khi hợp lệ; trống / lạ ⇒ false.
 */
export function isValidRate(v: unknown): boolean {
  const n = numOrNull(v);
  return n !== null && n >= SERVICE_RATE_MIN && n <= SERVICE_RATE_MAX && decimalPlaces(n) <= SERVICE_RATE_MAX_DECIMALS;
}

/**
 * Giá niêm yết hợp lệ: SỐ NGUYÊN đồng 0…9.999.999.999.999 (R-02-10-9). Tham số: `v` giá trị bất kỳ. Trả về: true khi hợp lệ; số lẻ / âm / vượt trần / trống ⇒ false.
 */
export function isValidPrice(v: unknown): boolean {
  const n = numOrNull(v);
  return n !== null && Number.isInteger(n) && n >= SERVICE_PRICE_MIN && n <= SERVICE_PRICE_MAX;
}

/**
 * Giá trị của hộp nhập «Đổi thuế suất / phí hàng loạt»: số hợp lệ theo `isValidRate` ⇒ số; ngược lại null (hộp khoá nút tiếp tục). Tham số: `v` giá trị ô. Trả về: số 0…100 hoặc null.
 */
export function parseRateValue(v: unknown): number | null {
  return isValidRate(v) ? Number(v) : null;
}

// ─── DANH MỤC MỨC THUẾ / PHÍ («Chọn từ danh mục», M7) ────────────────────────────────────────────────────────

/**
 * Mục ô «Chọn từ danh mục» từ kết quả SearchTaxLevels / SearchChargeLevels: `id` = GIÁ TRỊ phần trăm (số — KHÔNG phải Id bản ghi, prep-prompt mục 5) · `name` = nhãn hiển thị (displayName, thiếu ⇒ «N%»).
 * Phần tử không hợp lệ (không phải đối tượng / `percentage` không phải số 0…100) bị bỏ; trùng giá trị chỉ giữ một; sắp tăng dần. Tham số: `levels` mảng bất kỳ (phần `data` của phản hồi). Trả về: mảng mục (rỗng khi lạ).
 */
export function rateLevelOptions(levels: unknown): { id: number; name: string }[] {
  if (!Array.isArray(levels)) return [];
  const seen = new Map<number, string>();
  for (const row of levels) {
    if (row === null || typeof row !== 'object') continue;
    const r = row as Partial<ServiceRateLevelDTO>;
    const p = typeof r.percentage === 'number' && Number.isFinite(r.percentage) ? r.percentage : null;
    if (p === null || p < SERVICE_RATE_MIN || p > SERVICE_RATE_MAX || seen.has(p)) continue;
    seen.set(p, typeof r.displayName === 'string' && r.displayName.trim() ? r.displayName.trim() : formatPercent(p));
  }
  return [...seen.entries()].sort((a, b) => a[0] - b[0]).map(([id, name]) => ({ id, name }));
}

/**
 * Mức `rate` có trùng `Percentage` nào của danh mục không (so bằng nhau sau khi làm tròn 2 chữ số — tránh lệch dấu phẩy động `10.5` vs `10.500000001`). Tham số: `rate` số; `levels` mục của `rateLevelOptions`.
 * Trả về: true khi có mức trùng.
 */
export function isRateInCatalog(rate: number, levels: readonly { id: number }[]): boolean {
  const key = Math.round(rate * 100);
  return levels.some((l) => Math.round(l.id * 100) === key);
}

/**
 * Cảnh báo mềm M7 (R-02-10-13): Thuế suất HỢP LỆ nhưng không trùng mức Tax đang Sử dụng nào của khách sạn ⇒ cần hộp xác nhận (chỉ ở giao diện, máy chủ không đòi cờ).
 * `levels` null = CHƯA nạp được danh mục (lỗi mạng / phong bì lỗi) ⇒ KHÔNG cảnh báo (không có gì để so — cảnh báo mềm không được chặn lưu). Danh mục nạp được nhưng RỖNG ⇒ mọi thuế suất đều cảnh báo (đúng chữ R-02-10-13).
 * Tham số: `rate` thuế suất đang nhập; `levels` danh mục (null = chưa nạp). Trả về: true khi phải hỏi.
 */
export function needsTaxConfirm(rate: unknown, levels: readonly { id: number }[] | null): boolean {
  if (levels === null) return false;
  const n = numOrNull(rate);
  if (n === null || !isValidRate(n)) return false;
  return !isRateInCatalog(n, levels);
}

/**
 * Cảnh báo mềm M8 (R-02-10-27): dịch vụ Payment loại Đặt cọc (1) hoặc Hoàn tiền (2) lưu với «Vào tiền mặt» = Không ⇒ hỏi xác nhận; hỏi khi THÊM với Không và khi SỬA đổi từ Có sang Không (hoặc từ chưa biết sang Không);
 * sửa trường khác của dịch vụ đã là Không thì KHÔNG hỏi lại; loại Thanh toán thường (0) không hỏi. Tham số: `nature`, `paymentKind` của loại cha; `isCash` giá trị đang lưu vào; `previousIsCash` giá trị ĐÃ LƯU (null khi Thêm).
 * Trả về: true khi phải hỏi.
 */
export function needsCashConfirm(nature: unknown, paymentKind: unknown, isCash: unknown, previousIsCash: boolean | null): boolean {
  if (!isPayment(nature)) return false;
  const kind = paymentKindOf(paymentKind);
  if (kind !== SERVICE_PAYMENT_KIND.Deposit && kind !== SERVICE_PAYMENT_KIND.Refund) return false;
  return boolOrNull(isCash) === false && previousIsCash !== false;
}

/** Đang chuyển Trạng thái bật → tắt (kích hoạt đếm tham chiếu M6)? Tham số: `previous` trạng thái đã lưu; `next` trạng thái đang lưu. Trả về: true chỉ khi `previous === true` và `next === false`. */
export function isDeactivating(previous: boolean | null | undefined, next: boolean | null | undefined): boolean {
  return previous === true && next === false;
}

// ─── LUẬT PHỤ THUỘC GIỮA CÁC Ô (recipe §B25) ────────────────────────────────────────────────────────────────

/** Trạng thái các ô phụ thuộc vào loại dịch vụ đã chọn; `*AutoFilled` = giá trị đang hiện do MÁY điền (không phải người dùng gõ) — chỉ giá trị máy điền mới bị thay / xoá khi đổi loại. */
export interface TypeDependentState {
  taxRate: number | null;
  serviceCharge: number | null;
  isNET: boolean | null;
  isCash: boolean | null;
  requirePaymentRef: boolean | null;
  taxAutoFilled: boolean;
  chargeAutoFilled: boolean;
  refAutoFilled: boolean;
}

/**
 * Ô Thuế suất / Phí máy KHÔNG được ghi đè khi áp loại dịch vụ: ô đang giữ chuỗi bị từ chối (`moneyInput` — mô hình null nhưng ô KHÔNG trống; ghi đè là xoá chữ người dùng gõ và câu lỗi).
 * Thanh toán ⇒ rỗng (hai ô ẩn, phải dọn để form không lỗi vô hình). Tham số: `nature` bản chất của loại; `errors` lỗi hiện có của hai ô. Trả về: tên các ô giữ nguyên.
 */
export function rejectedRateFields(
  nature: unknown, errors: { taxRate: Record<string, unknown> | null | undefined; serviceCharge: Record<string, unknown> | null | undefined },
): ('taxRate' | 'serviceCharge')[] {
  if (natureOf(nature) === SERVICE_NATURE.Payment) return [];
  return (['taxRate', 'serviceCharge'] as const).filter((name) => !!errors[name]?.['moneyInput']);
}

/**
 * Người dùng CHỌN / ĐỔI loại dịch vụ (hộp Thêm): tính trạng thái mới của các ô phụ thuộc theo Bản chất; KHÔNG sửa đầu vào.
 * Revenue: Thuế suất / Phí điền sẵn mặc định khách sạn (R-02-10-12) CHỈ khi ô TRỐNG hoặc đang là giá trị do máy điền (giá trị người dùng đã gõ GIỮ NGUYÊN); IsNET điền sẵn true khi chưa có giá trị; «Vào tiền mặt» / mã tham chiếu về chưa chọn.
 * Payment: Thuế suất / Phí do máy điền thì xoá, người dùng gõ thì giữ (ẩn khỏi lệnh); «Vào tiền mặt» về CHƯA CHỌN (R-02-10-24, không điền sẵn); mã tham chiếu: loại Ghi công nợ ⇒ true ngay (R-02-10-29), loại khác ⇒ chưa có.
 * Bản chất chưa biết ⇒ trả NGUYÊN trạng thái. Tham số: `nature`, `paymentKind` của loại vừa chọn; `prev` trạng thái hiện tại; `defaults` mặc định khách sạn (null khi chưa nạp). Trả về: trạng thái mới.
 */
export function applyTypeChange(nature: unknown, paymentKind: unknown, prev: TypeDependentState, defaults: ServiceCreateDefaultsDTO | null): TypeDependentState {
  const n = natureOf(nature);
  if (n === null) return { ...prev };
  if (n === SERVICE_NATURE.Revenue) {
    const takeTax = prev.taxRate === null || prev.taxAutoFilled;
    const takeCharge = prev.serviceCharge === null || prev.chargeAutoFilled;
    const tax = takeTax ? (defaults?.defaultTaxRate ?? null) : prev.taxRate;
    const charge = takeCharge ? (defaults?.defaultServiceCharge ?? null) : prev.serviceCharge;
    return {
      taxRate: tax, serviceCharge: charge, isNET: prev.isNET ?? true, isCash: null, requirePaymentRef: null,
      taxAutoFilled: takeTax && tax !== null, chargeAutoFilled: takeCharge && charge !== null, refAutoFilled: false,
    };
  }
  const receivable = paymentKindOf(paymentKind) === SERVICE_PAYMENT_KIND.Receivable;
  return {
    taxRate: prev.taxAutoFilled ? null : prev.taxRate,
    serviceCharge: prev.chargeAutoFilled ? null : prev.serviceCharge,
    isNET: prev.isNET,
    isCash: null,
    requirePaymentRef: receivable ? true : null,
    taxAutoFilled: false,
    chargeAutoFilled: false,
    refAutoFilled: receivable,
  };
}

/**
 * Người dùng ĐỔI «Vào tiền mặt của ca»: ô «Bắt buộc mã tham chiếu» hiện khi đủ điều kiện (`paymentRefVisible`) — vừa hiện mà chưa có giá trị ⇒ tick sẵn true (R-02-10-28: «thêm thì ô hiện và tick sẵn»), người dùng bỏ tick được;
 * không còn đủ điều kiện ⇒ về null (ẩn; máy chủ lưu false). Giá trị người dùng đã chọn khi ô đang hiện được GIỮ. Tham số: `nature`, `paymentKind`, `isCash` giá trị mới; `prev` trạng thái ô mã tham chiếu. Trả về: trạng thái mới.
 */
export function applyCashChange(nature: unknown, paymentKind: unknown, isCash: unknown, prev: { requirePaymentRef: boolean | null; refAutoFilled: boolean }): { requirePaymentRef: boolean | null; refAutoFilled: boolean } {
  if (!paymentRefVisible(nature, paymentKind, isCash)) return { requirePaymentRef: null, refAutoFilled: false };
  if (prev.requirePaymentRef === null) return { requirePaymentRef: false, refAutoFilled: true };
  return { ...prev };
}

/**
 * Người dùng BẬT / TẮT «Giao dịch Discount» (R-02-10-22): bật ⇒ Cách ghi bill về Mặc định (0) và ô khoá, Giá về 0 khi THÊM (khi sửa Giá chỉ đọc, giữ nguyên); tắt ⇒ hai ngày hiệu lực về trống (R-02-10-32) và ô Cách ghi bill mở lại.
 * Tham số: `on` công tắc mới; `prev` giá trị hiện tại của Cách ghi bill · Giá · hai ngày; `isCreate` hộp đang Thêm. Trả về: giá trị mới của bốn ô (không sửa đầu vào).
 */
export function applyDiscountChange<D>(on: boolean, prev: { billType: number | null; price: number | null; validFrom: D | null; validTo: D | null }, isCreate: boolean): { billType: number | null; price: number | null; validFrom: D | null; validTo: D | null } {
  if (on) return { billType: SERVICE_BILL_TYPE.Default, price: isCreate ? 0 : prev.price, validFrom: prev.validFrom, validTo: prev.validTo };
  return { billType: prev.billType, price: prev.price, validFrom: null, validTo: null };
}

/** Kho xuất sau khi đổi Cách ghi bill (R-02-10-30): chỉ giữ khi «Theo từng sản phẩm» (1); mọi giá trị khác ⇒ trống (= Kho chính). Tham số: `billType` giá trị mới; `warehouseId` kho đang chọn. Trả về: Id kho hoặc null. */
export function warehouseAfterBillType(billType: unknown, warehouseId: unknown): number | null {
  return numOrNull(billType) === SERVICE_BILL_TYPE.BillItems ? numOrNull(warehouseId) : null;
}

// ─── NGÀY HIỆU LỰC (DateOnly) ────────────────────────────────────────────────────────────────────────────────

/** Ngày dạng `yyyy-MM-dd` theo NGÀY ĐỊA PHƯƠNG của `d` (KHÔNG dùng ISO UTC để khỏi lệch ngày). Tham số: `d` ngày. Trả về: chuỗi `yyyy-MM-dd`. */
export function formatLocalDate(d: Date): string {
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
}

/**
 * Giá trị ô ngày → chuỗi `yyyy-MM-dd` cho cột BE `DateOnly?`: `Date` hợp lệ ⇒ theo ngày địa phương; chuỗi bắt đầu `yyyy-MM-dd` ⇒ lấy đúng phần ngày; trống / không phải ngày ⇒ null. Tham số: `v` giá trị ô. Trả về: chuỗi ngày hoặc null.
 */
export function toDateOnlyString(v: unknown): string | null {
  if (v instanceof Date) return Number.isNaN(v.getTime()) ? null : formatLocalDate(v);
  if (typeof v === 'string') {
    const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(v.trim());
    return m ? `${m[1]}-${m[2]}-${m[3]}` : null;
  }
  return null;
}

/** Chuỗi `yyyy-MM-dd` (BE DateOnly) → `Date` 00:00 giờ địa phương cho ô ngày (không lệch múi giờ); trống / không hợp lệ ⇒ null. Tham số: `v` giá trị bất kỳ. Trả về: Date hoặc null. */
export function dateOnlyToDate(v: unknown): Date | null {
  if (v instanceof Date) return Number.isNaN(v.getTime()) ? null : v;
  const s = toDateOnlyString(v);
  if (!s) return null;
  const [y, m, d] = s.split('-').map(Number);
  const date = new Date(y, m - 1, d);
  return date.getFullYear() === y && date.getMonth() === m - 1 && date.getDate() === d ? date : null;
}

/** Hai ngày hiệu lực hợp lệ? Cả hai có giá trị thì `to` không được trước `from` (R-02-10-32); thiếu một phía là hợp lệ. Tham số: `from`, `to` giá trị ô ngày. Trả về: false chỉ khi `to` < `from`. */
export function validRangeOk(from: unknown, to: unknown): boolean {
  const a = toDateOnlyString(from);
  const b = toDateOnlyString(to);
  return !a || !b || b >= a;
}

// ─── DỰNG THÂN GỬI ───────────────────────────────────────────────────────────────────────────────────────────

/**
 * Thân THÊM (CreateServiceCommand) từ giá trị form + Bản chất / loại thanh toán của loại đã chọn. MỌI khoá luôn có mặt (null tường minh); ô không áp dụng cho Bản chất ⇒ giá trị cố định / null (máy chủ vẫn ép lại, R-02-10-7):
 * Revenue ⇒ gửi đơn vị · giá · thuế · phí · IsNET · cách ghi bill · hai cờ · kho (chỉ khi «Theo từng sản phẩm») · ngày hiệu lực (chỉ khi Giao dịch Discount); Payment ⇒ các ô đó null / false, «Vào tiền mặt» CHỈ true / false thật
 * (loại Ghi công nợ ⇒ false), mã tham chiếu chỉ khi ô hiện. Tham số: `raw` giá trị thô của form; `nature`, `paymentKind` của loại. Trả về: lệnh Thêm.
 */
export function buildCreatePayload(raw: ServiceFormValue, nature: unknown, paymentKind: unknown): CreateServicePayload {
  const revenue = isRevenue(nature);
  const discount = revenue && raw.isDiscountTrans === true;
  const billType = revenue ? (discount ? SERVICE_BILL_TYPE.Default : (numOrNull(raw.billType) ?? SERVICE_BILL_TYPE.Default)) : SERVICE_BILL_TYPE.Default;
  const receivable = isPayment(nature) && paymentKindOf(paymentKind) === SERVICE_PAYMENT_KIND.Receivable;
  return {
    serviceTypeId: numOrNull(raw.serviceTypeId),
    code: trimmed(raw.code),
    name: trimmed(raw.name),
    unitId: revenue ? numOrNull(raw.unitId) : null,
    price: revenue ? numOrNull(raw.price) : null,
    taxRate: revenue ? numOrNull(raw.taxRate) : null,
    serviceCharge: revenue ? numOrNull(raw.serviceCharge) : null,
    isNET: revenue ? boolOrNull(raw.isNET) : null,
    billType,
    isAllowEditPrice: revenue && raw.isAllowEditPrice === true,
    isDiscountTrans: discount,
    isCash: receivable ? false : (cashRequired(nature, paymentKind) ? boolOrNull(raw.isCash) : null),
    requirePaymentRef: paymentRefVisible(nature, paymentKind, raw.isCash) ? boolOrNull(raw.requirePaymentRef) : null,
    warehouseId: revenue && billType === SERVICE_BILL_TYPE.BillItems ? numOrNull(raw.warehouseId) : null,
    validFrom: discount ? toDateOnlyString(raw.validFrom) : null,
    validTo: discount ? toDateOnlyString(raw.validTo) : null,
    status: raw.status === true,
  };
}

/**
 * Thân SỬA (EditServiceCommand) — KHÔNG `serviceTypeId` / `price` / `taxRate` / `serviceCharge` / `isNET` (R-02-10-5/15). MỌI khoá luôn có mặt. `isCash` chỉ gửi khi ô bắt buộc chọn (loại Thanh toán 0 · 1 · 2), `requirePaymentRef` chỉ khi ô hiện —
 * còn lại null ⇒ máy chủ GIỮ giá trị đang lưu. Tham số: `raw` giá trị thô của form; `id` Id dịch vụ; `nature`, `paymentKind` của loại. Trả về: lệnh Sửa.
 */
export function buildEditPayload(raw: ServiceFormValue, id: number, nature: unknown, paymentKind: unknown): EditServicePayload {
  const revenue = isRevenue(nature);
  const discount = revenue && raw.isDiscountTrans === true;
  const billType = revenue ? (discount ? SERVICE_BILL_TYPE.Default : (numOrNull(raw.billType) ?? SERVICE_BILL_TYPE.Default)) : SERVICE_BILL_TYPE.Default;
  return {
    id,
    code: trimmed(raw.code),
    name: trimmed(raw.name),
    unitId: revenue ? numOrNull(raw.unitId) : null,
    billType,
    isAllowEditPrice: revenue && raw.isAllowEditPrice === true,
    isDiscountTrans: discount,
    isCash: cashRequired(nature, paymentKind) ? boolOrNull(raw.isCash) : null,
    requirePaymentRef: paymentRefVisible(nature, paymentKind, raw.isCash) ? boolOrNull(raw.requirePaymentRef) : null,
    warehouseId: revenue && billType === SERVICE_BILL_TYPE.BillItems ? numOrNull(raw.warehouseId) : null,
    validFrom: discount ? toDateOnlyString(raw.validFrom) : null,
    validTo: discount ? toDateOnlyString(raw.validTo) : null,
    status: raw.status === true,
  };
}

/** Thân ĐỔI GIÁ (ChangeServicePricingCommand): bốn ô luôn có mặt, ô trống ⇒ null (máy chủ từ chối thiếu, không mặc định). Tham số: `raw` giá trị thô của hộp; `id` Id dịch vụ. Trả về: lệnh đổi giá. */
export function buildPricingPayload(raw: { price?: unknown; taxRate?: unknown; serviceCharge?: unknown; isNET?: unknown }, id: number): ChangePricingPayload {
  return { id, price: numOrNull(raw.price), taxRate: numOrNull(raw.taxRate), serviceCharge: numOrNull(raw.serviceCharge), isNET: boolOrNull(raw.isNET) };
}

/** Một trường đã đổi ở hộp Đổi giá, thuế, phí (cho hộp xác nhận «cũ → mới»). */
export interface PricingChange { field: 'price' | 'taxRate' | 'serviceCharge' | 'isNET'; from: number | boolean | null; to: number | boolean | null; }

/**
 * Các trường Giá · Thuế suất · Phí · Giá đã gồm thuế phí ĐÃ ĐỔI so với bản ghi đang sửa (so `payload` với `dto`); rỗng ⇒ «chưa đổi gì» (nút Lưu thay đổi khoá, R-02-10-17: không đổi thì không ghi).
 * So số sau khi làm tròn 2 chữ số. Tham số: `dto` giá trị đã lưu; `payload` giá trị đang nhập. Trả về: danh sách trường đổi theo thứ tự Giá → Thuế → Phí → IsNET.
 */
export function pricingChanges(dto: Pick<ServiceDTO, 'price' | 'taxRate' | 'serviceCharge' | 'isNET'>, payload: ChangePricingPayload): PricingChange[] {
  const out: PricingChange[] = [];
  const num = (field: 'price' | 'taxRate' | 'serviceCharge', from: number): void => {
    const to = payload[field];
    if (to === null || Math.round(from * 100) !== Math.round(to * 100)) out.push({ field, from, to });
  };
  num('price', dto.price);
  num('taxRate', dto.taxRate);
  num('serviceCharge', dto.serviceCharge);
  if (payload.isNET === null || payload.isNET !== dto.isNET) out.push({ field: 'isNET', from: dto.isNET, to: payload.isNET });
  return out;
}

/**
 * Số theo ĐỊNH DẠNG VIỆT NAM: dấu phẩy thập phân, dấu chấm nghìn, tối đa `maxDecimals` chữ số lẻ (`10.5` → `10,5`; `1500000` → `1.500.000`; fe-review §3). Dùng cho Thuế suất / Phí ở lưới, khối xem trước và MỌI hộp xác nhận
 * (số thô «10.5» là kiểu Anh — người dùng VN gõ và đọc «10,5»). Tham số: `value` số (hoặc chuỗi số); `maxDecimals` số lẻ tối đa (mặc định 2 — khớp `decimal(5,2)`). Trả về: chuỗi; trống / không phải số ⇒ ''.
 */
export function formatVnNumber(value: unknown, maxDecimals = SERVICE_RATE_MAX_DECIMALS): string {
  const n = numOrNull(value);
  return n === null ? '' : new Intl.NumberFormat('vi-VN', { maximumFractionDigits: maxDecimals }).format(n);
}

/** Phần trăm theo định dạng Việt Nam kèm `%` (`10,5%`); trống / không phải số ⇒ «—». Tham số: `value` số. Trả về: chuỗi hiển thị. */
export function formatPercent(value: unknown): string {
  const text = formatVnNumber(value);
  return text === '' ? '—' : `${text}%`;
}

/**
 * Chữ của một giá trị trong dòng «cũ → mới» của hộp xác nhận đổi giá: Giá ⇒ số định dạng Việt Nam kèm `đ` (`1.500.000 đ`); Thuế · Phí ⇒ số kèm `%` (`10,5%`); IsNET ⇒ `yes` / `no` (đã dịch); trống ⇒ «—».
 * Tham số: `field` trường; `value` giá trị; `yes`, `no` chữ Có / Không đã dịch; `currency` hậu tố tiền (mặc định `đ`). Trả về: chuỗi hiển thị.
 */
export function formatPricingValue(field: PricingChange['field'], value: number | boolean | null | undefined, yes: string, no: string, currency = 'đ'): string {
  if (value === null || value === undefined) return '—';
  if (field === 'isNET') return value === true ? yes : no;
  if (!Number.isFinite(Number(value))) return '—';
  return field === 'price' ? `${formatVnNumber(value)} ${currency}` : formatPercent(value);
}

// ─── HÀNG LOẠT «ĐỔI THUẾ SUẤT / PHÍ DỊCH VỤ» ──────────────────────────────────────────────────────────────────

/** Tóm tắt các dòng đã chọn cho hộp xác nhận «Đổi thuế suất / phí hàng loạt». */
export interface RateBulkSummary {
  /** Tổng số dòng đã chọn. */
  total: number;
  /** Dòng Doanh thu có giá trị hiện tại KHÁC giá trị mới (sẽ đổi thật). */
  applicable: number;
  /** Dòng Doanh thu đã đúng giá trị mới (máy chủ bỏ qua, không lỗi). */
  unchanged: number;
  /** Dòng Thanh toán — máy chủ BỎ QUA kèm lý do PAYMENT_SERVICE ở bảng kết quả (không đổi được). */
  skippedPayment: number;
  /** Các giá trị hiện tại khác nhau của dòng sẽ đổi, tăng dần (nêu «giá trị cũ → mới» ở hộp). */
  oldValues: number[];
}

/**
 * Đếm các dòng đã chọn cho hộp xác nhận: dòng Payment (`nature` = 1) bị bỏ qua · dòng Revenue đã đúng giá trị mới ⇒ không đổi · còn lại sẽ đổi (kèm các giá trị cũ khác nhau). Dòng KHÔNG có `nature` (DTO lạ) coi là Revenue.
 * Danh sách rỗng ⇒ mọi số 0. Tham số: `rows` các dòng đã chọn; `field` cột sẽ đổi; `value` giá trị mới. Trả về: tóm tắt.
 */
export function rateBulkSummary(rows: readonly { nature?: number | null; taxRate?: number | null; serviceCharge?: number | null }[], field: 'taxRate' | 'serviceCharge', value: number): RateBulkSummary {
  const olds = new Set<number>();
  let applicable = 0;
  let unchanged = 0;
  let skippedPayment = 0;
  for (const row of rows) {
    if (isPayment(row?.nature)) { skippedPayment++; continue; }
    const current = numOrNull(row?.[field]);
    if (current !== null && Math.round(current * 100) === Math.round(value * 100)) { unchanged++; continue; }
    applicable++;
    if (current !== null) olds.add(current);
  }
  return { total: rows.length, applicable, unchanged, skippedPayment, oldValues: [...olds].sort((a, b) => a - b) };
}

// ─── BỘ LỌC LƯỚI THEO KHÁCH SẠN ─────────────────────────────────────────────────────────────────────────────

/**
 * Đổi VAI TRÒ (`account`) ⇒ khách sạn đang mở đổi (A-83): bỏ ô lọc «Loại dịch vụ» (`params.serviceTypeId` — loại dịch vụ là danh mục của khách sạn cũ; sửa tại chỗ). Ngữ cảnh khác ⇒ giữ nguyên.
 * Tham số: `change` thay đổi ngữ cảnh; `params` tham số lọc của lưới. Trả về: không. (Ô lọc Đơn vị do `applyUnitListContext` bỏ.)
 */
export function dropServiceTypeFilter(change: { kind: string }, params: Record<string, unknown>): void {
  if (change.kind === 'account') delete params['serviceTypeId'];
}

// ─── NHÃN TRÊN DÒNG LƯỚI ─────────────────────────────────────────────────────────────────────────────────────

/** Chữ các nhãn cảnh báo cạnh Tên (đã dịch bởi nơi gọi). */
export interface WarnTexts { notYetValid: string; expired: string; noProduct: string; }

/**
 * Nhãn CẢNH BÁO cạnh Tên của một dòng (R-02-10-33, R-02-10-19): «Chưa hiệu lực» · «Hết hiệu lực» · «Chưa gắn sản phẩm» — nối bằng « · » theo thứ tự đó; không có nhãn nào ⇒ ''. Chỉ để NHÌN, không đổi Trạng thái.
 * Tham số: `row` cờ của DTO; `texts` chữ đã dịch. Trả về: chuỗi nhãn hoặc ''.
 */
export function warnLabelOf(row: Pick<ServiceDTO, 'isNotYetValid' | 'isExpired' | 'noProduct'>, texts: WarnTexts): string {
  const parts: string[] = [];
  if (row?.isNotYetValid) parts.push(texts.notYetValid);
  if (row?.isExpired) parts.push(texts.expired);
  if (row?.noProduct) parts.push(texts.noProduct);
  return parts.join(' · ');
}

/** Gắn `warnLabel` + `billTypeText` + `taxRateText` + `serviceChargeText` (số theo định dạng Việt Nam «10,5», không kèm %) vào MỖI dòng của lưới (sửa tại chỗ; dòng không có cờ ⇒ chuỗi rỗng). Tham số: `rows` các dòng vừa tải; `warn` chữ cảnh báo; `billTypes` chữ hai giá trị Cách ghi bill theo chỉ số 0 · 1. Trả về: chính `rows`. */
export function withRowLabels(rows: ServiceDTO[], warn: WarnTexts, billTypes: readonly [string, string]): ServiceDTO[] {
  for (const row of rows) {
    row.warnLabel = warnLabelOf(row, warn);
    row.billTypeText = billTypes[numOrNull(row.billType) === SERVICE_BILL_TYPE.BillItems ? 1 : 0];
    row.taxRateText = formatVnNumber(row.taxRate);
    row.serviceChargeText = formatVnNumber(row.serviceCharge);
  }
  return rows;
}

/** Trần số mục máy chủ trả cho ô lọc Loại dịch vụ (BE ServiceService.MaxLookupItems = 50). */
export const SERVICE_TYPE_LOOKUP_CAP = 50;

/** Danh sách tra cứu có thể đã bị máy chủ cắt không? Đầy cỡ trần (`count >= cap`) ⇒ không chắc đã đủ ⇒ ô lọc giữ lối tìm theo chữ (select-api). Tham số: `count` số mục nhận được; `cap` trần. Trả về: true khi có thể bị cắt. */
export function lookupMayBeTruncated(count: number, cap: number): boolean {
  return count >= cap;
}
