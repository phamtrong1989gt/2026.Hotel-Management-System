// shared/list-load-error.interceptor.ts — lượt NẠP DANH SÁCH gặp lỗi hệ thống thì đi nhánh LỖI của lưới («Không tải được …» + «Thử lại») thay vì hiện như chưa có dữ liệu.
// Vì sao: máy chủ trả lỗi hệ thống bằng HTTP 200 + phong bì `status: false`, `errorCode` 2 (`ResponseCode.ServerError`). `searchPage()` của lõi chỉ nhận lỗi HTTP nên bóc phong bì đó
// thành 0 dòng ⇒ màn ghi «Chưa có …» (thử 28/12/2026: 36 màn, 5 hộp). Đổi ở MỘT chỗ này cho mọi màn; lõi tự xét mã lỗi rồi thì bỏ tệp này (de-nghi-loi.md, nhóm 15).
// Dùng ở app.config.ts: đứng NGAY SAU `pendingRequestInterceptor` — ngoài `cryptoInterceptor` nên thân đã giải mã, ngoài `errorInterceptor` nên không có thông báo nổi thứ hai.

import { HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { map } from 'rxjs';

/** Đuôi đường dẫn của các lượt nạp danh sách. Màn mới đọc bằng tên khác thì thêm ở đây (`scripts/tests/list-load-error.test.mjs` đỏ khi thiếu). */
const LIST_LOAD_PATH = /\/(?:\w*searchpaged|searchinventory|getbindings|searchexports|searchpersonaldata|searchcloserequests|searchguestlist|searchalerts|searchlogs)$/i;

/**
 * Đường dẫn có phải lượt nạp danh sách không (không phân biệt hoa thường, bỏ phần sau dấu `?`). Hàm thuần.
 * @param url địa chỉ của lượt gọi
 * @returns true khi đuôi đường dẫn nằm trong `LIST_LOAD_PATH`
 */
export function isListLoadUrl(url: string): boolean {
  return LIST_LOAD_PATH.test(url.split('?')[0]);
}

/**
 * Câu lỗi khi phong bì báo LỖI HỆ THỐNG (`errorCode` 2, gửi dạng số hoặc tên). Hàm thuần.
 * Từ chối bộ lọc mang mã khác ⇒ '' (giữ đường cũ: câu của máy chủ ở vùng rỗng khi màn bật `showSearchRejection`).
 * @param body thân phản hồi, giá trị bất kỳ
 * @returns câu của máy chủ, 'ServerError' khi máy chủ không gửi câu, '' khi không phải lỗi hệ thống
 */
export function serverErrorText(body: unknown): string {
  const envelope = body as { status?: unknown; errorCode?: unknown; message?: unknown } | null | undefined;
  if (!envelope || typeof envelope !== 'object' || envelope.status !== false) return '';
  if (!['2', 'ServerError'].includes(String(envelope.errorCode))) return '';
  return (typeof envelope.message === 'string' && envelope.message.trim()) || 'ServerError';
}

/** Lượt nạp danh sách trả phong bì lỗi hệ thống ⇒ ném câu lỗi (chuỗi, cùng dạng `errorInterceptor` của lõi trả cho màn); lượt khác đi qua nguyên vẹn. */
export const listLoadErrorInterceptor: HttpInterceptorFn = (req, next) => {
  if (!isListLoadUrl(req.url)) return next(req);
  return next(req).pipe(map((event) => {
    const text = event instanceof HttpResponse ? serverErrorText(event.body) : '';
    if (text) throw text;
    return event;
  }));
};
