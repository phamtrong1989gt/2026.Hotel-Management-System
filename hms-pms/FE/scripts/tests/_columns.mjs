// _columns.mjs — đọc khai báo cột của MỌI danh sách (`columnConfigs`) từ mã nguồn rồi tính bề rộng mặc định (A-238 / K4-7). Chạy đúng biểu thức trong tệp với các hàm dựng cột giả.
//   Cột không khai `width`: cột trạng thái 120 · cột hành động 100 · còn lại 150 (sàn ước lượng để tổng không bị đẹp giả).
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join, relative } from 'node:path';
import ts from 'typescript';
import { APP } from './_ts-loader.mjs';

const MAIN = join(APP, 'features', 'main');
export const DEFAULT_PX = 150;

const px = (w, fallback) => (w ? parseInt(w, 10) : fallback);
const col = (key, o = {}) => ({ key, width: px(o.width ?? (o.codeLength ? `${Math.max(80, o.codeLength * 9 + 20)}px` : null), DEFAULT_PX), declared: !!(o.width || o.codeLength), hidden: !!o.hidden || o.visible === false, find: !!o.find, sticky: !!(o.sticky || o.stickyEnd) });
const BUILDERS = {
  col,
  // hai hàm tính bề rộng của dự án (customer.util / shift.util): giữ đúng công thức tại cửa sổ giả lập
  wideColumnWidth: (base) => `${base}px`,
  lookupFlexWidth: (base, others, w) => `${Math.max(base, Math.min(w, 1440) - 80 - others)}px`,
  OTHER_COLUMNS_PX: 1146,
  colSelect: (w) => ({ key: 'select', width: px(w, 44), declared: true, hidden: false, sticky: true }),
  colStt: (_l, w) => ({ key: 'stt', width: px(w, 50), declared: true, hidden: false, sticky: true }),
  colAction: (w) => ({ key: 'action', width: px(w, 100), declared: !!w, hidden: false, sticky: true }),
  colStatus: (_p, key = 'status') => ({ key, width: 120, declared: false, hidden: false, find: true }),
  auditCols: () => [col('createdDate', { width: '110px' }), col('updatedDate', { width: '110px' })],
  auditColsFull: () => [...BUILDERS.auditCols(), col('createdUser', { hidden: true }), col('updatedUser', { hidden: true })],
};

/** Giá trị giả «gì cũng được» cho các tên tự do trong biểu thức cột (cellText, findText, hằng pill…). */
function anything() {
  const fn = function () { /* giả */ };
  return new Proxy(fn, { get: (_t, p) => (p === Symbol.toPrimitive ? () => '' : p === Symbol.iterator ? function* () {} : p === 'prototype' ? fn.prototype : anything()), apply: () => anything() });
}

function columnArray(source, file) {
  const tree = ts.createSourceFile(file, source, ts.ScriptTarget.ES2022, true);
  let found = null;
  const visit = (n) => {
    const named = (ts.isPropertyDeclaration(n) && n.name.getText() === 'columnConfigs' && n.initializer)
      || (ts.isBinaryExpression(n) && n.operatorToken.kind === ts.SyntaxKind.EqualsToken && n.left.getText() === 'this.columnConfigs');
    if (named) {
      const init = ts.isPropertyDeclaration(n) ? n.initializer : n.right;
      if (ts.isArrayLiteralExpression(init) && init.elements.length > 1 && !found) found = init.getText();
    }
    ts.forEachChild(n, visit);
  };
  visit(tree);
  return found;
}

/** Cột của một tệp (null = tệp không khai mảng cột). `width` = bề rộng cửa sổ giả lập. */
export function columnsOfFile(file, windowWidth = 1440) {
  const text = columnArray(readFileSync(file, 'utf8'), file);
  if (!text) return null;
  const js = ts.transpileModule(`const __cols = ${text};`, { compilerOptions: { target: ts.ScriptTarget.ES2022 } }).outputText;
  const scope = new Proxy({ ...BUILDERS, window: { innerWidth: windowWidth } }, {
    has: (_t, p) => p !== '__out',
    get: (t, p) => (p === Symbol.unscopables ? undefined : p in t ? t[p] : p in globalThis ? globalThis[p] : anything()),
  });
  return new Function('__s', `with (__s) { return (function () { ${js}\n return __cols; }).call(__s.__this); }`)(scope).flat().filter((c) => c && typeof c.key === 'string').map((c) => ({ ...c, hidden: !!c.hidden || c.visible === false }));
}

const walk = (dir) => readdirSync(dir).flatMap((n) => { const p = join(dir, n); return statSync(p).isDirectory() ? walk(p) : p.endsWith('.component.ts') ? [p] : []; });

/** Mọi danh sách: `{ name, columns, total }` (total = tổng cột hiện mặc định). */
export function listColumns() {
  return walk(MAIN).map((file) => {
    const columns = columnsOfFile(file);
    if (!columns?.length) return null;
    const name = relative(MAIN, file).replace(/\\/g, '/').replace(/\.component\.ts$/, '');
    return { name, columns, total: columns.filter((c) => !c.hidden).reduce((s, c) => s + c.width, 0) };
  }).filter(Boolean).sort((a, b) => b.total - a.total);
}
