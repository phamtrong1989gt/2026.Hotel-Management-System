// notification-setting.util.ts — HÀM THUẦN của trang «Tham số gửi thông báo» (không Angular / DOM; test node `scripts/tests/notification-setting-util.test.mjs`):
// đổi DTO ↔ giá trị form, lỗi từng ô (R-14-03-22 / 23), kiểm chéo thử lại (R-14-03-24), nút Lưu (UI-14-03-8), gộp ô chưa chạm với giá trị mới (lessons #20),
// payload ĐỦ trường (lessons #13) và cờ xác nhận cảnh báo chỉ gắn cho ĐÚNG bản người dùng đã xác nhận (R-14-03-25 / 26).

import { integerOrNull } from '../shift-definition/shift-definition.util';
import {
  NOTIFICATION_SETTING_CONFIRM_REQUIRED, NOTIFICATION_SETTING_RANGES, NOTIFICATION_SETTING_WARNING_RETENTION, NOTIFICATION_SETTING_WARNING_SCAN,
  type EditNotificationSettingPayload, type NotificationSettingFormValues, type NotificationSettingSaveResultDTO, type NotificationSettingValuesDTO,
  type NotificationSettingWarningDTO,
} from './notification-setting.model';
import { fingerprintText } from '../../shared/write-command.util';

/** Tám ô số, theo thứ tự trên màn. */
export const NOTIFICATION_SETTING_NUMBER_KEYS = [
  'groupThreshold', 'retryCount', 'retryIntervalMinutes', 'retryWindowHours',
  'batchWaitRetryCount', 'batchWaitMinutes', 'scanIntervalMinutes', 'addressRetentionDays',
] as const;

/** Chín khoá của form, theo thứ tự trên màn. */
export const NOTIFICATION_SETTING_KEYS = [...NOTIFICATION_SETTING_NUMBER_KEYS, 'sendChannelOrderNotices'] as const;

export type NotificationSettingNumberKey = (typeof NOTIFICATION_SETTING_NUMBER_KEYS)[number];
export type NotificationSettingKey = (typeof NOTIFICATION_SETTING_KEYS)[number];

/** Bốn ô của kiểm chéo thử lại (R-14-03-24): số lần thử lại × (giãn cách + chu kỳ quét) ≤ tuổi tối đa của chuỗi. Vi phạm ⇒ CẢ BỐN ô cùng đỏ kèm một câu (dev 2026-12-24, review UX S5a). */
export const NOTIFICATION_SETTING_RETRY_WINDOW_KEYS = ['retryCount', 'retryIntervalMinutes', 'scanIntervalMinutes', 'retryWindowHours'] as const;

/** Loại lỗi của một ô số: trống · không phải số nguyên · ngoài khoảng (R-14-03-22 / 23). */
export type NotificationSettingValueError = 'empty' | 'integer' | 'range';

/** Lỗi của MỘT ô số theo khoảng của khoá; null = hợp lệ. */
export function valueErrorOf(key: NotificationSettingNumberKey, value: unknown): NotificationSettingValueError | null {
  if (value === null || value === undefined || (typeof value === 'string' && value.trim() === '')) return 'empty';
  const n = integerOrNull(value);
  if (n === null) return 'integer';
  const { min, max } = NOTIFICATION_SETTING_RANGES[key];
  return n < min || n > max ? 'range' : null;
}

/** Giá trị form từ chín tham số của máy chủ. */
export function formValuesOf(dto: NotificationSettingValuesDTO): NotificationSettingFormValues {
  return {
    groupThreshold: dto.groupThreshold,
    retryCount: dto.retryCount,
    retryIntervalMinutes: dto.retryIntervalMinutes,
    retryWindowHours: dto.retryWindowHours,
    batchWaitRetryCount: dto.batchWaitRetryCount,
    batchWaitMinutes: dto.batchWaitMinutes,
    scanIntervalMinutes: dto.scanIntervalMinutes,
    addressRetentionDays: dto.addressRetentionDays,
    sendChannelOrderNotices: dto.sendChannelOrderNotices === true,
  };
}

/** Dạng so sánh của MỘT ô: 15 ≡ "15", null ≡ rỗng; công tắc «true» / «false». Giá trị không đọc được giữ nguyên chữ (khác mọi giá trị hợp lệ). */
function canonical(key: NotificationSettingKey, v: unknown): string {
  if (key === 'sendChannelOrderNotices') return String(v === true);
  if (v === null || v === undefined || v === '') return '';
  const n = integerOrNull(v);
  return n === null ? `?${String(v)}` : String(n);
}

/** Dấu nội dung của chín giá trị đã chuẩn hoá — chỉ lưu BĂM (A-109). */
export function fingerprintOf(v: NotificationSettingFormValues): string {
  return fingerprintText(NOTIFICATION_SETTING_KEYS.map((k) => canonical(k, v[k])).join('|'));
}

/** Form có KHÁC bản đã lưu không (so theo giá trị — đổi rồi đổi lại là chưa đổi). Chưa có bản so ⇒ false. */
export function isChanged(current: NotificationSettingFormValues, saved: NotificationSettingFormValues | null): boolean {
  return !!saved && fingerprintOf(current) !== fingerprintOf(saved);
}

/** Kiểm chéo CHẶN lưu (R-14-03-24): số lần thử lại × (giãn cách + chu kỳ quét) vượt tuổi tối đa của chuỗi. Bốn ô chưa đủ số nguyên ⇒ false (lỗi từng ô báo). */
export function isRetryWindowExceeded(v: NotificationSettingFormValues): boolean {
  const count = integerOrNull(v.retryCount);
  const interval = integerOrNull(v.retryIntervalMinutes);
  const scan = integerOrNull(v.scanIntervalMinutes);
  const hours = integerOrNull(v.retryWindowHours);
  if (count === null || interval === null || scan === null || hours === null) return false;
  return count * (interval + scan) > hours * 60;
}

/**
 * Điều kiện bật nút «Lưu tham số»: có quyền + đã nạp + hợp lệ + không đang lưu, và đã đổi giá trị. Kiểm chéo thử lại KHÔNG khoá nút: nó là lỗi của bốn ô (validator trên từng ô),
 * bấm khi còn lỗi ⇒ hiện lỗi dưới ô + nhảy tới ô lỗi đầu (chuẩn lõi form-dialog «Validate chuẩn form»).
 * Chưa có hàng thì chạm ô là đủ (UI-14-03-8: muốn lưu đúng mặc định thì đổi một ô rồi đổi lại).
 */
export function canSave(state: { canEdit: boolean; loaded: boolean; valid: boolean; saving: boolean; isDefault: boolean; changed: boolean; dirty: boolean }): boolean {
  return state.canEdit && state.loaded && state.valid && !state.saving && (state.changed || (state.isDefault && state.dirty));
}

/** Trước khi Lưu (lessons #20): ô người dùng CHƯA đổi so với bản lúc nạp lấy giá trị MỚI của máy chủ; ô đã đổi giữ giá trị người dùng. */
export function mergeUntouched(current: NotificationSettingFormValues, loaded: NotificationSettingFormValues, fresh: NotificationSettingFormValues): NotificationSettingFormValues {
  const merged = { ...current };
  for (const key of NOTIFICATION_SETTING_KEYS) {
    if (canonical(key, current[key]) === canonical(key, loaded[key])) merged[key] = fresh[key];
  }
  return merged;
}

/** Bản đọc lại có đúng của khách sạn đang hiện không (khách sạn suy từ vai trò nên có thể đổi giữa chừng). Thiếu mã ở một bên ⇒ false (thà dừng còn hơn ghi sang khách sạn khác). */
export function isSameHotel(shownHotelId: number | null | undefined, freshHotelId: number | null | undefined): boolean {
  return typeof shownHotelId === 'number' && shownHotelId > 0 && shownHotelId === freshHotelId;
}

/** Mốc của tham số trên máy chủ: có hàng hay chưa + `updatedDate` + chín giá trị đang lưu. */
export function serverMarkOf(dto: NotificationSettingValuesDTO & { isDefault: boolean; updatedDate?: string | null }): string {
  return [dto.isDefault ? 'default' : 'row', dto.updatedDate ?? '', fingerprintOf(formValuesOf(dto))].join('#');
}

/** Điều người dùng vừa đồng ý: các cảnh báo đã thấy, ứng với đúng nội dung gửi và đúng mốc máy chủ lúc hỏi. */
export interface NotificationSettingConfirmation {
  serverMark: string;
  fingerprint: string;
  codes: readonly string[];
}

/** Cờ được gắn cho lượt gửi này: CHỈ khi nội dung gửi và mốc máy chủ vẫn y như lúc người dùng đồng ý; khác ⇒ gửi không cờ để máy chủ hỏi lại. */
export function confirmedCodesFor(confirmation: NotificationSettingConfirmation | null, serverMark: string, fingerprint: string): readonly string[] {
  return confirmation && confirmation.serverMark === serverMark && confirmation.fingerprint === fingerprint ? confirmation.codes : [];
}

/** Payload ĐỦ trường: số nguyên (ô trống ⇒ null, KHÔNG thành 0), công tắc bool, hai cờ xác nhận theo mã cảnh báo đã đồng ý. */
export function buildPayload(v: NotificationSettingFormValues, confirmedCodes: readonly string[]): EditNotificationSettingPayload {
  return {
    groupThreshold: integerOrNull(v.groupThreshold),
    retryCount: integerOrNull(v.retryCount),
    retryIntervalMinutes: integerOrNull(v.retryIntervalMinutes),
    retryWindowHours: integerOrNull(v.retryWindowHours),
    batchWaitRetryCount: integerOrNull(v.batchWaitRetryCount),
    batchWaitMinutes: integerOrNull(v.batchWaitMinutes),
    scanIntervalMinutes: integerOrNull(v.scanIntervalMinutes),
    addressRetentionDays: integerOrNull(v.addressRetentionDays),
    sendChannelOrderNotices: v.sendChannelOrderNotices === true,
    confirmScanInterval: confirmedCodes.includes(NOTIFICATION_SETTING_WARNING_SCAN),
    confirmAddressRetention: confirmedCodes.includes(NOTIFICATION_SETTING_WARNING_RETENTION),
  };
}

/** Cảnh báo phải hỏi người dùng của một kết quả Lưu; rỗng khi kết quả không phải «cần xác nhận». */
export function warningsToConfirm(result: NotificationSettingSaveResultDTO | null | undefined): NotificationSettingWarningDTO[] {
  return result?.resultCode === NOTIFICATION_SETTING_CONFIRM_REQUIRED ? (result.warnings ?? []) : [];
}

/** Nội dung hộp xác nhận: mọi cảnh báo trong MỘT hộp, mỗi cảnh báo một dòng. */
export function confirmMessageOf(warnings: readonly NotificationSettingWarningDTO[]): string {
  return warnings.map((w) => w.message).join('\n');
}
