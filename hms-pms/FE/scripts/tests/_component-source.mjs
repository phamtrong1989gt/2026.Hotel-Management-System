// Đọc nguồn cho test: tệp `.component.ts` được ghép lại CSS của tệp `.scss` cạnh nó (style KHÔNG viết trong .ts — dev 2026-12-20),
// để một phép kiểm đọc được cả mã lẫn CSS của component. Tệp khác đọc nguyên văn.
// Hộp chi tiết đơn đã tách việc ra lớp thuần đặt cạnh (A-238, K3-4): đọc component là đọc CẢ các tệp tách — thân thật đứng TRƯỚC hàm mỏng cùng tên của component.
import { existsSync, readFileSync as readRaw } from 'node:fs';
import { basename, dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

/** Tệp tách của hộp chi tiết đơn, theo thứ tự ghép. */
const SPLIT = { 'reservation-detail.component.ts': ['reservation-price-edit.ts', 'reservation-batch-selection.ts', 'reservation-detail-satellites.ts', 'reservation-grid-view.ts', 'reservation-room-panel.ts'] };

/** Hàm chuyển tiếp `private x(...args) { return this.host.x(...args); }` của tệp tách: thân thật ở component ⇒ bỏ khi ghép, để tìm hàm theo tên ra đúng thân. */
const FORWARD = /^  private \w+\(\.\.\.args: .*\{ return this\.host\.\w+\(\.\.\.args\); \}\r?$/gm;

export function readFileSync(file, encoding) {
  let text = readRaw(file, encoding);
  const path = file instanceof URL ? fileURLToPath(file) : String(file);
  if (typeof text !== 'string' || !path.endsWith('.component.ts')) return text;
  const parts = (SPLIT[basename(path)] ?? []).map((name) => join(dirname(path), name)).filter((x) => existsSync(x));
  if (parts.length) text = [...parts.map((x) => readRaw(x, encoding).replace(FORWARD, '')), text].join('\n');
  return text.replace(/styleUrl: '\.\/([\w.-]+\.scss)',/, (_, name) => `styles: [\`${readRaw(join(dirname(path), name), 'utf8')}\`],`);
}
