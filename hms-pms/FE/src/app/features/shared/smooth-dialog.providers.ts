// shared/smooth-dialog.providers.ts — nối `smooth-dialog.util` vào ứng dụng: đếm lượt gọi API và giữ MỌI hộp MatDialog ẩn tới khi nạp xong (tối đa 400 ms).
// Dùng ở app.config.ts: `pendingRequestInterceptor` đứng ĐẦU danh sách interceptor + `provideSmoothDialogs()`.

import { HttpInterceptorFn } from '@angular/common/http';
import { EnvironmentProviders, InjectionToken, inject, provideAppInitializer } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { finalize } from 'rxjs';
import { PendingRequests, holdDialog } from './smooth-dialog.util';

/** Sổ lượt gọi API đang bay, một bản cho cả ứng dụng. */
export const PENDING_REQUESTS = new InjectionToken<PendingRequests>('pms.pending-requests', {
  providedIn: 'root',
  factory: () => new PendingRequests(),
});

/** Ghi mỗi lượt gọi vào sổ từ lúc bắt đầu tới lúc xong / lỗi / huỷ. Đặt đầu danh sách để đếm cả lúc interceptor sau còn đang chờ (mã hoá, làm mới token). */
export const pendingRequestInterceptor: HttpInterceptorFn = (req, next) => {
  const done = inject(PENDING_REQUESTS).begin();
  return next(req).pipe(finalize(done));
};

/**
 * Nghe mọi hộp được mở (kể cả hộp mở từ `MatDialog` riêng của component — chúng báo lên bản gốc) và giữ ẩn tới khi nạp xong.
 * @returns provider đặt ở `app.config.ts`
 */
export function provideSmoothDialogs(): EnvironmentProviders {
  return provideAppInitializer(() => {
    const dialog = inject(MatDialog);
    const requests = inject(PENDING_REQUESTS);
    dialog.afterOpened.subscribe((ref) => holdDialog(ref, requests));
  });
}
