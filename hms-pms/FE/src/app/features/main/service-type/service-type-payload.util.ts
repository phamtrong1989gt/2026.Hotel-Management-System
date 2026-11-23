// service-type-payload.util.ts — HÀM THUẦN của hộp Thêm / Sửa loại dịch vụ (KHÔNG import Angular / DOM ⇒ nạp được vào `node --test`, xem scripts/tests/service-type-payload.util.test.mjs).
// Vì sao tách: khung giao diện KHÔNG có khoá cho hành vi phụ thuộc theo Bản chất (spec G1 / G3) nên FE tự làm — gom quy tắc vào hàm thuần để có test:
//   • `applyNatureChange` — luật hiện / điền sẵn khi người dùng đổi Bản chất (PRD §12 «Hành vi phụ thuộc của M2», R-02-09-9 / R-02-09-10).
//   • `buildCreatePayload` / `buildEditPayload` — thân gửi đi: `paymentKind` PHẢI là null khi Doanh thu (BE từ chối «Loại thanh toán không hợp lệ»), `requireRoom` KHÔNG mặc định false (bài học Newtonsoft của PMS —
//     lệnh BE dùng `bool?` + [Required]), khoá luôn có mặt (null tường minh, không `undefined` bị JSON.stringify bỏ mất), `HotelId` KHÔNG có (A-83).
// Chỉ import tương đối (`./service-type.model`) — loader test (`_ts-loader.mjs`) từ chối import không tương đối.

import { SERVICE_TYPE_NATURE, SERVICE_TYPE_PAYMENT_KIND } from './service-type.model';
import type { ServiceTypeFormValue, ServiceTypePayload } from './service-type.model';

/**
 * Số hợp lệ của ô chọn: trống / chuỗi rỗng / không phải số hữu hạn ⇒ null; ngược lại số (0 là số hợp lệ — «Doanh thu» · «Thanh toán» của Loại thanh toán — KHÔNG thành null).
 * Tham số: `v` giá trị ô (số, chuỗi số hoặc trống). Trả về: số hoặc null.
 */
export function numOrNull(v: unknown): number | null {
  if (v === null || v === undefined || v === '') return null;
  const n = Number(v);
  return Number.isFinite(n) ? n : null;
}

/** Chuỗi cắt khoảng trắng đầu / cuối; null / không phải chuỗi ⇒ ''. Tham số: `v` giá trị ô. Trả về: chuỗi đã cắt (BE cũng cắt — R-02-09-2/3). */
export function trimmed(v: unknown): string {
  return typeof v === 'string' ? v.trim() : '';
}

/** Ô Gắn phòng ra bool THẬT hoặc null (chưa chọn): CHỈ `true` / `false` mới là giá trị; mọi thứ khác (null, undefined, chuỗi) ⇒ null — KHÔNG mặc định `false` (R-02-09-9). Tham số: `v` giá trị ô. Trả về: boolean hoặc null. */
export function requireRoomOrNull(v: unknown): boolean | null {
  return v === true || v === false ? v : null;
}

/** Bản chất = Thanh toán (1)? Chấp nhận số hoặc chuỗi số (giá trị từ URL / categoryData); trống / Doanh thu / giá trị lạ ⇒ false. Tham số: `nature` giá trị ô Bản chất. Trả về: true khi là Thanh toán. */
export function isPaymentNature(nature: unknown): boolean {
  return numOrNull(nature) === SERVICE_TYPE_NATURE.Payment;
}

/** Trạng thái của các ô phụ thuộc Bản chất — đầu vào / đầu ra của `applyNatureChange`. `requireRoomAutoFilled` = giá trị hiện ở ô Gắn phòng do MÁY điền sẵn (không phải người dùng chọn). */
export interface NatureDependents {
  requireRoom: boolean | null;
  paymentKind: number | null;
  requireRoomAutoFilled: boolean;
}

/**
 * Luật phụ thuộc khi NGƯỜI DÙNG đổi ô Bản chất (PRD §12 bảng «Hành vi phụ thuộc», 9.10; R-02-09-9/10):
 *  • Thanh toán (1) ⇒ ô Loại thanh toán HIỆN với giá trị Thanh toán (0); ô Gắn phòng ĐIỀN SẴN Không (false) CHỈ khi đang TRỐNG (null) hoặc đang hiện giá trị do MÁY điền — ghi nhớ là do máy điền.
 *    Người dùng đã chọn Có / Không (hoặc bản ghi đã lưu có giá trị) thì GIỮ NGUYÊN, không ghi đè (điều phối chốt 2026-11-22, sửa vòng hai).
 *  • Doanh thu (0) / chưa chọn ⇒ ô Loại thanh toán ẨN và XOÁ giá trị (null); ô Gắn phòng KHÔNG điền sẵn: CHỈ xoá giá trị do máy điền (lần chọn Thanh toán trước) về «chưa chọn» (null),
 *    còn giá trị chính người dùng đã chọn Có / Không thì GIỮ NGUYÊN (nên Doanh thu → Thanh toán → Doanh thu không làm mất `true` người dùng đã chọn).
 * Hàm thuần: không đổi `prev`. Tham số: `nature` giá trị Bản chất mới; `prev` trạng thái hiện tại của hai ô phụ thuộc. Trả về: trạng thái mới.
 */
export function applyNatureChange(nature: unknown, prev: NatureDependents): NatureDependents {
  if (isPaymentNature(nature)) {
    const userValue = prev.requireRoom !== null && !prev.requireRoomAutoFilled;   // người dùng đã chọn (hoặc bản ghi đã lưu) ⇒ giữ
    return {
      requireRoom: userValue ? prev.requireRoom : false,
      paymentKind: SERVICE_TYPE_PAYMENT_KIND.Payment,
      requireRoomAutoFilled: !userValue,
    };
  }
  return { requireRoom: prev.requireRoomAutoFilled ? null : prev.requireRoom, paymentKind: null, requireRoomAutoFilled: false };
}

/** Ba giá trị thuộc tính khoá (R-02-09-12) của một bản ghi: Bản chất · Gắn phòng · Loại thanh toán. */
export interface LockableValues {
  nature: number | null;
  requireRoom: boolean | null;
  paymentKind: number | null;
}

/**
 * Chọn ba giá trị thuộc tính khoá GỐC (đã lưu) từ bản ghi đọc — dùng khi máy chủ từ chối Sửa vì KEY_ATTRIBUTE_LOCKED (đua: có dịch vụ mới sau lúc mở hộp): FE khoá ba ô và CHÉP LẠI giá trị gốc để ô khoá không
 * giữ giá trị người dùng vừa đổi (`getRawValue` vẫn gửi cả ô khoá). Loại thanh toán chỉ giữ khi Bản chất = Thanh toán (Doanh thu ⇒ null — R-02-09-10). Hàm thuần.
 * Tham số: `dto` bản ghi đọc (DTO hoặc dòng lưới); vắng ⇒ không có gì để chép. Trả về: ba giá trị hoặc null khi không có `dto`.
 */
export function pickLockableValues(dto: { nature?: unknown; requireRoom?: unknown; paymentKind?: unknown } | null | undefined): LockableValues | null {
  if (!dto) return null;
  const nature = numOrNull(dto.nature);
  return {
    nature,
    requireRoom: requireRoomOrNull(dto.requireRoom),
    paymentKind: nature === SERVICE_TYPE_NATURE.Payment ? numOrNull(dto.paymentKind) : null,
  };
}

/**
 * Phần chung của thân gửi: Mã / Tên đã cắt khoảng trắng; Bản chất số; Gắn phòng bool thật hoặc null; Loại thanh toán CHỈ giữ khi Bản chất = Thanh toán (Doanh thu ⇒ null kể cả khi ô còn giá trị cũ);
 * Trạng thái `false` chỉ khi đúng `false` (mặc định bật — R-02-09-15). Tham số: `raw` giá trị thô của form. Trả về: thân không có `id`.
 */
function payloadBase(raw: ServiceTypeFormValue): ServiceTypePayload {
  const nature = numOrNull(raw.nature);
  return {
    code: trimmed(raw.code),
    name: trimmed(raw.name),
    nature,
    requireRoom: requireRoomOrNull(raw.requireRoom),
    paymentKind: nature === SERVICE_TYPE_NATURE.Payment ? numOrNull(raw.paymentKind) : null,
    status: raw.status !== false,
  };
}

/**
 * Thân CreateServiceTypeCommand (POST /Create): [code, name, nature, requireRoom, paymentKind, status] — KHÔNG `id`, KHÔNG `hotelId` (api.yaml commands; A-83).
 * Tham số: `raw` giá trị thô của form (`form.getRawValue()`). Trả về: thân gửi (mọi khoá có mặt, null tường minh).
 */
export function buildCreatePayload(raw: ServiceTypeFormValue): ServiceTypePayload {
  return payloadBase(raw);
}

/**
 * Thân EditServiceTypeCommand (PUT /Edit): [id, code, name, nature, requireRoom, paymentKind, status] — Sửa gửi LẠI cả ba thuộc tính khoá (máy chủ so với giá trị cũ; đổi khi đã có dịch vụ ⇒ KEY_ATTRIBUTE_LOCKED).
 * Tham số: `raw` giá trị thô của form (kể cả ô đang khoá); `id` Id loại dịch vụ đang sửa. Trả về: thân gửi.
 */
export function buildEditPayload(raw: ServiceTypeFormValue, id: number): ServiceTypePayload {
  return { id, ...payloadBase(raw) };
}

/**
 * Tổng số dịch vụ ĐANG Sử dụng của các dòng đếm (`activeCount`): dòng vắng / `activeCount` không phải số hữu hạn dương được tính 0. > 0 ⇒ chặn Ngừng sử dụng (R-02-09-16).
 * Tham số: `rows` các dòng kết quả CountReferences. Trả về: tổng (≥ 0).
 */
export function sumActiveCount(rows: ReadonlyArray<{ activeCount?: number | null } | null | undefined>): number {
  let total = 0;
  for (const row of rows) {
    const n = row?.activeCount;
    if (typeof n === 'number' && Number.isFinite(n) && n > 0) total += n;
  }
  return total;
}
