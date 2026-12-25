// Đọc nguồn cho test: tệp `.component.ts` được ghép lại CSS của tệp `.scss` cạnh nó (style KHÔNG viết trong .ts — dev 2026-12-20),
// để một phép kiểm đọc được cả mã lẫn CSS của component. Tệp khác đọc nguyên văn.
import { readFileSync as readRaw } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

export function readFileSync(file, encoding) {
  const text = readRaw(file, encoding);
  const path = file instanceof URL ? fileURLToPath(file) : String(file);
  if (typeof text !== 'string' || !path.endsWith('.component.ts')) return text;
  return text.replace(/styleUrl: '\.\/([\w.-]+\.scss)',/, (_, name) => `styles: [\`${readRaw(join(dirname(path), name), 'utf8')}\`],`);
}
