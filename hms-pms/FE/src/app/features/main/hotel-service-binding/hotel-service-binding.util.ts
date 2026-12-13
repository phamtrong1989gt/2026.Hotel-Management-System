// hotel-service-binding.util.ts — HÀM THUẦN của màn «Gán dịch vụ cấu hình» (KHÔNG import Angular / DOM ⇒ nạp được vào `node --test`, xem scripts/tests/hotel-service-binding.util.test.mjs): đọc phản hồi dịch vụ đủ điều kiện (fail-closed:
// phần tử lạ bị bỏ), dựng thân SaveBinding, gắn chữ «Ý nghĩa» / hậu quả / nhãn «Chưa gán» cho các dòng, dựng dòng của bảng chọn dịch vụ.
// Chỉ import tương đối (`./hotel-service-binding.model`) — loader test (`_ts-loader.mjs`) từ chối import không tương đối.

import { BINDING_CODES, BINDING_PAYMENT_CODES, BINDING_REQUIRED_CODE } from './hotel-service-binding.model';
import type { DeleteHotelServiceBindingParams, EligibleServiceOptionDTO, HotelServiceBindingDTO, SaveHotelServiceBindingPayload } from './hotel-service-binding.model';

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

/** Id số dương hoặc null ('' / 0 / âm / chuỗi lạ ⇒ null). Tham số: `v` giá trị bất kỳ. Trả về: Id hoặc null. */
export function positiveIdOrNull(v: unknown): number | null {
  const n = numOrNull(v);
  return n !== null && n > 0 ? n : null;
}

/**
 * Thân SaveBinding từ giá trị hộp Gán / Đổi: `bindingCode` cắt khoảng trắng; `serviceId` chỉ nhận số dương (trống ⇒ null ⇒ máy chủ báo REQUIRED, KHÔNG mặc định). KHÔNG mang khách sạn (máy chủ suy từ vai trò).
 * Mọi khoá luôn có mặt (null tường minh). Tham số: `bindingCode`, `serviceId`, `expectedServiceId` giá trị thô. Trả về: lệnh.
 */
export function buildSavePayload(bindingCode: unknown, serviceId: unknown, expectedServiceId: number | null = null): SaveHotelServiceBindingPayload {
  return { bindingCode: typeof bindingCode === 'string' ? bindingCode.trim() : '', serviceId: positiveIdOrNull(serviceId), expectedServiceId: positiveIdOrNull(expectedServiceId) };
}

/**
 * Dịch vụ ĐANG THẤY của một dòng (A-142, decisions #5): dòng đã gán ⇒ Id dịch vụ (số dương); dòng «Chưa gán» / dữ liệu lạ ⇒ null. Đây là giá trị gửi ở `expectedServiceId` của Gán / Đổi / Bỏ gán.
 * Tham số: `row` dòng của lưới (có thể null). Trả về: Id hoặc null.
 */
export function expectedServiceIdOf(row: Pick<HotelServiceBindingDTO, 'isAssigned' | 'serviceId'> | null | undefined): number | null {
  return row?.isAssigned === true ? positiveIdOrNull(row.serviceId) : null;
}

/**
 * Tham số query của Bỏ gán: `expectedServiceId` (dịch vụ đang thấy); trống ⇒ BỎ khoá (không gửi «null» thành chữ). Tham số: giá trị thô. Trả về: bản ghi query.
 */
export function deleteParamsOf(expectedServiceId: unknown): DeleteHotelServiceBindingParams {
  const e = positiveIdOrNull(expectedServiceId);
  return e === null ? {} : { expectedServiceId: e };
}

/** Phong bì ghi là ERR-STATE «dòng đã được người khác thay đổi» (trường `ExpectedServiceId`, không phân biệt hoa / thường). Tham số: `m` kết quả đã chuẩn hoá của adapter. Trả về: true ⇒ nạp lại bảng, KHÔNG đặt lỗi dưới ô. */
export function isStaleBindingReply(m: { ok: boolean; field?: string | null } | null | undefined): boolean {
  return !!m && !m.ok && (m.field ?? '').toLowerCase() === STALE_BINDING_FIELD.toLowerCase();
}

/**
 * Ngữ cảnh đổi (`onContextChanged`, sự kiện `account`) — khuôn Floor (A-140 C7, lessons #25): cùng đơn vị ⇒ `reload` (tải lại bảng); đơn vị khác ⇒ `reset` (khách sạn khác: tăng lượt, bỏ dòng cũ rồi tải bảng của khách sạn mới); sự kiện khác ⇒ `ignore`. Tham số: `kind` loại sự kiện; `loadedDepartment` đơn vị ứng với dữ liệu đang hiện; `currentDepartment` đơn vị hiện tại. Trả về: việc cần làm.
 */
export function contextChangeAction(kind: unknown, loadedDepartment: number | null | undefined, currentDepartment: number | null | undefined): 'ignore' | 'reload' | 'reset' {
  if (kind !== 'account') return 'ignore';
  return (loadedDepartment ?? 0) === (currentDepartment ?? 0) ? 'reload' : 'reset';
}

/**
 * Hộp Gán / Đổi đang mở mà ngữ cảnh đổi: có KHOÁ hộp NGAY lượt này không (A-145, khuôn room-connection-pick — lessons #25). Chỉ sự kiện `account` mà đơn vị KHÁC lúc mở hộp (khách sạn THẬT SỰ đổi, cùng
 * nghĩa `sameHotel`: null = 0) và hộp CHƯA khoá ⇒ true (bật `hotelChanged`: nút chọn khoá, «Thử lại» ẩn — không gọi SearchEligibleServices với khách sạn cũ, tránh 403 ⇒ /error + sự kiện bảo mật giả —, footer chỉ còn Đóng, báo MỘT lần).
 * Làm mới tài khoản cùng đơn vị, sự kiện khác, hoặc đã khoá ⇒ false. Tham số: `kind` loại sự kiện; `locked` hộp đã khoá chưa; `openedDepartment` đơn vị lúc mở hộp; `currentDepartment` đơn vị hiện tại. Không tác dụng phụ.
 */
export function dialogShouldLock(kind: unknown, locked: boolean, openedDepartment: number | null | undefined, currentDepartment: number | null | undefined): boolean {
  return kind === 'account' && !locked && (openedDepartment ?? 0) !== (currentDepartment ?? 0);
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

/** Số mục tối đa máy chủ trả (SearchEligibleServices) — trả đủ chừng này thì có thể còn dịch vụ chưa thấy. */
export const CHOICE_LIMIT = 500;

/** Cách nói «Giá đã gồm thuế phí» của bảng chọn: `net` / `gross` — mọi dịch vụ giống nhau, nói MỘT lần ở tiêu đề cột; `mixed` — ghi ở từng dòng. */
export type PriceMode = 'net' | 'gross' | 'mixed';

/** Tham số: `rows` các dòng của lượt nạp đầu; `truncated` danh sách đã chạm trần (còn dịch vụ chưa thấy ⇒ không được nói chung). Trả về: cách nói; rỗng ⇒ `mixed`. */
export function priceModeOf(rows: readonly { isNET: boolean }[], truncated: boolean): PriceMode {
  if (truncated || rows.length === 0) return 'mixed';
  if (rows.every((r) => r.isNET)) return 'net';
  return rows.every((r) => !r.isNET) ? 'gross' : 'mixed';
}

/** Một dòng của bảng chọn dịch vụ ở hộp Gán / Đổi: chữ đã định dạng theo tiếng Việt + Giá · Thuế · Phí · Giá đã gồm thuế phí (R-02-12-13). */
export interface ServiceChoiceRow {
  id: number;
  /** Mã dịch vụ: KHÔNG hiện, chỉ để ô lọc khớp được. */
  code: string;
  name: string;
  /** Tên loại dịch vụ ('' khi dịch vụ đang gán không còn trong danh sách). */
  typeName: string;
  priceText: string;
  taxText: string;
  chargeText: string;
  isNET: boolean;
  /** Dịch vụ ĐANG GÁN cho mục này. */
  isCurrent: boolean;
}

/** Phần của dòng lưới cần để dựng dòng «Đang gán» khi danh sách đủ điều kiện không trả nó. */
export type CurrentBinding = Pick<HotelServiceBindingDTO, 'isAssigned' | 'serviceId' | 'serviceName' | 'price' | 'taxRate' | 'serviceCharge' | 'isNET'>;

/**
 * Dòng của bảng chọn: dịch vụ ĐANG GÁN đứng đầu (lấy từ danh sách nếu có, không thì từ chính dòng lưới — dịch vụ không còn đủ điều kiện vẫn phải thấy), rồi phần còn lại theo thứ tự máy chủ. Không trùng Id.
 * Tham số: `options` danh sách đủ điều kiện; `current` dòng lưới (null / chưa gán ⇒ không ghim). Trả về: mảng dòng MỚI.
 */
export function choiceRowsOf(options: readonly EligibleServiceOptionDTO[], current: CurrentBinding | null | undefined): ServiceChoiceRow[] {
  const currentId = current?.isAssigned ? positiveIdOrNull(current.serviceId) : null;
  const ordered: EligibleServiceOptionDTO[] = [];
  if (currentId !== null && current) {
    ordered.push(options.find((o) => o.id === currentId) ?? {
      id: currentId, code: '', name: current.serviceName, displayName: current.serviceName, serviceTypeName: '',
      price: current.price ?? 0, taxRate: current.taxRate ?? 0, serviceCharge: current.serviceCharge ?? 0, isNET: current.isNET === true,
    });
  }
  ordered.push(...options);
  const seen = new Set<number>();
  return ordered.filter((o) => (seen.has(o.id) ? false : (seen.add(o.id), true))).map((o) => ({
    id: o.id, code: o.code, name: o.name, typeName: o.serviceTypeName, priceText: formatVnNumber(o.price), taxText: formatPercent(o.taxRate), chargeText: formatPercent(o.serviceCharge), isNET: o.isNET, isCurrent: o.id === currentId,
  }));
}

/** Mục của ô lọc «Loại»: các tên loại có trong danh sách, không trùng, xếp theo tiếng Việt. Tham số: `rows` dòng của bảng. Trả về: mảng `{ id, name }` (id = tên loại). */
export function typeItemsOf(rows: readonly { typeName: string }[]): { id: string; name: string }[] {
  return [...new Set(rows.map((r) => r.typeName).filter(Boolean))].sort((a, b) => a.localeCompare(b, 'vi')).map((t) => ({ id: t, name: t }));
}

/**
 * Lọc dòng của bảng chọn theo hàng lọc: `name` = chữ gõ (khớp Tên hoặc Mã), `typeName` = loại đã chọn; ô trống ⇒ không lọc theo ô đó.
 * Tham số: `rows` mọi dòng; `find` giá trị hàng lọc; `matches` hàm so khớp chữ (màn truyền `matchVi` của lõi — không phân biệt dấu). Trả về: mảng MỚI.
 */
export function filterChoiceRows(rows: readonly ServiceChoiceRow[], find: Record<string, unknown>, matches: (fields: string[], keyword: string) => boolean): ServiceChoiceRow[] {
  const keyword = String(find['name'] ?? '').trim();
  const type = String(find['typeName'] ?? '');
  return rows.filter((r) => (type === '' || r.typeName === type) && (keyword === '' || matches([r.name, r.code], keyword)));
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
