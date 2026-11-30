// reservation.intent.ts — gửi MỘT lệnh ghi của đơn đặt phòng theo Ý ĐỊNH (lessons #22): mã lấy từ RequestIntent (ghi lần chờ TRƯỚC khi gọi API), khép khi máy chủ trả kết quả đã xử lý
// (OK / ERR-DUP / ERR-STATE), trừ lần gửi khi bị từ chối RÕ; mất phản hồi / lỗi mạng ⇒ giữ mã. Kho theo người dùng + khách sạn + việc.
import { Observable, firstValueFrom } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import { CommandOutcome, RequestAttempt, RequestIntent, pendingKey, readCommandOutcome } from '../../shared/request-intent.util';

/** Dựng RequestIntent cho MỘT loại lệnh (scope ví dụ assign:123, checkin:123). */
export function newReservationIntent(accountId: unknown, departmentId: unknown, scope: string): RequestIntent {
  return new RequestIntent(appSessionStorage, pendingKey('reservation', accountId, departmentId, scope));
}

export interface IntentSend {
  res: unknown;
  outcome: CommandOutcome;
  attempt: RequestAttempt;
}

/** Gửi một lần: intent.next(fingerprint) → gọi → khép / trừ lần chờ theo kết cục. Lỗi mạng ném lên (mã vẫn giữ để bấm lại). */
export async function sendWithIntent(intent: RequestIntent, fingerprint: string, call: (requestId: string) => Observable<unknown>): Promise<IntentSend> {
  const attempt = intent.next(fingerprint);
  const res = await firstValueFrom(call(attempt.requestId));
  const outcome = readCommandOutcome(res);
  if (outcome.settled) intent.settle(attempt.requestId);
  else if (outcome.rejected) intent.reject(attempt.requestId);
  return { res, outcome, attempt };
}
