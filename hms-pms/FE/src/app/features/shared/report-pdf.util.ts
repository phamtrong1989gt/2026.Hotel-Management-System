// report-pdf.util — tệp PDF của báo cáo / phiếu (D-CORE-205): TẢI về máy hoặc IN thẳng. Máy chủ trả tệp TRONG phản hồi JSON (base64) để yêu cầu và tệp đi qua lớp mã hoá của lõi như mọi dữ liệu khách;
// khác Xuất Excel (blob).
//
// «In» của mọi màn dùng `printReportPdf` (dev chốt 2026-12-21: quầy lễ tân một máy in mặc định, «bấm In là in luôn»): nạp PDF vào MỘT khung ẩn rồi gọi in của khung đó.
//   • Trình duyệt mở với `--kiosk-printing` (Chrome / Edge, lối tắt của máy lễ tân — xem docs của dự án «in-truc-tiep-le-tan») ⇒ in thẳng ra máy in mặc định, không hộp thoại.
//   • Trình duyệt thường ⇒ hiện hộp thoại in của trình duyệt (xem trước + chọn máy in) — vẫn là «In», không còn tải tệp về.
//   • Khung không nạp / không in được ⇒ rơi về TẢI tệp như trước (người dùng không mất bản in).
//   • Tệp rỗng / base64 hỏng ⇒ NÉM lỗi như `downloadPdf` (nơi gọi đã có catch báo «in không được»): máy chủ đã ghi nhật ký «In», không để lễ tân bấm mà không thấy gì.

import { downloadBlob } from '@core/utils/download.util';

/** `ExportFileDto` của máy chủ. */
export interface ReportPdfFile {
  fileName: string;
  content: string;
}

/** Chờ sau khi khung báo đã nạp xong rồi mới gọi in: trình xem PDF của trình duyệt dựng trang sau sự kiện `load`, gọi sớm quá thì in ra tờ trắng. */
export const PRINT_AFTER_LOAD_MS = 400;
/** Khung không nạp xong trong chừng này thì coi như không in được ⇒ tải tệp (trình duyệt tắt trình xem PDF thì không có sự kiện `load`). */
export const PRINT_LOAD_TIMEOUT_MS = 15000;
/** Gỡ khung + thu hồi địa chỉ sau chừng này kể từ lúc `print()` trả về (lệnh in đã giao cho trình duyệt / máy in; trình duyệt thường có thể còn mở khung xem trước nên để dư). */
export const PRINT_CLEANUP_MS = 120000;

/** Đổi base64 thành blob pdf. */
function pdfBlob(file: ReportPdfFile): Blob {
  const binary = atob(file.content);
  const bytes = new Uint8Array(binary.length);
  for (let i = 0; i < binary.length; i++) bytes[i] = binary.charCodeAt(i);
  return new Blob([bytes], { type: 'application/pdf' });
}

/** Đổi base64 thành tệp pdf rồi tải (không còn nơi «In» nào gọi; giữ cho nơi cần TẢI hẳn). */
export function downloadPdf(file: ReportPdfFile): void {
  downloadBlob(pdfBlob(file), file.fileName);
}

/** Khung in đang sống (nếu có): bấm «In» liên tiếp thì khung cũ bị gỡ trước, không chồng khung. */
let liveFrame: { frame: HTMLIFrameElement; release: () => void } | null = null;

/**
 * IN tệp PDF: nạp vào khung ẩn rồi `print()`. Khung không nạp / `print` ném lỗi / khung không có cửa sổ ⇒ TẢI tệp (không ném). Sau khi in trả tiêu điểm bàn phím về phần tử đang có trước đó
 * (Esc / Enter / Tab của lễ tân không bị kẹt trong khung ẩn). Tệp rỗng hoặc base64 hỏng ⇒ NÉM lỗi (không gắn khung, không tải) để nơi gọi báo «in không được».
 * `doc` chỉ để test (mặc định `document`).
 */
export function printReportPdf(file: ReportPdfFile, doc: Document = document): void {
  if (!file?.content) throw new Error('Tệp PDF rỗng.');
  const blob = pdfBlob(file);   // base64 hỏng ⇒ atob ném, giống downloadPdf
  liveFrame?.release();

  const url = URL.createObjectURL(blob);
  const frame = doc.createElement('iframe');
  // Khung phải CÓ KÍCH THƯỚC và hiển thị thật (display:none / visibility:hidden ⇒ trình xem PDF không dựng, in ra tờ trắng): đặt ngoài màn, 1 px, không chặn chuột.
  frame.setAttribute('aria-hidden', 'true');
  frame.tabIndex = -1;
  frame.title = file.fileName;
  frame.style.cssText = 'position:fixed;left:-10000px;top:0;width:1px;height:1px;border:0;opacity:0;pointer-events:none;';

  const timers: ReturnType<typeof setTimeout>[] = [];
  let released = false;
  const release = (): void => {
    if (released) return;
    released = true;
    for (const t of timers) clearTimeout(t);
    frame.remove();
    URL.revokeObjectURL(url);
    if (liveFrame?.frame === frame) liveFrame = null;
  };
  const fallback = (): void => {
    if (released) return;
    release();
    downloadBlob(blob, file.fileName);
  };

  timers.push(setTimeout(fallback, PRINT_LOAD_TIMEOUT_MS));
  frame.addEventListener('load', () => {
    if (released) return;
    clearTimeout(timers[0]);
    timers.push(setTimeout(() => {
      if (released) return;
      try {
        const target = frame.contentWindow;
        if (!target) throw new Error('khung in không có cửa sổ');
        const before = doc.activeElement as HTMLElement | null;
        target.focus();
        try {
          target.print();
        } finally {
          before?.focus?.();   // trả tiêu điểm về chỗ cũ dù print ném lỗi
        }
        timers.push(setTimeout(release, PRINT_CLEANUP_MS));
      } catch {
        fallback();
      }
    }, PRINT_AFTER_LOAD_MS));
  });

  liveFrame = { frame, release };
  frame.src = url;
  doc.body.appendChild(frame);
}
