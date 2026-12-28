// night-audit.snapshot.ts — bản chụp ngày hệ thống của trang «Ngày hệ thống»: mở lại trang thì vẽ NGAY ngày vừa xem rồi mới đọc lại (cách giữ và giới hạn: `shared/screen-snapshot.util.ts`).
// Dữ liệu chỉ có mã / tên khách sạn và ngày (không có thông tin khách, không có tiền).

import { Injectable } from '@angular/core';
import { appSessionStorage } from '@core/storage/ns-storage';
import { ScreenSnapshot } from '../../shared/screen-snapshot.util';
import type { NightAuditCurrentDateDTO } from './night-audit.model';

@Injectable({ providedIn: 'root' })
export class NightAuditDateSnapshot extends ScreenSnapshot<NightAuditCurrentDateDTO | null> {
  /** Ghi vào sessionStorage của ứng dụng (nút «Xoá dữ liệu đã lưu» dọn được). */
  constructor() {
    super('snapshot.night-audit', appSessionStorage);
  }
}
