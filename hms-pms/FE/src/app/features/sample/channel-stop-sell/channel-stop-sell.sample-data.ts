// channel-stop-sell.sample-data.ts — DỮ LIỆU GIẢ của bản mẫu «Đóng bán» (đặc tả MOD-16 F03, decisions A-207). Ngày hệ thống minh hoạ 16/12/2026.

export type SampleCase = 'default' | 'unsupported' | 'empty' | 'loading' | 'error' | 'viewer';
export const SAMPLE_CASES: SampleCase[] = ['default', 'unsupported', 'empty', 'loading', 'error', 'viewer'];
export const caseOf = (value: string | null): SampleCase => SAMPLE_CASES.find((c) => c === value) ?? 'default';

export const SYSTEM_DATE = '2026-12-16';

/** Trạng thái tính ra từ quy tắc và ngày hệ thống (BR-M16-054). */
export const STOP_STATUS = { Upcoming: 1, Active: 2, Expired: 3, Reopened: 4 } as const;
export const STOP_STATUS_PILL = {
  [STOP_STATUS.Upcoming]: { text: 'Sắp hiệu lực', textKey: 'channel-stop-sell.statuses.1', icon: 'schedule', color: 'info' as const },
  [STOP_STATUS.Active]: { text: 'Đang đóng', textKey: 'channel-stop-sell.statuses.2', icon: 'block', color: 'error' as const },
  [STOP_STATUS.Expired]: { text: 'Đã hết hạn', textKey: 'channel-stop-sell.statuses.3', icon: 'event_busy', color: 'muted' as const },
  [STOP_STATUS.Reopened]: { text: 'Đã mở bán lại', textKey: 'channel-stop-sell.statuses.4', icon: 'lock_open', color: 'success' as const },
};

/** Loại phòng đã ghép với Hotel Link. */
export const STOP_ROOMS = [{ id: 1, name: 'Standard' }, { id: 2, name: 'Superior' }, { id: 3, name: 'Deluxe hướng biển' }, { id: 4, name: 'Family' }];

export interface SampleStopRule {
  id: number;
  /** 0 = mọi loại phòng đã ghép. */
  roomTypeId: number;
  from: string;
  to: string;
  reason: string;
  active: boolean;
  createdBy: string;
  createdAt: string;
  reopenedBy?: string;
}

export function statusOf(rule: SampleStopRule): number {
  if (!rule.active) return STOP_STATUS.Reopened;
  if (rule.to < SYSTEM_DATE) return STOP_STATUS.Expired;
  return rule.from > SYSTEM_DATE ? STOP_STATUS.Upcoming : STOP_STATUS.Active;
}

export function sampleRules(): SampleStopRule[] {
  return [
    { id: 6, roomTypeId: 0, from: '2026-12-31', to: '2027-01-01', reason: 'Đêm giao thừa bán tại quầy', active: true, createdBy: 'Nguyễn Thị Lan', createdAt: '2026-12-15T09:20:00' },
    { id: 5, roomTypeId: 4, from: '2026-12-24', to: '2026-12-25', reason: 'Giữ cho đoàn khách quen', active: true, createdBy: 'Trần Văn Hùng', createdAt: '2026-12-12T16:05:00' },
    { id: 4, roomTypeId: 3, from: '2026-12-16', to: '2026-12-18', reason: 'Sửa ban công tầng 3', active: true, createdBy: 'Nguyễn Thị Lan', createdAt: '2026-12-14T11:42:00' },
    { id: 3, roomTypeId: 1, from: '2026-12-10', to: '2026-12-12', reason: 'Tập huấn nội bộ', active: true, createdBy: 'Trần Văn Hùng', createdAt: '2026-12-01T08:10:00' },
    { id: 2, roomTypeId: 2, from: '2026-12-20', to: '2026-12-22', reason: 'Chờ duyệt giá lễ', active: false, createdBy: 'Nguyễn Thị Lan', createdAt: '2026-12-08T14:30:00', reopenedBy: 'Trần Văn Hùng' },
    { id: 1, roomTypeId: 0, from: '2026-11-20', to: '2026-11-21', reason: 'Mất điện theo lịch', active: true, createdBy: 'Trần Văn Hùng', createdAt: '2026-11-18T10:00:00' },
  ];
}

/** Cửa sổ đẩy lên kênh (khớp «Số ngày đẩy trước» ở Cấu hình). */
export const WINDOW_DAYS = 365;

/** Số ngày của một loại phòng đang bị đóng trong cửa sổ, kể từ ngày hệ thống; quy tắc chồng nhau chỉ tính một lần (BR-M16-050). */
export function closedDays(rules: SampleStopRule[], roomTypeId: number): number {
  const live = rules.filter((r) => r.active && (r.roomTypeId === 0 || r.roomTypeId === roomTypeId));
  const start = Date.parse(SYSTEM_DATE);
  let days = 0;
  for (let i = 0; i < WINDOW_DAYS; i++) {
    const day = new Date(start + i * 86_400_000).toISOString().slice(0, 10);
    if (live.some((r) => r.from <= day && day <= r.to)) days++;
  }
  return days;
}
