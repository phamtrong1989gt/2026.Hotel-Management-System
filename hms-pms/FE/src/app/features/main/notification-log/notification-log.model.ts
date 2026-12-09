// notification-log.model.ts — kiểu dữ liệu của module NotificationLog (#45; F-14-04 / 05 / 06) — khớp DTO / Command ở BE (Application/DTO, Application/Command; api.yaml 12 endpoint).
// DTO ≠ Command. Ngày gửi máy chủ dạng yyyy-MM-dd (FromDate / ToDate — R-14-04-52). KHÔNG DedupKey / RenderContext (R-14-04-53).

/** Kênh (ENotificationChannel): 0 Email · 1 SMS · 2 Nội bộ. */
export const NOTIFICATION_CHANNEL = { Email: 0, Sms: 1, Internal: 2 } as const;

/** Trạng thái dòng (ENotificationLogStatus): 1 Đã gửi · 2 Lỗi · 3 Bỏ qua · 4 Thư trả lại (0 không bao giờ ghi — R-14-04-5). */
export const NOTIFICATION_LOG_STATUS = { Sent: 1, Failed: 2, Skipped: 3, Bounced: 4 } as const;

/** Thứ tự chip trạng thái M1 (UI-14-04-3). */
export const LOG_STATUS_ORDER = [NOTIFICATION_LOG_STATUS.Sent, NOTIFICATION_LOG_STATUS.Failed, NOTIFICATION_LOG_STATUS.Skipped, NOTIFICATION_LOG_STATUS.Bounced];

/** Mười bốn loại thông báo (chuỗi mã SRS — ENotificationTriggerCode). */
export const NOTIFICATION_TRIGGERS = [
  'EV-01', 'CHECKIN_REMINDER', 'EV-03', 'CHECKOUT_REMINDER', 'EV-12', 'EV-09', 'BIRTHDAY_GREETING',
  'EV-13', 'EV-23', 'EV-20', 'EV-14', 'HOLD_UNTIL', 'EV-10', 'EV-32',
] as const;

/** Sáu loại cảnh báo vận hành (R-14-06-3). */
export const ALERT_TRIGGERS = ['EV-13', 'EV-23', 'EV-10', 'EV-14', 'EV-32', 'HOLD_UNTIL'] as const;

/** Bảy hành động quyền (DEV CHỐT 3, A-147 — script sso-120). */
export const NOTIFICATION_LOG_ROLE_ACTIONS = ['Index', 'Detail', 'Resend', 'Schedule', 'RunNow', 'Alerts', 'MarkSeen'] as const;

/** Cỡ trang mặc định / tối đa (R-14-04-51, DC-14). */
export const NOTIFICATION_PAGE_SIZE = 50;
export const NOTIFICATION_PAGE_SIZES = [20, 50, 100];

/** Khoảng ngày mặc định (ngày, tính cả hôm nay) và tối đa (R-14-04-52). */
export const DEFAULT_RANGE_DAYS = 7;
export const MAX_RANGE_DAYS = 92;

/** Giới hạn ô nhập M4 (R-14-04-37). */
export const ADDRESS_MAX = 200;
export const REASON_MAX = 500;

/** Dòng lưới M1 (NotificationLogDTO). */
export interface NotificationLogDTO {
  id: number;
  createdDate: string;
  triggerCode: string;
  triggerName: string | null;
  channel: number | null;
  status: number;
  reasonCode: string | null;
  reasonName: string | null;
  recipientAddress: string | null;
  isAddressMasked: boolean;
  bookingReference: string | null;
  reservationId: number | null;
  attemptNo: number;
  isManualResend: boolean;
  sentDate: string | null;
}

/** Hộp chi tiết M2 (NotificationLogDetailDTO). */
export interface NotificationLogDetailDTO extends NotificationLogDTO {
  templateId: number | null;
  reservationRoomId: number | null;
  eInvoiceId: number | null;
  customerId: number | null;
  errorMessage: string | null;
  providerCode: string | null;
  providerMessageId: string | null;
  renderedSubject: string | null;
  renderedBody: string | null;
  sourceEventId: string | null;
  batchId: string | null;
  previousLogId: number | null;
  followUpLogId: number | null;
  isHighAlert: boolean;
  canResend: boolean;
  canResendOther: boolean;
}

/** Kết quả K74 (NotificationResendResultDTO). */
export interface NotificationResendResultDTO {
  resultCode: string;
  isDuplicate: boolean;
  newLogId: number | null;
  newStatus: number | null;
}

/** Lệnh Gửi lại (M3). */
export interface NotificationResendCommand {
  requestId: string;
  logId: number;
}

/** Lệnh Gửi lại tới địa chỉ khác (M4). */
export interface NotificationResendOtherCommand extends NotificationResendCommand {
  newAddress: string;
  reason: string;
}

/** Một mã lý do của ô lọc. */
export interface NotificationReasonOptionDTO {
  code: string;
  name: string;
}

/** Danh mục ô lọc. */
export interface NotificationLogCatalogDTO {
  reasonCodes: NotificationReasonOptionDTO[];
  alertTriggerCodes: string[];
}

/** Một loại mốc ở M5. */
export interface NotificationScheduleRowDTO {
  triggerCode: string;
  triggerName: string | null;
  activeRuleCount: number;
  lastScanAt: string | null;
  lastCandidateCount: number | null;
  lastEmittedCount: number | null;
  lastError: string | null;
  daySkipSince: string | null;
}

/** Trang M5. */
export interface NotificationScheduleDTO {
  hotelId: number;
  hotelName: string | null;
  businessDate: string | null;
  clockNow: string;
  scanIntervalMinutes: number;
  canRunNow: boolean;
  message: string | null;
  autoScanConfigured: boolean;
  autoScanMessage: string | null;
  rows: NotificationScheduleRowDTO[];
}

/** Kết quả Chạy ngay (M6). */
export interface NotificationRunNowResultDTO {
  candidateCount: number;
  emittedCount: number;
  errors: string[];
}

/** Dòng M7 / hộp M8. */
export interface NotificationAlertDTO {
  id: number;
  createdDate: string;
  triggerCode: string;
  triggerName: string | null;
  status: number;
  reasonCode: string | null;
  isHighAlert: boolean;
  renderedSubject: string | null;
  renderedBody: string | null;
  isRenderError: boolean;
}

/** Huy hiệu + dải «chưa đóng ngày». */
export interface NotificationAlertSummaryDTO {
  newAlertCount: number;
  lastSeenAt: string | null;
  dayNotClosedBanner: string | null;
}

/** Ô đếm chip (`StatusCountDTO<ENotificationLogStatus>` của lõi). */
export interface NotificationCountRow {
  status: number | null;
  count: number;
}
