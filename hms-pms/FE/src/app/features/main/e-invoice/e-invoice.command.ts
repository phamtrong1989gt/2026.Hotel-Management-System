// e-invoice.command.ts — gửi MỘT lệnh ghi hoá đơn theo ý định (lessons #22, `features/shared/request-intent.util.ts`): ghi lần chờ TRƯỚC khi gửi; khép khi máy chủ đã lưu (OK · ERR-DUP · ERR-STATE);
// trừ khi bị từ chối rõ; mất phản hồi ⇒ GIỮ mã (bấm lại không ghi hai lần). Kho phiên theo (người dùng, khách sạn, nơi gửi) — đổi khách sạn là ý định khác.

import { HttpErrorResponse } from '@angular/common/http';
import { Observable, firstValueFrom } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import { ApiResponseData } from '@core/models/app.model';
import { ResponseAdapter } from '@core/base/response-adapter';
import { CommandOutcome, RequestIntent, pendingKey, readCommandOutcome } from '../../shared/request-intent.util';
import { EInvoiceWriteResultDTO } from './e-invoice.model';
import { commandFingerprint } from './e-invoice.util';

/** Kết cục một lần gửi. `lost` = mất phản hồi (không biết đã ghi chưa — mã được giữ); `forbidden` = HTTP 403 (chắc chắn không ghi — mã bị trừ, báo không đủ quyền). */
export interface EInvoiceSendResult {
  outcome: CommandOutcome | null;
  data: EInvoiceWriteResultDTO | null;
  lost: boolean;
  forbidden: boolean;
}

/** Khoá i18n của lần gửi không có phong bì: 403 ⇒ không đủ quyền; còn lại ⇒ mất phản hồi. */
export function sendFailureKey(sent: EInvoiceSendResult): string {
  return sent.forbidden ? 'e-invoice.forbidden' : 'e-invoice.lostResponse';
}

/** Tạo ý định gửi cho một nơi (hộp / nút / hoá đơn). */
export function newEInvoiceIntent(userId: unknown, departmentId: unknown, scope: string): RequestIntent {
  return new RequestIntent(appSessionStorage, pendingKey('e-invoice', userId, departmentId, scope));
}

/** Gửi lệnh với mã của ý định; đọc phong bì (bằng `adapter` của màn — không ép kiểu); khép / trừ lần chờ theo kết cục. */
export async function sendEInvoiceCommand(
  adapter: ResponseAdapter,
  intent: RequestIntent,
  kind: string,
  content: Record<string, unknown>,
  call: (requestId: string) => Observable<ApiResponseData<EInvoiceWriteResultDTO>>,
): Promise<EInvoiceSendResult> {
  const attempt = intent.next(commandFingerprint(kind, content));
  try {
    const res = await firstValueFrom(call(attempt.requestId));
    const outcome = readCommandOutcome(res);
    if (outcome.settled) intent.settle(attempt.requestId);
    else if (outcome.rejected) intent.reject(attempt.requestId);
    const data = adapter.payload<EInvoiceWriteResultDTO>(res) ?? null;
    return { outcome, data, lost: false, forbidden: false };
  } catch (err) {
    if (err instanceof HttpErrorResponse && err.status === 403) {
      intent.reject(attempt.requestId);   // máy chủ chặn ở lớp quyền ⇒ chắc chắn không ghi
      return { outcome: null, data: null, lost: false, forbidden: true };
    }
    return { outcome: null, data: null, lost: true, forbidden: false };
  }
}
