/**
 * notification-template.model.ts — kiểu dữ liệu của màn Mẫu thông báo (module #42, api.yaml NotificationTemplate). Chỉ khai kiểu + hằng, không Angular ⇒ nạp được vào `node --test`.
 */

/** Cỡ trang mặc định (R-14-01-32; BE tối đa 100). */
export const NOTIFICATION_TEMPLATE_PAGE_SIZE = 50;

/** Kênh gửi (ENotificationChannel của máy chủ). */
export const NOTIFICATION_CHANNEL = { email: 0, sms: 1, internal: 2 } as const;

/** Icon của từng kênh ở lưới (pill xám — F-14-01 M1). */
export const NOTIFICATION_CHANNEL_ICONS: Record<number, string> = { 0: 'mail', 1: 'sms', 2: 'notifications' };

/** Tên trường máy chủ trả khi cần xác nhận / lỗi riêng (đúng chữ `nameof` của lệnh). */
export const FIELD_CONFIRM_MISSING_OPT_OUT = 'ConfirmMissingOptOut';
export const FIELD_CONFIRM_DEACTIVATE = 'ConfirmDeactivate';
export const FIELD_CONFIRM_IN_USE = 'ConfirmInUse';
export const FIELD_ROW_VERSION = 'RowVersion';

export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

export class NotificationTemplateDTO {
  id: number;
  code: string;
  name: string;
  triggerCode: number;
  channel: number;
  subject?: string | null;
  /** Danh sách KHÔNG trả nội dung (null); chỉ GetById / phản hồi ghi mới có. */
  bodyTemplate?: string | null;
  isActive: boolean;
  /** Phiên bản hàng (base64) — gửi lại nguyên khi Sửa (R-14-01-17), không hiển thị. */
  rowVersion: string;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

/** Hàng lưới: thêm chữ hiển thị suy từ danh mục (mã loại, tên kênh). */
export interface NotificationTemplateRow extends NotificationTemplateDTO {
  triggerName?: string;
  triggerCodeText?: string;
}

export class NotificationTemplateCommand {
  id?: number;
  code?: string;
  name?: string;
  triggerCode?: number | null;
  channel?: number | null;
  subject?: string | null;
  bodyTemplate?: string;
  isActive: boolean;

  /** Dựng lệnh của hộp sửa từ bản ghi đã nạp (chép nguyên trường). */
  constructor(dto?: NotificationTemplateDTO) {
    if (dto) { Object.assign(this, dto); }
  }
}

/** Kênh cho phép của một loại thông báo (GET Catalog). */
export interface NotificationChannelRule {
  channel: number;
  maxBodyLength: number;
  hasSubject: boolean;
}

/** Biến được dùng ở một loại thông báo. */
export interface NotificationVariable {
  name: string;
  meaning: string;
  channels: number[];
  bodyOnly: boolean;
}

/** Một loại thông báo của danh mục cố định ở máy chủ. */
export interface NotificationTriggerCatalog {
  triggerCode: number;
  code: string;
  name: string;
  group: number;
  groupName: string;
  channels: NotificationChannelRule[];
  variables: NotificationVariable[];
}

export interface NotificationTemplatePreview {
  subject?: string | null;
  body: string;
}

/** Một hàng đếm tham chiếu theo bảng (GET CountReferences/{id}). */
export interface NotificationTemplateReferenceCount {
  tableName: string;
  count: number;
  activeCount: number;
}

/** Một mẫu đang hoạt động còn quy tắc hoạt động dùng (POST CountReferencesBatch). */
export interface NotificationTemplateBatchReferenceCount {
  id: number;
  code: string;
  name: string;
  count: number;
}
