// notification-log.command.ts — gửi MỘT lệnh Gửi lại (K74) theo ý định (lessons #22, `features/shared/request-intent.util.ts`): ghi lần chờ TRƯỚC khi gửi; khép khi máy chủ đã lưu (OK · ERR-DUP · ERR-STATE);
// trừ khi bị từ chối rõ (mã lý do — máy chủ KHÔNG lưu); mất phản hồi ⇒ GIỮ mã (bấm lại cùng nội dung không ghi hai lần). Kho phiên theo (người dùng, khách sạn, nơi gửi).
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, defer, firstValueFrom, from } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import { ApiResponseData } from '@core/models/app.model';
import { RequestIntent, pendingKey, readCommandOutcome } from '../../shared/request-intent.util';
import { NotificationResendResultDTO } from './notification-log.model';
import { commandFingerprint } from './notification-log.util';

/** Tạo ý định gửi cho một nơi (mỗi dòng nguồn × loại gửi lại). */
export function newNotificationIntent(userId: unknown, departmentId: unknown, scope: string): RequestIntent {
  return new RequestIntent(appSessionStorage, pendingKey('notification-log', userId, departmentId, scope));
}

/**
 * Gói lệnh Gửi lại thành Observable chạy TRONG hộp xác nhận (confirmWithNote — API chạy trong hộp, UI-14-04-7): lấy mã của ý định theo dấu nội dung, gọi API,
 * khép / trừ lần chờ theo phong bì; 403 ⇒ trừ (chắc chắn không ghi); lỗi khác ⇒ giữ mã rồi ném tiếp (hộp báo lỗi, bấm lại dùng lại mã).
 */
export function resendCall(intent: RequestIntent, kind: string, content: Record<string, unknown>,
  call: (requestId: string) => Observable<ApiResponseData<NotificationResendResultDTO>>): Observable<ApiResponseData<NotificationResendResultDTO>> {
  return defer(() => {
    const attempt = intent.next(commandFingerprint(kind, content));
    return from((async () => {
      try {
        const res = await firstValueFrom(call(attempt.requestId));
        const outcome = readCommandOutcome(res);
        if (outcome.settled) intent.settle(attempt.requestId);
        else if (outcome.rejected) intent.reject(attempt.requestId);
        return res;
      } catch (err) {
        if (err instanceof HttpErrorResponse && err.status === 403) intent.reject(attempt.requestId);
        throw err;
      }
    })());
  });
}
