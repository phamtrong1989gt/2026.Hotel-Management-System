// scripts/ui-ops/helpers.mjs — thao tác dùng chung của các kịch bản ui-ops: bấm nút theo nhãn, đọc / đặt giá trị form qua Angular dev API, bắt dữ liệu thô của lệnh Thêm / Sửa, chụp ảnh.
// Cần ứng dụng chạy chế độ dev (`ng serve`): dùng `window.ng.getComponent` / `window.ng.applyChanges` — không có thì kịch bản dừng ngay ở bước kiểm đầu.
import fs from 'node:fs';
import { sleep } from './browser.mjs';

/** Dựng bộ tiện ích gắn với trang `c` và thư mục ảnh `out`. */
export function makeHelpers(c, out) {
  /**
   * Bấm nút trong lớp phủ trên cùng (hộp thoại) có nhãn KẾT THÚC bằng `label` (chữ biểu tượng đứng trước nhãn không ảnh hưởng; «Lưu» không khớp «Lưu & đóng»).
   * Trả về: `{ x, y, text }` của nút đã bấm, hoặc null khi không thấy / nút đang khoá. Tác dụng phụ: một lần bấm chuột thật, rồi chờ `wait` ms.
   */
  const clickExact = async (label, wait = 2500) => {
    const p = await c.fn((label) => {
      const panes = [...document.querySelectorAll('.cdk-overlay-pane')].reverse();
      for (const root of [...panes, document]) {
        const b = [...root.querySelectorAll('button')].find((e) => { const r = e.getBoundingClientRect(); return r.width > 0 && r.height > 0 && (e.innerText || '').replace(/\s+/g, ' ').trim().endsWith(label) && !e.disabled; });
        if (b) { b.scrollIntoView({ block: 'nearest' }); const r = b.getBoundingClientRect(); return { x: r.x + r.width / 2, y: r.y + r.height / 2, text: (b.innerText || '').replace(/\s+/g, ' ').trim() }; }
      }
      return null;
    }, label);
    if (!p) return null;
    await c.mouse(p.x, p.y); await sleep(wait);
    return p;
  };

  /**
   * Chạy hàm `fnSrc` (mã nguồn dạng chuỗi `(comp, el, ...args) => …`) với THÀNH PHẦN Angular của phần tử cuối cùng khớp `tag`, rồi kích hoạt phát hiện thay đổi.
   * Trả về: giá trị hàm trả, hoặc `{ error }` khi không thấy phần tử. Tác dụng phụ: tuỳ hàm (đặt giá trị form…).
   */
  const comp = (tag, fnSrc, ...args) => c.fn(new Function('tag', 'args', `const el = [...document.querySelectorAll(tag)].pop(); if (!el) return { error: 'khong thay ' + tag }; const comp = window.ng.getComponent(el); const f = (${fnSrc}); const r = f(comp, el, ...args); try { window.ng.applyChanges(el); } catch (e) { /* bỏ qua */ } return r;`), tag, args);

  /**
   * Gói `service.create` / `service.edit` của hộp `tag` để GHI LẠI dữ liệu thô mà hộp gửi đi (thân lệnh bị FE mã hoá trước khi lên mạng nên không đọc được ở tầng mạng). Gọi một lần mỗi lần mở hộp;
   * gói trùng được bỏ qua. Tác dụng phụ: thay hai phương thức của service (hàm gốc vẫn được gọi).
   */
  const capture = (tag) => comp(tag, `(comp) => { if (!comp.service.__w) { comp.service.__w = true; window.__cap = window.__cap || []; for (const m of ['create', 'edit']) { const o = comp.service[m].bind(comp.service); comp.service[m] = (p) => { window.__cap.push({ m, p: JSON.parse(JSON.stringify(p)) }); return o(p); }; } } return true; }`);
  /** Lấy và xoá danh sách dữ liệu thô đã bắt: mảng `{ m: 'create' | 'edit', p }`. */
  const takeCaptured = () => c.fn(() => { const r = window.__cap || []; window.__cap = []; return r; });

  /** Số hộp thoại đang mở. */
  const dialogCount = () => c.fn(() => document.querySelectorAll('mat-dialog-container').length);
  /** Số ô đang đỏ (không hợp lệ) trong các hộp thoại. */
  const invalidCount = () => c.fn(() => document.querySelectorAll('mat-dialog-container .mat-form-field-invalid, mat-dialog-container .mat-mdc-form-field.mat-form-field-invalid').length);
  /** Nhãn của ô đang giữ con trỏ (nhãn form-field, hoặc aria-label, hoặc tên thẻ). */
  const focusLabel = () => c.fn(() => { const a = document.activeElement; return (a?.closest('mat-form-field')?.querySelector('mat-label, label')?.innerText || a?.getAttribute('aria-label') || a?.tagName || '').replace(/\s+/g, ' ').trim(); });

  /** Bấm đúp một dòng của lưới để mở hộp Sửa; `text` lọc dòng theo chữ chứa. Trả về true CHỈ KHI thấy dòng VÀ có đúng một hộp thoại mở sau đó (false: không thấy dòng, hoặc bấm xong mà hộp không mở). */
  const openRow = async (rowSel, text = null, nth = 0) => {
    const row = await c.locate(rowSel, text, nth);
    if (!row) return false;
    await c.mouse(row.x + 40, row.y, 1); await c.mouse(row.x + 40, row.y, 2);
    await sleep(3500);
    return (await dialogCount()) === 1;
  };
  /** Đóng mọi hộp thoại bằng nút «Đóng» (tối đa 3 lớp). */
  const closeAll = async () => { for (let i = 0; i < 3 && (await dialogCount()) > 0; i++) { await clickExact('Đóng', 900); await sleep(400); } };
  /** Chụp màn hình hiện tại ra `<out>/<name>.jpg`. */
  const shot = async (name) => {
    fs.mkdirSync(out, { recursive: true });
    const r = await c.send('Page.captureScreenshot', { format: 'jpeg', quality: 85 });
    fs.writeFileSync(`${out}/${name}.jpg`, Buffer.from(r.data, 'base64'));
  };
  return { clickExact, comp, capture, takeCaptured, dialogCount, invalidCount, focusLabel, openRow, closeAll, shot };
}
