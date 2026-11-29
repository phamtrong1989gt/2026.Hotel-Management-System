// ticket-price-early-late.util.ts — HÀM THUẦN của màn phụ phí đến sớm / về muộn (F-04-03): kiểm giá, dựng thân lệnh, khoá công tắc Hoạt động, tiêu đề đang bật khác, chặn xoá, giá bất thường.
// Không phụ thuộc Angular (chỉ import kiểu + hằng) để bài thử node nạp được (scripts/tests/ticket-price-early-late-*.test.mjs).

import {
  EAL_TYPE_CHECK_IN,
} from './ticket-price-early-late.model';
import type {
  TicketPriceEALCheckInDTO, TicketPriceEALCheckInItemDTO,
} from './ticket-price-early-late.model';
import {
  RATE_PRICE_FIELDS, findAbnormalPrices as findAbnormalAmong, isActiveLocked as lockedByItems, numOrNull, ratePriceValidator,
} from '../../shared/rate-price.util';
import type { RatePriceField, RatePriceWarning, RateTierValue } from '../../shared/rate-price.util';

// Phần chung với giá theo giờ nằm ở features/shared/rate-price.util; tệp này xuất lại dưới tên của màn.
export { buildEditPayload, decideActive, decideName, findOtherActive, isZeroPrice, numOrNull, syncActiveSwitch } from '../../shared/rate-price.util';

/** Bảy ô giá theo ĐÚNG thứ tự màn: Chủ nhật, Thứ hai … Thứ bảy (UI-04-03-10). */
export const EAL_PRICE_FIELDS = RATE_PRICE_FIELDS;

/** Tên một ô giá. */
export type EalPriceField = RatePriceField;

/** Validator một ô giá (R-04-03-18): số lẻ, âm, quá trần bị TỪ CHỐI kèm câu của màn. */
export const priceValidator = ratePriceValidator('ticket-price-early-late.priceInvalid');

/** Giá trị form của hộp tiêu đề (getRawValue). */
export interface EalHeaderForm {
  name?: string | null;
  roomTypeId?: number | null;
  partnerGroupId?: number | null;
  isActive?: boolean | null;
}

/** Thân lệnh THÊM tiêu đề: chỉ tên (đã cắt), loại phòng, nhóm — KHÔNG mang `isActive` (R-04-03-9). */
export function buildCreatePayload(value: EalHeaderForm): { name: string; roomTypeId: number | null; partnerGroupId: number | null } {
  return { name: (value.name ?? '').trim(), roomTypeId: numOrNull(value.roomTypeId), partnerGroupId: numOrNull(value.partnerGroupId) };
}

/** Tổng số mốc của hai loại theo bản chi tiết; chưa biết (bản của lưới, chưa có số đếm) ⇒ null. */
export function itemTotalOf(dto: Partial<TicketPriceEALCheckInDTO> | null | undefined): number | null {
  const early = numOrNull(dto?.checkInSomItemCount);
  const late = numOrNull(dto?.checkOutMuonItemCount);
  return early === null || late === null ? null : early + late;
}

/** Công tắc Hoạt động có bị KHOÁ không (R-04-03-9/10, UI-04-03-7): luật chung `isActiveLocked` với tổng số mốc hai loại. */
export function isActiveLocked(isCreate: boolean, dto: Partial<TicketPriceEALCheckInDTO> | null | undefined): boolean {
  return lockedByItems(isCreate, dto, itemTotalOf(dto));
}

/** Số giờ cuối chưa có giá của một loại mốc để hiện dải cảnh báo (R-04-03-31); không cảnh báo ⇒ null. */
export function missingToHourOf(dto: Partial<TicketPriceEALCheckInDTO> | null | undefined, type: number): number | null {
  const n = numOrNull(type === EAL_TYPE_CHECK_IN ? dto?.checkInSomMissingToHour : dto?.checkOutMuonMissingToHour);
  return n !== null && n > 0 ? n : null;
}

/** Giá trị form của hộp mốc. */
export type EalItemForm = RateTierValue;

/** Thân lệnh ghi mốc: tiêu đề cha + loại do màn truyền (không lấy từ ô nhập), giờ + bảy giá; `id` chỉ khi Sửa. */
export function buildItemPayload(value: EalItemForm, context: { headerId: number; type: number; id?: number | null }): Record<string, number | null> {
  const payload: Record<string, number | null> = { ticketPriceEALCheckInId: context.headerId, type: context.type, hour: numOrNull(value.hour) };
  for (const field of EAL_PRICE_FIELDS) payload[field] = numOrNull(value[field]);
  if (context.id) payload['id'] = context.id;
  return payload;
}

/** Một điểm bất thường của giá mốc (R-04-03-19). */
export type EalPriceWarning = RatePriceWarning;

/** Giá bất thường của mốc SẮP LƯU (R-04-03-19): chỉ so với các mốc CÙNG LOẠI, theo luật chung `findAbnormalPrices`. */
export function findAbnormalPrices(
  candidate: EalItemForm & { id?: number | null; type: number },
  siblings: ReadonlyArray<TicketPriceEALCheckInItemDTO>,
): EalPriceWarning[] {
  return findAbnormalAmong(candidate, siblings.filter((s) => s.type === candidate.type));
}
