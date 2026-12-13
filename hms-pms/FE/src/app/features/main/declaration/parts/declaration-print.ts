// parts/declaration-print.ts — in MỘT khối (bản danh sách giao công an) mà không in khung app / lớp phủ hộp thoại: đặt bản sao tĩnh của khối làm con trực tiếp của <body>, bật lớp
// `pms-printing` (kiểu in của app ở styles.scss ẩn mọi con khác của <body>), gọi window.print rồi dọn khi in xong. Bản sao giữ thuộc tính phạm vi kiểu của component nên nhìn y hệt.

const PRINT_ROOT_CLASS = 'pms-print-root';
const PRINTING_CLASS = 'pms-printing';

let dispose: (() => void) | null = null;

/** Hàm làm gì: gỡ bản sao đang chờ in (đóng hộp, hoặc trước lần in kế — có trình duyệt không bắn `afterprint`). Không có gì thì thôi. */
export function clearPrintSheet(): void {
  dispose?.();
}

/** Hàm làm gì: in riêng `sheet`. Tác dụng phụ: thêm tạm một nút vào <body>, mở hộp in của trình duyệt; gỡ ở `afterprint` hoặc qua `clearPrintSheet`. */
export function printSheetOnly(sheet: HTMLElement): void {
  const doc = sheet.ownerDocument;
  const view = doc.defaultView;
  if (!view) return;
  clearPrintSheet();
  const root = doc.createElement('div');
  root.className = PRINT_ROOT_CLASS;
  root.appendChild(sheet.cloneNode(true));
  doc.body.appendChild(root);
  doc.body.classList.add(PRINTING_CLASS);
  const done = (): void => {
    dispose = null;
    view.removeEventListener('afterprint', done);
    root.remove();
    doc.body.classList.remove(PRINTING_CLASS);
  };
  dispose = done;
  view.addEventListener('afterprint', done);
  view.print();
}
