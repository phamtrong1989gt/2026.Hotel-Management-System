// customer-ops.intent.ts — gửi MỘT lệnh ghi đợt 2 (ẩn danh hoá · lô · gộp · sao chép) theo Ý ĐỊNH (lessons #22): mã lấy từ `RequestIntent` (ghi lần chờ TRƯỚC khi gọi API), khép khi máy chủ trả
// kết quả đã lưu (OK · ERR-DUP · ERR-STATE), trừ lần gửi khi bị từ chối RÕ; mất phản hồi / lỗi mạng ⇒ giữ mã (bấm lại dùng đúng mã đó). Kho theo người dùng + khách sạn của vai trò + việc.
// Dấu nội dung CHỈ chứa Id / mã (customer-ops.util `*Fingerprint`). Module dữ liệu CÁ NHÂN KHÔNG ghi kho trình duyệt (customer.wiring «Dữ liệu cá nhân»): lần chờ giữ ở BỘ NHỚ PHIÊN TRANG của
// RequestIntent (sống qua đóng / mở lại hộp, mất khi tải lại trang — khi đó máy chủ vẫn chặn trùng theo RequestId đã lưu, chỉ mất khả năng gửi lại CÙNG mã) [AI-PROPOSED].
import { Observable, firstValueFrom } from 'rxjs';
import { CommandOutcome, PendingStorage, RequestAttempt, RequestIntent, pendingKey, readCommandOutcome } from '../../shared/request-intent.util';

/** Kho trình duyệt rỗng: không đọc / ghi gì (cùng cách hộp lô housekeeping). */
const NO_STORAGE: PendingStorage = { getItem: () => null, setItem: () => undefined, removeItem: () => undefined };

/** Dựng `RequestIntent` cho MỘT việc của hồ sơ khách (`scope` ví dụ `anonymize:12`, `merge:12`, `anonymize-batch`, `copy:3`); khoá theo người dùng + khách sạn của vai trò. */
export function newCustomerIntent(accountId: unknown, departmentId: unknown, scope: string): RequestIntent {
  return new RequestIntent(NO_STORAGE, pendingKey('customer', accountId, departmentId, scope));
}

/** Một lần gửi: phong bì, kết cục đã đọc, mã đã dùng. */
export interface CustomerIntentSend {
  res: unknown;
  outcome: CommandOutcome;
  attempt: RequestAttempt;
}

/**
 * Gửi một lần: `intent.next(fingerprint)` → gọi → khép / trừ lần chờ theo kết cục. Lỗi mạng / HTTP (403…) ném lên nơi gọi (mã vẫn giữ để bấm lại).
 * @param call hàm nhận `requestId` và trả Observable của lệnh.
 */
export async function sendCustomerIntent(intent: RequestIntent, fingerprint: string, call: (requestId: string) => Observable<unknown>): Promise<CustomerIntentSend> {
  const attempt = intent.next(fingerprint);
  const res = await firstValueFrom(call(attempt.requestId));
  const outcome = readCommandOutcome(res);
  if (outcome.settled) intent.settle(attempt.requestId);
  else if (outcome.rejected) intent.reject(attempt.requestId);
  return { res, outcome, attempt };
}
