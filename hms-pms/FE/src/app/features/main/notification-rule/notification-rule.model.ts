/**
 * notification-rule.model.ts — kiểu dữ liệu của màn Quy tắc thông báo (module #43 đợt 1, api.yaml NotificationRule). Chỉ khai kiểu + hằng, không Angular ⇒ nạp được vào `node --test`.
 */

/** Cỡ trang mặc định (R-14-02-29; BE tối đa 100). */
export const NOTIFICATION_RULE_PAGE_SIZE = 50;

/** Kênh gửi (ENotificationChannel của máy chủ). */
export const NOTIFICATION_CHANNEL = { email: 0, sms: 1, internal: 2 } as const;

/** Icon của từng kênh ở lưới (pill xám — F-14-02 M1). */
export const NOTIFICATION_CHANNEL_ICONS: Record<number, string> = { 0: 'mail', 1: 'sms', 2: 'notifications' };

/** Đơn vị số nhắc (ENotificationLeadUnit của máy chủ). */
export const LEAD_UNIT = { none: 0, day: 1, minute: 2 } as const;

/** Tên trường máy chủ trả khi cần xác nhận cảnh báo (đúng chữ `nameof` của lệnh; R-14-02-9, -18). */
export const FIELD_CONFIRM_WARNINGS = 'ConfirmWarnings';
/** Trường máy chủ gắn vào lỗi ERR-STATE «đã bị người khác thay đổi» (CatalogEditStamp.Field) ⇒ hộp hiện dải «Nạp lại» (A-145). */
export const FIELD_EXPECTED_UPDATED_DATE = 'ExpectedUpdatedDate';

export interface MinUserRef { id: number; displayName: string; avatar?: string | null; }

export class NotificationRuleDTO {
  id: number;
  /** Null ở dòng đăng ký loại mốc của module khác (R-14-02-16). */
  triggerCode?: number | null;
  /** Chuỗi mã loại đang lưu (vd EV-01). */
  triggerCodeText: string;
  channel?: number | null;
  templateId?: number | null;
  templateCode?: string | null;
  templateName?: string | null;
  /** false ⇒ nhãn «ngừng hoạt động» ở cột Mẫu (R-14-02-6). */
  templateIsActive?: boolean | null;
  leadOffset?: number | null;
  /** HH:mm. */
  sendAtTime?: string | null;
  isActive: boolean;
  isRegistered: boolean;
  createdDate: Date;
  createdUser: number;
  createdUserObject?: MinUserRef | null;
  updatedDate?: Date | null;
  updatedUser?: number | null;
  updatedUserObject?: MinUserRef | null;
}

/** Dòng lưới: DTO + chữ dựng ở giao diện. */
export interface NotificationRuleRow extends NotificationRuleDTO {
  triggerName?: string;
  /** «Mã — Tên» của mẫu; trống ở dòng đăng ký. */
  templateText?: string;
  /** «1 ngày» · «60 phút» · «—». */
  leadText?: string;
  /** HH:mm hoặc «—». */
  sendAtText?: string;
  /** Nhãn đứng sau tên loại: mã loại, hoặc «Đăng ký của module khác» ở dòng đăng ký. */
  triggerSuffix?: string;
  /** «ngừng hoạt động» khi mẫu của quy tắc đã tắt. */
  templateSuffix?: string;
}

/** Lệnh Thêm / Sửa (form dùng chung). */
export class NotificationRuleCommand {
  id?: number;
  triggerCode?: number | null;
  channel?: number | null;
  templateId?: number | null;
  leadOffset?: number | null;
  sendAtTime?: string | null;
  isActive: boolean;
}

export interface NotificationChannelOption { id: number; name: string; }

export interface NotificationRuleCatalog {
  triggerCode: number;
  code: string;
  name: string;
  group: number;
  groupName: string;
  channels: number[];
  leadUnit: number;
  leadMin: number;
  leadMax: number;
  leadDefault?: number | null;
  sendAtRequired: boolean;
  sendAtDefault?: string | null;
}

export interface NotificationRuleTemplateOption {
  id: number;
  code: string;
  name: string;
  isActive: boolean;
}
