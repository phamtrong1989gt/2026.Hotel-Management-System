// night-audit.util.ts — hàm THUẦN của hộp «Ngày hệ thống» (không Angular / DOM; test ở FE/scripts/tests/night-audit.util.test.mjs).
// Luật: F-11-01 mục «Giao diện» M1 (UI-11-01-2: chữ «Trễ n ngày» / «Vượt ngày đồng hồ n ngày», cảnh báo từ 2 ngày trở lên — khớp NA-37) và R-11-01-15, 17.

import type { NightAuditCurrentDateDTO } from './night-audit.model';

/** Ngưỡng trễ (ngày) bắt đầu hiện ghi chú cảnh báo — trễ 0 hoặc 1 ngày là bình thường (UI-11-01-2). */
export const NIGHT_AUDIT_LAG_WARN_DAYS = 2;

/** Trạng thái thân hộp: dữ liệu · chưa có ngày hệ thống · lỗi nạp. */
export type NightAuditViewState = 'ready' | 'empty' | 'error';

/** Một câu cần dịch kèm tham số nội suy. */
export interface NightAuditText { key: string; params?: { n: number }; }

/**
 * Chọn thân hộp từ kết quả đọc. Tham số: `ok` phong bì thành công; `dto` dữ liệu. Trả về: 'error' khi lỗi / không có dữ liệu · 'empty' khi khách sạn chưa có ngày hệ thống (thành công, KHÔNG phải lỗi — R-11-01-17) · 'ready'.
 */
export function nightAuditViewState(ok: boolean, dto: NightAuditCurrentDateDTO | null | undefined): NightAuditViewState {
  if (!ok || !dto) return 'error';
  return dto.hasBusinessDate ? 'ready' : 'empty';
}

/** Hàng «Khách sạn»: «[Mã] · [Tên]»; phần trống thì bỏ cả dấu ngăn. */
export function nightAuditHotelLabel(code: string | null | undefined, name: string | null | undefined): string {
  return [code, name].map((part) => (part ?? '').trim()).filter((part) => part.length > 0).join(' · ');
}

/** Ô «Chênh lệch»: 0 = bằng ngày đồng hồ · dương = trễ n ngày · âm = vượt ngày đồng hồ n ngày (n luôn dương); không có giá trị ⇒ null. */
export function nightAuditLagText(lagDays: number | null | undefined): NightAuditText | null {
  if (lagDays == null) return null;
  if (lagDays === 0) return { key: 'night-audit.lagEqual' };
  return lagDays > 0
    ? { key: 'night-audit.lagBehind', params: { n: lagDays } }
    : { key: 'night-audit.lagAhead', params: { n: -lagDays } };
}

/** Ghi chú cảnh báo dưới bảng: trễ từ {@link NIGHT_AUDIT_LAG_WARN_DAYS} ngày, hoặc vượt ngày đồng hồ (mọi mức âm); còn lại null. */
export function nightAuditLagWarning(lagDays: number | null | undefined): NightAuditText | null {
  if (lagDays == null) return null;
  if (lagDays >= NIGHT_AUDIT_LAG_WARN_DAYS) return { key: 'night-audit.warnBehind', params: { n: lagDays } };
  return lagDays < 0 ? { key: 'night-audit.warnAhead', params: { n: -lagDays } } : null;
}
