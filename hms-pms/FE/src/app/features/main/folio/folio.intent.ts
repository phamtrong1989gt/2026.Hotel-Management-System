// folio.intent.ts — gửi MỘT lệnh ghi của Folio theo Ý ĐỊNH (lessons #22): mã lấy từ `RequestIntent` (ghi lần chờ TRƯỚC khi gọi API), khép khi máy chủ trả kết quả đã lưu
// (OK · ERR-DUP · ERR-STATE), trừ lần gửi khi bị từ chối RÕ; mất phản hồi / lỗi mạng ⇒ giữ mã (bấm lại dùng đúng mã đó). Kho theo người dùng + khách sạn + việc.
import { Observable, firstValueFrom } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import { CommandOutcome, RequestAttempt, RequestIntent, isSameDuplicate, pendingKey, readCommandOutcome } from '../../shared/request-intent.util';

/** Dựng `RequestIntent` cho MỘT loại lệnh của Folio (`scope` ví dụ `service:123`, `pay:0:123`, `info:123:101:1`, `setting`). */
export function newFolioIntent(accountId: unknown, departmentId: unknown, scope: string): RequestIntent {
  return new RequestIntent(appSessionStorage, pendingKey('folio', accountId, departmentId, scope));
}

export interface IntentSend {
  res: unknown;
  outcome: CommandOutcome;
  attempt: RequestAttempt;
}

/**
 * Gửi một lần: `intent.next(fingerprint)` → gọi → khép / trừ lần chờ theo kết cục. Lỗi mạng ném lên cho nơi gọi (mã vẫn giữ để bấm lại).
 * @param call hàm nhận `requestId` và trả Observable của lệnh.
 */
export async function sendWithIntent(intent: RequestIntent, fingerprint: string, call: (requestId: string) => Observable<unknown>): Promise<IntentSend> {
  const attempt = intent.next(fingerprint);
  const res = await firstValueFrom(call(attempt.requestId));
  const outcome = readCommandOutcome(res);
  if (outcome.settled) intent.settle(attempt.requestId);
  else if (outcome.rejected) intent.reject(attempt.requestId);
  return { res, outcome, attempt };
}

/**
 * Kết quả CŨ (ERR-DUP) có phải «đúng lần đang làm» không: chỉ khi CHÍNH hộp này đã gửi mã đó và mọi lần gửi dưới mã cùng nội dung (lessons #22).
 * `carriesSecret` = lệnh mang dữ liệu cá nhân (thông tin khách của bill): máy chủ KHÔNG lưu bản đầy đủ nên không so được ⇒ luôn báo «kiểm lại».
 */
export function dupIsSame(sent: IntentSend, carriesSecret = false): boolean {
  return isSameDuplicate(sent.attempt, carriesSecret, true);
}
