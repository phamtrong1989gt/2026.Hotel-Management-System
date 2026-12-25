// reservation.ui.util.ts — hàm THUẦN cho các quyết định giao diện chốt sau review Reservation 2026-12-03 (A-146, dev «chốt hết theo đề xuất»): hộp đang mở khi đổi ngữ cảnh (chốt 1),
// hộp Huỷ đã ghi phí (M3 — chốt 6), lưới theo khuôn booking-status, ô lọc 1 ký tự, mục danh mục đã Ngừng ở hộp Sửa, tra cứu đối tác / nhóm nguồn khách đang Sử dụng (chốt 2, 7),
// phân trang bảng phòng-đơn, cờ ẩn danh người đặt, cảnh báo tải lại cùng tệp nhập khách, nghe đổi giá trị ô (thay `(ngModelChange)` trên ct-field không có [ngModel]). Test: reservation-ui.test.mjs.
import { sameHotel } from '../../shared/catalog-edit-stamp.util';
import { checkKeyword, checkRange } from './reservation.util';

// ───────────────────────────── Ngữ cảnh (chốt 1) ─────────────────────────────

/** Sự kiện ngữ cảnh tối thiểu của lõi (`ContextChange`: `catalog` | `account`). */
export interface ReservationContextEvent { kind: string }

/**
 * Hộp đang mở nhận sự kiện ngữ cảnh: CHỈ `account` VÀ đơn vị hiện tại khác đơn vị LÚC MỞ (= khách sạn khác, `sameHotel`) ⇒ `lock` (giữ hộp, khoá nút ghi, báo `reservation.hotelChanged`);
 * danh mục đổi / làm mới tài khoản cùng khách sạn ⇒ `ignore` (KHÔNG đóng hộp — không mất dữ liệu đang nhập). Không tác dụng phụ.
 */
export function dialogContextReaction(change: ReservationContextEvent | null | undefined, openedDepartment: number | null | undefined, currentDepartment: number | null | undefined): 'lock' | 'ignore' {
  return change?.kind === 'account' && !sameHotel(openedDepartment, currentDepartment) ? 'lock' : 'ignore';
}

/** Đóng hộp Huỷ / NoShow: đã «Ghi phí huỷ» mà chưa huỷ ⇒ LUÔN hỏi M3 «Phí huỷ đã ghi, phòng chưa huỷ» (kể cả khi khách sạn đã đổi); còn lại đóng ngay. */
export function cancelCloseAction(feePosted: unknown): 'remind' | 'close' {
  return feePosted ? 'remind' : 'close';
}

// ───────────────────────────── Lưới (khuôn booking-status) ─────────────────────────────

/**
 * Lưới nhận sự kiện ngữ cảnh: `catalog` ⇒ `ignore` (lưới không dùng danh mục riêng); `account` cùng đơn vị ⇒ `reload` (giữ bộ lọc); `account` khác đơn vị ⇒ `reset`
 * (bỏ NGAY dòng / tổng / dải của khách sạn cũ, xoá bộ lọc, tải lại).
 */
export function gridContextAction(change: ReservationContextEvent | null | undefined, loadedDepartment: number | null | undefined, currentDepartment: number | null | undefined): 'ignore' | 'reload' | 'reset' {
  if (change?.kind !== 'account') return 'ignore';
  return sameHotel(loadedDepartment, currentDepartment) ? 'reload' : 'reset';
}

/**
 * Tham số gửi máy chủ của lưới, dựng trên BẢN SAO (KHÔNG xoá chữ người dùng đang gõ ở ô lọc): từ khoá 1 ký tự ⇒ `query` null (KHÔNG gọi API, lưới giữ nguyên — R-06-01-5);
 * từ khoá quá 100 / khoảng ngày thiếu đầu, đảo, quá 366 ngày ⇒ `query` null + `error` (khoá i18n — R-06-01-7); trống ⇒ bỏ khỏi bản sao.
 */
export function listQuery(params: Record<string, unknown>): { query: Record<string, unknown> | null; error: string | null } {
  const query: Record<string, unknown> = { ...params };
  const raw = typeof params['keyword'] === 'string' ? (params['keyword'] as string) : null;
  const word = checkKeyword(raw);
  if (word.error) return { query: null, error: 'reservation.err.keywordLong' };
  for (const key of ['arrival', 'departure']) {
    const error = checkRange(params[key + 'From'] as string | null | undefined, params[key + 'To'] as string | null | undefined);
    if (error) return { query: null, error: `reservation.err.range.${error}` };
  }

  if (word.keyword) {
    query['keyword'] = word.keyword;
  } else if ((raw ?? '').trim().length > 0) {
    return { query: null, error: null };   // đúng 1 ký tự: chưa tìm, giữ chữ ở ô lọc
  } else {
    delete query['keyword'];
  }

  return { query, error: null };
}

// ───────────────────────────── Ô chọn danh mục ─────────────────────────────

/** Mục của ô chọn; `stopped` = danh mục đã Ngừng sử dụng (ô chọn khoá mục qua `disabledField="stopped"`). */
export interface ReservationChoice { id: number; name: string; stopped?: boolean }

/**
 * Hộp Sửa đơn: giá trị HIỆN TẠI của đơn (hình thức thanh toán / nguồn đặt phòng) không có trong danh sách đang Sử dụng (đã Ngừng) ⇒ chèn mục `{tên} (Ngừng)` có `stopped = true`
 * (ô hiện đúng tên, giữ được giá trị cũ — máy chủ nhận giá trị KHÔNG đổi; mục bị khoá nên không CHỌN LẠI được sau khi đã đổi sang mục khác). Không tác dụng phụ.
 */
export function withCurrentChoice(list: readonly { id: number; name: string }[] | null | undefined, currentId: number | null | undefined, currentName: string | null | undefined, stoppedSuffix: string): ReservationChoice[] {
  const out: ReservationChoice[] = (list ?? []).map((x) => ({ id: x.id, name: x.name, stopped: false }));
  if (!currentId || out.some((x) => x.id === currentId)) return out;
  out.push({ id: currentId, name: `${currentName || '#' + currentId} ${stoppedSuffix}`.trim(), stopped: true });
  return out;
}

/** Dòng trả về của `SearchPartnerGroups` (HỢP ĐỒNG API A-146: `[{ id, code, name, status }]`; cờ `isOta` của #105 S2 đã BỎ — ĐỔI 2026-12-04 theo dev, decisions #107 mục 8). */
export interface ReservationPartnerGroupOption { id: number; code?: string | null; name?: string | null; status?: boolean | null }

/**
 * Nguồn ô chọn MỚI nhóm nguồn khách: chỉ nhóm đang Sử dụng (chốt 7: nhóm Ngừng bị chặn khi CHỌN MỚI — giá trị cũ vẫn hiện ở «Hiện tại»), bỏ trùng Id. Nhãn: `'codeName'` (mặc định)
 * «Mã · Tên»; `'name'` CHỈ tên (hộp Tạo đơn — dev chốt 2026-12-04, review #13: không hiện mã kỹ thuật «KHACH_LE»). Tên trống ⇒ mã ⇒ «—» (dev 2026-12-24, S1: không lộ Id). Mục dạng `{ id, name }`.
 */
export function partnerGroupChoices(rows: readonly ReservationPartnerGroupOption[] | null | undefined, label: 'codeName' | 'name' = 'codeName'): ReservationChoice[] {
  const seen = new Set<number>();
  const out: ReservationChoice[] = [];
  for (const r of rows ?? []) {
    if (!r?.id || r.status === false || seen.has(r.id)) continue;
    seen.add(r.id);
    const text = label === 'name' ? (r.name || r.code) : [r.code, r.name].filter((x) => !!x).join(' · ');
    out.push({ id: r.id, name: text || '—' });
  }
  return out;
}

/** Dòng trả về của `SearchPartners` (`ReservationPartnerOptionDTO`: kèm nhóm nguồn khách mặc định của đối tác). */
export interface ReservationPartnerOption { id: number; code?: string | null; name?: string | null; status?: boolean | null; partnerGroupId?: number | null; partnerGroupName?: string | null }

/**
 * Danh sách BAN ĐẦU của ô chọn đối tác (lượt nạp key rỗng khi mở hộp — ct-select-for-api của lõi chỉ tự gọi API khi đã gõ ≥ 2 ký tự, nên không truyền `[filteredOptions]` thì mở ô thấy
 * TRỐNG): bỏ đối tác Ngừng (phòng xa — đã gọi activeOnly), bỏ trùng Id, giữ nguyên dòng (cần `partnerGroupId` để tự đặt nguồn khách). Không tác dụng phụ.
 */
export function partnerChoices(rows: readonly ReservationPartnerOption[] | null | undefined): ReservationPartnerOption[] {
  const seen = new Set<number>();
  return (rows ?? []).filter((r) => {
    if (!r?.id || r.status === false || seen.has(r.id)) return false;
    seen.add(r.id);
    return true;
  });
}

// #110 A1 (B-1b): ĐÃ GỠ hằng `RESERVATION_LOOKUP` (đường TƯƠNG ĐỐI `api/main/…` cấp cho ct-select-for-api ⇒ gõ tìm đi tới máy chủ FE, luôn «Không có kết quả»).
// Ô tìm của FORM lấy URL TUYỆT ĐỐI từ getter của service (`ReservationService.partnerSearchUrl` / `partnerGroupSearchUrl` / `guestSearchUrl`); ô LỌC lưới (findSelectApi) giữ đường
// tương đối vì g-cell-find của lõi TỰ nối serverAPI.

/**
 * Tham số của SearchPartners: `partnerGroupId` (BE mới 2026-12-03 — nhóm đối tác chọn trước) CHỈ khi là Id hợp lệ (> 0) ⇒ máy chủ chỉ trả đối tác THUỘC nhóm; vắng ⇒ mọi nhóm
 * (hộp Đổi đối tác, như cũ). Thuần — service đưa thẳng vào `getHeaders`.
 */
export function partnerSearchParams(key: string, activeOnly: boolean, partnerGroupId?: number | null): { key: string; activeOnly: boolean; partnerGroupId?: number } {
  return typeof partnerGroupId === 'number' && Number.isInteger(partnerGroupId) && partnerGroupId > 0 ? { key, activeOnly, partnerGroupId } : { key, activeOnly };
}

// ───────────────────────────── «Nạp mượt» khối có nạp lại (#110 B3 / B4 — dev: «form nháy nháy rất xấu») ─────────────────────────────

/** Cách vẽ MỘT khối tính lại từ máy chủ (tác động / báo giá / tồn / kết quả lô) — xem {@link reloadView}. */
export interface ReloadView { skeleton: boolean; dim: boolean; mark: boolean }

/**
 * B2 / B3 / B4: khối CHƯA có nội dung + đang nạp ⇒ khung xương ĐÚNG CHỖ (giữ chiều cao; vô hình tới khi LoadGate.shown); ĐÃ có nội dung + đang nạp lại ⇒ GIỮ nội dung cũ (khối cảnh báo /
 * chặn đứng yên), chỉ MỜ nhẹ (`is-loading` của lõi) + dấu chờ nhỏ ở tiêu đề khối KHI chờ quá 250 ms (`shown` của LoadGate) — không xoá trắng rồi vẽ lại, không thay khối bằng một dòng
 * «Đang tải». `pending` / `shown` = LoadGate.pending / .shown. Thuần.
 */
export function reloadView(pending: boolean, shown: boolean, hasContent: boolean): ReloadView {
  return { skeleton: pending && !hasContent, dim: pending && hasContent && shown, mark: pending && shown };
}

/** Đường dẫn tra cứu chỉ mục đang Sử dụng (HttpClient tự nối `&key=` sau dấu `?`); `base` = URL TUYỆT ĐỐI của service (#110 A1). */
export function activeOnlyUrl(base: string): string {
  return `${base}?activeOnly=true`;
}

// ───────────────────────────── Bảng phòng-đơn phân trang ─────────────────────────────

/** Cỡ trang bảng phòng-đơn = trần máy chủ cho SearchRooms (20 / 50 / 100); đơn tới CF-10 = 500 phòng-đơn ⇒ nhiều trang. */
export const RESERVATION_ROOM_PAGE_SIZE = 100;

/** Số trang (ít nhất 1). */
export function pageCount(total: number | null | undefined, size: number): number {
  return Math.max(1, Math.ceil(Math.max(Number(total) || 0, 0) / Math.max(size, 1)));
}

/** Gộp các dòng phòng-đơn đã thấy (mọi trang đã mở) theo Id — dòng mới đè dòng cũ — để lô / Xuất xét đủ phòng-đơn đã chọn ở trang khác. */
export function rememberRooms<T extends { id: number }>(known: ReadonlyMap<number, T>, rows: readonly T[]): Map<number, T> {
  const next = new Map(known);
  for (const row of rows) next.set(row.id, row);
  return next;
}

// ───────────────────────────── Ẩn danh người đặt ─────────────────────────────

/** Chữ thay thế của dữ liệu đã ẩn danh (ComplaintRules.Anonymized / F-03 ẩn danh khách) — CHỈ dùng khi máy chủ chưa trả cờ `ordererAnonymized`. */
export const RESERVATION_ANONYMIZED_TEXT = 'ĐÃ ẨN DANH';

/**
 * Được điền sẵn thông tin người đặt vào form khách mới (R-06-09-14) không: máy chủ trả cờ `ordererAnonymized` ⇒ theo cờ; CHƯA có cờ (GetById chưa trả — báo BE-A) ⇒ lùi về so chữ
 * thay thế (một chỗ duy nhất, có test). Không có đơn ⇒ false.
 */
export function ordererPrefillAllowed(dto: { ordererFullName?: string | null; ordererAnonymized?: boolean | null } | null | undefined): boolean {
  if (!dto) return false;
  if (typeof dto.ordererAnonymized === 'boolean') return !dto.ordererAnonymized;
  return dto.ordererFullName !== RESERVATION_ANONYMIZED_TEXT;
}

// ───────────────────────────── Nhập danh sách khách ─────────────────────────────

/** Chữ ký nhận diện «cùng tệp» (tên + dung lượng + lần sửa cuối) — không đọc nội dung tệp. */
export function importSignature(file: { name: string; size: number; lastModified?: number | null }): string {
  return `${file.name.trim().toLowerCase()}|${file.size}|${file.lastModified ?? 0}`;
}

/** Tệp này đã được Áp dụng cho đơn này trong phiên làm việc hiện tại ⇒ cảnh báo «tải lại cùng tệp tạo hồ sơ khách lần hai» (chốt 7). */
export function importAlreadyApplied(store: ReadonlyMap<number, ReadonlySet<string>>, reservationId: number, signature: string): boolean {
  return store.get(reservationId)?.has(signature) ?? false;
}

/** Ghi nhận tệp đã Áp dụng thành công cho đơn (bộ nhớ phiên, không lưu trình duyệt). Tác dụng phụ: sửa `store`. */
export function rememberApplied(store: Map<number, Set<string>>, reservationId: number, signature: string): void {
  const set = store.get(reservationId) ?? new Set<string>();
  set.add(signature);
  store.set(reservationId, set);
}

// ───────────────────────────── Khoá ô qua options ─────────────────────────────

/**
 * Options của ô với cờ `disabled` mới: cùng giá trị ⇒ trả CHÍNH đối tượng cũ (ct-* lõi không chạy lại, ô đang gõ không bị dựng lại); khác ⇒ đối tượng MỚI (ngOnChanges của ct-* khoá / mở control).
 * ct-* lõi đặt lại trạng thái control theo `options.disabled` lúc dựng ô và khi options đổi tham chiếu ⇒ `control.disable()` gọi tay một mình bị lõi bật lại. Thuần.
 */
export function withDisabled<T extends { disabled?: boolean } | null | undefined>(options: T, disabled: boolean): T {
  if (!options || !!options.disabled === disabled) return options;
  return { ...options, disabled } as T;
}

/**
 * Danh sách nguồn của ô chọn sau khi NẠP LẠI (Nạp mượt #110): cùng nội dung ⇒ trả CHÍNH mảng cũ (ct-field không nhận nguồn mới ⇒ ô đang chọn không bị dựng lại / chớp), khác ⇒ mảng mới.
 * So theo giá trị (JSON). Thuần.
 */
export function keepList<T>(current: readonly T[], next: readonly T[]): T[] {
  return JSON.stringify(current) === JSON.stringify(next) ? (current as T[]) : (next as T[]);
}

// ───────────────────────────── Nghe đổi giá trị ô ─────────────────────────────

/** Một nguồn giá trị (FormControl) tối thiểu. */
export interface ReservationValueSource { valueChanges: { subscribe(fn: (value: unknown) => void): { unsubscribe(): void } } }
/** Nhóm control (FormGroup) tối thiểu. */
export interface ReservationControlHost { get(name: string): ReservationValueSource | null }
/** Đăng ký có thể huỷ. */
export interface ReservationUnsubscribe { unsubscribe(): void }

/**
 * Nghe đổi giá trị các ô theo tên (thay `(ngModelChange)` đặt trên ct-field KHÔNG có [ngModel] — sự kiện đó KHÔNG BAO GIỜ phát). Ô không có ⇒ bỏ qua. Trả MỘT đăng ký gom mọi ô
 * (huỷ khi xoá dòng / khi hộp huỷ). Tác dụng phụ: subscribe.
 */
export function watchControls(host: ReservationControlHost, handlers: Record<string, (value: unknown) => void>): ReservationUnsubscribe {
  const subs: { unsubscribe(): void }[] = [];
  for (const [name, fn] of Object.entries(handlers)) {
    const source = host.get(name);
    if (source) subs.push(source.valueChanges.subscribe(fn));
  }

  return { unsubscribe: () => { for (const s of subs.splice(0)) s.unsubscribe(); } };
}
