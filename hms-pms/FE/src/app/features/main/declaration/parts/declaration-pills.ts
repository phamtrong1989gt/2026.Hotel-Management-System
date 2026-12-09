// parts/declaration-pills.ts — pill của cột Trạng thái / Loại khách / Kết quả lô (dùng chung các lưới của module) + bộ đọc phản hồi tải file (tệp hoặc JSON từ chối).
// Màu theo F-07-01 M1 (Chưa đủ cam · Sẵn sàng info · Đã xuất primary · Đã khai báo xanh lá · Lỗi đỏ), Loại khách pill xám, kết quả lô theo F-07-02 M1. Chữ Việt nguyên văn + khoá dịch (PILL-01).

import { HttpResponse } from '@angular/common/http';
import { downloadBlob, fileNameFromContentDisposition } from '@core/utils/download.util';
import { DECLARATION_EXPORT_RESULT, DECLARATION_GUEST_KIND, DECLARATION_STATUS } from '../declaration.model';
import { messageText } from '../declaration.util';

/** Pill Trạng thái hồ sơ (`EStayDeclarationStatus`). */
export const DECLARATION_STATUS_PILL = {
  [DECLARATION_STATUS.Incomplete]: { text: 'Chưa đủ', textKey: 'declaration.statuses.0', icon: 'pending', color: 'warn' as const },
  [DECLARATION_STATUS.Ready]: { text: 'Sẵn sàng', textKey: 'declaration.statuses.1', icon: 'task_alt', color: 'info' as const },
  [DECLARATION_STATUS.Exported]: { text: 'Đã xuất', textKey: 'declaration.statuses.2', icon: 'file_download_done', color: 'primary' as const },
  [DECLARATION_STATUS.Declared]: { text: 'Đã khai báo', textKey: 'declaration.statuses.3', icon: 'verified', color: 'success' as const },
  [DECLARATION_STATUS.Error]: { text: 'Lỗi', textKey: 'declaration.statuses.4', icon: 'error', color: 'error' as const },
};

/** Pill Loại khách (xám). */
export const DECLARATION_GUEST_KIND_PILL = {
  [DECLARATION_GUEST_KIND.Vietnam]: { text: 'Việt Nam', textKey: 'declaration.guestKinds.0', color: 'muted' as const },
  [DECLARATION_GUEST_KIND.Foreign]: { text: 'Nước ngoài', textKey: 'declaration.guestKinds.1', color: 'muted' as const },
  [DECLARATION_GUEST_KIND.NoGuest]: { text: 'Chưa có khách', textKey: 'declaration.guestKinds.2', color: 'muted' as const },
};

/** Pill Kết quả lô xuất. */
export const DECLARATION_EXPORT_RESULT_PILL = {
  [DECLARATION_EXPORT_RESULT.Creating]: { text: 'Đang tạo', textKey: 'declaration.exportResults.0', icon: 'hourglass_top', color: 'muted' as const },
  [DECLARATION_EXPORT_RESULT.Succeeded]: { text: 'Thành công', textKey: 'declaration.exportResults.1', icon: 'check_circle', color: 'success' as const },
  [DECLARATION_EXPORT_RESULT.PartiallySucceeded]: { text: 'Thành công một phần', textKey: 'declaration.exportResults.2', icon: 'rule', color: 'warn' as const },
  [DECLARATION_EXPORT_RESULT.Failed]: { text: 'Lỗi', textKey: 'declaration.exportResults.3', icon: 'error', color: 'error' as const },
};

/**
 * Đọc phản hồi tải file: JSON ⇒ câu từ chối của máy chủ (bỏ mã gợi ý đầu); tệp ⇒ tải về với tên từ Content-Disposition (tên có hậu tố mã lô do máy chủ đặt).
 * Trả về: '' khi đã tải, câu lỗi khi bị từ chối. Tác dụng phụ: tải tệp.
 */
export async function saveFileResponse(resp: HttpResponse<Blob>, fallbackName: string, fallbackError: string): Promise<string> {
  const type = resp.headers.get('content-type') ?? '';
  if (!resp.body) return fallbackError;
  if (type.includes('json')) {
    try {
      const env = JSON.parse(await resp.body.text()) as { status?: boolean; message?: string };
      return messageText(env?.message) || fallbackError;
    } catch {
      return fallbackError;
    }
  }
  downloadBlob(resp.body, fileNameFromContentDisposition(resp.headers.get('content-disposition'), fallbackName));
  return '';
}
