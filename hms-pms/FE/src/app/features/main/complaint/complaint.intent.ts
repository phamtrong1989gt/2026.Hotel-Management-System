// complaint.intent.ts — gửi MỘT lệnh ghi của khiếu nại theo Ý ĐỊNH (lessons #22): mã lấy từ RequestIntent (ghi lần chờ TRƯỚC khi gọi API), khép khi máy chủ trả kết quả đã lưu (OK / ERR-DUP / ERR-STATE),
// trừ lần gửi khi bị từ chối RÕ (cảnh báo trùng COMPLAINT_DUPLICATE không lưu ⇒ «Vẫn ghi» gửi lại CÙNG mã); mất phản hồi / lỗi mạng ⇒ giữ mã. Kho theo người dùng + khách sạn + việc.
import { Observable, firstValueFrom } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import { CommandOutcome, RequestAttempt, RequestIntent, pendingKey, readCommandOutcome } from '../../shared/request-intent.util';

/** Dựng RequestIntent cho MỘT loại lệnh (scope ví dụ `create`, `edit:12`, `compensate:12`). */
export function newComplaintIntent(accountId: unknown, departmentId: unknown, scope: string): RequestIntent {
  return new RequestIntent(appSessionStorage, pendingKey('complaint', accountId, departmentId, scope));
}

export interface ComplaintIntentSend {
  res: unknown;
  outcome: CommandOutcome;
  attempt: RequestAttempt;
}

/** Gửi một lần: intent.next(fingerprint) → gọi → khép / trừ lần chờ theo kết cục. Lỗi mạng ném lên (mã vẫn giữ để bấm lại). */
export async function sendWithIntent(intent: RequestIntent, fingerprint: string, call: (requestId: string) => Observable<unknown>): Promise<ComplaintIntentSend> {
  const attempt = intent.next(fingerprint);
  const res = await firstValueFrom(call(attempt.requestId));
  const outcome = readCommandOutcome(res);
  if (outcome.settled) intent.settle(attempt.requestId);
  else if (outcome.rejected) intent.reject(attempt.requestId);
  return { res, outcome, attempt };
}
