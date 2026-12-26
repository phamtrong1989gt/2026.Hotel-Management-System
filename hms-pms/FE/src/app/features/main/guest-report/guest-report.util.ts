// guest-report.util.ts — HÀM THUẦN của module Báo cáo khách #48 (không Angular / DOM — test ở `FE/scripts/tests/guest-report-util.test.mjs`).
// Gồm: ngày `yyyy-MM-dd` ↔ Date, bộ lọc mặc định (ngày đầu tháng chứa D … D — R-15-14-6), lỗi bộ lọc theo ĐÚNG thứ tự máy chủ (`GuestReportRules.ValidateRange` rồi ô riêng: Loại ≥ 1 — R-15-18-9,
// Ca nguyên dương — R-15-18-10, ô tìm ≤ 50 — R-15-17-9, Người ghi ≤ 100 — R-15-17-10), tham số GET (tên khớp `GuestReport*Query`, danh sách nối DẤU PHẨY «1,2» — A-131), thân Xuất / In ĐỦ 17 trường
// (lessons #13), khoá Xem / Xuất / In, câu vượt trần (dải g-note), lật trang F-15-19 bằng danh sách mã đơn (R-15-19-29), dừng sau `await` khi đổi khách sạn (lessons #25), quyền FAIL-CLOSED (RD-75).

import {
  GUEST_REPORT_KEYWORD_MAX, GUEST_REPORT_KIND, GUEST_REPORT_MAX_DAYS, GUEST_REPORT_MAX_SHIFT, GUEST_REPORT_MAX_USERS, GUEST_REPORT_ORDER_BATCH, PAYMENT_KINDS,
  GuestReportContextDTO, GuestReportFilter, GuestReportKind, GuestReportOptionDTO, GuestReportOrderRowDTO, GuestReportOutputCommand, GuestReportUserDTO,
} from './guest-report.model';

/** Lỗi bộ lọc (mã chung C15 + riêng — cùng thứ tự kiểm của máy chủ). */
export type GuestReportFilterError = 'DATE_REQUIRED' | 'DATE_ORDER' | 'DATE_AFTER_SYSTEM' | 'RANGE_TOO_LONG' | 'KIND_REQUIRED' | 'SHIFT_INVALID' | 'KEYWORD_TOO_LONG' | 'TOO_MANY_USERS';

/** Lý do khoá nút Xem. */
export type GuestReportViewBlock = 'noRole' | 'loadingContext' | 'noContext' | 'noSystemDate' | 'filter' | 'running';

/** Lý do khoá Xuất / In. */
export type GuestReportOutputBlock = 'notViewed' | 'failed' | 'running' | 'changed';

const DAY_RE = /^(\d{4})-(\d{2})-(\d{2})/;
const MS_PER_DAY = 86_400_000;

/** Hàm làm gì: Date (ô `ct-date`) / chuỗi ISO ⇒ `yyyy-MM-dd` theo NGÀY ĐỊA PHƯƠNG; trống / sai ⇒ null. Tác dụng phụ: không. */
export function toDateOnly(value: unknown): string | null {
  if (value instanceof Date) {
    if (Number.isNaN(value.getTime())) return null;
    const p = (n: number) => String(n).padStart(2, '0');
    return `${value.getFullYear()}-${p(value.getMonth() + 1)}-${p(value.getDate())}`;
  }
  if (typeof value === 'string') {
    const m = DAY_RE.exec(value.trim());
    return m ? `${m[1]}-${m[2]}-${m[3]}` : null;
  }
  return null;
}

/** Hàm làm gì: `yyyy-MM-dd` ⇒ Date 00:00 địa phương (cho `ct-date-range`); trống / sai ⇒ null. */
export function dateOnlyToDate(day: string | null | undefined): Date | null {
  const m = day ? DAY_RE.exec(day) : null;
  return m ? new Date(+m[1], +m[2] - 1, +m[3]) : null;
}

/** Hàm làm gì: `yyyy-MM-dd` (hoặc ISO) ⇒ «dd/MM/yyyy»; trống ⇒ ''. */
export function formatDmy(day: string | null | undefined): string {
  const d = toDateOnly(day);
  return d ? `${d.slice(8, 10)}/${d.slice(5, 7)}/${d.slice(0, 4)}` : '';
}

/** Hàm làm gì: số ngày lịch của [from, to] tính CẢ hai đầu; ngày sai ⇒ 0. */
export function rangeDays(from: string | null, to: string | null): number {
  const a = from ? DAY_RE.exec(from) : null;
  const b = to ? DAY_RE.exec(to) : null;
  if (!a || !b) return 0;
  return Math.round((Date.UTC(+b[1], +b[2] - 1, +b[3]) - Date.UTC(+a[1], +a[2] - 1, +a[3])) / MS_PER_DAY) + 1;
}

/** Hàm làm gì: bộ lọc rỗng (danh sách trống = mọi giá trị; Loại thanh toán = cả bốn — R-15-18-9; Tính theo / Xem theo / Trạng thái đơn = 0). */
export function emptyFilter(): GuestReportFilter {
  return {
    fromDate: null, toDate: null, viewMode: 0, basisMode: 0, roomTypeIds: [], serviceTypeIds: [], serviceIds: [], createdUserIds: [], paymentKinds: [...PAYMENT_KINDS], partnerIds: [],
    keyword: '', roomCode: '', shiftId: null, unassignedShiftOnly: false, includeCancelled: false, orderStatus: 0,
  };
}

/** Hàm làm gì: bộ lọc mặc định theo ngữ cảnh: Từ = ngày đầu tháng chứa D, Đến = D (R-15-14-6 … R-15-19-6); chưa có D ⇒ ngày trống. Tham số `_kind` giữ chỗ cho báo cáo có mặc định riêng. */
export function defaultFilter(_kind: GuestReportKind, ctx: GuestReportContextDTO | null): GuestReportFilter {
  const f = emptyFilter();
  const d = toDateOnly(ctx?.systemDate);
  f.toDate = d;
  f.fromDate = toDateOnly(ctx?.monthStart) ?? (d ? `${d.slice(0, 8)}01` : null);
  return f;
}

/** Hàm làm gì: bộ lọc MỘT ngày cho liên kết từ Dashboard (`?date=`). Tham số: `filter` — bộ lọc đang có; `day` — chữ trên URL. Trả về: bộ lọc mới, hoặc null khi trống / không phải ngày lịch thật (`2026-02-30`). Tác dụng phụ: không. */
export function dayRangeFilter(filter: GuestReportFilter, day: string | null): GuestReportFilter | null {
  if (!day || !/^\d{4}-\d{2}-\d{2}$/.test(day)) return null;
  const parsed = new Date(`${day}T00:00:00Z`);
  if (Number.isNaN(parsed.getTime()) || parsed.toISOString().slice(0, 10) !== day) return null;
  return { ...filter, fromDate: day, toDate: day };
}

/** Hàm làm gì: lỗi khoảng ngày theo ĐÚNG thứ tự `GuestReportRules.ValidateRange` (trống → thứ tự → quá D → quá 366 ngày). */
export function rangeError(from: string | null, to: string | null, systemDate: string | null): GuestReportFilterError | null {
  if (!from || !to) return 'DATE_REQUIRED';
  if (from > to) return 'DATE_ORDER';
  if (systemDate && to > systemDate) return 'DATE_AFTER_SYSTEM';
  return rangeDays(from, to) > GUEST_REPORT_MAX_DAYS ? 'RANGE_TOO_LONG' : null;
}

/** Hàm làm gì: mã ca hợp lệ (số nguyên dương ≤ 2.147.483.647 — R-15-18-10). Trống ⇒ hợp lệ (không lọc). */
export function shiftValid(shiftId: number | null | undefined): boolean {
  return shiftId === null || shiftId === undefined || (Number.isInteger(shiftId) && shiftId > 0 && shiftId <= GUEST_REPORT_MAX_SHIFT);
}

/**
 * Hàm làm gì: lỗi bộ lọc đang chỉnh của một báo cáo (chặn Xem — lỗi hiện dưới hàng lọc): khoảng ngày trước; sau đó ô riêng theo báo cáo — F-15-17 ô tìm ≤ 50 · Người ghi ≤ 100; F-15-18 Loại ≥ 1 · Ca nguyên dương
 * (khi không bật «Chỉ không gắn ca») · ô tìm ≤ 50; F-15-19 Số phòng ≤ 50. Trả về: mã lỗi hoặc null. Tác dụng phụ: không.
 */
export function filterError(kind: GuestReportKind, f: GuestReportFilter, systemDate: string | null): GuestReportFilterError | null {
  const range = rangeError(f.fromDate, f.toDate, systemDate);
  if (range) return range;
  const tooLong = (s: string) => s.trim().length > GUEST_REPORT_KEYWORD_MAX;
  switch (kind) {
    case GUEST_REPORT_KIND.ServiceUsage:
      if (tooLong(f.keyword)) return 'KEYWORD_TOO_LONG';
      return f.createdUserIds.length > GUEST_REPORT_MAX_USERS ? 'TOO_MANY_USERS' : null;
    case GUEST_REPORT_KIND.GuestPayments:
      if (f.paymentKinds.length === 0) return 'KIND_REQUIRED';
      if (!f.unassignedShiftOnly && !shiftValid(f.shiftId)) return 'SHIFT_INVALID';
      return tooLong(f.keyword) ? 'KEYWORD_TOO_LONG' : null;
    case GUEST_REPORT_KIND.Orders:
      return tooLong(f.roomCode) ? 'KEYWORD_TOO_LONG' : null;
    default:
      return null;
  }
}

/** Hàm làm gì: lý do khoá Xem (không quyền Index, chưa nạp ngữ cảnh, khách sạn chưa có ngày hệ thống, bộ lọc lỗi, đang chạy); null = Xem được. */
export function viewBlock(state: {
  hasIndex: boolean; contextState: 'loading' | 'ready' | 'failed'; ctx: GuestReportContextDTO | null; filterError: GuestReportFilterError | null; running: boolean;
}): GuestReportViewBlock | null {
  if (!state.hasIndex) return 'noRole';
  if (state.contextState === 'loading') return 'loadingContext';
  if (state.contextState === 'failed' || !state.ctx) return 'noContext';
  if (!state.ctx.systemDate) return 'noSystemDate';
  if (state.filterError) return 'filter';
  if (state.running) return 'running';
  return null;
}

/** Hàm làm gì: lý do khoá Xuất / In: chưa chạy, lần chạy gần nhất lỗi, đang xử lý. Bảng rỗng KHÔNG khoá. */
export function outputBlock(viewed: boolean, failed: boolean, running: boolean, filterChanged = false): GuestReportOutputBlock | null {
  if (!viewed) return 'notViewed';
  if (failed) return 'failed';
  if (running) return 'running';
  if (filterChanged) return 'changed';
  return null;
}

/**
 * Hàm làm gì: bộ lọc đang chỉnh có KHÁC bộ lọc của lần Xem gần nhất không (review UX 2026-12-24 S8) — khác ⇒ khoá Xuất / In và nhắc «bấm Xem để cập nhật», vì tệp xuất / bản in LUÔN theo bộ lọc đã Xem (lessons #14)
 * nên nếu để mở thì người dùng tưởng tệp theo ô đang thấy. So theo GIÁ TRỊ: chuỗi cắt khoảng trắng đầu / cuối, trống = null = undefined = false, mảng không phân biệt thứ tự.
 * Tham số: `applied` bộ lọc đã Xem (null ⇒ chưa Xem ⇒ không «đổi»), `current` bộ lọc đang chỉnh. Trả về: true nếu có ô khác. Tác dụng phụ: không.
 */
export function filtersDiffer(applied: object | null | undefined, current: object): boolean {
  if (!applied) return false;
  const norm = (v: unknown): string => {
    if (v == null || v === false) return '';
    if (Array.isArray(v)) return v.map(String).sort().join(',');
    return typeof v === 'string' ? v.trim() : String(v);
  };
  const a = applied as Record<string, unknown>;
  const c = current as Record<string, unknown>;
  for (const key of new Set([...Object.keys(a), ...Object.keys(c)])) {
    if (norm(a[key]) !== norm(c[key])) return true;
  }
  return false;
}


/** Ghi một giá trị vào tham số GET (null / chuỗi trống ⇒ không gửi). */
function put(q: Record<string, unknown>, key: string, value: unknown): void {
  if (value === null || value === undefined) return;
  if (typeof value === 'string' && value.trim() === '') return;
  q[key] = typeof value === 'string' ? value.trim() : value;
}

/** Ghi một danh sách số vào tham số GET dạng «1,2» (binder dấu phẩy của BE — A-131 mục 1); rỗng ⇒ không gửi. */
function putIds(q: Record<string, unknown>, key: string, ids: readonly number[]): void {
  if (ids.length > 0) q[key] = ids.join(',');
}

/**
 * Hàm làm gì: tham số GET của endpoint đọc chính một báo cáo (tên khớp thuộc tính `GuestReport*Query` của BE) + phân trang + mốc đọc (lật trang F-15-17 / F-15-18).
 * Trả về: bản đồ tham số. Tác dụng phụ: không.
 */
export function buildQuery(kind: GuestReportKind, f: GuestReportFilter, pageIndex: number, pageSize: number, readMark: number | null = null): Record<string, unknown> {
  const q: Record<string, unknown> = { pageIndex, pageSize };
  put(q, 'fromDate', f.fromDate);
  put(q, 'toDate', f.toDate);
  switch (kind) {
    case GUEST_REPORT_KIND.GuestsByNationality:
      q['viewMode'] = f.viewMode;
      break;
    case GUEST_REPORT_KIND.CancelNoShow:
      q['viewMode'] = f.viewMode;
      q['basisMode'] = f.basisMode;
      putIds(q, 'roomTypeIds', f.roomTypeIds);
      break;
    case GUEST_REPORT_KIND.StayLength:
      putIds(q, 'roomTypeIds', f.roomTypeIds);
      break;
    case GUEST_REPORT_KIND.ServiceUsage:
      putIds(q, 'serviceTypeIds', f.serviceTypeIds);
      putIds(q, 'serviceIds', f.serviceIds);
      putIds(q, 'createdUserIds', f.createdUserIds);
      put(q, 'keyword', f.keyword);
      q['includeCancelled'] = f.includeCancelled;
      put(q, 'readMark', readMark);
      break;
    case GUEST_REPORT_KIND.GuestPayments:
      putIds(q, 'serviceIds', f.serviceIds);
      q['paymentKinds'] = f.paymentKinds.join(',');   // rỗng ⇒ "" ⇒ máy chủ KIND_REQUIRED (không lặng lẽ thành «mọi loại»)
      if (f.unassignedShiftOnly) q['unassignedShiftOnly'] = true;
      else put(q, 'shiftId', f.shiftId);
      put(q, 'keyword', f.keyword);
      q['includeCancelled'] = f.includeCancelled;
      put(q, 'readMark', readMark);
      break;
    case GUEST_REPORT_KIND.Orders:
      q['basisMode'] = f.basisMode;
      q['orderStatus'] = f.orderStatus;
      putIds(q, 'partnerIds', f.partnerIds);
      put(q, 'roomCode', f.roomCode);
      break;
  }
  return q;
}

/** Hàm làm gì: thân lệnh Xuất / In ĐỦ 17 trường (lessons #13): ô của báo cáo đang xem lấy từ bộ lọc ĐÃ ÁP; ô của báo cáo khác về giá trị trung tính. */
export function buildOutputCommand(kind: GuestReportKind, f: GuestReportFilter): GuestReportOutputCommand {
  const K = GUEST_REPORT_KIND;
  const usage = kind === K.ServiceUsage;
  const pay = kind === K.GuestPayments;
  const trim = (s: string) => (s.trim() === '' ? null : s.trim());
  return {
    report: kind,
    fromDate: f.fromDate,
    toDate: f.toDate,
    viewMode: kind === K.GuestsByNationality || kind === K.CancelNoShow ? f.viewMode : 0,
    basisMode: kind === K.CancelNoShow || kind === K.Orders ? f.basisMode : 0,
    roomTypeIds: kind === K.CancelNoShow || kind === K.StayLength ? [...f.roomTypeIds] : [],
    serviceTypeIds: usage ? [...f.serviceTypeIds] : [],
    serviceIds: usage || pay ? [...f.serviceIds] : [],
    createdUserIds: usage ? [...f.createdUserIds] : [],
    paymentKinds: pay ? [...f.paymentKinds] : [...PAYMENT_KINDS],
    partnerIds: kind === K.Orders ? [...f.partnerIds] : [],
    keyword: usage || pay ? trim(f.keyword) : null,
    roomCode: kind === K.Orders ? trim(f.roomCode) : null,
    shiftId: pay && !f.unassignedShiftOnly ? f.shiftId : null,
    unassignedShiftOnly: pay ? f.unassignedShiftOnly : false,
    includeCancelled: usage || pay ? f.includeCancelled : false,
    orderStatus: kind === K.Orders ? f.orderStatus : 0,
  };
}

/** Hàm làm gì: mã đơn của MỘT trang từ danh sách đã sắp của lần Xem (R-15-19-29; ≤ 100 mã). Trang ngoài phạm vi ⇒ []. */
export function orderPageIds(orderIds: readonly number[], pageIndex: number, pageSize: number): number[] {
  const size = Math.min(Math.max(1, Math.trunc(pageSize) || 1), GUEST_REPORT_ORDER_BATCH);
  const start = (Math.max(1, Math.trunc(pageIndex) || 1) - 1) * size;
  return orderIds.slice(start, start + size);
}

/** Hàm làm gì: nút mở hộp chi tiết đơn bấm được không (quyền Detail + đơn có giao dịch — R-15-19-30). */
export function canOpenOrder(row: GuestReportOrderRowDTO | null | undefined, hasDetail: boolean): boolean {
  return hasDetail && !!row && row.reservationId > 0 && row.hasTransactions;
}

/** Hàm làm gì: câu máy chủ có phải câu VƯỢT TRẦN Xuất / In («Kết quả vượt 50.000 dòng…») ⇒ dải g-note thay toast. */
export function isLimitMessage(message: unknown): boolean {
  return typeof message === 'string' && /^Kết quả vượt [\d.,\s]+ dòng/.test(message.trim());
}

/** Hàm làm gì: chữ một số ngoài bảng: null / không hữu hạn ⇒ «—» (mẫu số 0); còn lại qua `format`. */
export function metricText(value: number | null | undefined, format: (n: number) => string): string {
  return typeof value === 'number' && Number.isFinite(value) ? format(value) : '—';
}

/** Hàm làm gì: tên hiển thị của người dùng lõi; không có ⇒ mã / ''. */
export function userText(user: GuestReportUserDTO | null | undefined, id?: number | null): string {
  return user?.displayName || user?.fullName || user?.userName || (id ? String(id) : '');
}

/** Hàm làm gì: phong bì danh sách của lõi (`data` / `totalRecord` / `page`) cho `BaseMainModuleComponent.searchPage`; lần chạy lỗi ⇒ danh sách rỗng. */
export function toListEnvelope<T>(page: { rows?: T[]; totalRows?: number; pageIndex?: number } | null, pageIndex: number): { status: boolean; data: T[]; totalRecord: number; page: number } {
  return { status: true, data: page?.rows ?? [], totalRecord: page?.totalRows ?? 0, page: page?.pageIndex || pageIndex };
}

/** Hàm làm gì: số thứ tự bắt đầu của trang (trang 2 × 50 ⇒ 50). */
export function sttOffset(pageIndex: number | undefined, pageSize: number | undefined): number {
  const i = Math.max(1, Math.trunc(Number(pageIndex) || 1));
  const s = Math.max(0, Math.trunc(Number(pageSize) || 0));
  return (i - 1) * s;
}

/** Hàm làm gì: lượt bất đồng bộ có phải DỪNG không (lessons #25): màn đã huỷ, khách sạn đổi, hoặc đã có lượt mới hơn. */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown, genBefore: number, genNow: number): boolean {
  return destroyed || turnBefore !== turnNow || genBefore !== genNow;
}

/** Hàm làm gì: FAIL-CLOSED quyền (RD-75) — vai trò khai controller mà thiếu hành động ⇒ khoá không ai có. Trả về: chính `roleKey`. */
export function failClosedRoleKeys<T extends Record<string, string | number>>(roleKey: T, declared: boolean, actions: readonly string[]): T {
  const keys = roleKey as Record<string, string | number>;
  if (declared) for (const a of actions) keys[a] ??= `__no-role-${a}__`;
  return roleKey;
}

/** Hàm làm gì: nhãn một mục ô lọc «Mã · Tên» kèm hậu tố Ngừng sử dụng. */
export function optionLabel(o: Pick<GuestReportOptionDTO, 'code' | 'name' | 'status'>, stoppedSuffix: string): string {
  const base = o.code && o.code !== o.name ? `${o.code} · ${o.name}` : o.name;
  return o.status === false && stoppedSuffix ? `${base} (${stoppedSuffix})` : base;
}

/** Hàm làm gì: danh sách ô chọn `{ id, name }` (giữ thứ tự máy chủ); `parentIds` ≠ rỗng ⇒ chỉ mục có cha thuộc danh sách (ô Dịch vụ theo ô Loại dịch vụ — R-15-17-8). */
export function toChoices(options: readonly GuestReportOptionDTO[] | null | undefined, stoppedSuffix: string, parentIds: readonly number[] = []): { id: number; name: string }[] {
  return (options ?? []).filter((o) => parentIds.length === 0 || (o.parentId != null && parentIds.includes(o.parentId))).map((o) => ({ id: o.id, name: optionLabel(o, stoppedSuffix) }));
}

/** Hàm làm gì: bỏ khỏi `ids` các mã không còn trong danh sách chọn (đổi ô Loại dịch vụ ⇒ bỏ dịch vụ không còn thuộc loại — R-15-17-8). */
export function keepIds(ids: readonly number[], choices: readonly { id: number }[]): number[] {
  const allowed = new Set(choices.map((c) => c.id));
  return ids.filter((id) => allowed.has(id));
}

/** Hàm làm gì: đọc danh sách số của ô chọn nhiều (mảng hoặc chuỗi «1,2»; bỏ phần tử không phải số hữu hạn). */
export function toIds(value: unknown): number[] {
  const list = Array.isArray(value) ? value : typeof value === 'string' && value.trim() !== '' ? value.split(',') : [];
  return list.map(Number).filter((n) => Number.isFinite(n));
}

/** Hàm làm gì: đọc ô số nguyên (ô Ca — chuỗi người dùng gõ); trống ⇒ null; không phải số ⇒ NaN (để `shiftValid` báo lỗi). */
export function toIntOrNull(value: unknown): number | null {
  if (value === null || value === undefined || (typeof value === 'string' && value.trim() === '')) return null;
  const n = Number(value);
  return Number.isFinite(n) ? n : Number.NaN;
}
