// parts/folio-write.model.ts — KIỂU DỮ LIỆU của vòng 4 (ui-design.md v2.5.8+): List chọn đơn + năm hộp ghi (Thêm dịch vụ · Thanh toán …) theo quy tắc «Folio đang chọn là nơi ghi».
// Chỉ kiểu + hằng thuần (không Angular, không API). Hình dữ liệu = DTO ĐỀ XUẤT; trường nào CHƯA có ở BE ghi rõ trong chú thích (cần BE).

import type { FolioReservationRow } from '../../../main/folio/folio.model';

/** Cách xác định «Phòng phát sinh» (UseReservationRoomId — độc lập với Folio đích, ui-design v2.5.8 quy tắc 2). */
export type FolioCtxRoomMode =
  /** Folio phòng: mặc định CHÍNH phòng đó, hiện chữ + «Đổi». */
  | 'fixed'
  /** Folio MAIN, đơn chỉ có MỘT phòng-đơn đang ở: tự chọn, hiện chữ + «Đổi». */
  | 'auto'
  /** Dịch vụ không đòi phòng: «Cả đơn», hiện chữ + «Đổi». */
  | 'whole'
  /** Folio MAIN, nhiều phòng, dịch vụ đòi phòng: ô chọn BẮT BUỘC (trong thân hộp, không ở dải). */
  | 'pick';

/** Ngữ cảnh GHI của hộp — chỉ đọc, do màn Folio truyền xuống (API không đổi: vẫn gửi folioReservationRoomId + page như cũ). */
export interface FolioWriteCtx {
  /** Mã phòng-đơn của «Phòng phát sinh» mặc định (null = chưa xác định). */
  roomId?: number | null;
  /** Đơn bật tự chuyển ghi: đang đứng ở Folio phòng nhưng tiền vào sổ quỹ chung (R-08-02-9). */
  autoMoved?: boolean;
  /** «P.103 · Folio 10» (Folio phòng) hoặc «Sổ quỹ chung» (MAIN) — chữ đã dựng. */
  folioLabel: string;
  isMain: boolean;
  /** Số của bill (trang) đang chọn ở màn Folio. */
  page: number;
  /** Chữ phòng phát sinh đã chọn (null khi `roomMode` là `pick` mà chưa chọn). */
  roomName: string | null;
  roomMode: FolioCtxRoomMode;
  /** Dải thông tin chỉ đọc của SRS (F-08-02 / F-08-03 M1: «Khách sạn · Phòng · Giờ nhận → giờ trả · Đối tác»). */
  info?: { hotel: string; stay: string; partner: string };
}

/** Một dịch vụ để chọn (`SearchServiceOptions` hiện có; `requireRoom` + `defaultPrice` đã có ở dịch vụ — chỉ FE đọc). */
export interface FolioServiceOption {
  id: number;
  name: string;
  /** Loại dịch vụ (cột 1 của hộp 3 cột) — cùng tên trường với `FolioServiceOptionDTO`. */
  serviceTypeId: number;
  serviceTypeName: string;
  /** Giá đã gồm thuế phí (`FolioServiceOptionDTO.isNET`). */
  isNET: boolean;
  /** true ⇒ «Phòng phát sinh» bắt buộc (BR dịch vụ đòi phòng). */
  requireRoom: boolean;
  /** Đơn giá lấy từ bảng giá (mặc định của ô Giá). */
  price: number;
  /** Cấu hình «Cách ghi bill» của DỊCH VỤ (cùng tên ô `FolioServiceOptionDTO.billType`): 0 Mặc định (ô Giá + Số lượng) · 1 Theo từng sản phẩm (bảng sản phẩm — R-08-02-14). */
  billType: 0 | 1;
  /** Cấu hình «cho sửa giá» của dịch vụ (`IsAllowEditPrice`, R-08-02-10): false ⇒ ô Giá khoá. */
  allowEditPrice: boolean;
  /** Sản phẩm đã gắn với dịch vụ (chỉ dùng khi billType = 1; rỗng ⇒ chưa ghi được). */
  products?: { productId: number; name: string; unitName?: string; price: number; stock?: number | null }[];
}

/** Một LOẠI dịch vụ để hiện thành nút (thanh ghi của Màn Folio) hoặc khoá cứng trong hộp Thêm dịch vụ. Màn thật gom từ `FolioServiceOptionDTO.serviceTypeId / serviceTypeName`; `count` = số dịch vụ của loại. */
export interface FolioServiceType { id: number; name: string; count: number }

/** Một dòng của bảng sản phẩm trong hộp ghi: số lượng 0 = không bán. */
/** `stock` = tồn ở kho mà dịch vụ bán từ đó (kho của dịch vụ, trống ⇒ Kho chính); null = sản phẩm không theo dõi kho. CHƯA có ở `FolioProductOptionDTO` (cần BE). */
/** `unitName` = đơn vị tính của sản phẩm (dòng 60). CHƯA có ở `FolioProductOptionDTO` (cần BE khi áp màn thật). */
export interface FolioProductRow { productId: number; name: string; unitName?: string; price: number; quantity: number; stock?: number | null }

/** Dòng tóm tắt tiền của giao dịch sắp ghi — máy chủ tính (`AmountPreview`); FE chỉ định dạng. */
export interface FolioAmountRow { price: number; quantity: number; totalDiscount: number; totalFirstTax: number; totalService: number; totalTax: number; total: number }

/** Phương thức thanh toán (dịch vụ Payment). */
export interface FolioMethodOption { id: number; name: string }

/** Một dòng của List chọn đơn: các trường THẬT của `Reservation/SearchPaged` (điện thoại, ngày ở, số phòng / khách, tiền dịch vụ, đã thu — giữ dấu sổ, đến / đi hôm nay)
 *  + `hiddenOwing` là ĐỀ XUẤT CẦN máy chủ: Folio còn nợ mà số gộp cả đơn che mất. */
export interface FolioListRow extends FolioReservationRow {
  ordererPhone?: string | null;
  arrival?: string | null;
  departure?: string | null;
  roomCount: number;
  guestCount: number;
  serviceAmount: number;
  paidAmount: number;
  isArrivalToday?: boolean;
  isDepartureToday?: boolean;
  hiddenOwing?: { count: number; amount: number } | null;
  /** Khách đang ở của đơn — KHÔNG hiện thành cột; chỉ để «máy chủ giả» tìm được theo tên khách như `keyword` thật. */
  guestNames?: string[];
  partnerId?: number;
}

/** Bỏ dấu + chữ thường: so khớp ô tìm (máy chủ làm việc này ở màn thật; ở bản mẫu lọc giả trên mảng). */
export function foldText(s: string): string {
  return s.normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/đ/g, 'd').replace(/Đ/g, 'D').toLowerCase();
}

/** Ô tìm theo cột của List, theo tên tham số `Reservation/SearchPaged`: ô CHỮ · ô CHỌN NHIỀU · ô KHOẢNG NGÀY (`{khoá}From` / `{khoá}To`).
 *  `keyword` là ô tìm CHUNG của máy chủ (R-06-01-5); RIÊNG `bookingName` CHƯA có ở máy chủ (cần thêm). */
export const LIST_TEXT_KEYS = ['roomCode', 'bookingName', 'keyword', 'ordererPhone', 'bookingReference'] as const;
export const LIST_SELECT_KEYS = ['status', 'partnerId'] as const;
export const LIST_RANGE_KEYS = ['arrival', 'departure', 'createdDate'] as const;
export const LIST_FIND_KEYS: readonly string[] = [...LIST_TEXT_KEYS, ...LIST_SELECT_KEYS, ...LIST_RANGE_KEYS.flatMap((k) => [`${k}From`, `${k}To`])];
export type ListFind = Record<string, string>;

/** Chuỗi của đơn mà một ô tìm so vào. `keyword`: mã · người đặt · tên đặt phòng · điện thoại · đối tác · số phòng · khách CHƯA trả phòng (như máy chủ thật). */
function findValues(o: FolioListRow, key: string): string[] {
  if (key === 'roomCode') return o.roomCodes ?? [];
  if (key === 'bookingReference') return [o.bookingReference];
  if (key === 'bookingName') return [o.bookingName ?? ''];
  if (key === 'ordererPhone') return [(o.ordererPhone ?? '').replace(/\s/g, '')];
  const inHouse = o.status === 4 ? [] : (o.guestNames ?? []);
  return [o.bookingReference, o.ordererFullName, o.bookingName ?? '', (o.ordererPhone ?? '').replace(/\s/g, ''), o.ordererPhone ?? '', o.partnerName ?? '', ...(o.roomCodes ?? []), ...inHouse];
}

/** Đơn khớp mọi ô tìm đã nhập (chữ: không dấu, không phân biệt hoa thường). Máy chủ làm việc này ở màn thật. */
export function orderMatches(o: FolioListRow, find: ListFind): boolean {
  const text = LIST_TEXT_KEYS.every((key) => {
    const raw = String(find[key] ?? '').trim();
    const k = foldText(key === 'ordererPhone' ? raw.replace(/\s/g, '') : raw);
    return k === '' || findValues(o, key).some((v) => foldText(v).includes(k));
  });
  const select = LIST_SELECT_KEYS.every((key) => {
    const picked = String(find[key] ?? '').split(',').filter((x) => x !== '');
    return picked.length === 0 || picked.includes(String(o[key]));
  });
  const range = LIST_RANGE_KEYS.every((key) => {
    const day = String(o[key] ?? '').slice(0, 10);
    const from = String(find[`${key}From`] ?? '');
    const to = String(find[`${key}To`] ?? '');
    return (from === '' || day >= from) && (to === '' || day <= to);
  });
  return text && select && range;
}

/** Danh sách rút gọn của một ô một dòng: không quá `max` thì hiện đủ, nhiều hơn thì bớt một phần tử để nhường chỗ cho «… +n»; phần khớp ô tìm đứng TRƯỚC để thu ngân thấy ngay vì sao đơn hiện ra. */
export function briefList(items: readonly string[] | null | undefined, max: number, keyword = ''): { text: string; more: number; full: string } | null {
  if (!items?.length) return null;
  const k = foldText(keyword.trim());
  const sorted = k === '' ? [...items] : [...items].sort((a, b) => Number(foldText(b).includes(k)) - Number(foldText(a).includes(k)));
  const keep = sorted.length > max ? Math.max(1, max - 1) : sorted.length;
  return { text: sorted.slice(0, keep).join(', '), more: sorted.length - keep, full: sorted.join(', ') };
}

/** Một bill còn nợ (đợt 1 hộp ghi: Đền bù và Thu thay tự chọn bill còn nợ khi chỗ đang đứng không nợ — dev 2026-12-10 «1a»). `ctx` = chữ «Ghi vào …» của bill đó. */
export interface FolioDebtBill { folioKey: number; page: number; balance: number; ctx: FolioWriteCtx }

/** Nơi ghi của dịch vụ KHÔNG ghi tay được (dev «2b»). Máy chủ thật đang LỌC BỎ các dịch vụ này (`FolioService.Read`) — cần BE trả kèm mã nơi ghi. */
export type FolioElsewhereRoute = 'compensation' | 'roomCharge' | 'cancelFee';
export interface FolioElsewhereService { serviceTypeId: number; name: string; route: FolioElsewhereRoute }
