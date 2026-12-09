// hotel-service-binding.util.ts — HÀM THUẦN của màn «Gán dịch vụ cấu hình» (KHÔNG import Angular / DOM ⇒ nạp được vào `node --test`, xem scripts/tests/hotel-service-binding.util.test.mjs): đọc phản hồi khách sạn / dịch vụ đủ điều kiện (fail-closed:
// phần tử lạ bị bỏ), chọn khách sạn ban đầu của ô lọc, dựng thân SaveBinding, gắn chữ «Ý nghĩa» / hậu quả / nhãn «Chưa gán» cho sáu dòng, xem trước Giá · Thuế · Phí của dịch vụ đã chọn.
// Chỉ import tương đối (`./hotel-service-binding.model`) — loader test (`_ts-loader.mjs`) từ chối import không tương đối.

import { BINDING_CODES, BINDING_PAYMENT_CODES, BINDING_REQUIRED_CODE } from './hotel-service-binding.model';
import type { DeleteHotelServiceBindingParams, EligibleServiceOptionDTO, HotelOptionDTO, HotelServiceBindingDTO, SaveHotelServiceBindingPayload } from './hotel-service-binding.model';

/** Tên trường máy chủ gắn vào phong bì ERR-STATE khi dịch vụ đang gán đã đổi (BE `SaveHotelServiceBindingCommand.ExpectedServiceId` / `DeleteHotelServiceBindingCommand.ExpectedServiceId`). */
export const STALE_BINDING_FIELD = 'ExpectedServiceId';

/** Số hữu hạn hoặc null (trống / chuỗi rỗng / không phải số ⇒ null). Tham số: `v` giá trị bất kỳ. Trả về: số hoặc null. */
export function numOrNull(v: unknown): number | null {
  if (v === null || v === undefined || v === '') return null;
  const n = Number(v);
  return Number.isFinite(n) ? n : null;
}

/**
 * Số theo ĐỊNH DẠNG VIỆT NAM: dấu phẩy thập phân, dấu chấm nghìn, tối đa 2 chữ số lẻ (`10.5` → `10,5`; fe-review §3) — Thuế suất / Phí ở lưới và khối xem trước KHÔNG hiện số thô kiểu Anh. Cùng luật với `formatVnNumber` của module Dịch vụ
 * (hai module là hai thư mục độc lập, không import chéo nên mỗi nơi giữ một bản ngắn). Tham số: `value` số (hoặc chuỗi số). Trả về: chuỗi; trống / không phải số ⇒ ''.
 */
export function formatVnNumber(value: unknown): string {
  const n = numOrNull(value);
  return n === null ? '' : new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 2 }).format(n);
}

/** Phần trăm theo định dạng Việt Nam kèm `%` (`10,5%`); trống / không phải số ⇒ «—». Tham số: `value` số. Trả về: chuỗi hiển thị. */
export function formatPercent(value: unknown): string {
  const text = formatVnNumber(value);
  return text === '' ? '—' : `${text}%`;
}

/**
 * Khoá i18n của câu «Chưa có dịch vụ phù hợp» trong hộp Gán / Đổi theo mã: DEPOSIT ⇒ câu của luật dịch vụ đặt cọc (R-02-12-20); sáu mã cũ ⇒ câu Revenue + RequireRoom (R-02-12-4).
 * Tham số: `code` mã của dòng. Trả về: khoá i18n. Tác dụng phụ: không.
 */
export function noEligibleKey(code: unknown): string {
  return (BINDING_PAYMENT_CODES as readonly unknown[]).includes(code) ? 'hotel-service-binding.note.noEligibleDeposit' : 'hotel-service-binding.note.noEligible';
}

/** Có phải MỘT trong bảy mã cấu hình không (phân biệt hoa / thường — mã là hằng cố định). Tham số: `v` giá trị bất kỳ. Trả về: true khi là mã hợp lệ. */
export function isBindingCode(v: unknown): boolean {
  return typeof v === 'string' && (BINDING_CODES as readonly string[]).includes(v);
}

/**
 * Danh sách khách sạn ĐƯỢC PHÉP từ phần `data` của SearchHotels: phần tử không phải đối tượng / thiếu `id` số dương bị bỏ; trùng `id` chỉ giữ một. `displayName` thiếu ⇒ «Mã - Tên». Tham số: `payload` giá trị bất kỳ.
 * Trả về: mảng mục (rỗng khi lạ).
 */
export function hotelOptionsOf(payload: unknown): HotelOptionDTO[] {
  if (!Array.isArray(payload)) return [];
  const seen = new Set<number>();
  const out: HotelOptionDTO[] = [];
  for (const row of payload) {
    if (row === null || typeof row !== 'object') continue;
    const r = row as Partial<HotelOptionDTO>;
    const id = numOrNull(r.id);
    if (id === null || id <= 0 || seen.has(id)) continue;
    seen.add(id);
    const code = typeof r.code === 'string' ? r.code : '';
    const name = typeof r.name === 'string' ? r.name : '';
    const display = typeof r.displayName === 'string' && r.displayName.trim() ? r.displayName : [code, name].filter(Boolean).join(' - ');
    out.push({ id, code, name, displayName: display, isCurrent: r.isCurrent === true });
  }
  return out;
}

/**
 * Khách sạn CHỌN SẴN ở ô lọc lúc mở màn (A-88): khách sạn đánh dấu `isCurrent` (của vai trò); không có mà danh sách chỉ MỘT mục ⇒ mục đó; còn lại ⇒ null (để máy chủ dùng khách sạn của vai trò).
 * Tham số: `hotels` danh sách đã đọc. Trả về: Id khách sạn hoặc null.
 */
export function initialHotelId(hotels: readonly HotelOptionDTO[]): number | null {
  const current = hotels.find((h) => h.isCurrent);
  if (current) return current.id;
  return hotels.length === 1 ? hotels[0].id : null;
}

/** Giá trị ô chọn Khách sạn → Id số dương hoặc null ('' của mục «tất cả» / chuỗi lạ ⇒ null). Tham số: `v` giá trị ô chọn phát ra. Trả về: Id hoặc null. */
export function hotelIdOrNull(v: unknown): number | null {
  const n = numOrNull(v);
  return n !== null && n > 0 ? n : null;
}

/**
 * Thân SaveBinding từ giá trị hộp Gán / Đổi: `hotelId` là LỰA CHỌN (khoá, lấy từ ô lọc); `bindingCode` cắt khoảng trắng; `serviceId` chỉ nhận số dương (trống ⇒ null ⇒ máy chủ báo REQUIRED, KHÔNG mặc định).
 * Mọi khoá luôn có mặt (null tường minh). Tham số: `hotelId`, `bindingCode`, `serviceId` giá trị thô. Trả về: lệnh.
 */
export function buildSavePayload(hotelId: unknown, bindingCode: unknown, serviceId: unknown, expectedServiceId: number | null = null): SaveHotelServiceBindingPayload {
  const sid = numOrNull(serviceId);
  return { hotelId: hotelIdOrNull(hotelId), bindingCode: typeof bindingCode === 'string' ? bindingCode.trim() : '', serviceId: sid !== null && sid > 0 ? sid : null, expectedServiceId: hotelIdOrNull(expectedServiceId) };
}

/**
 * Dịch vụ ĐANG THẤY của một dòng (A-142, decisions #5): dòng đã gán ⇒ Id dịch vụ (số dương); dòng «Chưa gán» / dữ liệu lạ ⇒ null. Đây là giá trị gửi ở `expectedServiceId` của Gán / Đổi / Bỏ gán.
 * Tham số: `row` dòng của lưới (có thể null). Trả về: Id hoặc null.
 */
export function expectedServiceIdOf(row: Pick<HotelServiceBindingDTO, 'isAssigned' | 'serviceId'> | null | undefined): number | null {
  return row?.isAssigned === true ? hotelIdOrNull(row.serviceId) : null;
}

/**
 * Tham số query của Bỏ gán: `hotelId` (lựa chọn, CHỤP lúc bấm — không phải khách sạn đang chọn lúc gửi) + `expectedServiceId`; khoá null bị BỎ (không gửi «null» thành chữ). Tham số: giá trị thô. Trả về: bản ghi query.
 */
export function deleteParamsOf(hotelId: unknown, expectedServiceId: unknown): DeleteHotelServiceBindingParams {
  const out: DeleteHotelServiceBindingParams = {};
  const h = hotelIdOrNull(hotelId);
  const e = hotelIdOrNull(expectedServiceId);
  if (h !== null) out.hotelId = h;
  if (e !== null) out.expectedServiceId = e;
  return out;
}

/** Phong bì ghi là ERR-STATE «dòng đã được người khác thay đổi» (trường `ExpectedServiceId`, không phân biệt hoa / thường). Tham số: `m` kết quả đã chuẩn hoá của adapter. Trả về: true ⇒ nạp lại bảng, KHÔNG đặt lỗi dưới ô. */
export function isStaleBindingReply(m: { ok: boolean; field?: string | null } | null | undefined): boolean {
  return !!m && !m.ok && (m.field ?? '').toLowerCase() === STALE_BINDING_FIELD.toLowerCase();
}

/**
 * Ngữ cảnh đổi (`onContextChanged`, sự kiện `account`) — khuôn Floor (A-140 C7, lessons #25): cùng đơn vị ⇒ `reload` (tải lại bảng, GIỮ khách sạn đang chọn); đơn vị khác ⇒ `reset` (khách sạn khác: tăng lượt, bỏ `hotelId` cũ — Id cũ ngoài tập được phép ⇒ 403 đá /error —,
 * nạp LẠI danh sách khách sạn rồi tải bảng của khách sạn mới); sự kiện khác ⇒ `ignore`. Tham số: `kind` loại sự kiện; `loadedDepartment` đơn vị ứng với dữ liệu đang hiện; `currentDepartment` đơn vị hiện tại. Trả về: việc cần làm.
 */
export function contextChangeAction(kind: unknown, loadedDepartment: number | null | undefined, currentDepartment: number | null | undefined): 'ignore' | 'reload' | 'reset' {
  if (kind !== 'account') return 'ignore';
  return (loadedDepartment ?? 0) === (currentDepartment ?? 0) ? 'reload' : 'reset';
}

/**
 * Hộp Gán / Đổi đang mở mà ngữ cảnh đổi: có KHOÁ hộp NGAY lượt này không (A-145, khuôn room-connection-pick — lessons #25). Chỉ sự kiện `account` mà đơn vị KHÁC lúc mở hộp (khách sạn THẬT SỰ đổi, cùng
 * nghĩa `sameHotel`: null = 0) và hộp CHƯA khoá ⇒ true (bật `hotelChanged`: ô chọn Dịch vụ khoá + ngừng gọi SearchEligibleServices với khách sạn cũ — tránh 403 ⇒ /error + sự kiện bảo mật giả —, footer chỉ còn Đóng, báo MỘT lần).
 * Làm mới tài khoản cùng đơn vị, sự kiện khác, hoặc đã khoá ⇒ false. Tham số: `kind` loại sự kiện; `locked` hộp đã khoá chưa; `openedDepartment` đơn vị lúc mở hộp; `currentDepartment` đơn vị hiện tại. Không tác dụng phụ.
 */
export function dialogShouldLock(kind: unknown, locked: boolean, openedDepartment: number | null | undefined, currentDepartment: number | null | undefined): boolean {
  return kind === 'account' && !locked && (openedDepartment ?? 0) !== (currentDepartment ?? 0);
}

/**
 * Áp danh sách khách sạn (SearchHotels) về muộn: chỉ áp khi còn ĐÚNG lượt khách sạn lúc gọi (đổi khách sạn giữa chừng ⇒ bỏ, không chọn sẵn Id của khách sạn cũ); áp ⇒ giữ `hotelId` người dùng đã chọn, chưa chọn ⇒ `initialHotelId`.
 * SearchHotels lỗi ⇒ `list` rỗng ⇒ `hotelId` giữ nguyên (null = khách sạn của vai trò — máy chủ tự suy), KHÔNG rơi về Id cũ. Tham số: `startTurn` / `currentTurn` lượt; `currentHotelId` ô lọc hiện tại; `list` danh sách. Trả về: `null` = bỏ; ngược lại trạng thái mới.
 */
export function acceptHotels(startTurn: number, currentTurn: number, currentHotelId: number | null, list: readonly HotelOptionDTO[]): { hotels: HotelOptionDTO[]; hotelId: number | null } | null {
  if (startTurn !== currentTurn) return null;
  return { hotels: [...list], hotelId: currentHotelId ?? initialHotelId(list) };
}

/**
 * Danh sách dịch vụ ĐỦ ĐIỀU KIỆN từ phần `data` của SearchEligibleServices: phần tử không phải đối tượng / thiếu `id` số dương bị bỏ; trùng `id` giữ một; Giá · Thuế · Phí thiếu ⇒ 0, IsNET thiếu ⇒ false.
 * `displayName` thiếu ⇒ «Mã - Tên». Tham số: `payload` giá trị bất kỳ. Trả về: mảng mục (rỗng khi lạ).
 */
export function eligibleOptionsOf(payload: unknown): EligibleServiceOptionDTO[] {
  if (!Array.isArray(payload)) return [];
  const seen = new Set<number>();
  const out: EligibleServiceOptionDTO[] = [];
  for (const row of payload) {
    if (row === null || typeof row !== 'object') continue;
    const r = row as Partial<EligibleServiceOptionDTO>;
    const id = numOrNull(r.id);
    if (id === null || id <= 0 || seen.has(id)) continue;
    seen.add(id);
    const code = typeof r.code === 'string' ? r.code : '';
    const name = typeof r.name === 'string' ? r.name : '';
    out.push({
      id, code, name,
      displayName: typeof r.displayName === 'string' && r.displayName.trim() ? r.displayName : [code, name].filter(Boolean).join(' - '),
      serviceTypeName: typeof r.serviceTypeName === 'string' ? r.serviceTypeName : '',
      price: numOrNull(r.price) ?? 0, taxRate: numOrNull(r.taxRate) ?? 0, serviceCharge: numOrNull(r.serviceCharge) ?? 0, isNET: r.isNET === true,
    });
  }
  return out;
}

/** Bốn giá trị xem trước (R-02-12-13) của dịch vụ đã chọn ở hộp Gán / Đổi. */
export interface ServicePreview { price: number; taxRate: number; serviceCharge: number; isNET: boolean; }

/**
 * Giá · Thuế · Phí · IsNET để XEM TRƯỚC của dịch vụ đang chọn: tìm trong danh sách đủ điều kiện theo `serviceId`; không có (vd dịch vụ đang gán nhưng danh sách tìm không trả) ⇒ dùng chính dòng đang Đổi nếu khớp Id;
 * còn lại ⇒ null (khối xem trước ẩn). Tham số: `serviceId` dịch vụ đang chọn; `options` danh sách đủ điều kiện; `current` dòng đang Đổi (null khi Gán). Trả về: bản xem trước hoặc null.
 */
export function previewOf(serviceId: unknown, options: readonly EligibleServiceOptionDTO[], current: Pick<HotelServiceBindingDTO, 'serviceId' | 'price' | 'taxRate' | 'serviceCharge' | 'isNET'> | null): ServicePreview | null {
  const id = numOrNull(serviceId);
  if (id === null || id <= 0) return null;
  const hit = options.find((o) => o.id === id);
  if (hit) return { price: hit.price, taxRate: hit.taxRate, serviceCharge: hit.serviceCharge, isNET: hit.isNET };
  if (current && numOrNull(current.serviceId) === id) {
    return { price: current.price ?? 0, taxRate: current.taxRate ?? 0, serviceCharge: current.serviceCharge ?? 0, isNET: current.isNET === true };
  }
  return null;
}

/** Chữ FE (đã dịch) cho sáu dòng: ý nghĩa + hậu quả theo từng mã (`meaning` / `consequence` do nơi gọi tra từ i18n) và hai nhãn cố định. */
export interface BindingTexts {
  meaning: (code: string) => string;
  consequence: (code: string) => string;
  unassigned: string;
  required: string;
}

/**
 * Gắn chữ FE vào MỖI dòng của bảng (sửa tại chỗ): `meaning` = ý nghĩa của mã; dòng CHƯA gán ⇒ `unassignedLabel` («Chưa gán»), `consequence` = câu hậu quả khi thiếu mã (R-02-12-12) và — riêng ROOM_DAY — `requiredLabel`
 * («Bắt buộc để qua kiểm tra sẵn sàng», R-02-12-11); dòng đã gán ⇒ ba trường đó rỗng. Mọi dòng: `taxRateText` / `serviceChargeText` = Thuế / Phí theo định dạng Việt Nam «10,5» (dòng chưa gán ⇒ rỗng). Mã lạ (ngoài sáu mã) ⇒ `meaning` rỗng, không hậu quả. Tham số: `rows` các dòng vừa tải; `texts` chữ đã dịch. Trả về: chính `rows`.
 */
export function withBindingTexts(rows: HotelServiceBindingDTO[], texts: BindingTexts): HotelServiceBindingDTO[] {
  for (const row of rows) {
    const known = isBindingCode(row.bindingCode);
    row.meaning = known ? texts.meaning(row.bindingCode) : '';
    const missing = known && !row.isAssigned;
    row.unassignedLabel = missing ? texts.unassigned : '';
    row.consequence = missing ? texts.consequence(row.bindingCode) : '';
    row.requiredLabel = missing && row.bindingCode === BINDING_REQUIRED_CODE ? texts.required : '';
    row.taxRateText = formatVnNumber(row.taxRate);
    row.serviceChargeText = formatVnNumber(row.serviceCharge);
  }
  return rows;
}
