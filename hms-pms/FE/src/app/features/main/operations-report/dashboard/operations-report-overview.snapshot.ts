// operations-report-overview.snapshot.ts — bản chụp phần GetOverview của Dashboard (cùng cách với `operations-report-dashboard.snapshot.ts`; R-15-10-43). Chỉ số đếm: không tiền, không thông tin khách.
// Đọc ra còn phải qua quyền mở màn đang có (`normalizeOverview`).

import { Injectable } from '@angular/core';
import { appSessionStorage } from '@core/storage/ns-storage';
import { ScreenSnapshot } from '../../../shared/screen-snapshot.util';
import type { OperationsReportOverviewDTO } from '../parts/operations-dashboard.model';

@Injectable({ providedIn: 'root' })
export class OperationsReportOverviewSnapshot extends ScreenSnapshot<OperationsReportOverviewDTO | null> {
  /** Ghi vào sessionStorage của ứng dụng (nút «Xoá dữ liệu đã lưu» dọn được). */
  constructor() {
    super('snapshot.operations-report-overview', appSessionStorage);
  }
}
