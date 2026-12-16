// operations-report-dashboard.snapshot.ts — bản chụp của Dashboard: mở lại màn thì vẽ NGAY bản vừa xem rồi mới đọc lại (cách giữ và giới hạn: `shared/screen-snapshot.util.ts`).
// Số tiền CHỈ ở bộ nhớ (không ghi xuống sessionStorage); đọc ra còn phải qua quyền Doanh thu đang có (`normalizeDashboard`). Dữ liệu không có thông tin khách.

import { Injectable } from '@angular/core';
import { appSessionStorage } from '@core/storage/ns-storage';
import { ScreenSnapshot } from '../../../shared/screen-snapshot.util';
import type { OperationsReportDashboardDTO } from '../operations-report.model';
import { DASHBOARD_MONEY_FIELDS } from '../parts/operations-dashboard-data.util';

@Injectable({ providedIn: 'root' })
export class OperationsReportDashboardSnapshot extends ScreenSnapshot<OperationsReportDashboardDTO | null> {
  /** Ghi vào sessionStorage của ứng dụng (nút «Xoá dữ liệu đã lưu» dọn được). */
  constructor() {
    super('snapshot.operations-report-dashboard', appSessionStorage, DASHBOARD_MONEY_FIELDS);
  }
}
