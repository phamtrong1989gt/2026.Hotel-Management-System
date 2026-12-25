// folio.dot3.util.ts — HÀM THUẦN của module Folio ĐỢT 3 (#31, A-136; không Angular, test bằng node — scripts/tests/folio-dot3.test.mjs):
//   (1) tập chọn của hộp tính tiền phòng (M17): chọn / bỏ theo dòng chọn được, «chọn tất cả theo bộ lọc», tổng tạm tính + số lô, thân lệnh Commit;
//   (2) bảng kết quả lô (M19 / M7): đếm, Thử lại / Tiếp tục (gửi ĐỦ dòng như lần đầu + mã lô gốc — decisions #41), «Xác nhận lại» = lô MỚI với số tiền mới;
//   (3) M7: dòng nhập → thân lệnh, bảng xem trước còn hợp lệ không (đổi dòng ⇒ phải xem trước lại);
//   (4) F-08-08 (M21): dòng từ giao dịch đã chọn, dòng cân gợi ý theo bill, đủ điều kiện xác nhận (mọi bill về 0);
//   (5) M5 «Lưu và thêm mới» GIỮ dịch vụ / phòng / Folio / trang, đặt lại số lượng 1, giá niêm yết, chiết khấu 0 (BR-M08-047, R-08-02-17).
import {
  AdjustAfterPayload, FOLIO_BATCH_REQUEST_ID_MAX, FOLIO_BATCH_RESULT, FOLIO_BATCH_STATUS, FOLIO_ROW_CODES, FolioAdjustBalancePayload, FolioAdjustLinePayload, FolioAdjustResultDTO,
  FolioBatchResultDTO, FolioBatchRowDTO, FolioRoomChargeLinePayload, FolioRoomChargePreviewDTO, FolioRoomChargeRowDTO, FolioServiceByRoomLinePayload, FolioServiceOptionDTO, FolioTransactionDTO, PostRoomChargePayload,
  PostServiceByRoomPayload,
} from './folio.model';

// ───────────────────────── (1) Tập chọn tiền phòng ─────────────────────────

/** Một dòng đã chọn: số tiền tạm tính và cơ sở giá ĐANG HIỆN cho người dùng (máy chủ so lại lúc ghi — R-08-06-17, 27). */
export interface RoomChargePick { reservationRoomId: number; total: number; basis: string | null; label: string }

/** Chỉ dòng `selectable` (hợp lệ, không trùng, không chỉ xem) và có số tiền mới chọn được (R-08-06-10, 16). */
export function canPickRoomCharge(row: Pick<FolioRoomChargeRowDTO, 'selectable' | 'total'> | null | undefined): boolean {
  return !!row && row.selectable === true && typeof row.total === 'number';
}

/** Đảo chọn MỘT dòng; dòng không chọn được thì bỏ qua. Trả MAP MỚI (không sửa map cũ). */
export function togglePick(picks: ReadonlyMap<number, RoomChargePick>, row: FolioRoomChargeRowDTO): Map<number, RoomChargePick> {
  const next = new Map(picks);
  if (next.has(row.reservationRoomId)) next.delete(row.reservationRoomId);
  else if (canPickRoomCharge(row)) next.set(row.reservationRoomId, pickOf(row));
  return next;
}

/** «Chọn tất cả theo bộ lọc» (R-08-06-23): thay tập chọn bằng TẬP CHỌN máy chủ trả (mọi trang), bỏ dòng không chọn được. */
export function picksFromSelection(selection: readonly FolioRoomChargeRowDTO[]): Map<number, RoomChargePick> {
  const next = new Map<number, RoomChargePick>();
  for (const row of selection) if (canPickRoomCharge(row)) next.set(row.reservationRoomId, pickOf(row));
  return next;
}

/**
 * Số phòng của từng phòng-đơn đã thấy ở lần xem trước (dòng của trang đang hiện + TẬP CHỌN mọi trang) — bảng kết quả lô nói «P.103» thay cho Id phòng-đơn (dev 2026-12-24, S1a).
 * Ghi vào `into` (giữ qua các lần nạp trang) rồi trả lại chính nó.
 */
export function roomCodeIndex(preview: Pick<FolioRoomChargePreviewDTO, 'rows' | 'selection'> | null | undefined, into: Map<number, string | null> = new Map()): Map<number, string | null> {
  for (const row of [...(preview?.rows ?? []), ...(preview?.selection ?? [])]) into.set(row.reservationRoomId, row.roomCode ?? null);
  return into;
}

/** Cột «Phòng» của bảng kết quả lô: số phòng theo phòng-đơn của dòng; chưa biết số phòng ⇒ «—». */
export function batchRoomText(row: Pick<FolioBatchRowDTO, 'reservationRoomId'>, roomCodes: ReadonlyMap<number, string | null>): string {
  return roomCodes.get(row.reservationRoomId) ?? '—';
}

/**
 * Cột «Folio» của bảng xem trước tiền phòng: sổ quỹ chung (không có Folio phòng-đơn) ⇒ «Sổ quỹ chung»; Folio phòng-đơn ⇒ «P.103 · Folio 10» (số phòng lấy theo chính phòng-đơn đó nếu đã thấy,
 * chưa thấy thì chỉ «Folio 10» — KHÔNG đoán «chưa gán phòng»). Không hiện số Id trần (dev 2026-12-24, S1a).
 */
export function folioWhereText(folioReservationRoomId: number | null | undefined, roomCodes: ReadonlyMap<number, string | null>, translate: (key: string, params?: object) => string): string {
  if (!folioReservationRoomId) return translate('folio.card.main');
  const folio = translate('folio.main.folio', { code: folioReservationRoomId });
  const room = roomCodes.get(folioReservationRoomId);
  return room ? `${translate('folio.card.room', { room })} · ${folio}` : folio;
}

/** Dựng mục tập chọn từ một dòng xem trước (số tiền + cơ sở giá đang hiện). */
function pickOf(row: FolioRoomChargeRowDTO): RoomChargePick {
  return { reservationRoomId: row.reservationRoomId, total: row.total as number, basis: row.priceBasis ?? null, label: `${row.roomCode ?? '—'} · ${row.bookingReference}` };
}

/** Tóm tắt hộp xác nhận (M18): số dòng, tổng tạm tính của CẢ tập chọn, số lô CF-10 (R-08-06-27). */
export function pickSummary(picks: ReadonlyMap<number, RoomChargePick>, perBatch: number): { count: number; total: number; batches: number } {
  const list = [...picks.values()];
  const size = Math.max(1, Math.floor(perBatch) || 1);
  return { count: list.length, total: list.reduce((s, p) => s + p.total, 0), batches: Math.ceil(list.length / size) };
}

/** Phạm vi một đơn vượt CF-10 dòng ⇒ máy chủ chặn ERR-LIMIT (R-08-06-23): khoá nút sớm. Phạm vi khách sạn tự chia lô. */
export function pickOverLimit(count: number, perBatch: number, scopeOrder: boolean, hardMax = 1000): boolean {
  return count > hardMax || (scopeOrder && count > perBatch);
}

/** Dòng của lệnh theo thứ tự phòng-đơn tăng dần (cùng thứ tự máy chủ chạy). */
export function pickLines(picks: ReadonlyMap<number, RoomChargePick>): FolioRoomChargeLinePayload[] {
  return [...picks.values()].sort((a, b) => a.reservationRoomId - b.reservationRoomId)
    .map((p) => ({ reservationRoomId: p.reservationRoomId, expectedTotal: p.total, expectedPriceBasis: p.basis }));
}

/** Thân lệnh Commit — LUÔN đủ trường (lessons #13). `retryOf` có giá trị ⇒ Thử lại / Tiếp tục CHÍNH lô (dòng phải giữ nguyên như lần đầu). */
export function buildRoomChargePayload(
  bindingCode: string, lines: FolioRoomChargeLinePayload[], page: number | null, note: string | null, expectedDate: string | null, reservationId: number | null,
  checkoutTime: string | null, retryOf: string | null, requestId: string,
): PostRoomChargePayload {
  const cleanNote = note === null ? null : String(note).trim() || null;
  return { bindingCode, reservationId, checkoutTime: lines.length === 1 ? checkoutTime : null, page, note: cleanNote, lines: lines.map((l) => ({ ...l })), retryOfRequestId: retryOf, expectedDate, requestId };
}

/**
 * Phòng-đơn cần ô «Giờ ra» (R-08-06-10): máy chủ chỉ ra ĐÚNG MỘT phòng thiếu giờ (`checkoutRoomId`) VÀ hộp đang thu hẹp vào một phòng hoặc phạm vi chỉ có một dòng.
 * Nhiều phòng ⇒ null (bấm «Nhập giờ ra» trên dòng để thu hẹp), tránh làm mất các dòng khác.
 */
export function roomChargeTimeRoom(dto: { checkoutRoomId?: number | null; countAll: number }, scopeRoomId: number | null): number | null {
  const id = dto.checkoutRoomId ?? null;
  return id !== null && (scopeRoomId !== null || dto.countAll <= 1) ? id : null;
}

/** Lỗi ô «Giờ ra» (chuỗi «yyyy-MM-ddTHH:mm»): trống · trước giờ vào · sau «bây giờ» (cùng cận với máy chủ — máy chủ kiểm lại). */
export function roomChargeTimeIssue(stamp: string | null, inTime: string | null | undefined, now: string): 'required' | 'before' | 'future' | null {
  if (!stamp) return 'required';
  const at = stamp.slice(0, 16);
  if (inTime && at < inTime.slice(0, 16).replace(' ', 'T')) return 'before';
  return at > now.slice(0, 16) ? 'future' : null;
}

/** Giờ ra gửi kèm lệnh ghi: CHỈ khi lệnh có đúng một dòng và đó là phòng đang có ô «Giờ ra». */
export function checkoutTimeFor(lines: readonly FolioRoomChargeLinePayload[], timeRoomId: number | null, stamp: string | null): string | null {
  return lines.length === 1 && lines[0].reservationRoomId === timeRoomId ? stamp : null;
}

/** Mã lô hợp lệ với máy chủ (≤ 48, không «#»). */
export function batchRequestIdOk(id: string | null | undefined): boolean {
  return typeof id === 'string' && id.length > 0 && id.length <= FOLIO_BATCH_REQUEST_ID_MAX && !id.includes('#');
}

// ───────────────────────── (2) Kết quả lô ─────────────────────────

export interface BatchView {
  processed: number; skipped: number; errors: number; notProcessed: number; dayStopped: boolean; duplicate: boolean;
  /** Thử lại dòng Lỗi / Tiếp tục sau ERR-DAY được (lô đã khép, còn dòng Lỗi hoặc Chưa xử lý). */
  canRetry: boolean;
  /** Dòng «Cần xác nhận lại» (số tiền MỚI) — Commit lại là MỘT LÔ MỚI (R-08-06-19). */
  reconfirm: FolioRoomChargeLinePayload[];
}

/** Đọc bảng kết quả lô (M19 / M7 Kết quả). */
export function batchView(result: FolioBatchResultDTO | null | undefined): BatchView {
  const rows = result?.rows ?? [];
  const dayStopped = result?.status === FOLIO_BATCH_STATUS.StoppedByDayError || result?.resultCode === FOLIO_ROW_CODES.ErrDay;
  const errors = rows.filter((r) => r.result === FOLIO_BATCH_RESULT.Error).length;
  const notProcessed = rows.filter((r) => r.result === FOLIO_BATCH_RESULT.NotProcessed).length;
  const running = result?.status === FOLIO_BATCH_STATUS.Running;
  return {
    processed: rows.filter((r) => r.result === FOLIO_BATCH_RESULT.Processed).length,
    skipped: rows.filter((r) => r.result === FOLIO_BATCH_RESULT.Skipped).length,
    errors, notProcessed, dayStopped, duplicate: !!result?.isDuplicate,
    canRetry: !!result && !running && !!result.batchRequestId && (errors > 0 || notProcessed > 0),
    reconfirm: rows.filter((r) => r.result === FOLIO_BATCH_RESULT.Skipped && r.resultCode === FOLIO_ROW_CODES.Reconfirm && typeof r.total === 'number')
      .map((r) => ({ reservationRoomId: r.reservationRoomId, expectedTotal: r.total as number, expectedPriceBasis: null })),
  };
}

/** Khoá tô màu kết quả dòng (pill): đã ghi · bỏ qua · lỗi · chưa xử lý. */
export function batchRowTone(result: number): 'success' | 'warn' | 'error' | 'info' {
  return result === FOLIO_BATCH_RESULT.Processed ? 'success' : result === FOLIO_BATCH_RESULT.Skipped ? 'warn' : result === FOLIO_BATCH_RESULT.Error ? 'error' : 'info';
}

// ───────────────────────── (3) M7 ghi dịch vụ theo số phòng ─────────────────────────

/** Một dòng bảng nhập của M7 (phòng-đơn đang ở của đơn, dịch vụ, sản phẩm, số lượng, trang tuỳ chọn). */
export interface ServiceByRoomRow { reservationRoomId: number | null; serviceId: number | null; productId: number | null; quantity: number | null; page: number | null }

/** Dòng trống mới (số lượng mặc định 1). */
export function newServiceByRoomRow(): ServiceByRoomRow {
  return { reservationRoomId: null, serviceId: null, productId: null, quantity: 1, page: null };
}

/** Thân lệnh M7 — LUÔN đủ trường; dòng thiếu phòng-đơn / dịch vụ vẫn gửi (máy chủ trả Chặn theo dòng, không đoán ở FE). */
export function buildServiceByRoomPayload(
  rows: readonly ServiceByRoomRow[], reservationId: number | null, page: number | null, expectedDate: string | null, preview: boolean, requestId: string | null, retryOf: string | null,
): PostServiceByRoomPayload {
  const lines: FolioServiceByRoomLinePayload[] = rows.map((r) => ({ roomId: null, reservationRoomId: r.reservationRoomId, serviceId: r.serviceId, productId: r.productId, quantity: r.quantity, page: r.page }));
  return { preview, reservationId, page, lines, retryOfRequestId: preview ? null : retryOf, expectedDate, requestId: preview ? null : requestId };
}

/** Dấu nội dung của bảng nhập: bảng xem trước chỉ còn đúng khi dấu này KHÔNG đổi sau lần xem trước. */
export function rowsSignature(rows: readonly ServiceByRoomRow[], page: number | null): string {
  return JSON.stringify([page, rows.map((r) => [r.reservationRoomId, r.serviceId, r.productId, r.quantity, r.page])]);
}

/** «Xác nhận và ghi» chỉ mở khi đã xem trước ĐÚNG bảng đang nhập, có ≥ 1 dòng hợp lệ và KHÔNG còn dòng Chặn (mục Giao diện F-08-02; decisions #44). */
export function serviceByRoomCanConfirm(preview: FolioBatchResultDTO | null | undefined, previewSignature: string | null, currentSignature: string): boolean {
  if (!preview || previewSignature !== currentSignature) return false;
  const rows = preview.rows ?? [];
  return rows.length > 0 && rows.every((r) => r.resultCode === FOLIO_ROW_CODES.Valid);
}

// ───────────────────────── (4) F-08-08 điều chỉnh sau Check-out ─────────────────────────

/** Dòng điều chỉnh dựng từ giao dịch đã chọn ở M1: thanh toán ⇒ đảo dấu; doanh thu ⇒ điều chỉnh theo số tiền (người dùng nhập D). Dòng đảo dấu / huỷ / điều chỉnh không nhận. */
export function adjustLinesFromRows(rows: readonly FolioTransactionDTO[], page: number | null): FolioAdjustLinePayload[] {
  return rows.filter((r) => !r.isCancelled && r.page !== 100 && (r.referentType === null || r.referentType === undefined || r.referentType === 3) && (r.postMode ?? 0) !== 1)
    .map((r) => (r.nature === 1
      ? { kind: 'reverse', rootId: r.id, mode: null, quantity: null, amount: null, percent: null, products: null, serviceId: null, price: null, useReservationRoomId: null, hasRealCash: true, page }
      : { kind: 'edit', rootId: r.id, mode: 'amount', quantity: null, amount: null, percent: null, products: null, serviceId: null, price: null, useReservationRoomId: null, hasRealCash: null, page }) as FolioAdjustLinePayload);
}

/** Dòng cân gợi ý theo bill của bản xem trước: S &gt; 0 ⇒ thanh toán (hoặc công nợ khi đơn có đối tác khác Khách lẻ); S &lt; 0 ⇒ hoàn tiền; S = 0 ⇒ không có (R-08-08-16). */
export function suggestBalances(preview: FolioAdjustResultDTO | null | undefined, serviceByKind: Readonly<Record<number, number | null>>): FolioAdjustBalancePayload[] {
  return (preview?.bills ?? []).filter((b) => b.sum !== 0 && b.suggestedKind !== null && b.suggestedKind !== undefined)
    .map((b) => ({ page: b.page, kind: b.suggestedKind as number, serviceId: serviceByKind[b.suggestedKind as number] ?? null, amount: Math.abs(b.sum), paymentRef: null }));
}

/** Thân lệnh F-08-08 — LUÔN đủ trường; xem trước không mang mã chống lặp. */
export function buildAdjustPayload(
  reservationId: number, page: number | null, lines: FolioAdjustLinePayload[], balances: FolioAdjustBalancePayload[], reason: string | null, expectedDate: string | null,
  preview: boolean, requestId: string | null,
): AdjustAfterPayload {
  const r = reason === null ? null : String(reason).trim() || null;
  return { preview, reservationId, page, lines: lines.map((l) => ({ ...l })), balances: balances.map((b) => ({ ...b })), reason: r, expectedDate, requestId: preview ? null : requestId };
}

/** «Xác nhận điều chỉnh» chỉ mở khi: đơn thoả điều kiện, có ≥ 1 dòng, mọi bill bị chạm về ĐÚNG 0 theo bản xem trước MỚI NHẤT của chính nội dung đang nhập, có lý do (R-08-08-16, 19). */
export function adjustCanConfirm(preview: FolioAdjustResultDTO | null | undefined, previewSignature: string | null, currentSignature: string, reason: string | null): boolean {
  if (!preview || !preview.eligible || previewSignature !== currentSignature) return false;
  if (!String(reason ?? '').trim()) return false;
  return preview.lines.length > 0 && preview.bills.length > 0 && preview.bills.every((b) => b.balanceAfter === 0);
}

/** Dấu nội dung của lần điều chỉnh (dòng + dòng cân + trang). */
export function adjustSignature(page: number | null, lines: readonly FolioAdjustLinePayload[], balances: readonly FolioAdjustBalancePayload[]): string {
  return JSON.stringify([page, lines, balances]);
}

// ───────────────────────── (5) M5 «Lưu và thêm mới» ─────────────────────────

/**
 * Giá trị đặt lại sau «Lưu và thêm mới» (BR-M08-047, R-08-02-17): GIỮ dịch vụ, phòng phát sinh, Folio, trang; số lượng 1, giá về giá niêm yết của dịch vụ đang chọn, chiết khấu 0 (trống),
 * ghi chú / lý do trống. `kept` là giá trị form TRƯỚC khi khung footer đưa form về giá trị lúc mở.
 */
export function resetForNextValues(
  kept: { serviceId: unknown; useReservationRoomId: unknown; folioReservationRoomId: unknown; page: unknown },
  service: Pick<FolioServiceOptionDTO, 'price'> | null,
): Record<string, unknown> {
  return {
    serviceId: kept.serviceId ?? null, useReservationRoomId: kept.useReservationRoomId ?? null, folioReservationRoomId: kept.folioReservationRoomId ?? null, page: kept.page ?? null,
    quantity: 1, price: service ? service.price : null, discountRate: null, discountPrice: null, note: null,
  };
}
