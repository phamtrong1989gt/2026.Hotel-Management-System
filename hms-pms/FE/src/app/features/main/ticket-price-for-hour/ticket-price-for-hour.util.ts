// ticket-price-for-hour.util.ts — HÀM THUẦN của màn giá theo giờ (F-04-02): kiểm giá, dựng thân lệnh, khoá công tắc Hoạt động, tiêu đề đang bật khác, cảnh báo thiếu mốc, giá bất thường, tham số giá giờ.
// Không phụ thuộc Angular (chỉ import kiểu + hằng) để bài thử node nạp được (scripts/tests/ticket-price-for-hour-*.test.mjs).

import {
  HOUR_MODE_LARGEST, HOUR_MODE_SMALLEST,
} from './ticket-price-for-hour.model';
import type {
  TicketPriceForHourDTO, TicketPriceHourSettingDTO, TicketPriceHourSettingWarningsDTO,
} from './ticket-price-for-hour.model';
import { RATE_PRICE_FIELDS, isActiveLocked as lockedByItems, numOrNull, ratePriceValidator } from '../../shared/rate-price.util';
import { editStamp } from '../../shared/catalog-edit-stamp.util';
import type { RatePriceField, RatePriceWarning, RateTierValue } from '../../shared/rate-price.util';

// Phần chung với phụ phí đến sớm / về muộn nằm ở features/shared/rate-price.util; tệp này xuất lại dưới tên của màn.
export { buildEditPayload, decideActive, decideName, findAbnormalPrices, findOtherActive, isZeroPrice, numOrNull, syncActiveSwitch } from '../../shared/rate-price.util';

/** Bảy ô giá theo ĐÚNG thứ tự màn: Chủ nhật, Thứ hai … Thứ bảy (UI-04-02-9). */
export const HOUR_PRICE_FIELDS = RATE_PRICE_FIELDS;

/** Tên một ô giá. */
export type HourPriceField = RatePriceField;

/** Validator một ô giá (R-04-02-17): số lẻ, âm, quá trần bị TỪ CHỐI kèm câu của màn. */
export const priceValidator = ratePriceValidator('ticket-price-for-hour.priceInvalid');

/** Giá trị form của hộp tiêu đề (getRawValue). */
export interface HourHeaderForm {
  name?: string | null;
  roomTypeId?: number | null;
  partnerGroupId?: number | null;
  isActive?: boolean | null;
}

/** Thân lệnh THÊM tiêu đề: chỉ tên (đã cắt), loại phòng, nhóm — KHÔNG mang `isActive` (R-04-02-9). */
export function buildCreatePayload(value: HourHeaderForm): { name: string; roomTypeId: number | null; partnerGroupId: number | null } {
  return { name: (value.name ?? '').trim(), roomTypeId: numOrNull(value.roomTypeId), partnerGroupId: numOrNull(value.partnerGroupId) };
}

/** Số mốc theo bản chi tiết; chưa biết (bản của lưới chưa có số đếm) ⇒ null. */
export function itemCountOf(dto: Partial<TicketPriceForHourDTO> | null | undefined): number | null {
  return numOrNull(dto?.itemCount);
}

/** Công tắc Hoạt động có bị KHOÁ không (R-04-02-9/10, UI-04-02-7): luật chung `isActiveLocked` với số mốc của tiêu đề. */
export function isActiveLocked(isCreate: boolean, dto: Partial<TicketPriceForHourDTO> | null | undefined): boolean {
  return lockedByItems(isCreate, dto, itemCountOf(dto));
}

/** Dải cảnh báo thiếu mốc trên bảng mốc: khoá i18n + tham số. */
export interface HourTierWarning {
  key: string;
  params: Record<string, unknown>;
}

/**
 * Cảnh báo thiếu mốc (R-04-02-28), chỉ cho tiêu đề ĐANG BẬT: (a) chưa có mốc nào ⇒ nêu loại phòng và nhóm; (b) máy chủ trả số giờ thiếu (cách chọn 1, mốc nhỏ nhất lớn hơn 1) ⇒ «từ 1 đến N».
 * Không cảnh báo ⇒ null.
 */
export function tierWarningOf(dto: Partial<TicketPriceForHourDTO> | null | undefined): HourTierWarning | null {
  if (dto?.isActive !== true) return null;
  if (itemCountOf(dto) === 0) {
    return { key: 'ticket-price-for-hour.missing.noItems', params: { roomType: dto.roomTypeName ?? '', group: dto.partnerGroupName ?? '' } };
  }
  const to = numOrNull(dto.missingToHour);
  return to !== null && to > 0 ? { key: 'ticket-price-for-hour.missing.range', params: { to } } : null;
}

/** Giá trị form của hộp mốc. */
export type HourItemForm = RateTierValue;

/** Thân lệnh ghi mốc: tiêu đề cha do màn truyền (không lấy từ ô nhập), giờ + bảy giá; `id` chỉ khi Sửa. */
export function buildItemPayload(value: HourItemForm, context: { headerId: number; id?: number | null }): Record<string, number | null> {
  const payload: Record<string, number | null> = { ticketPriceForHourId: context.headerId, hour: numOrNull(value.hour) };
  for (const field of HOUR_PRICE_FIELDS) payload[field] = numOrNull(value[field]);
  if (context.id) payload['id'] = context.id;
  return payload;
}

/** Một điểm bất thường của giá mốc (R-04-02-18). */
export type HourPriceWarning = RatePriceWarning;

// ─── Tham số giá giờ (R-04-02-30…33) ─────────────────────────────────────────

/** Hai tham số ở dạng đã chuẩn hoá. */
export interface HourSettingValue {
  hourTierMode: number | null;
  hourToDayAfterHours: number | null;
}

/**
 * Thân lệnh lưu tham số: LUÔN mang đủ HAI khoá (số giờ trống gửi `null` = không chuyển giá ngày — bỏ khoá thì máy chủ hiểu là xoá giá trị mà người dùng không thấy). Ô số giờ là ô chữ: toàn khoảng trắng là trống;
 * chữ không đọc được cũng ra `null` ở đây nên PHẢI bị validator của ô chặn trước khi gọi (form không hợp lệ thì không gửi).
 */
export function buildSettingPayload(value: { hourTierMode?: unknown; hourToDayAfterHours?: unknown } | null | undefined): HourSettingValue {
  const hours = value?.hourToDayAfterHours;
  return { hourTierMode: numOrNull(value?.hourTierMode), hourToDayAfterHours: numOrNull(typeof hours === 'string' ? hours.trim() : hours) };
}

/** Thân lệnh lưu tham số gửi thật: hai tham số + khách sạn của hộp LÚC MỞ + mốc của dòng tham số (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03). */
export interface HourSettingSaveBody extends HourSettingValue {
  hotelId: number | null;
  expectedUpdatedDate: string | null;
}

/**
 * Dựng thân lưu tham số từ giá trị form + bản đọc lúc mở (`dto` của GetSetting): `hotelId` để máy chủ TỪ CHỐI khi khách sạn đã đổi (không ghi nhầm khách sạn), `expectedUpdatedDate` = mốc dòng tham số
 * (`updatedDate ?? createdDate`; null khi khách sạn chưa có dòng) để máy chủ chặn «người ghi sau thắng» — lệch ⇒ ERR-STATE, hộp nạp lại.
 */
export function buildSettingSaveBody(value: { hourTierMode?: unknown; hourToDayAfterHours?: unknown } | null | undefined, dto: TicketPriceHourSettingDTO | null | undefined): HourSettingSaveBody {
  const hotelId = typeof dto?.hotelId === 'number' && dto.hotelId > 0 ? dto.hotelId : null;
  return { ...buildSettingPayload(value), hotelId, expectedUpdatedDate: editStamp(dto) };
}

/**
 * Lỗi mức form «chưa đổi» để nút «Lưu tham số» khoá (R-04-02-31): chưa nạp được giá trị đang dùng (`baseline` null) hoặc hai ô bằng giá trị đang dùng ⇒ `{ unchanged: true }`; đã đổi ⇒ null.
 * Ô trống và null là một.
 */
export function settingUnchangedError(baseline: HourSettingValue | null, value: { hourTierMode?: unknown; hourToDayAfterHours?: unknown }): { unchanged: true } | null {
  if (!baseline) return { unchanged: true };
  const now = buildSettingPayload(value);
  const same = now.hourTierMode === baseline.hourTierMode && now.hourToDayAfterHours === baseline.hourToDayAfterHours;
  return same ? { unchanged: true } : null;
}

/** Một lựa chọn «Cách chọn mốc». */
export interface HourTierModeOption { id: number; name: string; }

/**
 * Hai lựa chọn của ô «Cách chọn mốc»: tên lấy từ categoryData `hourTierModes` (enum của máy chủ), vắng thì dùng nhãn i18n; lựa chọn mặc định (0) thêm hậu tố «(mặc định)».
 */
export function tierModeOptions(category: unknown, labels: { smallest: string; largest: string; defaultSuffix: string }): HourTierModeOption[] {
  const list = Array.isArray(category) ? (category as Array<{ id?: unknown; name?: unknown }>) : [];
  const nameOf = (id: number, fallback: string) => {
    const found = list.find((x) => numOrNull(x?.id) === id);
    return typeof found?.name === 'string' && found.name.trim() !== '' ? found.name : fallback;
  };
  return [
    { id: HOUR_MODE_SMALLEST, name: `${nameOf(HOUR_MODE_SMALLEST, labels.smallest)} ${labels.defaultSuffix}` },
    { id: HOUR_MODE_LARGEST, name: nameOf(HOUR_MODE_LARGEST, labels.largest) },
  ];
}

/** Dải tóm tắt tham số dưới tiêu đề màn danh sách (UI-04-02-6): khoá i18n của hai phần; chưa đọc được ⇒ null (không hiện giá trị đoán). */
export function settingSummary(setting: TicketPriceHourSettingDTO | null | undefined): { modeKey: string; dayKey: string; hours: number | null } | null {
  const mode = numOrNull(setting?.hourTierMode);
  if (mode !== HOUR_MODE_SMALLEST && mode !== HOUR_MODE_LARGEST) return null;
  const hours = numOrNull(setting?.hourToDayAfterHours);
  return {
    modeKey: `ticket-price-for-hour.summary.mode-${mode}`,
    dayKey: hours === null ? 'ticket-price-for-hour.summary.noDay' : 'ticket-price-for-hour.summary.day',
    hours,
  };
}

/** Một dòng của hộp cảnh báo sau lưu (M9): câu nguyên văn của máy chủ (`text`) hoặc khoá i18n + tham số. */
export type HourSettingWarningLine = { text: string } | { key: string; params: Record<string, unknown> };

/**
 * Các dòng của hộp M9 (R-04-02-33): (a) câu của máy chủ rồi mỗi cặp (loại phòng, nhóm) một dòng, thừa quá danh sách trả về thì một dòng «còn N cặp»;
 * (b) số và tên tiêu đề giá giờ, rồi số và tên tiêu đề phụ phí có mốc nhỏ nhất lớn hơn 1. Không có cảnh báo ⇒ mảng rỗng (không mở hộp).
 */
export function settingWarningLines(warnings: TicketPriceHourSettingWarningsDTO | null | undefined): HourSettingWarningLine[] {
  if (!warnings) return [];
  const lines: HourSettingWarningLine[] = [];
  const pairs = warnings.missingDayPricePairs ?? [];
  const pairCount = numOrNull(warnings.missingDayPricePairCount) ?? 0;
  if (pairCount > 0) {
    if (warnings.missingDayPriceMessage) lines.push({ text: warnings.missingDayPriceMessage });
    for (const pair of pairs) lines.push({ key: 'ticket-price-for-hour.warning.pair', params: { roomType: pair.roomTypeName, group: pair.partnerGroupName } });
    if (pairCount > pairs.length) lines.push({ key: 'ticket-price-for-hour.warning.morePairs', params: { n: pairCount - pairs.length } });
  }
  const hourNames = warnings.hourHeaderNames ?? [];
  if (hourNames.length) lines.push({ key: 'ticket-price-for-hour.warning.hourHeaders', params: { n: hourNames.length, names: hourNames.join(', ') } });
  const ealNames = warnings.ealHeaderNames ?? [];
  if (ealNames.length) lines.push({ key: 'ticket-price-for-hour.warning.ealHeaders', params: { n: ealNames.length, names: ealNames.join(', ') } });
  return lines;
}
