// report-view.util — xem báo cáo trên trình duyệt (viewer DevExpress của lõi, src/Services/Report/FE). Máy chủ mở một phiên xem cho đúng người đang đăng nhập rồi trả mã phiên.
// Thư viện DevExpress nặng: CHỈ nạp bằng `import()` ở lần xem đầu tiên — đừng import tĩnh `@report-viewer/*` ở bất cứ đâu.

import { MatDialog } from '@angular/material/dialog';

/** `ReportViewSession` của máy chủ. */
export interface ReportViewSession {
  sessionId: string;
  expiresAt: string;
  /** Phiên cho tải Excel / Word (người xem có quyền Xuất). */
  officeDownload?: boolean;
}

/** Mở hộp xem toàn màn hình. */
export async function openReportViewer(dialog: MatDialog, session: ReportViewSession, title: string): Promise<void> {
  const { ReportViewerDialogComponent } = await import('@report-viewer/report-viewer.dialog.component');
  const data = { sessionId: session.sessionId, title, officeDownload: session.officeDownload === true };
  dialog.open(ReportViewerDialogComponent, { data, panelClass: 'dialog-fullscreen', autoFocus: false });
}
