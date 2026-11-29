// ticket-price-for-day-copy.util.ts — hàm THUẦN của hộp «Sao chép giá» (F-04-01 M2): kiểm điều kiện theo từng ô (R-04-01-30, 32), dựng lệnh đủ trường, khoá Áp dụng sao chép (R-04-01-36), pill trạng thái.

import {
  DAY_PRICE_ADJUST, DAY_PRICE_OVERWRITE,
  type CopyDayPriceCommand, type DayPriceCopyPreviewDTO, type DayPriceCopyStatus,
} from './ticket-price-for-day.model';
import { DAY_PRICE_MAX_DAYS, addDaysIso, dateValueToIso, inclusiveDays, isValidDayPrice } from './ticket-price-for-day.util';

const PREFIX = 'ticket-price-for-day';

export interface DayPriceCopyFormValue {
  sourcePartnerGroupId: number | null | undefined;
  sourceFromDate: unknown;
  sourceToDate: unknown;
  targetPartnerGroupId: number | null | undefined;
  targetFromDate: unknown;
  roomTypeIds: number[] | null | undefined;
  adjustMode: number | null | undefined;
  adjustDirection: number | null | undefined;
  adjustValue: number | null | undefined;
  overwriteMode: number | null | undefined;
}

export type DayPriceCopyField = keyof DayPriceCopyFormValue;

export interface DayPriceCopyError {
  field: DayPriceCopyField;
  key: string;
}

/** Ngày cuối khoảng đích = ngày đầu đích + (số ngày nguồn − 1); thiếu dữ liệu ⇒ null (dòng chỉ đọc của nhóm «Đích»). */
export function targetToIso(value: Pick<DayPriceCopyFormValue, 'sourceFromDate' | 'sourceToDate' | 'targetFromDate'>): string | null {
  const from = dateValueToIso(value.sourceFromDate);
  const to = dateValueToIso(value.sourceToDate);
  const target = dateValueToIso(value.targetFromDate);
  if (!from || !to || !target) return null;
  const days = inclusiveDays(from, to);
  return days < 1 || days > DAY_PRICE_MAX_DAYS ? null : addDaysIso(target, days - 1);
}

/** Loại control của từng ô hộp sao chép — quyết định dạng lỗi control đó vẽ được. */
export type DayPriceCopyControlKind = 'date' | 'select' | 'choice' | 'value';

export const DAY_PRICE_COPY_CONTROLS: Readonly<Record<DayPriceCopyField, DayPriceCopyControlKind>> = {
  sourcePartnerGroupId: 'select', sourceFromDate: 'date', sourceToDate: 'date', targetPartnerGroupId: 'select', targetFromDate: 'date', roomTypeIds: 'select',
  adjustMode: 'choice', adjustDirection: 'choice', adjustValue: 'value', overwriteMode: 'choice',
};

export interface DayPriceCopyFieldError {
  field: DayPriceCopyField;
  /** Giá trị cho control.setErrors — đúng dạng mà control của ô đó vẽ được. */
  errors: Record<string, unknown>;
}

/**
 * Chỗ hiện một câu lỗi (câu đã dịch của giao diện hoặc câu của máy chủ, tên trường C# hay camelCase).
 * ct-date / ô số / ô tiền vẽ lỗi dạng `{ messageKey }`; ô chọn danh sách vẽ khoá `server`; nhóm nút KHÔNG vẽ lỗi nào.
 * @returns null khi không ô nào vẽ được (không rõ trường, nhóm nút, ô điều chỉnh đang ẩn, câu rỗng) ⇒ nơi gọi báo bằng thông báo nhanh.
 */
export function copyFieldError(field: string | null | undefined, message: string | null | undefined, adjustMode: number | null | undefined): DayPriceCopyFieldError | null {
  const name = (field ? field.charAt(0).toLowerCase() + field.slice(1) : '') as DayPriceCopyField;
  if (!message || !Object.prototype.hasOwnProperty.call(DAY_PRICE_COPY_CONTROLS, name)) return null;
  const kind = DAY_PRICE_COPY_CONTROLS[name];
  if (kind === 'choice' || (name === 'adjustValue' && adjustMode === DAY_PRICE_ADJUST.keep)) return null;
  return { field: name, errors: kind === 'select' ? { server: message } : { copyRule: { messageKey: message } } };
}

/** Phần của một AbstractControl mà {@link placeCopyFieldError} cần. */
export interface DayPriceCopyErrorTarget {
  errors: Record<string, unknown> | null;
  setErrors(errors: Record<string, unknown>): void;
  markAsTouched(): void;
}

/**
 * Đặt câu lỗi tay dưới một ô và đánh dấu đã chạm. Ô tiền đang tự báo chuỗi bị từ chối (`moneyInput`, mô hình null) thì CHỈ đánh dấu đã chạm:
 * đè lên sẽ thành «Bạn chưa nhập giá trị điều chỉnh» trong khi ô đang có chữ.
 */
export function placeCopyFieldError(control: DayPriceCopyErrorTarget, errors: Record<string, unknown>): void {
  if (!control.errors?.['moneyInput']) control.setErrors(errors);
  control.markAsTouched();
}

/** Khoá lỗi do {@link copyFieldError} đặt bằng tay (lỗi nghiệp vụ của giao diện hoặc của máy chủ) — không validator nào của form tự sinh hai khoá này. */
export const DAY_PRICE_COPY_ERROR_KEYS: readonly string[] = ['copyRule', 'server'];

/** Phần của một AbstractControl mà {@link clearCopyFieldErrors} cần. */
export interface DayPriceCopyErrorHolder {
  errors: Record<string, unknown> | null;
  updateValueAndValidity(options?: { emitEvent?: boolean }): void;
}

/**
 * Tính lại các ô đang mang lỗi đặt tay: Angular chỉ tự xoá lỗi của ô VỪA SỬA, còn câu lỗi phụ thuộc nhiều ô (trần 92 ngày, nguồn trùng đích) phải được xoá khi người dùng sửa ô KHÁC.
 * Chạy lại validator của ô (lỗi «bắt buộc» còn đúng thì vẫn còn); ô không mang lỗi đặt tay giữ nguyên; không phát valueChanges. Gọi khi đổi tham số và trước mỗi lần Xem trước.
 */
export function clearCopyFieldErrors(controls: readonly DayPriceCopyErrorHolder[]): void {
  for (const control of controls) {
    if (control.errors && DAY_PRICE_COPY_ERROR_KEYS.some((key) => key in control.errors!)) control.updateValueAndValidity({ emitEvent: false });
  }
}

/** Kiểm ô điều chỉnh: hướng và giá trị đúng miền theo kiểu phần trăm / số tiền (R-04-01-32). */
function adjustError(value: DayPriceCopyFormValue): DayPriceCopyError | null {
  if (value.adjustMode === DAY_PRICE_ADJUST.keep) return null;
  if (value.adjustDirection === null || value.adjustDirection === undefined) return { field: 'adjustDirection', key: `${PREFIX}.err.adjustChoice` };
  const amount = value.adjustValue;
  if (amount === null || amount === undefined || (amount as unknown) === '') return { field: 'adjustValue', key: `${PREFIX}.err.noAdjustValue` };
  const n = Number(amount);
  if (value.adjustMode === DAY_PRICE_ADJUST.percent) {
    const twoDecimals = Math.abs(n * 100 - Math.round(n * 100)) < 1e-7;
    return Number.isFinite(n) && n >= 0 && n <= 1000 && twoDecimals ? null : { field: 'adjustValue', key: `${PREFIX}.err.adjustPercent` };
  }
  return isValidDayPrice(n) ? null : { field: 'adjustValue', key: `${PREFIX}.err.adjustAmount` };
}

/** Kiểm điều kiện Xem trước — trả lỗi ĐẦU TIÊN kèm ô để đặt dưới đúng ô; null = đủ (khi đó mới gọi máy chủ). */
export function copyError(value: DayPriceCopyFormValue): DayPriceCopyError | null {
  const error = (field: DayPriceCopyField, name: string): DayPriceCopyError => ({ field, key: `${PREFIX}.err.${name}` });
  if (!(Number(value.sourcePartnerGroupId ?? 0) > 0)) return error('sourcePartnerGroupId', 'copyNoSourceGroup');
  if (!(Number(value.targetPartnerGroupId ?? 0) > 0)) return error('targetPartnerGroupId', 'copyNoTargetGroup');
  const from = dateValueToIso(value.sourceFromDate);
  const to = dateValueToIso(value.sourceToDate);
  if (!from) return error('sourceFromDate', 'copyNoSourceRange');
  if (!to) return error('sourceToDate', 'copyNoSourceRange');
  const target = dateValueToIso(value.targetFromDate);
  if (!target) return error('targetFromDate', 'copyNoTargetFrom');
  if (!(value.roomTypeIds ?? []).length) return error('roomTypeIds', 'noRoomType');
  if (value.adjustMode === null || value.adjustMode === undefined) return error('adjustMode', 'adjustChoice');
  if (value.overwriteMode !== DAY_PRICE_OVERWRITE.skip && value.overwriteMode !== DAY_PRICE_OVERWRITE.overwrite) return error('overwriteMode', 'adjustChoice');
  const adjust = adjustError(value);
  if (adjust) return adjust;
  const days = inclusiveDays(from, to);
  if (days < 1) return error('sourceToDate', 'dateRangeInvalid');
  if (days > DAY_PRICE_MAX_DAYS) return error('sourceToDate', 'rangeTooLarge');
  if (Number(value.sourcePartnerGroupId) === Number(value.targetPartnerGroupId) && target === from) return error('targetFromDate', 'copySameTarget');
  return null;
}

/** Lệnh sao chép ĐỦ MƯỜI trường (không điều chỉnh ⇒ hướng và giá trị gửi null). Chỉ gọi sau khi copyError trả null. */
export function buildCopyCommand(value: DayPriceCopyFormValue): CopyDayPriceCommand {
  const keep = value.adjustMode === DAY_PRICE_ADJUST.keep;
  return {
    sourcePartnerGroupId: Number(value.sourcePartnerGroupId),
    sourceFromDate: dateValueToIso(value.sourceFromDate)!,
    sourceToDate: dateValueToIso(value.sourceToDate)!,
    targetPartnerGroupId: Number(value.targetPartnerGroupId),
    targetFromDate: dateValueToIso(value.targetFromDate)!,
    roomTypeIds: (value.roomTypeIds ?? []).map(Number),
    adjustMode: Number(value.adjustMode),
    adjustDirection: keep ? null : Number(value.adjustDirection),
    adjustValue: keep ? null : Number(value.adjustValue),
    overwriteMode: Number(value.overwriteMode),
  };
}

/** Dấu vân của mọi tham số: khác dấu vân lúc Xem trước ⇒ bảng xem trước bị xoá, Áp dụng sao chép khoá (R-04-01-36). */
export function copyFingerprint(value: DayPriceCopyFormValue): string {
  const keep = value.adjustMode === DAY_PRICE_ADJUST.keep;
  return JSON.stringify([
    value.sourcePartnerGroupId ?? null, dateValueToIso(value.sourceFromDate), dateValueToIso(value.sourceToDate),
    value.targetPartnerGroupId ?? null, dateValueToIso(value.targetFromDate),
    [...(value.roomTypeIds ?? [])].map(Number).sort((a, b) => a - b),
    value.adjustMode ?? null, keep ? null : value.adjustDirection ?? null, keep ? null : value.adjustValue ?? null, value.overwriteMode ?? null,
  ]);
}

/** Cộng ba loại ô bỏ qua. */
export function copySkipCount(preview: DayPriceCopyPreviewDTO): number {
  return preview.skipSourceEmptyCount + preview.skipTargetHasPriceCount + preview.skipUnchangedCount;
}

/** Cộng hai loại ô lỗi (giá âm, vượt trần). */
export function copyErrorCount(preview: DayPriceCopyPreviewDTO): number {
  return preview.negativeCount + preview.overMaxCount;
}

/** Lý do khoá Áp dụng sao chép khi đã có bảng: còn ô lỗi, hoặc không ô nào cần ghi; null = được bấm (R-04-01-36). */
export function copyBlockReason(preview: DayPriceCopyPreviewDTO): { key: string; params?: { n: number } } | null {
  const errors = copyErrorCount(preview);
  if (errors > 0) return { key: `${PREFIX}.copy.hasErrors`, params: { n: errors } };
  return preview.createCount + preview.updateCount > 0 ? null : { key: `${PREFIX}.err.noChange` };
}

/** Pill trạng thái một ô: «Tạo mới» / «Cập nhật», ba loại bỏ qua xám kèm lý do, hai loại lỗi đỏ. */
export function copyStatusView(status: DayPriceCopyStatus): { key: string; css: string } {
  const css: Record<DayPriceCopyStatus, string> = {
    TAO_MOI: 'g-badge g-badge--success',
    CAP_NHAT: 'g-badge g-badge--info',
    BO_QUA_NGUON_TRONG: 'g-badge',
    BO_QUA_DICH_CO_GIA: 'g-badge',
    BO_QUA_KHONG_DOI: 'g-badge',
    LOI_GIA_AM: 'g-badge g-badge--error',
    LOI_VUOT_TRAN: 'g-badge g-badge--error',
  };
  return { key: `${PREFIX}.status.${status}`, css: css[status] ?? 'g-badge' };
}
