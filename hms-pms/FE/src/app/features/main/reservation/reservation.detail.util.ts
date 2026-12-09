// reservation.detail.util.ts — HÀM THUẦN của hộp CHI TIẾT ĐƠN thiết kế lại (ui-design-detail.md 2.2–2.8): lưới giá phòng-đơn × đêm (chọn ô / dòng / cột, nháp giá, chênh lệch,
// thân lệnh EditRoomPrices), nút chính theo trạng thái phòng-đơn, chip lọc phòng, thẻ tổng Thanh toán, nhóm dòng thời gian Lịch sử. Không Angular / DOM ⇒ test node chạy thẳng.
// Luật khoá ô do MÁY CHỦ quyết (`lockReason` của ô, `rowLockReason` của dòng — một hàm luật cho lưới và lệnh); FE chỉ đọc mã đó, không tự suy ngày / trạng thái.
import { RESERVATION_STATUS } from './reservation.model';
import { checkKeyword } from './reservation.util';
import {
  EditRoomPricesItem, EditRoomPricesPayload, PAYMENT_KIND, PRICE_LOCK, ReservationHistoryItemDTO, ReservationMoneySummaryDTO, ReservationPaymentListDTO, ReservationPriceGridCellDTO,
  ReservationPriceGridDTO, ReservationPriceGridRowDTO, ReservationRoomPriceChangeDTO,
} from './reservation.detail.model';

/** Giá nguyên đồng 0..9.999.999.999.999 (DC-11). */
export const PRICE_MAX = 9_999_999_999_999;
/** Lý do đổi giá ≤ 500 ký tự (R-06-04-17). */
export const PRICE_REASON_MAX = 500;
/** [AI-PROPOSED] Trên ngưỡng này ô sửa được KHÔNG vẽ ô nhập trong lưới (chỉ chọn ô + nhập ở bảng «Sửa giá») — giữ hộp nhẹ khi trang nhiều phòng × nhiều đêm. */
export const PRICE_INLINE_MAX = 600;
/** Cỡ trang lưới phòng-đơn (máy chủ chỉ nhận 20 / 50 / 100 — B1). */
export const DETAIL_PAGE_SIZES = [20, 50, 100] as const;
export const DETAIL_PAGE_SIZE = 50;

/** Nháp giá của MỘT đêm: `manual` = giá tay (gửi giá); false = tra lại bảng giá (gửi null, máy chủ tính lại — giá hiện là giá xem trước của máy chủ). */
export interface PriceDraft { price: number; manual: boolean }
export type PriceDrafts = ReadonlyMap<string, PriceDraft>;
/** Lý do khoá (khoá i18n `reservation.price.lock.<code>` + tham số). */
export interface PriceLockText { code: string; params: Record<string, string> }

/** `yyyy-MM-dd` của một chuỗi ngày ISO; sai dạng ⇒ null. */
export function dayKey(value: string | null | undefined): string | null {
  const m = typeof value === 'string' ? /^(\d{4})-(\d{2})-(\d{2})/.exec(value.trim()) : null;
  return m ? `${m[1]}-${m[2]}-${m[3]}` : null;
}

/** `dd/MM` của ngày (tiêu đề cột, danh sách đêm). */
export function dayShort(day: string): string { return `${day.slice(8, 10)}/${day.slice(5, 7)}`; }

/**
 * Chữ badge «Ngày HT» DÙNG CHUNG của hộp chi tiết đơn và hộp Tạo đơn (dev chốt 2026-12-04, review Tạo đơn #7): «‹thứ ngắn› dd/MM/yyyy» (vd «T3 01/12/2026»).
 * `dow` = chữ thứ theo chỉ số 0 (CN)…6 (T7) — nơi gọi dịch khoá `reservation.grid.dow.<n>`. Ngày sai / trống ⇒ null (không hiện badge). Không tác dụng phụ.
 */
export function systemDayText(value: string | null | undefined, dow: (index: number) => string): string | null {
  const day = dayKey(value);
  if (!day) return null;
  const index = new Date(Date.UTC(+day.slice(0, 4), +day.slice(5, 7) - 1, +day.slice(8, 10))).getUTCDay();
  return `${dow(index)} ${dayShort(day)}/${day.slice(0, 4)}`;
}

/** Khoá ô = `phòng-đơn|yyyy-MM-dd`. */
export function cellKey(reservationRoomId: number, day: string): string { return `${reservationRoomId}|${day}`; }

/** Tách khoá ô; sai dạng ⇒ null. */
export function parseCellKey(key: string): { reservationRoomId: number; day: string } | null {
  const [id, day] = key.split('|');
  const n = Number(id);
  return Number.isInteger(n) && n > 0 && dayKey(day) === day ? { reservationRoomId: n, day } : null;
}

/** Ô của dòng theo ngày (`yyyy-MM-dd`); đêm ngoài thời gian ở / đã cắt ⇒ undefined. */
export function cellOf(row: Pick<ReservationPriceGridRowDTO, 'cells'>, day: string): ReservationPriceGridCellDTO | undefined {
  return row.cells.find((c) => dayKey(c.date) === day);
}

/** Lý do khoá của ô (dòng khoá thắng ô); null = sửa được. Thứ tự đọc theo máy chủ — FE không tự suy. */
export function lockOf(row: Pick<ReservationPriceGridRowDTO, 'rowLockReason'>, cell: Pick<ReservationPriceGridCellDTO, 'lockReason'> | undefined): string | null {
  if (row.rowLockReason && row.rowLockReason !== PRICE_LOCK.None) return row.rowLockReason;
  if (!cell) return PRICE_LOCK.NotInStay;
  return cell.lockReason && cell.lockReason !== PRICE_LOCK.None ? cell.lockReason : null;
}

/** Câu lý do khoá (khoá i18n + tham số) — tooltip ô sọc và danh sách «Đêm không sửa được». */
export function lockText(code: string, day: string, systemDate: string | null | undefined): PriceLockText {
  const sys = dayKey(systemDate);
  return { code, params: { day: dayShort(day), date: sys ? `${sys.slice(8, 10)}/${sys.slice(5, 7)}/${sys.slice(0, 4)}` : '' } };
}

/** Giá hợp lệ để áp (nguyên đồng, 0..PRICE_MAX). */
export function priceValid(value: unknown): value is number {
  return typeof value === 'number' && Number.isInteger(value) && value >= 0 && value <= PRICE_MAX;
}

/** Mọi ô SỬA ĐƯỢC của trang (khoá ô). */
export function editableKeys(grid: Pick<ReservationPriceGridDTO, 'rows'> | null): string[] {
  const out: string[] = [];
  for (const row of grid?.rows ?? []) for (const cell of row.cells) {
    const day = dayKey(cell.date);
    if (day && lockOf(row, cell) === null) out.push(cellKey(row.reservationRoomId, day));
  }
  return out;
}

export interface PickResult { picked: Set<string>; skipped: { key: string; code: string }[] }

/** Bấm MỘT ô: ô khoá ⇒ không chọn, trả lý do; Ctrl / Shift (`additive`) ⇒ thêm / bớt; bấm thường ⇒ chỉ ô đó. */
export function pickCell(grid: Pick<ReservationPriceGridDTO, 'rows'> | null, picked: ReadonlySet<string>, key: string, additive: boolean): PickResult {
  const parsed = parseCellKey(key);
  const row = parsed ? grid?.rows.find((r) => r.reservationRoomId === parsed.reservationRoomId) : undefined;
  const code = row && parsed ? lockOf(row, cellOf(row, parsed.day)) : PRICE_LOCK.NotInStay;
  if (code !== null) return { picked: new Set(picked), skipped: [{ key, code }] };
  const next = additive ? new Set(picked) : new Set<string>();
  if (additive && next.has(key)) next.delete(key); else next.add(key);
  return { picked: next, skipped: [] };
}

/** Bấm tên phòng = mọi đêm SỬA ĐƯỢC của dòng; ô khoá tự bỏ qua và được liệt kê. */
export function pickRow(grid: Pick<ReservationPriceGridDTO, 'rows'> | null, picked: ReadonlySet<string>, reservationRoomId: number, additive: boolean): PickResult {
  const row = grid?.rows.find((r) => r.reservationRoomId === reservationRoomId);
  const next = additive ? new Set(picked) : new Set<string>();
  const skipped: { key: string; code: string }[] = [];
  if (!row) return { picked: next, skipped };
  if (row.cells.length === 0 && row.rowLockReason !== PRICE_LOCK.None) skipped.push({ key: cellKey(row.reservationRoomId, ''), code: row.rowLockReason });
  for (const cell of row.cells) {
    const day = dayKey(cell.date);
    if (!day) continue;
    const key = cellKey(row.reservationRoomId, day);
    const code = lockOf(row, cell);
    if (code === null) next.add(key); else skipped.push({ key, code });
  }
  return { picked: next, skipped };
}

/** Chọn cả CỘT (một đêm) = mọi dòng có ô sửa được của đêm đó; dòng không có đêm này bỏ qua im lặng. */
export function pickColumn(grid: Pick<ReservationPriceGridDTO, 'rows'> | null, picked: ReadonlySet<string>, day: string, additive: boolean): PickResult {
  const next = additive ? new Set(picked) : new Set<string>();
  const skipped: { key: string; code: string }[] = [];
  for (const row of grid?.rows ?? []) {
    const cell = cellOf(row, day);
    if (!cell) continue;
    const key = cellKey(row.reservationRoomId, day);
    const code = lockOf(row, cell);
    if (code === null) next.add(key); else skipped.push({ key, code });
  }
  return { picked: next, skipped };
}

/** Ô đã lưu của khoá (để so «gõ lại đúng giá cũ ⇒ bỏ nháp»). */
function savedCell(grid: Pick<ReservationPriceGridDTO, 'rows'> | null, key: string): ReservationPriceGridCellDTO | undefined {
  const parsed = parseCellKey(key);
  const row = parsed ? grid?.rows.find((r) => r.reservationRoomId === parsed.reservationRoomId) : undefined;
  return row && parsed && lockOf(row, cellOf(row, parsed.day)) === null ? cellOf(row, parsed.day) : undefined;
}

/** Đặt giá TAY cho một ô (gõ thẳng vào ô): ô khoá / giá sai ⇒ giữ nguyên; bằng đúng giá đã lưu ⇒ bỏ nháp. */
export function setCellPrice(grid: Pick<ReservationPriceGridDTO, 'rows'> | null, drafts: PriceDrafts, key: string, price: unknown): Map<string, PriceDraft> {
  const next = new Map(drafts);
  const cell = savedCell(grid, key);
  if (!cell || !priceValid(price)) return next;
  if (price === cell.price) next.delete(key); else next.set(key, { price, manual: true });
  return next;
}

/** «Áp cho n đêm»: mọi ô ĐANG CHỌN sửa được nhận giá tay; giá sai ⇒ không đổi gì. */
export function applyPrice(grid: Pick<ReservationPriceGridDTO, 'rows'> | null, drafts: PriceDrafts, picked: ReadonlySet<string>, price: unknown): Map<string, PriceDraft> {
  if (!priceValid(price)) return new Map(drafts);
  let next = new Map(drafts);
  for (const key of picked) next = setCellPrice(grid, next, key, price);
  return next;
}

/** «Tra lại bảng giá»: đặt nháp theo giá MÁY CHỦ xem trước (PreviewRoomPrices với price null); ô đã đúng bảng giá (cùng giá, không phải giá tay) ⇒ bỏ nháp. */
export function applyRateChanges(grid: Pick<ReservationPriceGridDTO, 'rows'> | null, drafts: PriceDrafts, changes: readonly ReservationRoomPriceChangeDTO[]): Map<string, PriceDraft> {
  const next = new Map(drafts);
  for (const ch of changes) {
    const day = dayKey(ch.date);
    if (!day) continue;
    const key = cellKey(ch.reservationRoomId, day);
    const cell = savedCell(grid, key);
    if (!cell || !priceValid(ch.newPrice)) continue;
    if (ch.newPrice === cell.price && !cell.isManual) next.delete(key); else next.set(key, { price: ch.newPrice, manual: false });
  }
  return next;
}

/** Thân «xem trước tra bảng giá» cho các ô đang chọn (price null — máy chủ trả giá mới / đêm thiếu giá / đêm bị loại). */
export function ratePreviewPayload(reservationId: number, grid: Pick<ReservationPriceGridDTO, 'rows'> | null, picked: ReadonlySet<string>): EditRoomPricesPayload {
  const drafts = new Map<string, PriceDraft>();
  for (const key of picked) if (savedCell(grid, key)) drafts.set(key, { price: 0, manual: false });
  return buildPricesPayload(reservationId, grid, drafts, null, null, null);
}

/** Giá đang hiện của ô (nháp thắng giá đã lưu). */
export function effectivePrice(cell: Pick<ReservationPriceGridCellDTO, 'price'>, draft: PriceDraft | undefined): number { return draft ? draft.price : cell.price; }

/** Nháp CÓ HIỆU LỰC của ô: chỉ ô sửa được (nháp còn sót ở ô đã khoá — vd vừa ghi tiền phòng — bị bỏ qua ở mọi tổng). */
function liveDraft(row: ReservationPriceGridRowDTO, cell: ReservationPriceGridCellDTO, day: string, drafts: PriceDrafts): PriceDraft | undefined {
  return lockOf(row, cell) === null ? drafts.get(cellKey(row.reservationRoomId, day)) : undefined;
}

/** Tổng dòng theo nháp (đêm hiệu lực của dòng). */
export function rowTotalWith(row: ReservationPriceGridRowDTO, drafts: PriceDrafts): number {
  let total = 0;
  for (const cell of row.cells) {
    const day = dayKey(cell.date);
    total += effectivePrice(cell, day ? liveDraft(row, cell, day, drafts) : undefined);
  }
  return row.cells.length === 0 ? row.rowTotal : total;
}

/** Hàng tổng theo nháp: tổng mỗi đêm + tổng chung của TRANG. */
export function footerWith(grid: Pick<ReservationPriceGridDTO, 'rows' | 'nights'> | null, drafts: PriceDrafts): { byDay: Record<string, number>; total: number } {
  const byDay: Record<string, number> = {};
  for (const n of grid?.nights ?? []) { const d = dayKey(n); if (d) byDay[d] = 0; }
  let total = 0;
  for (const row of grid?.rows ?? []) {
    for (const cell of row.cells) {
      const day = dayKey(cell.date);
      if (!day) continue;
      const price = effectivePrice(cell, liveDraft(row, cell, day, drafts));
      byDay[day] = (byDay[day] ?? 0) + price;
    }
    total += rowTotalWith(row, drafts);
  }
  return { byDay, total };
}

/** Tóm tắt thanh lưu: n đêm · m phòng · chênh lệch (mới − cũ) · tổng trang mới. Nháp của ô không còn sửa được bị bỏ qua. */
export function draftSummary(grid: Pick<ReservationPriceGridDTO, 'rows' | 'nights'> | null, drafts: PriceDrafts): { nights: number; rooms: number; diff: number; newTotal: number } {
  let nights = 0;
  let diff = 0;
  const rooms = new Set<number>();
  for (const [key, draft] of drafts) {
    const cell = savedCell(grid, key);
    if (!cell) continue;
    nights++;
    diff += draft.price - cell.price;
    rooms.add(parseCellKey(key)!.reservationRoomId);
  }
  return { nights, rooms: rooms.size, diff, newTotal: footerWith(grid, drafts).total };
}

/** Bỏ nháp của ô không còn trên trang / đã khoá (sau nạp lại — ERR-STATE, đã ghi tiền phòng giữa chừng). */
export function pruneDrafts(grid: Pick<ReservationPriceGridDTO, 'rows'> | null, drafts: PriceDrafts): Map<string, PriceDraft> {
  const next = new Map<string, PriceDraft>();
  for (const [key, draft] of drafts) if (savedCell(grid, key)) next.set(key, draft);
  return next;
}

/**
 * Thân EditRoomPrices / PreviewRoomPrices (MỘT lệnh cho mọi đêm): nhóm theo phòng-đơn (tăng dần), đêm tăng dần; giá tay gửi giá, tra bảng giá gửi null;
 * `expectedStatus` + `expectedUpdatedDate` lấy NGUYÊN VĂN từ lưới đã đọc; `exclude` = khoá ô máy chủ vừa báo bị loại (NIGHT_LOCKED) ⇒ không gửi lại.
 */
export function buildPricesPayload(reservationId: number, grid: Pick<ReservationPriceGridDTO, 'rows'> | null, drafts: PriceDrafts, reason: unknown, expectedDate: string | null,
  requestId: string | null, exclude: ReadonlySet<string> = new Set()): EditRoomPricesPayload {
  const byRoom = new Map<number, EditRoomPricesItem>();
  for (const key of [...drafts.keys()].sort()) {
    if (exclude.has(key) || !savedCell(grid, key)) continue;
    const { reservationRoomId, day } = parseCellKey(key)!;
    const row = grid!.rows.find((r) => r.reservationRoomId === reservationRoomId)!;
    let item = byRoom.get(reservationRoomId);
    if (!item) {
      item = { reservationRoomId, expectedStatus: row.status, expectedUpdatedDate: row.updatedDate ?? null, nights: [] };
      byRoom.set(reservationRoomId, item);
    }
    const draft = drafts.get(key)!;
    item.nights.push({ date: day, price: draft.manual ? draft.price : null });
  }
  const items = [...byRoom.values()].sort((a, b) => a.reservationRoomId - b.reservationRoomId);
  for (const item of items) item.nights.sort((a, b) => a.date.localeCompare(b.date));
  const text = typeof reason === 'string' ? reason.trim() : '';
  return { reservationId, items, reason: text === '' ? null : text, expectedDate: dayKey(expectedDate), requestId };
}

/** Lý do đổi giá: bắt buộc, ≤ 500 (R-06-04-17). */
export function priceReasonIssue(reason: unknown): 'required' | 'tooLong' | null {
  const text = typeof reason === 'string' ? reason.trim() : '';
  if (text === '') return 'required';
  return text.length > PRICE_REASON_MAX ? 'tooLong' : null;
}

/** Nút «Lưu giá» của hộp lưu: khoá theo thứ tự đổi khách sạn → đang gửi → không còn đêm để lưu → lý do. */
export function priceSaveBlock(state: { hotelChanged: boolean; busy: boolean; nights: number; reason: unknown }): 'hotelChanged' | 'busy' | 'noChange' | 'required' | 'tooLong' | null {
  if (state.hotelChanged) return 'hotelChanged';
  if (state.busy) return 'busy';
  if (state.nights <= 0) return 'noChange';
  return priceReasonIssue(state.reason);
}

/** Nút «Sửa giá» hiện khi: có quyền EditRoomPrice, đơn không chỉ xem / khách sạn không đổi, trang có ít nhất một ô sửa được. */
export function priceEditAllowed(state: { permitted: boolean; readOnly: boolean; grid: Pick<ReservationPriceGridDTO, 'rows'> | null }): boolean {
  return state.permitted && !state.readOnly && editableKeys(state.grid).length > 0;
}

// ───────────── Bảng điều khiển phòng đang chọn: MỘT nút chính theo trạng thái + ≤ 2 nút phụ + menu ⋮ (2.4.4) ─────────────

export type RoomOp = 'assign' | 'reassign' | 'checkIn' | 'checkOut' | 'move' | 'editRoom' | 'roomType' | 'cancel' | 'noShow' | 'undo' | 'folio' | 'guestNew';
/** `disabled`: thao tác HIỆN nhưng khoá, kèm lý do (tooltip) — chỉ lý do máy khách biết chắc (vòng 7). */
export interface RoomActionPlan { primary: RoomOp | null; secondary: RoomOp[]; menu: RoomOp[]; disabled: Partial<Record<RoomOp, string>> }
/** Lý do chặn một thao tác mà máy khách biết trước + thao tác GỠ chặn (nếu có, lên làm nút chính). */
export interface RoomOpBlock { reason: string; fix: RoomOp | null }

/**
 * Thao tác theo trạng thái phòng-đơn (bảng 2.4.4): chỉ giữ thao tác `can(op)` (hợp lệ theo trạng thái VÀ có quyền — nơi gọi quyết).
 * Nút chính thiếu quyền ⇒ [AI-PROPOSED] nút phụ đầu tiên lên làm chính. Cuối menu luôn «Mở Folio phòng» khi được phép.
 * Vòng 7 (dev): nút chính chọn THEO ĐIỀU KIỆN — nút chính bị chặn (`block(op)` ≠ null, vd Check-in khi chưa có khách) ⇒ nó vẫn HIỆN nhưng khoá (tooltip = lý do) ngay sau
 * nút chính, và thao tác gỡ chặn (`fix`, vd «Khách mới») lên làm nút chính; không có thao tác gỡ ⇒ [AI-PROPOSED] KHÔNG tô đặc nút nào (nút đặc làm việc khác sẽ dẫn sai).
 */
export function roomActionPlan(room: { status: number; roomId?: number | null }, can: (op: RoomOp) => boolean, block: (op: RoomOp) => RoomOpBlock | null = () => null): RoomActionPlan {
  let primary: RoomOp | null;
  let secondary: RoomOp[];
  let menu: RoomOp[];
  if (room.status === RESERVATION_STATUS.Booked && !room.roomId) {
    [primary, secondary, menu] = ['assign', ['editRoom'], ['roomType', 'cancel', 'noShow']];
  } else if (room.status === RESERVATION_STATUS.Booked) {
    [primary, secondary, menu] = ['checkIn', ['reassign', 'editRoom'], ['roomType', 'noShow', 'cancel']];
  } else if (room.status === RESERVATION_STATUS.Checkin) {
    [primary, secondary, menu] = ['checkOut', ['move', 'editRoom'], ['roomType', 'undo']];
  } else {
    [primary, secondary, menu] = ['undo', [], []];
  }
  const sec = secondary.filter((op) => can(op));
  let main = primary && can(primary) ? primary : (sec.shift() ?? null);
  const disabled: Partial<Record<RoomOp, string>> = {};
  const stop = main ? block(main) : null;
  if (main && stop) {
    disabled[main] = stop.reason;
    const fix = stop.fix && can(stop.fix) ? stop.fix : null;
    sec.unshift(main);                                    // thao tác bị chặn: HIỆN, khoá, đứng ngay sau nút chính
    const at = fix ? sec.indexOf(fix) : -1;
    if (at > 0) sec.splice(at, 1);                        // thao tác gỡ chặn đã là nút phụ ⇒ lên làm chính, không lặp
    main = fix;
  }
  const rest = menu.filter((op) => can(op) && op !== main);
  if (can('folio')) rest.push('folio');
  return { primary: main, secondary: sec.slice(0, 2), menu: [...sec.slice(2), ...rest], disabled };
}

/** Vòng 7 (dev): thứ tự kiểm chặn Check-in máy khách biết trước — CÙNG thứ tự với máy chủ (ReservationService.CheckIn.cs EvaluateCheckInAsync: tạm giữ → ngày → không khách → thiếu giấy tờ). */
export type CheckInBlockKind = 'hold' | 'date' | 'noGuest' | 'missingDoc';
/** Thao tác GỠ chặn của từng lý do (null = gỡ ở nơi khác: Sửa đơn / danh sách khách). */
export const CHECK_IN_FIX: Record<CheckInBlockKind, RoomOp | null> = { hold: null, date: null, noGuest: 'guestNew', missingDoc: null };

/**
 * Lý do chặn Check-in máy khách biết chắc: đơn tạm giữ (R-06-05 MsgHoldBlocked) · ngày nhận ≠ ngày hệ thống (MsgDateMismatch) · chưa có khách trong phòng (MsgNoGuest)
 * · khách thiếu giấy tờ (CodeMissingDocument). `presentGuests` / `missingDocs` null = chưa biết ⇒ không chặn (máy chủ vẫn kiểm lại khi bấm).
 */
export function checkInBlock(f: { isHold: boolean; checkInDay: string | null; systemDay: string | null; presentGuests: number | null; missingDocs: number | null }): CheckInBlockKind | null {
  if (f.isHold) return 'hold';
  if (f.checkInDay && f.systemDay && f.checkInDay !== f.systemDay) return 'date';
  if (f.presentGuests === 0) return 'noGuest';
  if ((f.missingDocs ?? 0) > 0) return 'missingDoc';
  return null;
}

/** Vòng 7 (dev): nút bảng điều khiển phải MỘT hàng — bề rộng nội dung của panel 340 px (trừ đệm) dành cho nút chính + nút phụ; ⋮ và khe đã trừ. */
export const PANEL_ACTION_BUDGET = 262;
/** Bề rộng ước của một g-button sm có icon (đo ảnh 1920: «Check-in» 94 px, «Xếp lại phòng» 121 px ⇒ ≈ 46 + 6,5 px/ký tự; lấy 7 px/ký tự cho an toàn). */
export function panelButtonWidth(label: string): number { return 46 + 7 * [...label].length; }

/**
 * Giữ nút phụ vừa MỘT hàng với nút chính (≤ 2 nút phụ, khe 8 px); nút không vừa ⇒ vào đầu menu ⋮ (thao tác bị khoá luôn giữ ngoài — đứng ngay sau nút chính).
 * `labelOf(op)` = nhãn đã dịch.
 */
export function fitPanelActions(plan: RoomActionPlan, labelOf: (op: RoomOp) => string, budget: number = PANEL_ACTION_BUDGET): RoomActionPlan {
  let used = plan.primary ? panelButtonWidth(labelOf(plan.primary)) : 0;
  const shown: RoomOp[] = [];
  const spill: RoomOp[] = [];
  for (const op of plan.secondary) {
    const width = panelButtonWidth(labelOf(op)) + (used > 0 ? 8 : 0);
    if (plan.disabled[op] !== undefined || (spill.length === 0 && shown.length < 2 && used + width <= budget)) { shown.push(op); used += width; } else spill.push(op);
  }
  return { ...plan, secondary: shown, menu: [...spill, ...plan.menu] };
}

/**
 * Vòng 6 (dev): các thuộc tính phòng-đơn là CỘT riêng, cùng dính trái thành một khối — bề rộng từng cột (px), theo thứ tự.
 * #111 mục 9 thêm «Số dư Folio» vào khối này; #113 (dev CHỐT 2026-12-05) CHUYỂN nó sang nhóm dính PHẢI ({@link GRID_END_COLS}) ⇒ khối trái lại 5 cột (`[stickyStart]="5"`).
 * #114b: khối trái 500 px (cột Phòng 132) ⇒ ngưỡng dính 4 cột tiền = 1154 px (còn 2 đêm trọn); 1366 (khung ~926–950, chỉ «Tổng» dính) thấy 2 đêm trọn.
 */
export const GRID_LEFT_COLS = [
  { key: 'sel', width: 40 },
  { key: 'room', width: 132 },   // #114b (dev 2026-12-06 «~120»): 84 → 132 — ô lọc cột Phòng đọc TRỌN gợi ý «Số phòng» + mã (ảnh #114: 1 ký tự; 120 đo thật còn «Số phò»); «Loại phòng» vẫn nhận phần dư
  { key: 'status', width: 128 },
  { key: 'type', width: 116 },
  { key: 'guests', width: 84 },
] as const;
/** Vị trí dính trái của cột thứ i trong khối (cộng dồn bề rộng các cột trước). */
export function leftOffset(index: number): number { return GRID_LEFT_COLS.slice(0, Math.max(0, index)).reduce((s, c) => s + c.width, 0); }
/** Bề rộng (px) của CẢ khối dính trái — một nguồn cho bề rộng bảng và vị trí tự cuộn. */
export const GRID_ROOM_WIDTH = leftOffset(GRID_LEFT_COLS.length);
export const GRID_NIGHT_WIDTH = 110;
/** #118: bề rộng (px) của cột đêm DUY NHẤT ở chế độ «hôm nay» — nhãn «Hôm nay · T3 01/12» (18 ký tự) bị cắt «…» ở 110 px (ảnh #118); chế độ «tất cả» giữ {@link GRID_NIGHT_WIDTH}. #121: 150 → 174 vì chữ đầu cột 14px (`.pms-table-m3`). */
export const GRID_TODAY_WIDTH = 174;
/** #121 (dev CHỐT 2026-12-09): cột «Nhận / Trả» (một cột hai dòng) đứng sau «Khách», NGOÀI khối dính trái ⇒ cuộn ngang cùng các đêm. */
export const GRID_TIMES_WIDTH = 116;
export const GRID_TOTAL_WIDTH = 130;
/**
 * #113 (dev CHỐT 2026-12-05): nhóm dính PHẢI theo thứ tự «Tổng → Tiền DV → Đã TT → Số dư Folio» (`[stickyEnd]="4"`) — số căn phải. «Tiền DV» / «Đã TT» 96 px đủ «100.000.000»
 * (nhóm phải rộng thêm 192 px so với #111 ⇒ vùng đêm hẹp lại — dev chấp nhận); «Số dư Folio» giữ 112 px của #111 (đủ «−22.400.000»).
 */
export const GRID_END_COLS = [
  { key: 'total', width: GRID_TOTAL_WIDTH },
  { key: 'service', width: 96 },
  { key: 'paid', width: 96 },
  { key: 'folio', width: 112 },
] as const;
/** Bề rộng (px) của CẢ nhóm dính phải (#113) — một nguồn cho bề rộng bảng, phần dư của «Loại phòng» và vị trí tự cuộn. */
export const GRID_END_WIDTH = GRID_END_COLS.reduce((s, c) => s + c.width, 0);

/** Bề rộng bảng (px) = tổng các cột — bảng fixed KHÔNG giãn theo khung (đơn 1 đêm không kéo cột đêm ra cả trăm px). `nightWidth` (#118): 110 mặc định, {@link GRID_TODAY_WIDTH} ở chế độ «hôm nay»; #121: cộng cột «Nhận / Trả». */
export function gridWidth(nights: number, nightWidth: number = GRID_NIGHT_WIDTH, times: number = GRID_TIMES_WIDTH): number { return GRID_ROOM_WIDTH + times + Math.max(0, nights) * nightWidth + GRID_END_WIDTH; }

/**
 * Số cột đêm thấy TRỌN giữa hai nhóm dính khi khung rộng `viewport` px và CHƯA cuộn ngang («Loại phòng» ở bề rộng tối thiểu, cột «Nhận / Trả» còn trên màn — #121) — số báo cáo 1366 / 1920 (#113 mục 7).
 * `end` = bề rộng nhóm dính PHẢI (mặc định cả 4 cột #113; #114 khung hẹp chỉ «Tổng» — {@link stickyEndWidth}). `times` (#121c) = bề rộng cột «Nhận / Trả» đang vẽ — 0 khi Sửa giá (cột ẩn).
 */
export function visibleNights(viewport: number, end: number = GRID_END_WIDTH, times: number = GRID_TIMES_WIDTH): number { return Math.max(0, Math.floor((viewport - GRID_ROOM_WIDTH - times - end) / GRID_NIGHT_WIDTH)); }

/** #114 (dev CHỐT 2026-12-05): khung còn thấy ít nhất chừng này đêm TRỌN khi dính cả 4 cột tiền ⇒ dính 4; ít hơn ⇒ chỉ «Tổng» dính. */
export const GRID_STICKY_MIN_NIGHTS = 2;

/**
 * #114 (dev CHỐT 2026-12-05 — tiếp #113 D2 «1366 không thấy trọn đêm nào»): số cột dính PHẢI theo bề rộng KHUNG lưới — vẫn thấy ≥ {@link GRID_STICKY_MIN_NIGHTS} đêm trọn khi dính
 * cả nhóm «Tổng → Tiền DV → Đã TT → Số dư Folio» ⇒ 4 (như #113); hẹp hơn ⇒ 1 (chỉ «Tổng», ba cột tiền cuộn cùng đêm). Ngưỡng 1270 px từ #121 (cột «Nhận / Trả»; #114b: 1154, #114: 1106) = {@link visibleNights} 2. Tác dụng phụ: không.
 * @param viewport bề rộng khung cuộn của lưới (px — `clientWidth`)
 * @returns 4 hoặc 1
 */
export function gridStickyEnd(viewport: number, times: number = GRID_TIMES_WIDTH): number {
  return visibleNights(viewport, GRID_END_WIDTH, times) >= GRID_STICKY_MIN_NIGHTS ? GRID_END_COLS.length : 1;
}

/** Bề rộng (px) của nhóm dính phải ứng với số cột dính (4 ⇒ cả nhóm {@link GRID_END_WIDTH}; 1 ⇒ chỉ «Tổng»). */
export function stickyEndWidth(count: number): number { return count >= GRID_END_COLS.length ? GRID_END_WIDTH : GRID_TOTAL_WIDTH; }

/**
 * #114: thứ tự nhóm cột CUỐI lưới theo số cột dính — dính 4: «Tổng → Tiền DV → Đã TT → Số dư Folio» (#113); dính 1: ba cột tiền ĐI TRƯỚC (cuộn cùng đêm) và «Tổng» CUỐI
 * (lõi `[stickyEnd]` dính N cột CUỐI — muốn chỉ «Tổng» dính thì «Tổng» phải đứng cuối). Thứ tự khung hẹp Tiền DV → Đã TT → Số dư Folio → Tổng: dev CHỐT #114b mục 4.
 */
export function gridEndKeys(stickyEnd: number): string[] {
  const keys = GRID_END_COLS.map((c) => c.key as string);
  return stickyEnd >= GRID_END_COLS.length ? keys : [...keys.slice(1), keys[0]];
}

/**
 * #114: sắp nhóm cột CUỐI của lưới theo {@link gridEndKeys} — cột khác (thuộc tính + đêm) giữ nguyên thứ tự, nhóm cuối đứng sau cùng theo số cột dính. Tác dụng phụ: không (mảng MỚI).
 * @param columns cột đã dựng theo thứ tự #113 (… đêm · total · service · paid · folio)
 * @param stickyEnd số cột dính phải đang áp ({@link gridStickyEnd})
 */
export function arrangeGridEnd<T extends { key: string }>(columns: readonly T[], stickyEnd: number): T[] {
  const order = gridEndKeys(stickyEnd);
  const end = new Map(columns.filter((c) => order.includes(c.key)).map((c) => [c.key, c] as const));
  return [...columns.filter((c) => !end.has(c.key)), ...order.map((k) => end.get(k)).filter((c): c is T => !!c)];
}

/** scrollLeft để cột HÔM NAY lọt tầm nhìn ngay sau cột dính (chừa một đêm trước làm ngữ cảnh); không có hôm nay / đêm đầu ⇒ 0. */
export function todayScrollLeft(todayIndex: number, nights: number = Number.MAX_SAFE_INTEGER, viewport: number = 0, block: number = GRID_ROOM_WIDTH, end: number = GRID_END_WIDTH, times: number = GRID_TIMES_WIDTH): number {
  if (todayIndex <= 0 || todayIndex >= nights) return 0;   // hôm nay là đêm đầu / trước đêm đầu / ngoài khoảng ⇒ đầu lưới
  // Cột đêm i nằm ở x = khối dính + «Nhận / Trả» + i × đêm (tính từ mép trái BẢNG); cột dính trái phủ [scrollLeft, scrollLeft + khối dính] ⇒ scrollLeft = «Nhận / Trả» + (i − 1) × đêm
  // đặt đêm TRƯỚC hôm nay ngay sau cột dính (#121: cột «Nhận / Trả» không dính nên cuộn qua). Khung hẹp (không đủ chỗ cho đêm trước + hôm nay giữa hai nhóm dính) ⇒ hôm nay đứng ngay sau cột dính.
  // v2 (decisions #108, V2-8): `block` = bề rộng THẬT của khối dính `[stickyStart]` lõi (cột Loại phòng nhận phần dư — typeColumnWidth); mặc định = bề rộng tối thiểu.
  // #113: nhóm dính phải = GRID_END_WIDTH (Tổng + Tiền DV + Đã TT + Số dư Folio); #114: `end` = bề rộng nhóm dính phải ĐANG áp (khung hẹp chỉ «Tổng»).
  const roomForTwo = block + 2 * GRID_NIGHT_WIDTH + end;
  return times + (viewport > 0 && viewport < roomForTwo ? todayIndex : todayIndex - 1) * GRID_NIGHT_WIDTH;
}

/** Cột hôm nay có lọt HẲN vào vùng giữa hai nhóm dính (trái Phòng-đơn, phải nhóm dính — #113 / #114) không — kiểm công thức tự cuộn. `block` = bề rộng thật của khối dính trái; `end` = nhóm dính phải. */
export function todayVisible(scrollLeft: number, todayIndex: number, viewport: number, block: number = GRID_ROOM_WIDTH, end: number = GRID_END_WIDTH, times: number = GRID_TIMES_WIDTH): boolean {
  if (todayIndex < 0) return true;
  const start = block + times + todayIndex * GRID_NIGHT_WIDTH - scrollLeft;
  return start >= block && start + GRID_NIGHT_WIDTH <= viewport - end;
}

/** Nhãn tầng: tên đã bắt đầu bằng tiền tố («Tầng 2», «tầng trệt») ⇒ giữ nguyên, ngược lại ghép «Tầng 2»; trống ⇒ ''. */
export function floorLabel(name: string | null | undefined, prefix: string): string {
  const text = (name ?? '').trim();
  if (!text) return '';
  return text.toLocaleLowerCase('vi').startsWith(prefix.trim().toLocaleLowerCase('vi')) ? text : `${prefix} ${text}`;
}

// ───────────── Chip lọc phòng-đơn (GetRoomCounts → SearchRooms / GetPriceGrid) ─────────────

export type RoomChipKey = 'all' | 'booked' | 'checkin' | 'checkout' | 'cancel' | 'noShow' | 'unassigned' | 'noGuest';
/** #121 (dev CHỐT 2026-12-09): việc còn thiếu đứng TRƯỚC («Chưa xếp» · «Chưa có khách») rồi tới trạng thái — đơn đoàn ở 1366 không bị dồn hai chip này vào «Thêm». */
export const ROOM_CHIP_KEYS: RoomChipKey[] = ['all', 'unassigned', 'noGuest', 'booked', 'checkin', 'checkout', 'cancel', 'noShow'];

/** Tham số lọc của chip (máy chủ nhận MỘT `status` ⇒ Huỷ và Khách không đến là hai chip). */
export function roomChipParams(key: RoomChipKey): Record<string, unknown> {
  switch (key) {
    case 'booked': return { status: RESERVATION_STATUS.Booked };
    case 'checkin': return { status: RESERVATION_STATUS.Checkin };
    case 'checkout': return { status: RESERVATION_STATUS.Checkout };
    case 'cancel': return { status: RESERVATION_STATUS.Cancel };
    case 'noShow': return { status: RESERVATION_STATUS.NoShow };
    case 'unassigned': return { unassigned: true };
    case 'noGuest': return { noGuest: true };
    default: return {};
  }
}

/**
 * Số của chip từ GetRoomCounts. Huỷ / Khách không đến: máy chủ trả RIÊNG `cancel` / `noShow` (2026-12-03 — bỏ hai lượt SearchRooms cỡ trang 1 của vòng 7); bản API cũ chưa có hai trường
 * ⇒ gộp `cancelOrNoShow` = 0 thì cả hai = 0 (chắc chắn), gộp > 0 ⇒ null (dấu chờ «–» của lõi).
 */
export function roomChipCount(key: RoomChipKey, counts: { total: number; booked: number; checkin: number; checkout: number; cancelOrNoShow?: number; cancel?: number | null; noShow?: number | null; unassigned: number; noGuest: number } | null): number | null {
  if (!counts) return null;
  switch (key) {
    case 'all': return counts.total;
    case 'booked': return counts.booked;
    case 'checkin': return counts.checkin;
    case 'checkout': return counts.checkout;
    case 'cancel': case 'noShow': return typeof counts[key] === 'number' ? counts[key] : counts.cancelOrNoShow === 0 ? 0 : null;
    case 'unassigned': return counts.unassigned;
    case 'noGuest': return counts.noGuest;
    default: return null;
  }
}

// ───────────── Dải đầu đơn / tab Thanh toán / tab Lịch sử ─────────────

/** Màu Số dư Folio theo R-08-01-6: 0 xanh · dương đỏ (khách còn nợ) · âm cam (khách dư). */
export function balanceTone(balance: number | null | undefined): 'success' | 'error' | 'warn' | null {
  if (typeof balance !== 'number' || !Number.isFinite(balance)) return null;
  if (balance === 0) return 'success';
  return balance > 0 ? 'error' : 'warn';
}

/**
 * Câu dưới Số dư Folio (vòng 7, dev): số dư 0 mà CHƯA ghi gì vào Folio (tiền phòng dự kiến > 0, đã ghi 0) ⇒ 'notPosted' «Chưa ghi Folio» — không để hiểu nhầm là đã trả đủ;
 * số dư 0 còn lại ⇒ 'success' «Đã cân»; dương / âm theo balanceTone.
 */
export function balanceNoteKey(m: Pick<ReservationMoneySummaryDTO, 'balance' | 'roomPlanned' | 'roomPosted'> | null | undefined): 'notPosted' | 'success' | 'error' | 'warn' | null {
  const tone = balanceTone(m?.balance);
  return tone === 'success' && (m?.roomPosted ?? 0) === 0 && (m?.roomPlanned ?? 0) > 0 ? 'notPosted' : tone;
}

/**
 * Cảnh báo sức chứa có SỐ THẬT (vòng 7): «2 khách > sức chứa 1 (Standard đơn)». Số khách = max(khách đang ở, NL + TE đặt) — cùng điều kiện máy chủ (R-06-09-28,
 * ReservationService.Read.cs GetRoomGuests); sức chứa = trường `capacity` của GetRoomGuests (BE thêm 2026-12-03 — hết bóc số từ câu máy chủ). Không có số ⇒ null (giữ câu máy chủ).
 */
export function capacityFacts(capacity: number | null | undefined, present: number, adults: number, childrens: number): { guests: number; capacity: number } | null {
  return typeof capacity === 'number' && Number.isFinite(capacity) ? { guests: Math.max(present, (adults || 0) + (childrens || 0)), capacity } : null;
}

/** Thứ tự thẻ tổng của tab Thanh toán: Đặt cọc · Thanh toán · Hoàn tiền · Công nợ đối tác (+ thẻ «Đã thu ròng»). */
export const PAYMENT_CARD_ORDER = [PAYMENT_KIND.Deposit, PAYMENT_KIND.Payment, PAYMENT_KIND.Refund, PAYMENT_KIND.PartnerDebt] as const;

/** Thẻ tổng theo loại (đủ 4 thẻ, mặc định 0 — luật «dải ô số liệu luôn đủ ô») từ `totalsByKind` của máy chủ. */
export function paymentCards(list: Pick<ReservationPaymentListDTO, 'totalsByKind'> | null): { kind: number; amount: number; count: number }[] {
  return PAYMENT_CARD_ORDER.map((kind) => {
    const t = list?.totalsByKind.find((x) => x.kind === kind);
    return { kind, amount: t?.amount ?? 0, count: t?.count ?? 0 };
  });
}

/** Số tiền HIỂN THỊ có dấu theo loại: Hoàn tiền hiện âm; các loại khác dương. Dòng đã huỷ không vào tổng (nơi gọi lọc). */
export function signedAmount(kind: number, amount: number): number { return kind === PAYMENT_KIND.Refund ? -Math.abs(amount) : Math.abs(amount); }

/** Tổng ròng của các dòng ĐANG HIỆN (bỏ dòng đã huỷ). */
export function visibleNet(items: readonly { kind: number; amount: number; isCancelled: boolean }[]): number {
  return items.filter((x) => !x.isCancelled).reduce((s, x) => s + signedAmount(x.kind, x.amount), 0);
}

/** Mã loại lô (BATCH_OP) từ `action` của mục BATCH (`M06-BATCH_<LOẠI>`); lạ ⇒ null (không mở được kết quả). */
export function batchOpOfAction(action: string | null | undefined): number | null {
  const map: Record<string, number> = { CHECKIN: 0, CHECKOUT: 1, CANCEL: 2, NOSHOW: 3, ADD_ROOMS: 4, CHANGE_CHECKOUT_DATE: 5, AUTO_ASSIGN: 6, IMPORT_GUESTS: 7 };
  const m = typeof action === 'string' ? /^M06-BATCH_(\w+)$/.exec(action) : null;
  return m && m[1] in map ? map[m[1]] : null;
}

/** Nhóm dòng thời gian theo NGÀY (giữ thứ tự máy chủ — mới nhất trước). */
export function groupHistoryByDay(items: readonly ReservationHistoryItemDTO[]): { day: string; items: ReservationHistoryItemDTO[] }[] {
  const out: { day: string; items: ReservationHistoryItemDTO[] }[] = [];
  for (const item of items) {
    const day = dayKey(item.at) ?? '';
    const last = out[out.length - 1];
    if (last && last.day === day) last.items.push(item); else out.push({ day, items: [item] });
  }
  return out;
}

/** Gộp trang «Tải thêm» không trùng khoá. */
export function mergeHistory(current: readonly ReservationHistoryItemDTO[], next: readonly ReservationHistoryItemDTO[]): ReservationHistoryItemDTO[] {
  const seen = new Set(current.map((x) => x.key));
  return [...current, ...next.filter((x) => !seen.has(x.key))];
}

/** Tham số `kinds` của GetHistory: chip đang chọn (một loại) hoặc trống = mọi loại được xem. */
export function historyKindsParam(kind: string | null, allowed: readonly string[]): string | null {
  return kind && allowed.includes(kind) ? kind : null;
}

// ───────────── Hộp chi tiết v2 (dev CHỐT 2026-12-04, decisions #108 — ui-design-detail.md «v2», V2-1…18) ─────────────

/**
 * Chip HIỆN của hàng công cụ (V2-6 phòng · V2-11 thanh toán — UI-06-01-17 «ẩn chip số 0»): giữ «Tất cả» (`key = 'all'`), chip ĐANG CHỌN và chip có số &gt; 0; chip 0 / chưa có số bị bỏ.
 * Lõi `g-status-chips` chủ ý làm MỜ chứ không ẩn chip 0 và chưa có `[hideZero]` (phiếu lõi P-1) ⇒ màn lọc mảng trước khi truyền.
 */
export function visibleChips<T extends { key?: string | number | null; count?: number | null }>(chips: readonly T[], isActive: (chip: T) => boolean): T[] {
  return chips.filter((c) => c.key === 'all' || isActive(c) || (typeof c.count === 'number' && c.count > 0));
}

/**
 * Hàng công cụ lưới phòng (V2-5 / V2-6): đơn ≤ 1 phòng-đơn ⇒ không chip (vẫn hiện khi ĐANG lọc — còn lối bỏ lọc); «Sửa giá» / «Xem tất cả lược đồ giá» (#118) theo điều kiện riêng; hàng không còn gì ⇒ không vẽ hàng.
 * #114 (dev CHỐT 2026-12-05): BỎ ô tìm chung — Phòng / Loại phòng lọc TRONG CỘT. #114b (dev CHỐT 2026-12-06): cột Khách hiện SỐ khách («1/2»), không có chữ để tìm ⇒ ô «Tìm tên khách»
 * về hàng công cụ (`search` — cùng điều kiện chip: đơn ≤ 1 phòng-đơn không cần tìm, trừ khi đang lọc).
 */
export function roomToolbarPlan(totalRooms: number | null | undefined, filtered: boolean, hasAction: boolean): { chips: boolean; search: boolean; row: boolean } {
  const many = (totalRooms ?? 0) > 1 || filtered;
  return { chips: many, search: many, row: many || hasAction };
}

/** Dòng đếm dưới pill Trạng thái (V2-2, tinh chỉnh DT-21): CHỈ khi phòng-đơn có ≥ 2 trạng thái khác nhau (một trạng thái ⇒ pill đã nói). */
export function statusLineShown(parts: readonly unknown[]): boolean { return parts.length >= 2; }

/** Phần NL / TE / EB của ô Lưu trú (V2-3): chỉ khi có trẻ em hoặc em bé &gt; 0, và bỏ phần bằng 0 («16 khách» thay «16 khách (16 NL, 0 TE, 0 EB)»). */
export function guestParts(adults: number, childrens: number, babies: number): { key: 'adults' | 'childrens' | 'babies'; n: number }[] {
  if (!(childrens > 0) && !(babies > 0)) return [];
  const parts: { key: 'adults' | 'childrens' | 'babies'; n: number }[] = [{ key: 'adults', n: adults }, { key: 'childrens', n: childrens }, { key: 'babies', n: babies }];
  return parts.filter((p) => p.n > 0);
}

/** Dòng phụ của ô Số dư Folio: «Dự kiến còn thu x» hoặc câu tình trạng (khoá `reservation.band.balance.*`). */
export type BalanceSub = { key: 'expected'; v: number } | { key: 'notPosted' | 'success' | 'error' | 'warn'; v?: undefined };

/**
 * Dòng phụ ba ô tiền của dải đầu (V2-4 — CHỈ khi có nghĩa): Tiền phòng «đã ghi Folio x» khi x &gt; 0; Đã thu «gồm cọc y» khi y &gt; 0; Số dư Folio: còn đêm CHƯA ghi Folio
 * (`roomNotPosted` &gt; 0) ⇒ «Dự kiến còn thu x» (`expectedToCollect` = số dư + tiền phòng chưa ghi, #89 — UI-06-01-16 dev chốt CÓ), ngược lại câu tình trạng (balanceNoteKey).
 */
export function moneySubLines(m: Pick<ReservationMoneySummaryDTO, 'balance' | 'roomPlanned' | 'roomPosted' | 'roomNotPosted' | 'depositTotal' | 'expectedToCollect'> | null | undefined):
  { planned: number | null; deposit: number | null; balance: BalanceSub | null } {
  if (!m) return { planned: null, deposit: null, balance: null };
  const note = balanceNoteKey(m);
  return {
    planned: m.roomPosted > 0 ? m.roomPosted : null,
    deposit: m.depositTotal > 0 ? m.depositTotal : null,
    balance: m.roomNotPosted > 0 ? { key: 'expected', v: m.expectedToCollect } : note ? { key: note } : null,
  };
}

/**
 * Mục chú giải dưới lưới (V2-9): CHỈ mục có trên trang — giá tay (ô `isManual` chưa ghi Folio) · đã ghi Folio · ngoài khoảng ở (dòng thuê ngày thiếu đêm của trang).
 * #118: `only` (chế độ «hôm nay» — lưới chỉ một cột đêm) ⇒ chỉ ô của các đêm ĐANG HIỆN mới tính giá tay / đã ghi Folio (chú giải không nói về cột đang ẩn); bỏ `only` ⇒ như trước.
 * @param rows dòng lưới giá của trang
 * @param nights các đêm đang hiện (dùng cho «Ngoài lưu trú»)
 * @param only (tuỳ chọn) giới hạn ô tính giá tay / đã ghi Folio vào các đêm này
 * @returns các mục chú giải có trên màn, theo thứ tự giá tay · đã ghi Folio · ngoài lưu trú
 */
export function legendKeys(rows: readonly Pick<ReservationPriceGridRowDTO, 'cells' | 'rentalType'>[], nights: readonly string[], only?: readonly string[]): ('manual' | 'posted' | 'out')[] {
  let manual = false;
  let posted = false;
  let out = false;
  for (const row of rows) {
    const days = new Set<string>();
    for (const cell of row.cells) {
      const day = dayKey(cell.date);
      if (day) days.add(day);
      if (only && !(day && only.includes(day))) continue;
      if (cell.isPosted) posted = true; else if (cell.isManual) manual = true;
    }
    if (row.rentalType !== 1 && nights.some((n) => !days.has(n))) out = true;
  }
  return [...(manual ? ['manual' as const] : []), ...(posted ? ['posted' as const] : []), ...(out ? ['out' as const] : [])];
}

/** Ô trải của dòng THUÊ GIỜ (V2-8 — `[cellSpan]` lõi thay «—» từng ô, GAP-1 cũ): ô đêm ĐẦU trải hết các cột đêm (lõi dừng trước khối dính «Tổng»); ô khác / dòng thuê ngày ⇒ null. */
export function hourlySpan(hourly: boolean, columnKey: string, firstNightKey: string | null, nights: number): number | null {
  return hourly && nights > 1 && columnKey === firstNightKey ? nights : null;
}

/**
 * Bề rộng cột «Loại phòng» (V2-7, UI-06-01-18 — THAY cách lấp DT-22): cột chữ nhận PHẦN DƯ của khung ⇒ «Tổng» 130 px nằm SÁT đêm cuối và vẫn sát mép phải; khung hẹp hơn tổng cột
 * ⇒ giữ bề rộng tối thiểu (GRID_LEFT_COLS) và cuộn ngang. Lõi chưa có `SimpleTableColumn.fill` (phiếu P-4) ⇒ màn đo khung rồi đặt biến `--rv-type-w`.
 * #121 (dev CHỐT 2026-12-09): khung HẸP (`stickyEnd` = chỉ «Tổng») đang xem MỘT đêm ⇒ chỗ trống trước «Tổng» chỉ chứa NGUYÊN các cột tiền còn lại, phần lẻ dồn cho «Loại phòng» — không cột tiền nào bị che dở.
 */
export function typeColumnWidth(viewport: number, nights: number, nightWidth: number = GRID_NIGHT_WIDTH, stickyEnd: number = GRID_END_COLS.length, times: number = GRID_TIMES_WIDTH): number {
  const min = GRID_LEFT_COLS[3].width;
  if (stickyEnd < GRID_END_COLS.length && nights === 1) {
    const free = Math.floor(viewport) - (GRID_ROOM_WIDTH + times + nightWidth + GRID_TOTAL_WIDTH);
    let whole = 0;
    for (const column of GRID_END_COLS.slice(1)) { if (whole + column.width > free) break; whole += column.width; }
    return min + Math.max(0, free - whole);
  }
  return Math.max(min, Math.floor(viewport) - (gridWidth(nights, nightWidth, times) - min));
}

/** Một dòng của cột «Nhận / Trả» (#121): chữ trong ô · có phải giờ THỰC · chú thích đủ năm. */
export interface GridTimeCell { text: string; actual: boolean; tip: string }

/**
 * #121 (dev CHỐT 2026-12-09): giờ THỰC (`actual`) có thì hiện (màn in đậm), chưa có thì giờ dự kiến (chữ mờ). Trong ô năm HAI số (`dd/MM/yy HH:mm` — cột 116 px, vẫn phân biệt được
 * lượt ở vắt qua năm); chú thích ghi đủ năm, giờ thực kèm giờ dự kiến. `stamp` = định dạng ngày giờ do màn cấp (rỗng ⇒ «—»). Hàm THUẦN.
 */
export function gridTimeCell(kind: 'In' | 'Out', planned: string | null | undefined, actual: string | null | undefined,
  x: { t: (key: string, params: Record<string, unknown>) => string; stamp: (value: string, pattern: string) => string | null }): GridTimeCell {
  const value = actual || planned;
  const at = (v: string | null | undefined, pattern: string): string => (v ? x.stamp(v, pattern) || '—' : '—');
  return {
    text: at(value, 'dd/MM/yy HH:mm'), actual: !!actual,
    tip: x.t(`reservation.grid.time${kind}${actual ? 'Actual' : 'Planned'}`, { at: at(value, 'dd/MM/yyyy HH:mm'), plan: at(planned, 'dd/MM/yyyy HH:mm') }),
  };
}

/** Một dòng «Nhận» / «Trả» của mục Lưu trú ở bảng phòng (#121): khoá nhãn · giá trị đủ năm · dòng phụ · có phải giờ thực (in đậm). */
export interface StayTimeLine { label: string; value: string; hint: string; actual: boolean }

/**
 * #121 (dev CHỐT 2026-12-09 «phải có cả năm»): HAI dòng thay dòng «Ngày … → …» — «Nhận» / «Trả» `dd/MM/yyyy HH:mm`; có giờ thực ⇒ giá trị = giờ thực, dòng phụ «Thực tế · dự kiến …»;
 * chưa có ⇒ MỘT dòng «giờ dự kiến · dự kiến», không dòng phụ (dev 2026-12-09 «thẻ khách bên phải bị đẩy xuống, gọn mục Lưu trú lại»). `stamp` = «dd/MM/yyyy HH:mm» (rỗng ⇒ «—»). Hàm THUẦN.
 */
export function stayTimeLines(room: { checkInTime?: string | null; checkOutTime?: string | null; actualCheckInTime?: string | null; actualCheckOutTime?: string | null },
  x: { t: (key: string, params?: Record<string, unknown>) => string; stamp: (value: string) => string | null }): StayTimeLine[] {
  const at = (v: string | null | undefined): string => (v ? x.stamp(v) || '—' : '—');
  const line = (key: 'in' | 'out', planned: string | null | undefined, actual: string | null | undefined): StayTimeLine => ({
    label: x.t(`reservation.panel.${key}`), value: actual ? at(actual) : planned ? `${at(planned)} · ${x.t('reservation.panel.timePlanned')}` : '—', actual: !!actual,
    hint: actual ? x.t('reservation.panel.timeActual', { plan: at(planned) }) : '',
  });
  return [line('in', room.checkInTime, room.actualCheckInTime), line('out', room.checkOutTime, room.actualCheckOutTime)];
}

/** #121: số thẻ khung xương của phần Khách = số khách của phòng-đơn ĐANG chọn (SearchRooms `guestCount`); 0 / thiếu ⇒ không thẻ (màn giữ chỗ bằng câu «chưa có khách»). */
export function guestGhosts(guestCount: number | null | undefined): number[] {
  const n = Math.max(0, Math.floor(Number(guestCount) || 0));
  return Array.from({ length: n }, (_, i) => i);
}

/** Kết quả {@link shownNights}: các đêm hiện thành cột · đêm gần ngày hệ thống nhất · ngày hệ thống nằm TRƯỚC / SAU kỳ lưu trú (chỉ chế độ «hôm nay»). */
export interface ShownNights { days: string[]; focusDay: string | null; outside: 'before' | 'after' | null }

/**
 * #118 (dev CHỐT 2026-12-06): lưới «Phòng & giá» mặc định chỉ hiện ĐÊM CỦA NGÀY HỆ THỐNG (đêm cần thanh toán hôm nay — KHÔNG ngày đồng hồ, memory «giao dịch theo ngày hệ thống»);
 * «Xem tất cả lược đồ giá» hiện mọi đêm. Hàm THUẦN, không tác dụng phụ, không sửa mảng truyền vào.
 *
 * Chế độ «hôm nay» (`allNights` false): ngày hệ thống có trong `nights` ⇒ đúng đêm đó; trước đêm đầu (đơn chưa tới ngày đến) hoặc rơi vào khoảng trống giữa hai đêm ⇒ đêm kế tiếp
 * (đêm ĐẦU khi trước kỳ), `outside` = 'before'; sau đêm cuối (quá ngày trả) ⇒ đêm CUỐI, `outside` = 'after'; ngày hệ thống trống / sai dạng ⇒ đêm đầu, KHÔNG báo ngoài kỳ (không biết hôm nay);
 * danh sách rỗng ⇒ không cột. Chế độ «tất cả»: mọi đêm (đã sắp tăng dần), `outside` luôn null (không còn cột nào bị ẩn để báo).
 * @param nights các đêm `yyyy-MM-dd` của trang lưới (`grid.nights` đã qua {@link dayKey}) — thứ tự bất kỳ, hàm tự sắp bản sao
 * @param systemDay ngày hệ thống (`grid.systemDate ?? systemDate`; nhận cả chuỗi ISO — lấy phần ngày)
 * @param allNights true = «Xem tất cả lược đồ giá»
 * @returns `days` đêm hiện thành cột · `focusDay` đêm GẦN ngày hệ thống nhất (null khi không có đêm hoặc không biết ngày hệ thống) · `outside` 'before' | 'after' | null
 */
export function shownNights(nights: readonly string[], systemDay: string | null | undefined, allNights: boolean): ShownNights {
  const list = [...nights].sort();
  const sys = dayKey(systemDay);
  let focusDay: string | null = null;
  let side: 'before' | 'after' | null = null;
  if (list.length > 0 && sys) {
    const next = list.find((d) => d >= sys);
    focusDay = next ?? list[list.length - 1];
    side = next === undefined ? 'after' : next === sys ? null : 'before';
  }
  if (allNights) return { days: list, focusDay, outside: null };
  return { days: focusDay ? [focusDay] : list.length > 0 ? [list[0]] : [], focusDay, outside: side };
}

/**
 * #118: chế độ lưới theo SỐ ĐÊM của trang — lưới chỉ có 0–1 đêm thì «hôm nay» và «tất cả» là MỘT (không nút chuyển, và «Sửa giá» không bị khoá oan: không ngõ cụt).
 * @param nightCount số đêm của trang (`grid.nights`)
 * @param allNights người dùng đã bấm «Xem tất cả lược đồ giá»
 * @returns `all` = đang thấy MỌI đêm (cho phép «Sửa giá») · `canToggle` = có nút chuyển chế độ (≥ 2 đêm)
 */
export function nightsView(nightCount: number, allNights: boolean): { all: boolean; canToggle: boolean } {
  return { all: allNights || nightCount <= 1, canToggle: nightCount > 1 };
}

/** Mục HÀNG LOẠT của Lịch sử (V2-17): loại lô (BATCH_OP — khoá i18n SẴN CÓ `reservation.batch.op.*`) + số phòng / xong / lỗi từ DTO; loại lạ / mục khác ⇒ null (giữ chữ máy chủ). */
export function batchHistoryView(item: Pick<ReservationHistoryItemDTO, 'kind' | 'action' | 'batchTotal' | 'batchProcessed' | 'batchErrors'>): { op: number; total: number; ok: number; errors: number } | null {
  if (item.kind !== 'BATCH') return null;
  const op = batchOpOfAction(item.action);
  return op === null ? null : { op, total: item.batchTotal ?? 0, ok: item.batchProcessed ?? 0, errors: item.batchErrors ?? 0 };
}

/** Lọc loại của Lịch sử (V2-15): «all» + loại máy chủ cho xem (thứ tự `order`); ≤ 1 loại ⇒ rỗng (không vẽ nhóm nút). */
export function historyKindOptions(allowed: readonly string[], order: readonly string[]): string[] {
  const kinds = order.filter((k) => allowed.includes(k));
  return kinds.length > 1 ? ['all', ...kinds] : [];
}

/** Máy chủ đã bỏ mục nhật ký đơn / giá vì vai trò thiếu quyền Nhật ký hành động (#90 — UI-06-01-20 GIỮ) ⇒ màn hiện MỘT dòng giải thích (V2-18). */
export function historyHiddenByRole(allowed: readonly string[]): boolean { return !allowed.includes('LOG') || !allowed.includes('PRICE'); }

/** Chip loại giao dịch (V2-11): «Tất cả» (số = tổng giao dịch hiệu lực) + Đặt cọc · Thanh toán · Hoàn tiền · Công nợ đối tác (số = `totalsByKind[].count`); ẩn chip 0 bằng visibleChips. */
export function paymentChipCounts(list: Pick<ReservationPaymentListDTO, 'totalsByKind'> | null): { key: string; kind: number | null; count: number }[] {
  const cards = paymentCards(list);
  return [{ key: 'all', kind: null, count: cards.reduce((s, c) => s + c.count, 0) }, ...cards.map((c) => ({ key: `k${c.kind}`, kind: c.kind, count: c.count }))];
}

/** Tab Thanh toán CHỈ hiện trạng thái rỗng (V2-13) khi đơn chưa có giao dịch nào, KỂ CẢ đã huỷ (đang xem mọi loại + có dòng huỷ); còn lại vẽ hàng công cụ + bảng. */
export function paymentsAllEmpty(list: Pick<ReservationPaymentListDTO, 'total'> | null, kind: number | null, includeCancelled: boolean): boolean {
  return !!list && list.total === 0 && kind === null && includeCancelled;
}

// ───────────── Đợt #109 (dev CHỐT 2026-12-05 — sửa sau review lần 4 + tab Thông tin đơn đầy đủ) ─────────────

/** Dòng phụ ô «Người đặt» ở dải đầu (W2 — #109; V2-1): CHỈ số điện thoại (email ở tab Thông tin đơn); người đặt đã ẩn danh ⇒ rỗng (không lộ SĐT). */
export function ordererBandSub(phone: string | null | undefined, anonymized: boolean | null | undefined): string {
  return anonymized ? '' : (phone ?? '').trim();
}

/** Lý do một lượt nạp trang lưới phòng-đơn (mục 6 — #109). */
export type GridLoadCause = 'open' | 'page' | 'filter' | 'write' | 'reload';
/** Tự cuộn tới «hôm nay» (DT-14) CHỈ khi mở hộp, đổi trang, đổi lọc; nạp lại sau thao tác ghi / nút «Tải lại» ⇒ GIỮ vị trí cuộn người dùng đang xem (mục 6 — #109). */
export function autoScrollToday(cause: GridLoadCause): boolean { return cause === 'open' || cause === 'page' || cause === 'filter'; }

/**
 * Một dòng của tab «Thông tin đơn» (mục 11 — #109): `header` = khoá i18n tiêu đề nhóm; `label` = khoá i18n nhãn; `value` đã định dạng (null ⇒ «—» của ct-info);
 * `kind: 'status'` = màn vẽ bằng pill trạng thái SẴN CÓ (cellPill của cột Trạng thái danh sách); `valueClass` = lớp chữ của lõi. #121: tab chia THẺ ({@link infoColumns}) nên bỏ cờ trải hàng của bảng 2 cột.
 */
export interface InfoLine { header?: string; label?: string; value?: string | number | null; kind?: 'status'; valueClass?: string }

/** Nguồn tab Thông tin đơn: CHỈ trường SẴN CÓ của `ReservationDetailDTO` (BE không đổi — #109). */
export interface InfoSource {
  bookingReference: string; status: number; partnerGroupName?: string | null; partnerName?: string | null; bookingStatusName?: string | null; onlineCode?: string | null;
  rentalType: number; paymentName?: string | null; arrival?: string | null; departure?: string | null; isBreakfast: boolean; isVisitors: boolean; bookingName?: string | null;
  colorVisitors?: string | null; isHold: boolean; holdUntil?: string | null; isHoldOverdue: boolean; autoMoveToMain: boolean;
  ordererFullName?: string | null; ordererPhone?: string | null; ordererEmail?: string | null; ordererAnonymized?: boolean;
  createdDate?: string | null; createdUser?: number | null; createdUserObject?: unknown; updatedDate?: string | null; updatedUser?: number | null; updatedUserObject?: unknown; note?: string | null;
}
/** Số đếm GetRoomCounts — CÙNG số với dải đầu (11b: tab lặp thông tin dải đầu). */
export interface InfoCounts { total: number; adults: number; childrens: number; babies: number }
/** Dịch + định dạng do màn cấp (hàm thuần không gọi Angular): `t` = ngx-translate, `stamp` = «dd/MM/yyyy HH:mm» (rỗng ⇒ null). */
export interface InfoText { t: (key: string, params?: Record<string, unknown>) => string; stamp: (value: string | null | undefined) => string | null }

/** Chuỗi có chữ ⇒ đã cắt khoảng trắng; rỗng / thiếu ⇒ null («—»). */
function infoText(value: string | null | undefined): string | null {
  const text = typeof value === 'string' ? value.trim() : '';
  return text === '' ? null : text;
}

/** Tên người dùng từ đối tượng người dùng của lõi (`displayName`); thiếu tên ⇒ khoá i18n `reservation.label.user` theo Id (KHÔNG «#id» cứng — mục 9); không Id ⇒ null («—»). */
export function userText(user: unknown, id: number | null | undefined, t: InfoText['t']): string | null {
  const name = infoText((user as { displayName?: string | null } | null | undefined)?.displayName);
  return name ?? (id ? t('reservation.label.user', { id }) : null);
}

/**
 * Các dòng tab «Thông tin đơn» (mục 11 — dev CHỐT 2026-12-05, #109; thay V2-14 «chỉ cái dải đầu chưa nói»): ct-info bảng 2 cột có viền, BA nhóm có tiêu đề (hàng tiêu đề nhóm của ct-info):
 * **Đơn đặt phòng** — Mã │ Trạng thái · Nhóm đối tác │ Đối tác · Nguồn │ Mã OTA · Hình thức thuê │ Hình thức thanh toán · Ngày giờ đến │ Ngày giờ đi · Số phòng │ Số khách · Bữa sáng │ Khách đoàn
 * · (khi đoàn) Tên đặt phòng │ Màu đoàn (mã màu — lõi chưa có ô hiện màu chỉ đọc) · Tạm giữ │ Giữ phòng đến (khi tạm giữ; quá hạn ⇒ «· Quá hạn», chữ warn) · «Ghi tiền mặc định vào sổ quỹ chung»
 * (nhãn #108 của cờ autoMoveToMain — khi bật); người đặt ĐÃ ẨN DANH ⇒ BỎ dòng Tên đặt phòng (#110 C2: đơn đoàn để trống Tên đoàn ⇒ bookingName = họ tên người đặt, EV-24 chưa che — backlog);
 * **Người đặt** — Họ tên │ Điện thoại · Email; đã ẩn danh ⇒ MỘT dòng «Đã ẩn danh», KHÔNG SĐT / email; **Theo dõi** — Ngày tạo │ Người tạo · Sửa lần cuối │ Người sửa (chưa sửa ⇒ «—»);
 * Ghi chú hết hàng, cuối cùng. 11a: KHÔNG nhóm Tiền; 11b: CÓ lặp dải đầu. Ô rỗng ⇒ null («—» của ct-info).
 */
export function infoLines(d: InfoSource, counts: InfoCounts | null | undefined, x: InfoText): InfoLine[] {
  const yes = (v: boolean) => x.t(v ? 'reservation.yes' : 'reservation.no');
  const hold = x.stamp(d.holdUntil);
  const order: InfoLine[] = [
    { header: 'reservation.info.section.order' },
    { label: 'reservation.bookingReference', value: infoText(d.bookingReference) },
    { label: 'reservation.status', value: d.status, kind: 'status' },
    { label: 'reservation.partnerGroupName', value: infoText(d.partnerGroupName) },
    { label: 'reservation.partnerName', value: infoText(d.partnerName) },
    { label: 'reservation.bookingStatusName', value: infoText(d.bookingStatusName) },
    { label: 'reservation.onlineCode', value: infoText(d.onlineCode) },
    { label: 'reservation.rentalType', value: x.t(d.rentalType === 1 ? 'reservation.rental.hour' : 'reservation.rental.day') },
    { label: 'reservation.paymentName', value: infoText(d.paymentName) },
    { label: 'reservation.info.arrival', value: x.stamp(d.arrival) },
    { label: 'reservation.info.departure', value: x.stamp(d.departure) },
    { label: 'reservation.info.roomCount', value: counts ? counts.total : null },
    { label: 'reservation.info.guestCount', value: counts ? counts.adults + counts.childrens + counts.babies : null },
    { label: 'reservation.info.breakfast', value: yes(d.isBreakfast) },
    { label: 'reservation.isVisitors', value: yes(d.isVisitors) },
    ...(d.isVisitors && !d.ordererAnonymized ? [{ label: 'reservation.bookingName', value: infoText(d.bookingName) }] : []),
    ...(d.isVisitors ? [{ label: 'reservation.info.colorVisitors', value: infoText(d.colorVisitors), valueClass: 'g-text--mono' }] : []),
    { label: 'reservation.isHold', value: yes(d.isHold) },
    ...(d.isHold ? [d.isHoldOverdue && hold ? { label: 'reservation.holdUntil', value: x.t('reservation.info.holdOverdue', { at: hold }), valueClass: 'g-text--warn' } : { label: 'reservation.holdUntil', value: hold }] : []),
    ...(d.autoMoveToMain ? [{ label: 'reservation.info.autoMoveToMain', value: yes(true) }] : []),
  ];
  const orderer: InfoLine[] = d.ordererAnonymized
    ? [{ header: 'reservation.info.section.orderer' }, { label: 'reservation.fullName', value: x.t('reservation.band.anonymized'), valueClass: 'g-text--muted' }]
    : [
      { header: 'reservation.info.section.orderer' },
      { label: 'reservation.fullName', value: infoText(d.ordererFullName) },
      { label: 'reservation.ordererPhone', value: infoText(d.ordererPhone) },
      { label: 'reservation.ordererEmail', value: infoText(d.ordererEmail) },
    ];
  const edited = !!infoText(d.updatedDate);
  const audit: InfoLine[] = [
    { header: 'reservation.info.section.audit' },
    { label: 'reservation.createdDate', value: x.stamp(d.createdDate) },
    { label: 'reservation.createdUser', value: userText(d.createdUserObject, d.createdUser, x.t) },
    { label: 'reservation.info.updatedDate', value: edited ? x.stamp(d.updatedDate) : null },
    { label: 'reservation.info.updatedUser', value: edited ? userText(d.updatedUserObject, d.updatedUser, x.t) : null },
  ];
  return [...order, ...orderer, ...audit, { label: 'reservation.note', value: infoText(d.note) }];
}

/** Một thẻ của tab «Thông tin đơn» (#121): tiêu đề (khoá i18n) · icon · khoá nhãn thuộc thẻ; `note` = thẻ Ghi chú (chữ nhiều dòng, không phải bảng nhãn / giá trị). */
export interface InfoCardDef { title: string; icon: string; labels: readonly string[]; note?: boolean }

/** #121 (dev CHỐT 2026-12-09 «nên chia các box tốt hơn»; thay MỘT ct-info bảng 2 cột của #109): BA cột thẻ; tên + icon thẻ như hộp Tạo đơn. */
export const INFO_CARD_COLUMNS: readonly (readonly InfoCardDef[])[] = [
  [
    { title: 'reservation.create.step.stay', icon: 'event', labels: ['reservation.rentalType', 'reservation.info.arrival', 'reservation.info.departure', 'reservation.info.roomCount', 'reservation.info.guestCount', 'reservation.info.breakfast', 'reservation.isHold', 'reservation.holdUntil'] },
    { title: 'reservation.note', icon: 'notes', labels: ['reservation.note'], note: true },
  ],
  [
    { title: 'reservation.create.step.source', icon: 'handshake', labels: ['reservation.partnerGroupName', 'reservation.partnerName', 'reservation.bookingStatusName', 'reservation.onlineCode', 'reservation.paymentName'] },
    { title: 'reservation.info.section.order', icon: 'description', labels: ['reservation.bookingReference', 'reservation.status', 'reservation.isVisitors', 'reservation.bookingName', 'reservation.info.colorVisitors', 'reservation.info.autoMoveToMain'] },
  ],
  [
    { title: 'reservation.info.section.orderer', icon: 'person', labels: ['reservation.fullName', 'reservation.ordererPhone', 'reservation.ordererEmail'] },
    { title: 'reservation.info.section.audit', icon: 'manage_history', labels: ['reservation.createdDate', 'reservation.createdUser', 'reservation.info.updatedDate', 'reservation.info.updatedUser'] },
  ],
];

/** Xếp các dòng {@link infoLines} (bỏ hàng tiêu đề) vào thẻ theo khoá nhãn; thứ tự trong thẻ = thứ tự dòng của `infoLines`; dòng bị điều kiện ẩn thì thẻ không có. Hàm THUẦN. */
export function infoColumns(lines: readonly InfoLine[]): (InfoCardDef & { lines: InfoLine[] })[][] {
  return INFO_CARD_COLUMNS.map((column) => column.map((card) => ({ ...card, lines: lines.filter((l) => !l.header && card.labels.includes(l.label ?? '')) })));
}

// ───────────── Đợt #111 (dev CHỐT 2026-12-05 — dải đầu 8 ô RỘNG BẰNG NHAU + cột «Số dư Folio» trong lưới Phòng & giá) ─────────────

/** Hàm chữ cho ô dải đầu (#111): `t` dịch khoá · `stamp` «dd/MM/yyyy HH:mm» (rỗng ⇒ null) · `time` «HH:mm» · `dow` tên thứ ngắn theo chỉ số `Date.getDay()` (0 = CN). */
export interface BandText {
  t: (key: string, params?: Record<string, unknown>) => string;
  stamp: (value: string | null | undefined) => string | null;
  time: (value: string) => string;
  dow: (index: number) => string;
}

/** Số đếm phòng-đơn / khách của đơn (GetRoomCounts) dùng cho dòng phụ ô Lưu trú. */
export interface BandCounts { total: number; adults: number; childrens: number; babies: number }

/** Nội dung ô «Lưu trú» (#111): dòng chính · dòng phụ · tooltip chữ đủ (có thứ trong tuần + NL / TE / EB). */
export interface StayBand { main: string; sub: string; tip: string }

/**
 * Ô 1 «Trạng thái» — dòng phụ «Lập dd/MM/yyyy HH:mm» theo `CreatedDate` (#111 ô 1; giờ THẬT của bản ghi — log / audit; người lập ở tab Thông tin đơn). Không có ngày ⇒ ''.
 * Tác dụng phụ: không.
 */
export function createdBandSub(createdDate: string | null | undefined, x: Pick<BandText, 't' | 'stamp'>): string {
  const at = x.stamp(createdDate);
  return at ? x.t('reservation.band.created', { at }) : '';
}

/**
 * Ô 2 «Đối tác» — dòng phụ CHỈ nhóm đối tác (#111 ô 2: bỏ «nguồn …» — Nguồn đặt phòng ở tab Thông tin đơn). Nhóm trống / TRÙNG tên đối tác (Khách lẻ / Khách lẻ — vòng 7) ⇒ ''.
 * Tác dụng phụ: không.
 */
export function partnerBandSub(partnerName: string | null | undefined, groupName: string | null | undefined): string {
  const group = (groupName ?? '').trim();
  return group && group !== (partnerName ?? '').trim() ? group : '';
}

/**
 * Ô 4 «Lưu trú» (#111 ô 4): thuê NGÀY ⇒ chính «dd/MM → dd/MM/yyyy» (khác năm ⇒ cả hai có năm), phụ «n đêm · n phòng · n khách»; thuê GIỜ ⇒ chính «dd/MM HH:mm → HH:mm»
 * (khác ngày ⇒ thêm ngày trả), phụ «n giờ · n phòng · n khách». Thứ trong tuần + phần NL / TE / EB (chỉ khi có TE / EB — V2-3) CHỈ ở tooltip. Thiếu ngày ⇒ «—».
 * Tác dụng phụ: không.
 */
export function stayBand(r: { arrival?: string | null; departure?: string | null; rentalType?: number | null }, counts: BandCounts | null | undefined, x: BandText): StayBand {
  const a = dayKey(r.arrival);
  const d = dayKey(r.departure);
  if (!a || !d || !r.arrival || !r.departure) return { main: '—', sub: '', tip: '' };
  const dow = (day: string) => x.dow(new Date(+day.slice(0, 4), +day.slice(5, 7) - 1, +day.slice(8, 10)).getDay());
  const crossYear = a.slice(0, 4) !== d.slice(0, 4);
  const full = (day: string) => `${dayShort(day)}/${day.slice(0, 4)}`;
  const people = counts ? x.t('reservation.band.roomsGuests', { rooms: counts.total, guests: counts.adults + counts.childrens + counts.babies }) : '';
  const parts = counts ? guestParts(counts.adults, counts.childrens, counts.babies).map((p) => x.t(`reservation.band.part.${p.key}`, { n: p.n })) : [];
  const peopleTip = people && parts.length ? `${people} (${parts.join(', ')})` : people;
  if (r.rentalType === 1) {
    const span = x.t('reservation.band.hours', { n: Math.max(0, Math.round((Date.parse(r.departure) - Date.parse(r.arrival)) / 3_600_000)) });
    const sameDay = a === d;
    const main = `${crossYear ? full(a) : dayShort(a)} ${x.time(r.arrival)} → ${sameDay ? '' : `${crossYear ? full(d) : dayShort(d)} `}${x.time(r.departure)}`;
    const tip = `${dow(a)} ${full(a)} ${x.time(r.arrival)} → ${sameDay ? '' : `${dow(d)} ${full(d)} `}${x.time(r.departure)}`;
    return { main, sub: [span, people].filter((s) => s).join(' · '), tip: [tip, span, peopleTip].filter((s) => s).join(' · ') };
  }
  const span = x.t('reservation.band.nights', { n: Math.max(0, Math.round((Date.parse(d) - Date.parse(a)) / 86_400_000)) });
  const main = `${crossYear ? full(a) : dayShort(a)} → ${full(d)}`;
  const tip = `${dow(a)} ${crossYear ? full(a) : dayShort(a)} → ${dow(d)} ${full(d)}`;
  return { main, sub: [span, people].filter((s) => s).join(' · '), tip: [tip, span, peopleTip].filter((s) => s).join(' · ') };
}

/**
 * Ô 6 «Tổng tiền dịch vụ» (#111 ô 6 — dev: «tổng tiền giao dịch»; decisions #94.6): Σ phí đã ghi Folio (Nature 0 — tiền phòng đã ghi, dịch vụ, phụ thu, phí huỷ, giảm giá âm).
 * Cùng định nghĩa cột «Tổng tiền dịch vụ» của danh sách (`ServiceAmount`): «Tổng» = dịch vụ + đã thu (có dấu) = số dư Folio ⇒ dịch vụ = `balance + paidNet` của GetMoneySummary
 * (`paidNet` = −Σ giao dịch thu — R-08-01-13) — GetById KHÔNG điền `ServiceAmount` nên lấy từ nguồn tiền SẴN CÓ của hộp, không thêm BE. Dòng phụ «gồm tiền phòng đã ghi x»
 * khi `roomPosted` ≠ 0 (như tooltip cột danh sách). Chưa có số ⇒ null. Tác dụng phụ: không.
 */
export function serviceBand(m: Pick<ReservationMoneySummaryDTO, 'balance' | 'paidNet' | 'roomPosted'> | null | undefined): { total: number; roomPosted: number | null } | null {
  if (!m) return null;
  return { total: m.balance + m.paidNet, roomPosted: m.roomPosted !== 0 ? m.roomPosted : null };
}

/**
 * Tông chữ cột «Số dư Folio» của lưới Phòng & giá (#111 mục 9): phân loại theo {@link balanceTone} (CÙNG hàm bảng điều khiển phải), bảng màu dev chốt cho cột —
 * còn phải thu (&gt; 0) ⇒ 'warn' · khách dư (&lt; 0) ⇒ 'info' · 0 ⇒ 'muted' (chữ mờ); không có số ⇒ null (ô «—»). Tác dụng phụ: không.
 */
export function folioColumnTone(balance: number | null | undefined): 'warn' | 'info' | 'muted' | null {
  const tone = balanceTone(balance);
  return tone === 'error' ? 'warn' : tone === 'warn' ? 'info' : tone === 'success' ? 'muted' : null;
}

/** Nguồn tiền của MỘT dòng lưới (#113): dòng lưới giá B1 hoặc dòng SearchRooms cùng trang — cùng ba trường VW-06 của máy chủ. */
export type RoomMoneySource = Partial<Pick<ReservationPriceGridRowDTO, 'folioCharges' | 'folioPaid' | 'folioRoomPosted'>>;
/** Chữ + lớp tông + tooltip của MỘT ô tiền (#113). */
export interface MoneyColumnCell { text: string; cls: string; tip: string }

/**
 * #113 mục 3 (dev CHỐT 2026-12-05) — hai ô «Tiền DV» và «Đã TT» của một phòng-đơn trong lưới Phòng & giá. Nguồn: dòng lưới giá trước, dòng SearchRooms sau (như cột «Số dư Folio» #111).
 * «Tiền DV» = Σ phí đã ghi vào Folio của phòng-đơn (gồm tiền phòng đã ghi — decisions #94.6), «Đã TT» = Σ thanh toán ĐỔI DẤU (số dương — như «Đã thu» dải đầu); máy chủ tính, FE không cộng trừ
 * ngoài tooltip. Số 0 ⇒ chữ mờ; không có số (máy chủ chưa trả) ⇒ «—» mờ. Tooltip «Tiền DV» (chỉ khi có số): «Tiền phòng đã ghi x · Dịch vụ, phụ thu y» với x = tiền phòng đã ghi, y = DV − x.
 * `fmt.money` định dạng tiền (null ⇒ «—»), `fmt.t` dịch khoá. Tác dụng phụ: không.
 */
export function roomMoneyColumns(grid: RoomMoneySource | null | undefined, room: RoomMoneySource | null | undefined,
  fmt: { money: (value: number | null | undefined) => string; t: (key: string, params?: Record<string, unknown>) => string }): { service: MoneyColumnCell; paid: MoneyColumnCell } {
  const num = (v: number | null | undefined): number | null => (typeof v === 'number' && Number.isFinite(v) ? v : null);
  const charges = num(grid?.folioCharges) ?? num(room?.folioCharges);
  const paid = num(grid?.folioPaid) ?? num(room?.folioPaid);
  const posted = num(grid?.folioRoomPosted) ?? num(room?.folioRoomPosted) ?? 0;
  const tone = (v: number | null): string => (v === null || v === 0 ? 'g-text--muted' : '');
  return {
    service: {
      text: fmt.money(charges), cls: tone(charges),
      tip: charges === null ? '' : fmt.t('reservation.grid.serviceTip', { room: fmt.money(posted), other: fmt.money(charges - posted) }),
    },
    paid: { text: fmt.money(paid), cls: tone(paid), tip: '' },
  };
}

/**
 * #114 (dev CHỐT 2026-12-05; thay ô tìm chung #113): bộ lọc TRONG CỘT của lưới «Phòng & giá» — tham số gửi SearchRooms / GetPriceGrid (CÙNG tham số — R-06-01-13):
 * `roomCode` (cột Phòng) · `guestName` (#114b: ô «Tìm tên khách» ở HÀNG CÔNG CỤ — cột Khách hiện số, không có ô lọc) · `roomTypeId` (cột Loại phòng). null = không lọc.
 */
export interface GridFind { roomCode: string | null; guestName: string | null; roomTypeId: number | null }
/** Không lọc cột nào. */
export const NO_GRID_FIND: GridFind = Object.freeze({ roomCode: null, guestName: null, roomTypeId: null });
/** Tham số ô lọc cột ⇒ khoá `GridFind` (cũng là tên thuộc tính `ReservationRoomSearchCommand` BE bản camelCase — test đọc tệp Command so khoá, lessons #23). */
export const GRID_FIND_PARAMS = ['roomCode', 'guestName', 'roomTypeId'] as const;
/** #114b: tham số của HÀNG LỌC TRONG BẢNG (`[(findValue)]`) — `guestName` thuộc ô tìm của hàng công cụ. */
export const TABLE_FIND_PARAMS = ['roomCode', 'roomTypeId'] as const;

/**
 * #114 — một lần ÁP của hàng lọc trong cột (`(findChange)` của g-simple-table lõi: ô chữ Enter / ngừng gõ `findDebounce`, ô chọn chọn xong); #114b: `guestName` GIỮ theo `applied` (ô tìm hàng công cụ). Ô chữ cùng luật từ khoá máy chủ
 * (`ReservationRules.CheckKeyword` ↔ `checkKeyword`: cắt khoảng trắng, > 100 ký tự lỗi ĐÚNG trường, dưới 2 ký tự coi như KHÔNG lọc — 1 ký tự: không gọi API, không báo đỏ);
 * ô Loại phòng: id số dương, khác ⇒ không lọc. `applied` = bộ lọc lưới ĐANG áp. Kết quả: `tooLong` ⇒ báo lỗi (field = tham số), không gọi API · `same` ⇒ bộ lọc hiệu lực không đổi:
 * không gọi lại · `search` ⇒ nạp lại TRANG 1 với `find`. Tác dụng phụ: không.
 * @param value giá trị phát ra của bảng (`{ [tham số]: giá trị }` — chỉ ô có giá trị)
 * @param applied bộ lọc đang áp
 */
export function gridFindStep(value: Record<string, unknown> | null | undefined, applied: GridFind): { kind: 'search' | 'same' | 'tooLong'; find: GridFind; field: 'roomCode' | null } {
  const v = value ?? {};
  const raw = v['roomCode'];
  const room = checkKeyword(typeof raw === 'string' || typeof raw === 'number' ? String(raw) : null);
  if (room.error) return { kind: 'tooLong', find: applied, field: 'roomCode' };
  const type = Number(v['roomTypeId']);
  const find: GridFind = { roomCode: room.keyword, guestName: applied.guestName, roomTypeId: Number.isInteger(type) && type > 0 ? type : null };
  const same = find.roomCode === applied.roomCode && find.guestName === applied.guestName && find.roomTypeId === applied.roomTypeId;
  return { kind: same ? 'same' : 'search', find, field: null };
}

/** Tham số gửi máy chủ của bộ lọc cột (bỏ cột không lọc). */
export function gridFindParams(find: GridFind): Record<string, string | number> {
  const out: Record<string, string | number> = {};
  for (const key of GRID_FIND_PARAMS) { const value = find[key]; if (value !== null && value !== undefined) out[key] = value; }
  return out;
}

/** #116 (W1): bộ lọc ĐANG ÁP của lưới «Phòng & giá» ở dạng tham số máy chủ (= ReservationRoomSearchCommand: Status / Unassigned / NoGuest / RoomCode / GuestName / RoomTypeId). */
export interface RoomListFilter { status?: number; unassigned?: boolean; noGuest?: boolean; roomCode?: string; guestName?: string; roomTypeId?: number }

/**
 * #116 (W1 — review lần 6; R-06-01-19 «xuất theo bộ lọc đang chọn»): MỘT nguồn tham số lọc cho trang lưới (SearchRooms + GetPriceGrid — R-06-01-13) VÀ Xuất Excel của hộp Chi tiết:
 * chip trạng thái (`roomChipParams`) + lọc cột / ô «Tìm tên khách» (`gridFindParams` của `appliedFind`). Tệp xuất = đúng các dòng lưới đang lọc (`roomsTotal`). Tác dụng phụ: không.
 * @param chip chip trạng thái đang chọn
 * @param find bộ lọc cột + tên khách ĐANG ÁP
 */
export function roomListFilter(chip: RoomChipKey, find: GridFind): RoomListFilter {
  return { ...roomChipParams(chip), ...gridFindParams(find) } as RoomListFilter;
}

/** #114b: giá trị đặt lại cho hàng lọc của BẢNG (`[(findValue)]`) từ bộ lọc đang áp — chỉ {@link TABLE_FIND_PARAMS} (không đưa `guestName` vào túi ô lọc của bảng). */
export function tableFindValue(find: GridFind): Record<string, string | number> {
  const out: Record<string, string | number> = {};
  for (const key of TABLE_FIND_PARAMS) { const value = find[key]; if (value !== null && value !== undefined) out[key] = value; }
  return out;
}

/**
 * #114b (dev CHỐT 2026-12-06) — một lần chốt ô «Tìm tên khách» của HÀNG CÔNG CỤ (`(searchChange)` của g-list-toolbar: Enter / ✕ / ngừng gõ 400 ms). Cùng luật từ khoá máy chủ
 * (`checkKeyword` ↔ `ReservationRules.CheckKeyword`): 1 ký tự ⇒ `wait` (không gọi API, giữ bộ lọc cũ, không báo đỏ) · xoá trắng ⇒ bỏ lọc tên (chỉ gọi khi đang lọc tên) ·
 * > 100 ⇒ `tooLong` (chốt dự phòng — ô của lõi chặn gõ quá `searchMaxlength`) · cùng tên đang áp ⇒ `same` · khác ⇒ `search` (nạp lại TRANG 1, ô lọc cột GIỮ). Tác dụng phụ: không.
 * @param value chữ ô tìm phát ra
 * @param applied bộ lọc đang áp
 */
export function guestSearchStep(value: string | null | undefined, applied: GridFind): { kind: 'search' | 'same' | 'wait' | 'tooLong'; find: GridFind } {
  const text = (value ?? '').trim();
  const check = checkKeyword(text);
  if (check.error) return { kind: 'tooLong', find: applied };
  if (check.keyword === null && text.length > 0) return { kind: 'wait', find: applied };
  if (check.keyword === applied.guestName) return { kind: 'same', find: applied };
  return { kind: 'search', find: { ...applied, guestName: check.keyword } };
}

/** Bộ lọc cột có đang lọc cột nào không. */
export function gridFindActive(find: GridFind): boolean { return GRID_FIND_PARAMS.some((key) => find[key] !== null && find[key] !== undefined); }

/**
 * #114b (dev CHỐT 2026-12-06): nguồn danh mục ô lọc «Loại phòng» — MỌI loại của đơn từ GetRoomCounts (`roomTypes`, không phụ thuộc trang / bộ lọc lưới); máy chủ cũ chưa trả
 * (`undefined` / không phải mảng) ⇒ các phòng-đơn hộp đã nạp (`knownRooms` — cách của #114). Tác dụng phụ: không.
 * @param countTypes `ReservationRoomCountsDTO.roomTypes`
 * @param known phòng-đơn đã nạp
 */
export function roomTypeFindSource(countTypes: readonly { id: number; name?: string | null }[] | null | undefined, known: Iterable<{ roomTypeId?: number | null; roomTypeName?: string | null }>): { roomTypeId?: number | null; roomTypeName?: string | null }[] {
  return Array.isArray(countTypes) ? countTypes.map((t) => ({ roomTypeId: t.id, roomTypeName: t.name })) : [...known];
}

/**
 * #114 — danh mục ô lọc «Loại phòng» = loại phòng CÓ trong đơn (#114b: nguồn {@link roomTypeFindSource}), sắp theo tên, không trùng. Trả CÙNG mảng `prev` khi nội dung không đổi
 * (ô lọc lõi đòi `items` trả cùng một mảng tới khi danh sách đổi). Tác dụng phụ: không.
 * @param rooms phòng-đơn đã nạp (`roomTypeId` + `roomTypeName`)
 * @param prev danh mục lần trước
 * @param fallbackName #116 (N2): tên dự phòng khi loại không có tên (khoá i18n `reservation.label.roomTypeRef` — không chuỗi cứng)
 */
export function roomTypeFindItems(rooms: Iterable<{ roomTypeId?: number | null; roomTypeName?: string | null }>, prev: readonly { id: number; name: string }[], fallbackName: (id: number) => string): { id: number; name: string }[] {
  const byId = new Map<number, string>();
  for (const r of rooms) if (typeof r.roomTypeId === 'number' && r.roomTypeId > 0 && !byId.has(r.roomTypeId)) byId.set(r.roomTypeId, (r.roomTypeName ?? '').trim() || fallbackName(r.roomTypeId));
  const next = [...byId].map(([id, name]) => ({ id, name })).sort((a, b) => a.name.localeCompare(b.name, 'vi') || a.id - b.id);
  const same = next.length === prev.length && next.every((x, i) => x.id === prev[i].id && x.name === prev[i].name);
  return same ? (prev as { id: number; name: string }[]) : next;
}
