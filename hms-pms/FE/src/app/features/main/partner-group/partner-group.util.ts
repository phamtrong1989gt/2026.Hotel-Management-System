// partner-group.util.ts — HÀM THUẦN của màn Nhóm đối tác (không Angular / DOM — chạy được bằng `node --test scripts/tests/partner-group.util.test.mjs`).
//   • CHẾ ĐỘ CHỈ ĐỌC khi ô lọc Khách sạn chọn khách sạn KHÁC khách sạn của vai trò (R-03-01-2; A-93 mục 1): `hotelIdFromFilter` · `isReadOnlyView` · `currentHotelIdOf` · `hotelNameOf`.
//   • PAYLOAD GHI ĐỦ TRƯỜNG (lessons #13): `buildWritePayload` — lệnh Sửa có cờ bool (`isOta`, `status`) KHÔNG-null phía BE; thiếu trường ⇒ lặng lẽ tắt cờ / bật lại nhóm Ngừng sử dụng.
//   • Hộp đếm-trước của «Xoá hàng loạt» (recipe fe-patterns §B24): `bulkLineParams`.
// Dữ liệu LẠ từ máy chủ được xử lý NGHIÊM (không bao giờ biến «không đọc được» thành «được phép ghi»): khách sạn của vai trò chưa biết + đang xem khách sạn khác ⇒ KHOÁ.

import type { PartnerGroupHotelOption } from './partner-group.model';

/** Payload ghi (Thêm / Sửa) — ĐỦ trường của CreatePartnerGroupCommand / EditPartnerGroupCommand: `id` chỉ có khi Sửa; `hotelId` = khách sạn màn đang xem (đối chiếu ở máy chủ), null = không gửi. */
export interface PartnerGroupWritePayload {
  id?: number;
  hotelId: number | null;
  code: string;
  name: string;
  isOta: boolean;
  status: boolean;
}

/** Hàm làm gì: đổi giá trị lạ sang số nguyên DƯƠNG, ngược lại null. Tham số: `value` số / chuỗi số. Trả về: số nguyên > 0 hoặc null. */
export function positiveIntOrNull(value: unknown): number | null {
  const n = typeof value === 'string' && value.trim() !== '' ? Number(value) : value;
  return typeof n === 'number' && Number.isInteger(n) && n > 0 ? n : null;
}

/**
 * Id khách sạn mà bộ lọc của lưới đang lọc ĐÚNG MỘT: số / chuỗi số nguyên dương ⇒ Id đó; mảng đúng một phần tử ⇒ phần tử đó; rỗng / nhiều hơn một / giá trị lạ ⇒ null (= khách sạn của vai trò, không đọc chéo).
 * Tham số: `value` giá trị của tham số `hotelId` trong `params` của lưới (ô lọc chọn một trả số, URL trả chuỗi). Trả về: Id hoặc null.
 */
export function hotelIdFromFilter(value: unknown): number | null {
  if (Array.isArray(value)) return value.length === 1 ? positiveIntOrNull(value[0]) : null;
  return positiveIntOrNull(value);
}

/**
 * Màn có phải CHỈ ĐỌC không (R-03-01-2): đang xem một khách sạn (`viewedHotelId`) KHÁC khách sạn của vai trò (`currentHotelId`). Không chọn khách sạn nào (null) ⇒ khách sạn của vai trò ⇒ ghi được;
 * chọn đúng khách sạn của vai trò ⇒ ghi được; chọn khách sạn khác ⇒ KHOÁ. FAIL-CLOSED: đã chọn khách sạn nhưng chưa biết khách sạn của vai trò (SearchHotels chưa về / lỗi) ⇒ KHOÁ (không bao giờ mở nút ghi khi chưa chắc).
 * Tham số: `viewedHotelId` khách sạn đang xem (`hotelIdFromFilter`); `currentHotelId` khách sạn của vai trò (`currentHotelIdOf`). Trả về: true = chỉ đọc.
 */
export function isReadOnlyView(viewedHotelId: number | null, currentHotelId: number | null): boolean {
  if (viewedHotelId === null) return false;
  if (currentHotelId === null) return true;
  return viewedHotelId !== currentHotelId;
}

/**
 * Khách sạn của các DÒNG ĐANG HIỆN trên lưới = khách sạn đã hỏi ở lượt tải THÀNH CÔNG gần nhất (null = khách sạn của vai trò); `undefined` = chưa có lượt nào (chưa biết).
 * Ô lọc «Khách sạn» KHÔNG tự tìm khi đổi nên giá trị ô lọc có thể KHÁC khách sạn của dòng đang hiện (A-140 C7, lessons #14 — khuôn `features/main/partner/partner.util.ts`).
 */
export type LoadedHotel = number | null | undefined;

/** Lý do màn đang khoá ghi (null = ghi được): đang hỏi lại khách sạn của vai trò · chưa tải lượt nào · ô lọc lệch lượt tải (chưa bấm tìm) · dòng đang hiện của khách sạn khác · chưa biết khách sạn của vai trò. */
export type ReadOnlyReason = 'checkingRole' | 'notLoaded' | 'pendingSearch' | 'otherHotel' | 'unknownRoleHotel';

/** Các dòng đang hiện có thuộc khách sạn KHÁC khách sạn của vai trò không (dải «Đang xem khách sạn <tên> (chỉ đọc)»). Chưa tải lượt nào ⇒ false (chưa có dòng để gắn nhãn). */
export function isOtherHotelOnScreen(loaded: LoadedHotel, currentHotelId: number | null): boolean {
  return loaded !== undefined && isReadOnlyView(loaded, currentHotelId);
}

/**
 * Lý do khoá mọi đường ghi (R-03-01-2, A-140 C7), null = ghi được. FAIL-CLOSED: CHỈ mở khi không đang hỏi lại khách sạn của vai trò, ĐÃ tải xong một lượt, ô lọc KHÔNG lệch lượt tải đó
 * (không chọn = khách sạn của vai trò) và khách sạn của lượt tải là của vai trò. Đổi ô lọc mà chưa bấm tìm ⇒ khoá (dòng đang hiện vẫn của khách sạn cũ — sửa / xoá theo ô lọc là sai khách sạn).
 * Tham số: `checkingRole` đang hỏi lại; `loaded` khách sạn của dòng đang hiện; `filterHotelId` ô lọc; `currentHotelId` khách sạn của vai trò.
 */
export function readOnlyReasonOf(checkingRole: boolean, loaded: LoadedHotel, filterHotelId: number | null, currentHotelId: number | null): ReadOnlyReason | null {
  if (checkingRole) return 'checkingRole';
  if (loaded === undefined) return 'notLoaded';
  if ((loaded ?? currentHotelId) !== (filterHotelId ?? currentHotelId)) return 'pendingSearch';
  if (!isReadOnlyView(loaded, currentHotelId)) return null;
  return currentHotelId === null ? 'unknownRoleHotel' : 'otherHotel';
}

/** Khoá i18n câu nhắc (tooltip nút bị khoá) theo lý do; null (ghi được) ⇒ ''. Chỉ `otherHotel` nói «đang xem khách sạn khác». */
export function readOnlyHintKey(reason: ReadOnlyReason | null): string {
  if (reason === null) return '';
  return reason === 'otherHotel' ? 'partner-group.readOnlyHint' : `partner-group.readOnlyHints.${reason}`;
}

/** Sau khi hỏi lại khách sạn của vai trò: có phải tải lại lưới không — khách sạn ĐỔI, hoặc trước đó chưa biết (không chắc dòng đang hiện thuộc khách sạn nào). */
export function needsGridReload(previousHotelId: number | null, nextHotelId: number | null): boolean {
  return previousHotelId === null || previousHotelId !== nextHotelId;
}

/**
 * Id khách sạn CỦA VAI TRÒ từ phần `data` của SearchHotels: phần tử có `isCurrent === true` và `id` nguyên dương; không có / dữ liệu lạ ⇒ null (⇒ `isReadOnlyView` khoá khi đang xem khách sạn khác).
 * Tham số: `payload` phần `data` của phản hồi. Trả về: Id hoặc null.
 */
export function currentHotelIdOf(payload: unknown): number | null {
  if (!Array.isArray(payload)) return null;
  for (const item of payload) {
    if (item !== null && typeof item === 'object' && (item as { isCurrent?: unknown }).isCurrent === true) {
      const id = positiveIntOrNull((item as { id?: unknown }).id);
      if (id !== null) return id;
    }
  }
  return null;
}

/**
 * Tên khách sạn có Id `id` trong phần `data` của SearchHotels (nhãn dải «Đang xem khách sạn <tên> (chỉ đọc)»): `name` thiếu ⇒ `displayName`; không thấy ⇒ chuỗi rỗng.
 * Tham số: `payload` phần `data` của phản hồi; `id` khách sạn cần tên (null ⇒ ''). Trả về: tên hoặc ''.
 */
export function hotelNameOf(payload: unknown, id: number | null): string {
  if (id === null || !Array.isArray(payload)) return '';
  for (const item of payload as Partial<PartnerGroupHotelOption>[]) {
    if (item !== null && typeof item === 'object' && item.id === id) {
      return typeof item.name === 'string' && item.name !== '' ? item.name : (typeof item.displayName === 'string' ? item.displayName : '');
    }
  }
  return '';
}

/**
 * Khách sạn mà hộp Thêm / Sửa gửi kèm lệnh ghi để MÁY CHỦ ĐỐI CHIẾU (A-88, A-145): khách sạn của dòng đang hiện (`viewed`, đọc chéo) hoặc — khi đang xem khách sạn của vai trò (`viewed` = null) —
 * khách sạn của vai trò ĐÃ BIẾT lúc mở hộp (`currentHotelId`). Gửi null thì máy chủ bỏ đối chiếu ⇒ đổi vai trò sang khách sạn B lúc hộp mở sẽ ghi sang B; nên chỉ trả null khi CHƯA biết cả hai.
 * Tham số: `viewed` khách sạn của lượt tải (null = khách sạn của vai trò); `currentHotelId` khách sạn của vai trò (SearchHotels `isCurrent`). Trả về: Id khách sạn (> 0) hoặc null.
 */
export function writeHotelIdOf(viewed: number | null | undefined, currentHotelId: number | null | undefined): number | null {
  return positiveIntOrNull(viewed) ?? positiveIntOrNull(currentHotelId);
}

/**
 * Dựng payload ghi ĐỦ trường từ giá trị form (lessons #13): `code` / `name` (chuỗi, '' khi thiếu), `isOta` và `status` LUÔN là boolean (chỉ `true` thật mới ra true — không biến null / chuỗi thành bật), `hotelId` = khách sạn đối chiếu (`writeHotelIdOf` — null chỉ khi chưa biết),
 * `id` CHỈ khi Sửa (số nguyên dương). Không đổi đầu vào. Tham số: `value` giá trị form (`getRawValue()`); `viewedHotelId` khách sạn đang xem; `isEdit` đang Sửa bản ghi đã có. Trả về: payload ghi.
 */
export function buildWritePayload(value: Record<string, unknown>, viewedHotelId: number | null, isEdit: boolean): PartnerGroupWritePayload {
  const payload: PartnerGroupWritePayload = {
    hotelId: viewedHotelId,
    code: typeof value['code'] === 'string' ? value['code'] : '',
    name: typeof value['name'] === 'string' ? value['name'] : '',
    isOta: value['isOta'] === true,
    status: value['status'] === true,
  };
  const id = positiveIntOrNull(value['id']);
  if (isEdit && id !== null) payload.id = id;
  return payload;
}

/**
 * Tham số nội suy của MỘT dòng hộp đếm-trước «Xoá hàng loạt» (khoá i18n `partner-group.confirm.deleteBulk.line`): `{ code, name, n }` — `n` = tổng tham chiếu (mọi trạng thái). Dòng lạ ⇒ chuỗi rỗng / 0 (hàm thuần, không ném).
 * Tham số: `row` một phần tử của CountReferencesBatch. Trả về: tham số nội suy.
 */
export function bulkLineParams(row: unknown): Record<string, unknown> {
  const r = (row !== null && typeof row === 'object' ? row : {}) as { code?: unknown; name?: unknown; count?: unknown };
  return { code: typeof r.code === 'string' ? r.code : '', name: typeof r.name === 'string' ? r.name : '', n: typeof r.count === 'number' && Number.isFinite(r.count) ? r.count : 0 };
}

/**
 * Câu cần báo khi lượt tải lưới bị máy chủ TỪ CHỐI mà vẫn trả HTTP 200 (`status: false` — interceptor chung không toast): đọc chéo quá trần «hãy lọc hẹp hơn», khách sạn không hợp lệ…
 * Thành công / phong bì lạ / không có câu ⇒ '' (không báo). Tham số: `m` kết quả `responseAdapter.mutation(res)`. Trả về: câu của máy chủ hoặc ''.
 */
export function listFailureMessage(m: { ok?: unknown; message?: unknown } | null | undefined): string {
  if (!m || m.ok !== false) return '';
  return typeof m.message === 'string' ? m.message.trim() : '';
}
