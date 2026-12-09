// folio.amount.util.ts — HÀM THUẦN của khối tóm tắt tiền (dev 2026-12-03: «mọi chỗ chọn dịch vụ đều hiện trước thuế, thuế suất, tiền thuế, sau thuế — nhìn giống màn bill»).
// KHÔNG tính thuế phí ở FE (DEV CHỐT 5): số do máy chủ trả (GET AmountPreview gọi CHUNG FolioMath.Compute). Tệp này chỉ (1) dựng tham số xem trước TỪ ĐÚNG thân lệnh ghi của hộp (cùng hàm build*Payload
// ⇒ xem trước và lệnh ghi không lệch đầu vào); (2) phẳng hoá tham số GET + khoá so trùng; (3) dựng MỘT dòng bảng tóm tắt (thứ tự cột như bill). KHÔNG Angular, KHÔNG gọi API.
import {
  FOLIO_AMOUNT_KIND, FolioAmountPreviewDTO, FolioAmountQuery, FolioProductLinePayload, PostCompensationPayload, PostDiscountPayload, PostServicePayload,
  ReplaceTransactionPayload,
} from './folio.model';
import type { ServiceByRoomRow } from './folio.dot3.util';

/** Mã gán của dịch vụ đền bù (máy chủ tự lấy — M8 không cho chọn dịch vụ). */
export const FOLIO_COMPENSATION_BINDING = 'COMPENSATION';

/** Thời gian chờ sau lần gõ cuối trước khi hỏi máy chủ (ms). */
export const FOLIO_AMOUNT_DEBOUNCE_MS = 250;

/** Tham số rỗng của một kiểu dòng (mọi ô null) — các hàm dưới chỉ điền ô của hộp mình. */
function emptyQuery(kind: number): FolioAmountQuery {
  return {
    kind, serviceId: null, bindingCode: null, transactionId: null, price: null, quantity: null, discountRate: null, discountPrice: null, products: null, amount: null, percent: null,
    reservationId: null, folioReservationRoomId: null, page: null,
  };
}

/** Chưa nhập số: dịch vụ thường ⇒ Số lượng trống; bán theo sản phẩm ⇒ chưa dòng nào có số lượng (productLines bỏ dòng 0). */
function blankAmount(quantity: number | null, products: readonly FolioProductLinePayload[] | null): boolean {
  return products === null ? quantity === null : products.length === 0;
}

/** M5 Thêm giao dịch dịch vụ: tham số từ ĐÚNG thân lệnh PostService; chưa chọn dịch vụ / ô Số lượng trống (dịch vụ thường) ⇒ null (khối hiện «—» + lời mời, KHÔNG câu lỗi khi chưa gõ). */
export function amountQueryFromPost(payload: Pick<PostServicePayload, 'serviceId' | 'quantity' | 'price' | 'discountRate' | 'discountPrice' | 'products'>): FolioAmountQuery | null {
  if (payload.serviceId === null || blankAmount(payload.quantity, payload.products)) return null;
  return {
    ...emptyQuery(FOLIO_AMOUNT_KIND.charge), serviceId: payload.serviceId, quantity: payload.quantity, price: payload.price, discountRate: payload.discountRate, discountPrice: payload.discountPrice,
    products: payload.products,
  };
}

/** M14 Huỷ và ghi lại (chỉ giao dịch doanh thu): kèm Id giao dịch cũ ⇒ máy chủ dùng snapshot thuế phí khi vẫn cùng dịch vụ (R-08-04-33). Thanh toán ⇒ null (không có thuế phí). */
export function amountQueryFromReplace(payload: ReplaceTransactionPayload, revenue: boolean): FolioAmountQuery | null {
  if (!revenue || payload.serviceId === null || blankAmount(payload.quantity, payload.products)) return null;
  return {
    ...emptyQuery(FOLIO_AMOUNT_KIND.charge), serviceId: payload.serviceId, transactionId: payload.transactionId, quantity: payload.quantity, price: payload.price,
    discountRate: payload.discountRate, discountPrice: payload.discountPrice, products: payload.products,
  };
}

/** M9 Giảm giá toàn đơn: Số tiền ⇒ khoản giảm SL −1; Phần trăm ⇒ máy chủ đọc cơ sở của bill (Folio + trang). Chưa chọn dịch vụ / kiểu, hoặc ô số của kiểu đang chọn còn trống ⇒ null. */
export function amountQueryFromDiscount(payload: PostDiscountPayload): FolioAmountQuery | null {
  if (payload.serviceId === null || payload.isPercent === null) return null;
  if (payload.isPercent) {
    if (payload.percent === null) return null;
    return {
      ...emptyQuery(FOLIO_AMOUNT_KIND.percent), serviceId: payload.serviceId, percent: payload.percent, reservationId: payload.reservationId,
      folioReservationRoomId: payload.folioReservationRoomId, page: payload.page,
    };
  }
  if (payload.amount === null) return null;
  return { ...emptyQuery(FOLIO_AMOUNT_KIND.reduce), serviceId: payload.serviceId, amount: payload.amount };
}

/** M8 Ghi đền bù: dịch vụ = dịch vụ gán COMPENSATION (máy chủ chọn), số tiền ⇒ khoản giảm SL −1. Ô Số tiền trống ⇒ null. */
export function amountQueryFromCompensation(payload: Pick<PostCompensationPayload, 'amount'>): FolioAmountQuery | null {
  if (payload.amount === null) return null;
  return { ...emptyQuery(FOLIO_AMOUNT_KIND.reduce), bindingCode: FOLIO_COMPENSATION_BINDING, amount: payload.amount };
}

/** M7 Ghi dịch vụ theo số phòng: một dòng của bảng (giá niêm yết; sản phẩm ⇒ một dòng sản phẩm) — cùng cách máy chủ tính dòng lô. Dòng chưa chọn dịch vụ / Số lượng trống ⇒ null. */
export function amountQueryFromByRoomRow(row: ServiceByRoomRow | null | undefined): FolioAmountQuery | null {
  if (!row || row.serviceId === null || row.quantity === null) return null;
  const products: FolioProductLinePayload[] | null = row.productId === null ? null : [{ productId: row.productId, quantity: row.quantity, price: null }];
  return { ...emptyQuery(FOLIO_AMOUNT_KIND.charge), serviceId: row.serviceId, quantity: products ? null : row.quantity, products };
}

/**
 * Phẳng hoá tham số cho GET (khớp model binding [FromQuery] của ASP.NET: `products[0].productId`); bỏ ô null. Trả về đối tượng mới, thứ tự khoá cố định ⇒ dùng làm khoá so trùng được.
 * @param query tham số (null ⇒ null).
 * @returns cặp khoá–giá trị phẳng.
 */
export function amountQueryParams(query: FolioAmountQuery | null): Record<string, string | number | boolean> | null {
  if (!query) return null;
  const out: Record<string, string | number | boolean> = {};
  const keys: (keyof FolioAmountQuery)[] = ['kind', 'serviceId', 'bindingCode', 'transactionId', 'price', 'quantity', 'discountRate', 'discountPrice', 'amount', 'percent', 'reservationId', 'folioReservationRoomId', 'page'];
  for (const key of keys) {
    const value = query[key];
    if (value !== null && value !== undefined && typeof value !== 'object') out[key] = value as string | number | boolean;
  }
  (query.products ?? []).forEach((line, i) => {
    out[`products[${i}].productId`] = line.productId;
    out[`products[${i}].quantity`] = line.quantity;
    if (line.price !== null && line.price !== undefined) out[`products[${i}].price`] = line.price;
  });
  return out;
}

/** Khoá so trùng của tham số: cùng khoá ⇒ không hỏi lại máy chủ. */
export function amountQueryKey(query: FolioAmountQuery | null): string {
  const params = amountQueryParams(query);
  return params ? JSON.stringify(params) : '';
}

/** MỘT dòng của bảng tóm tắt — cùng thứ tự cột với bill (Giá · SL · CK · Trước thuế phí · Phí [tỷ lệ · tiền] · Thuế [thuế suất · tiền] · Tổng). Chưa có số ⇒ mọi ô null («—»). */
export interface FolioAmountRow {
  price: number | null; quantity: number | null; totalDiscount: number | null; totalFirstTax: number | null; serviceRate: number | null; totalService: number | null; taxRate: number | null;
  totalTax: number | null; total: number | null;
}

/** Dòng trống («—» ở mọi ô) — giữ chỗ cố định khi chưa chọn dịch vụ. */
export const EMPTY_AMOUNT_ROW: FolioAmountRow = {
  price: null, quantity: null, totalDiscount: null, totalFirstTax: null, serviceRate: null, totalService: null, taxRate: null, totalTax: null, total: null,
};

/** Dòng tóm tắt từ kết quả máy chủ: thuế suất / tỷ lệ phí hiện khi máy chủ đã xác định dịch vụ (`serviceId`, kể cả chưa đủ số); số tiền chỉ khi `ready`. */
export function amountRowOf(preview: FolioAmountPreviewDTO | null | undefined): FolioAmountRow {
  if (!preview) return EMPTY_AMOUNT_ROW;
  const ready = preview.ready;
  const known = preview.serviceId !== null && preview.serviceId !== undefined;
  const n = (v: number | null | undefined) => (ready && v !== null && v !== undefined ? v : null);
  return {
    price: n(preview.price), quantity: n(preview.quantity), totalDiscount: n(preview.totalDiscount), totalFirstTax: n(preview.totalFirstTax), serviceRate: known ? preview.serviceRate : null,
    totalService: n(preview.totalService), taxRate: known ? preview.taxRate : null, totalTax: n(preview.totalTax), total: n(preview.total),
  };
}

/** «Tổng» đặt cạnh tiêu đề nhóm của hộp Thêm dịch vụ (dev 2026-12-08): ĐÚNG số máy chủ trả khi đã đủ để tính; còn lại null (không hiện, FE không tự cộng). */
export function headerTotalOf(preview: FolioAmountPreviewDTO | null | undefined): number | null {
  return preview?.ready ? preview.total ?? null : null;
}

/** Dòng chữ trạng thái dưới tiêu đề khối: khoá i18n + tham số. Thứ tự: chưa có tham số → lỗi tải → lý do máy chủ → cách tính (NET / cộng thêm). */
export function amountStatus(hasQuery: boolean, preview: FolioAmountPreviewDTO | null | undefined, failed: boolean): { key: string; params?: Record<string, unknown>; tone: 'muted' | 'warn' } {
  if (!hasQuery) return { key: 'folio.amountBox.status.pick', tone: 'muted' };
  if (failed) return { key: 'folio.amountBox.status.failed', tone: 'warn' };
  if (!preview) return { key: 'folio.amountBox.status.wait', tone: 'muted' };
  if (preview.message) return { key: 'folio.amountBox.status.message', params: { message: preview.message }, tone: 'warn' };
  return { key: preview.isNET ? 'folio.amountBox.status.net' : 'folio.amountBox.status.gross', tone: 'muted' };
}
