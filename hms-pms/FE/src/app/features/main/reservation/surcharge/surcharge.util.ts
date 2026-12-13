// surcharge.util.ts — HÀM THUẦN của phụ phí thu tại chỗ (R-06-05-31, R-06-07-48): đọc xem trước của Folio (RoomChargePreview) cho MỘT phòng-đơn, dựng lệnh ghi một dòng (trang 1), đọc kết quả lô.
// Số tiền LUÔN do máy chủ tính; giao diện không tự tính. Test node `scripts/tests/reservation-surcharge.test.mjs`.
import { buildRoomChargePayload } from '../../folio/folio.dot3.util';
import { FOLIO_BATCH_RESULT, FOLIO_ROW_CODES, FolioBatchResultDTO, FolioRoomChargeParams, FolioRoomChargePreviewDTO, PostRoomChargePayload } from '../../folio/folio.model';

export type SurchargeBinding = 'EAL_IN' | 'EAL_OUT';

/** Trang bill nhận phụ phí thu tại chỗ (dev chốt UI-v4-3: trang 1, không hỏi). */
export const SURCHARGE_PAGE = 1;
/** Dòng xem trước thiếu ô giá / mốc giờ (FolioRules `THIEU_GIA`, `THIEU_MOC_GIO`) ⇒ báo quản lý khai giá. */
const MISSING_PRICE_CODES = ['THIEU_GIA', 'THIEU_MOC_GIO'];
/** Ghi chú «vượt mốc cao nhất» (BE `EarlyLatePriceResult.AboveHighestTier`). */
const ABOVE_HIGHEST = 'VUOT_MOC_CAO_NHAT';

/** Một khoản phụ phí ghi được: số tiền + cơ sở giá gửi lại lúc ghi (máy chủ so lại), ngày hệ thống làm ExpectedDate. */
export interface SurchargeLine { total: number; hours: number; overMax: boolean; basis: string | null; systemDate: string }

export type SurchargeQuote =
  | { kind: 'none' }
  | { kind: 'amount'; line: SurchargeLine }
  | { kind: 'posted' }
  | { kind: 'noPrice'; message: string };

/** `done` = đã nằm trên bill; `stale` = số tiền / trạng thái vừa đổi, đọc lại; `failed` = không ghi được. */
export type SurchargePostState = 'done' | 'stale' | 'failed';

/** Tham số xem trước của ĐÚNG một phòng-đơn; `checkoutTime` chỉ dùng cho phụ phí về muộn. */
export function surchargeParams(binding: SurchargeBinding, reservationId: number, reservationRoomId: number, checkoutTime: string | null = null): FolioRoomChargeParams {
  return { bindingCode: binding, reservationId, reservationRoomId, checkoutTime, pageIndex: 1, pageSize: 10 };
}

/** Xem trước → việc cần hiện. Chưa gán dịch vụ, không có dòng của phòng (trong ân hạn / không đủ điều kiện) ⇒ `none` (ẩn khối — dev chốt 2026-12-13). */
export function readSurcharge(dto: FolioRoomChargePreviewDTO | null | undefined, reservationRoomId: number): SurchargeQuote {
  if (!dto?.serviceId || !dto.systemDate || dto.notConfiguredMessage) return { kind: 'none' };
  const row = dto.rows.find((r) => r.reservationRoomId === reservationRoomId);
  if (!row) return { kind: 'none' };
  if (row.rowCode === FOLIO_ROW_CODES.Duplicate) return { kind: 'posted' };
  if (row.rowCode && MISSING_PRICE_CODES.includes(row.rowCode)) return { kind: 'noPrice', message: row.rowMessage ?? '' };
  if (!row.selectable || typeof row.total !== 'number') return { kind: 'none' };
  return { kind: 'amount', line: { total: row.total, hours: row.chargedHours ?? 0, overMax: row.notice === ABOVE_HIGHEST, basis: row.priceBasis ?? null, systemDate: dto.systemDate } };
}

/** Lệnh ghi MỘT dòng. `checkoutTime` chỉ đi kèm phụ phí về muộn (đến sớm tính theo giờ vào thực đã lưu). */
export function surchargePayload(binding: SurchargeBinding, reservationId: number, reservationRoomId: number, line: SurchargeLine, checkoutTime: string | null, requestId: string): PostRoomChargePayload {
  return buildRoomChargePayload(binding, [{ reservationRoomId, expectedTotal: line.total, expectedPriceBasis: line.basis }], SURCHARGE_PAGE, null, line.systemDate, reservationId,
    binding === 'EAL_OUT' ? checkoutTime : null, null, requestId);
}

/** Kết quả lô một dòng. Dòng trùng = người khác vừa ghi ⇒ `stale` (đọc lại sẽ thấy «đã ghi»). */
export function surchargePostState(result: FolioBatchResultDTO | null | undefined): SurchargePostState {
  const row = result?.rows[0];
  if (row?.result === FOLIO_BATCH_RESULT.Processed) return 'done';
  return row?.resultCode === FOLIO_ROW_CODES.Reconfirm || row?.resultCode === FOLIO_ROW_CODES.Duplicate ? 'stale' : 'failed';
}
