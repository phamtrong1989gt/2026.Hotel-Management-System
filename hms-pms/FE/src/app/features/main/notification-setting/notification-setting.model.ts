// notification-setting.model.ts — hợp đồng `api/main/NotificationSetting` (MOD-14 · F-14-03, module #44; api.yaml). Trang cấu hình MỘT hàng mỗi khách sạn — `HotelId` do máy chủ suy từ vai trò, KHÔNG gửi.
// KHÔNG có thời gian chờ nhà cung cấp (R-14-03-35): API không trả, lệnh không gửi.

/** Miền tám ô số (R-14-03-22) — cùng giá trị với máy chủ (`NotificationSettingRules`). */
export const NOTIFICATION_SETTING_RANGES = {
  groupThreshold: { min: 2, max: 500 },
  retryCount: { min: 0, max: 10 },
  retryIntervalMinutes: { min: 1, max: 1440 },
  retryWindowHours: { min: 1, max: 168 },
  batchWaitRetryCount: { min: 1, max: 20 },
  batchWaitMinutes: { min: 1, max: 60 },
  scanIntervalMinutes: { min: 5, max: 60 },
  addressRetentionDays: { min: 90, max: 3650 },
} as const;

/** Mã kết quả «chưa ghi vì còn cảnh báo chưa xác nhận» (R-14-03-25 / 26). */
export const NOTIFICATION_SETTING_CONFIRM_REQUIRED = 'CONFIRM_REQUIRED';
/** Mã kết quả «chưa ghi vì kiểm chéo thử lại» (R-14-03-24). */
export const NOTIFICATION_SETTING_RETRY_WINDOW_EXCEEDED = 'RETRY_WINDOW_EXCEEDED';
/** Mã cảnh báo chu kỳ quét lớn so với số phút nhắc (R-14-03-25). */
export const NOTIFICATION_SETTING_WARNING_SCAN = 'SCAN_INTERVAL';
/** Mã cảnh báo hạ hạn lưu địa chỉ nhận (R-14-03-26). */
export const NOTIFICATION_SETTING_WARNING_RETENTION = 'ADDRESS_RETENTION';

/** Chín tham số của máy chủ. */
export interface NotificationSettingValuesDTO {
  groupThreshold: number;
  retryCount: number;
  retryIntervalMinutes: number;
  retryWindowHours: number;
  batchWaitRetryCount: number;
  batchWaitMinutes: number;
  scanIntervalMinutes: number;
  addressRetentionDays: number;
  sendChannelOrderNotices: boolean;
}

/** GET GetSetting — tham số hiện hành của khách sạn đang mở. */
export interface NotificationSettingDTO extends NotificationSettingValuesDTO {
  /** Khách sạn của bản đọc (máy chủ suy từ vai trò, CHỈ trả về — lệnh không gửi); dùng để dừng Lưu khi khách sạn đổi giữa chừng. */
  hotelId: number;
  hotelName: string;
  /** Khách sạn chưa có hàng: chín giá trị là mặc định (R-14-03-21). */
  isDefault: boolean;
  updatedDate?: string | null;
  updatedUser?: number | null;
  defaults: NotificationSettingValuesDTO;
}

/** Một cảnh báo máy chủ đòi xác nhận. */
export interface NotificationSettingWarningDTO {
  code: string;
  message: string;
}

/** PUT Edit — kết quả: đã ghi (`item`) hoặc chưa ghi (`resultCode`, `warnings`). */
export interface NotificationSettingSaveResultDTO {
  resultCode: string;
  item: NotificationSettingDTO | null;
  warnings: NotificationSettingWarningDTO[];
}

/** Giá trị chín ô của form (kiểu thô của control). */
export interface NotificationSettingFormValues {
  groupThreshold: unknown;
  retryCount: unknown;
  retryIntervalMinutes: unknown;
  retryWindowHours: unknown;
  batchWaitRetryCount: unknown;
  batchWaitMinutes: unknown;
  scanIntervalMinutes: unknown;
  addressRetentionDays: unknown;
  sendChannelOrderNotices: unknown;
}

/** Thân PUT Edit — LUÔN đủ chín trường (lessons #13) + hai cờ xác nhận. */
export interface EditNotificationSettingPayload {
  groupThreshold: number | null;
  retryCount: number | null;
  retryIntervalMinutes: number | null;
  retryWindowHours: number | null;
  batchWaitRetryCount: number | null;
  batchWaitMinutes: number | null;
  scanIntervalMinutes: number | null;
  addressRetentionDays: number | null;
  sendChannelOrderNotices: boolean;
  confirmScanInterval: boolean;
  confirmAddressRetention: boolean;
}
