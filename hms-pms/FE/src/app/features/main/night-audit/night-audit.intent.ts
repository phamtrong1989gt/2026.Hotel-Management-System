// night-audit.intent.ts — gửi MỘT lệnh Đóng ngày / Mở lại ngày theo Ý ĐỊNH (lessons #22; F-11-02 R-11-02-55, F-11-03 R-11-03-21): mã lấy từ `RequestIntent` (ghi lần chờ TRƯỚC khi gọi API — mất phản hồi vẫn còn mã),
// khép khi máy chủ trả kết quả đã lưu (OK · ERR-DUP · ERR-STATE ⇒ lần sau mã MỚI), trừ lần gửi khi bị từ chối RÕ (ERR-BUSY, ERR-DAY, GATE_BLOCKED…); lỗi mạng ⇒ giữ mã (bấm lại / mở lại hộp / tải lại trang dùng đúng mã đó).
// Kho theo NGƯỜI DÙNG + đơn vị của vai trò (= khách sạn) + việc (`close` · `reopen`).
import { Observable, firstValueFrom } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import { CommandOutcome, RequestAttempt, RequestIntent, isSameDuplicate, pendingKey, readCommandOutcome } from '../../shared/request-intent.util';

/** Dựng `RequestIntent` cho MỘT loại lệnh của MOD-11 (`scope` = `close` · `reopen` · `set-date` — đợt 3). */
export function newNightAuditIntent(accountId: unknown, departmentId: unknown, scope: 'close' | 'reopen' | 'set-date'): RequestIntent {
  return new RequestIntent(appSessionStorage, pendingKey('night-audit', accountId, departmentId, scope));
}

/** Một lần gửi: phản hồi thô + kết cục đã đọc + mã đã dùng. */
export interface NightAuditSend {
  res: unknown;
  outcome: CommandOutcome;
  attempt: RequestAttempt;
}

/**
 * Gửi một lần: `intent.next(fingerprint)` → gọi → khép / trừ lần chờ theo kết cục. Lỗi mạng ném lên cho nơi gọi (mã vẫn giữ để bấm lại).
 * @param call hàm nhận `requestId` và trả Observable của lệnh.
 */
export async function sendWithIntent(intent: RequestIntent, fingerprint: string, call: (requestId: string) => Observable<unknown>): Promise<NightAuditSend> {
  const attempt = intent.next(fingerprint);
  const res = await firstValueFrom(call(attempt.requestId));
  const outcome = readCommandOutcome(res);
  if (outcome.settled) intent.settle(attempt.requestId);
  else if (outcome.rejected) intent.reject(attempt.requestId);
  return { res, outcome, attempt };
}

/** Kết quả CŨ (ERR-DUP) là «đúng lần đang làm» chỉ khi CHÍNH nơi này đã gửi mã đó và mọi lần gửi dưới mã cùng nội dung (lệnh không mang bí mật; kết quả lưu không chép lại nội dung ⇒ itemMatches = true). */
export function dupIsSame(sent: NightAuditSend): boolean {
  return isSameDuplicate(sent.attempt, false, true);
}
