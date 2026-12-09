// complaint.pills.ts — pill của cột Trạng thái / Mức độ (F-13-04 M1: Mức độ Thấp xám · Trung bình vàng · Cao đỏ; Trạng thái Mới ghi nhận · Đang xử lý · Đã xử lý xong) — dùng chung lưới và hộp chi tiết.
// Chữ Việt nguyên văn + khoá i18n (`textKey`), mỗi mục có icon (UL25).
import { COMPLAINT_SEVERITY, COMPLAINT_STATUS } from './complaint.model';

/** Pill Trạng thái khiếu nại (`EComplaintStatus`). */
export const COMPLAINT_STATUS_PILL = {
  [COMPLAINT_STATUS.Open]: { text: 'Mới ghi nhận', textKey: 'complaint.statusName.open', icon: 'fiber_new', color: 'info' as const },
  [COMPLAINT_STATUS.InProgress]: { text: 'Đang xử lý', textKey: 'complaint.statusName.inProgress', icon: 'pending', color: 'primary' as const },
  [COMPLAINT_STATUS.Resolved]: { text: 'Đã xử lý xong', textKey: 'complaint.statusName.resolved', icon: 'task_alt', color: 'success' as const },
};

/** Pill Mức độ (`EComplaintSeverity`). */
export const COMPLAINT_SEVERITY_PILL = {
  [COMPLAINT_SEVERITY.Low]: { text: 'Thấp', textKey: 'complaint.severityName.low', icon: 'south', color: 'muted' as const },
  [COMPLAINT_SEVERITY.Medium]: { text: 'Trung bình', textKey: 'complaint.severityName.medium', icon: 'drag_handle', color: 'warn' as const },
  [COMPLAINT_SEVERITY.High]: { text: 'Cao', textKey: 'complaint.severityName.high', icon: 'priority_high', color: 'error' as const },
};
