// stock-count.intent.ts — gửi MỘT lệnh ghi của phiếu kiểm kê theo Ý ĐỊNH (lessons #22; R-12-04-38, R-12-06-22): mã lấy từ RequestIntent (ghi lần chờ TRƯỚC khi gọi API — mất phản hồi vẫn giữ mã, bấm lại gửi ĐÚNG mã cũ),
// khép khi máy chủ trả kết quả đã lưu (OK / ERR-DUP / ERR-STATE), trừ lần gửi khi bị từ chối RÕ. Kho theo người dùng + khách sạn + việc (scope ví dụ `post:12`, `create`).
import { Observable, firstValueFrom } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import { CommandOutcome, RequestAttempt, RequestIntent, pendingKey, readCommandOutcome } from '../../shared/request-intent.util';

/** Dựng RequestIntent cho MỘT loại lệnh trên MỘT phiếu. */
export function newStockCountIntent(accountId: unknown, departmentId: unknown, scope: string): RequestIntent {
  return new RequestIntent(appSessionStorage, pendingKey('stock-count', accountId, departmentId, scope));
}

export interface StockCountIntentSend {
  res: unknown;
  outcome: CommandOutcome;
  attempt: RequestAttempt;
}

/** Gửi một lần: intent.next(fingerprint) → gọi → khép / trừ lần chờ theo kết cục. Lỗi mạng ném lên (mã vẫn giữ để bấm lại). */
export async function sendWithIntent(intent: RequestIntent, fingerprint: string, call: (requestId: string) => Observable<unknown>): Promise<StockCountIntentSend> {
  const attempt = intent.next(fingerprint);
  const res = await firstValueFrom(call(attempt.requestId));
  const outcome = readCommandOutcome(res);
  if (outcome.settled) intent.settle(attempt.requestId);
  else if (outcome.rejected) intent.reject(attempt.requestId);
  return { res, outcome, attempt };
}
