// declaration-setting.model.ts — hợp đồng `api/main/DeclarationSetting` (MOD-07 · F-07-05, module #36; api.yaml). Trang cấu hình MỘT hàng mỗi khách sạn — `HotelId` do máy chủ suy từ vai trò, KHÔNG gửi.

/** Độ dài tối đa của `requestId` (R-07-05-20, cùng cột `CommandRequest.RequestId`). */
export const DECLARATION_SETTING_REQUEST_ID_MAX = 64;

/** Mục của ô chọn đại diện «bộ mặc định» (máy chủ lưu `formatCode` = null) — chuỗi riêng để ô chọn có giá trị khác rỗng. */
export const DECLARATION_SETTING_DEFAULT_FORMAT_ID = '__default__';

/** Miền bốn ô số (R-07-05-5…8) — cùng giá trị với máy chủ (`DeclarationSettingRules`). */
export const DECLARATION_SETTING_RANGES = {
  foreignDeadlineHours: { min: 1, max: 72 },
  exportFileRetentionHours: { min: 1, max: 24 },
  recordRetentionYears: { min: 1, max: 30 },
  noIdAgeThreshold: { min: 0, max: 18 },
} as const;

/** Bảy tham số (giờ là chuỗi «HH:mm»). */
export interface DeclarationSettingValuesDTO {
  domesticCutoffTime: string;
  domesticNextDayDeadlineTime: string;
  foreignDeadlineHours: number;
  exportFileRetentionHours: number;
  recordRetentionYears: number;
  noIdAgeThreshold: number;
  formatCode: string | null;
}

/** Một bộ chuyển đổi định dạng đã cài (`code` null = bộ mặc định). */
export interface DeclarationSettingFormatOptionDTO {
  code: string | null;
  name: string;
}

/** GET GetSetting — cấu hình hiện hành của khách sạn đang mở. */
export interface DeclarationSettingDTO extends DeclarationSettingValuesDTO {
  /** Khách sạn của bản đọc (suy từ vai trò, A-83) — CHỈ trả về để dừng Lưu khi khách sạn đổi giữa chừng (A-145); lệnh Lưu không gửi. */
  hotelId: number;
  hotelName: string;
  /** Khách sạn chưa có hàng: bảy giá trị là mặc định (R-07-05-3). */
  isDefault: boolean;
  updatedDate?: string | null;
  updatedUser?: number | null;
  defaults: DeclarationSettingValuesDTO;
  formatOptions: DeclarationSettingFormatOptionDTO[];
}

/** PUT Edit — kết quả (`ERR-DUP` = kết quả CŨ của cùng `requestId`, vẫn là thành công). */
export interface DeclarationSettingSaveResultDTO {
  item: DeclarationSettingDTO | null;
  isDuplicate: boolean;
  resultCode: string;
}

/** GET GetGuestKindCounts — ba số khách theo loại (R-07-05-16 / 17). */
export interface DeclarationSettingGuestKindCountsDTO {
  vietnamCount: number;
  foreignCount: number;
  unknownCount: number;
  domesticNationalityCode: string | null;
  domesticNationalityName: string | null;
}

/** Giá trị bảy ô của form (kiểu thô của control). */
export interface DeclarationSettingFormValues {
  domesticCutoffTime: unknown;
  domesticNextDayDeadlineTime: unknown;
  foreignDeadlineHours: unknown;
  exportFileRetentionHours: unknown;
  recordRetentionYears: unknown;
  noIdAgeThreshold: unknown;
  formatCode: unknown;
}

/** Thân PUT Edit — LUÔN đủ bảy trường + `requestId` (lessons #13). */
export interface EditDeclarationSettingPayload {
  domesticCutoffTime: string;
  domesticNextDayDeadlineTime: string;
  foreignDeadlineHours: number | null;
  exportFileRetentionHours: number | null;
  recordRetentionYears: number | null;
  noIdAgeThreshold: number | null;
  formatCode: string | null;
  requestId: string;
}
