// partner-group.util.ts — HÀM THUẦN của màn Nhóm đối tác (không Angular / DOM — chạy được bằng `node --test scripts/tests/partner-group.util.test.mjs`).
//   • KHOÁ GHI khi chưa chắc dòng đang hiện thuộc khách sạn của vai trò: `readOnlyReasonOf` · `needsGridReload` · `currentHotelIdOf`.
//   • PAYLOAD GHI ĐỦ TRƯỜNG (lessons #13): `buildWritePayload` — lệnh Sửa có cờ bool (`isOta`, `status`) KHÔNG-null phía BE; thiếu trường ⇒ lặng lẽ tắt cờ / bật lại nhóm Ngừng sử dụng.
//   • Hộp đếm-trước của «Xoá hàng loạt» (recipe fe-patterns §B24): `bulkLineParams`.
// Dữ liệu LẠ từ máy chủ được xử lý NGHIÊM (không bao giờ biến «không đọc được» thành «được phép ghi»): chưa tải xong / đang hỏi lại khách sạn của vai trò ⇒ KHOÁ.

/** Payload ghi (Thêm / Sửa) — ĐỦ trường của CreatePartnerGroupCommand / EditPartnerGroupCommand: `id` chỉ có khi Sửa; `hotelId` = khách sạn đối chiếu ở máy chủ, null = không đối chiếu. */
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

/** Lý do màn đang khoá ghi (null = ghi được): đang hỏi lại khách sạn của vai trò · chưa tải xong lượt nào. */
export type ReadOnlyReason = 'checkingRole' | 'notLoaded';

/** Lý do khoá mọi đường ghi (A-140 C7), null = ghi được. FAIL-CLOSED: CHỈ mở khi không đang hỏi lại khách sạn của vai trò và ĐÃ tải xong một lượt. Tham số: `checkingRole` đang hỏi lại; `loaded` đã tải xong. */
export function readOnlyReasonOf(checkingRole: boolean, loaded: boolean): ReadOnlyReason | null {
  if (checkingRole) return 'checkingRole';
  return loaded ? null : 'notLoaded';
}

/** Khoá i18n câu nhắc (tooltip nút bị khoá) theo lý do; null (ghi được) ⇒ ''. */
export function readOnlyHintKey(reason: ReadOnlyReason | null): string {
  return reason === null ? '' : `partner-group.readOnlyHints.${reason}`;
}

/** Sau khi hỏi lại khách sạn của vai trò: có phải tải lại lưới không — khách sạn ĐỔI, hoặc trước đó chưa biết (không chắc dòng đang hiện thuộc khách sạn nào). */
export function needsGridReload(previousHotelId: number | null, nextHotelId: number | null): boolean {
  return previousHotelId === null || previousHotelId !== nextHotelId;
}

/**
 * Id khách sạn CỦA VAI TRÒ từ phần `data` của SearchHotels: phần tử có `isCurrent === true` và `id` nguyên dương; không có / dữ liệu lạ ⇒ null (⇒ hộp ghi không gửi khách sạn đối chiếu).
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
 * Dựng payload ghi ĐỦ trường từ giá trị form (lessons #13): `code` / `name` (chuỗi, '' khi thiếu), `isOta` và `status` LUÔN là boolean (chỉ `true` thật mới ra true — không biến null / chuỗi thành bật), `hotelId` = khách sạn đối chiếu (khách sạn của vai trò; null chỉ khi chưa biết),
 * `id` CHỈ khi Sửa (số nguyên dương). Không đổi đầu vào. Tham số: `value` giá trị form (`getRawValue()`); `viewedHotelId` khách sạn đối chiếu; `isEdit` đang Sửa bản ghi đã có. Trả về: payload ghi.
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
