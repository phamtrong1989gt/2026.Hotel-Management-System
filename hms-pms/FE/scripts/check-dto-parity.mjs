// =============================================================================
// check-dto-parity.mjs — GATE "trường DTO của giao diện phải có ở máy chủ" (review kiến trúc K3-7).
//
//   Hợp đồng FE ↔ BE viết tay ở hai nơi; trường khai tuỳ chọn (`?:`) thì trình biên dịch không báo khi máy chủ không gửi (đã gặp: `ShiftCashMovementDTO.businessDate`).
//     DP-01  mỗi trường của `interface *DTO | *Command | *Query | *Input` (tệp `src/app/**/*.model.ts`) phải có ở lớp / record C# CÙNG TÊN (gộp partial, kế thừa, tham số vị trí của record,
//            tên theo camelCase của bộ tuần tự JSON, `[JsonProperty]` / `[JsonPropertyName]` đổi tên, `[JsonIgnore]` = không gửi).
//     DP-02  dòng miễn trong EXEMPT không còn cần ⇒ đỏ (dọn sổ).
//     DP-03  interface KHÔNG có lớp C# cùng tên phải nằm trong UNMATCHED; tên mới ⇒ đỏ.
//     DP-04  tên còn khai ở UNMATCHED mà nay đã ghép được / không còn interface ⇒ đỏ.
//   Chỉ so TÊN trường, không so kiểu / tính bắt buộc; không so chiều máy chủ → giao diện.
//   C# đọc ở `../BE/Modules` (ưu tiên) và `src/Core/{Framework,Modules}` của lõi (lớp cơ sở, DTO dùng chung). Fail (exit 1). Thuộc chuỗi `npm run check`.
// =============================================================================

import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { join, relative, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import ts from 'typescript';

/** Trường giao diện TỰ GẮN (máy chủ không gửi / không nhận): `Interface.field` → lý do. */
export const EXEMPT = {
  'EInvoiceLineDTO.originalLineNo': 'giao diện tự gắn khi sửa dòng (giữ số dòng gốc), lúc gửi đổi thành lineNo — e-invoice.util.ts',
  'RoomBlockDTO.stateKind': 'giao diện tự gắn sau mỗi lần tải cho cột «Trạng thái» — room-block.util.ts → withStateKind',
};

/** Interface giao diện KHÔNG có lớp C# cùng tên (tên khác ở máy chủ hoặc chỉ giao diện dùng) — trường của chúng KHÔNG được so. Danh sách chỉ được ngắn đi. */
export const UNMATCHED = [
  'EInvoiceIdCommand', 'FolioShortcutCountDTO', 'FolioAmountQuery', 'GuestReportUserDTO', 'EligibleServiceOptionDTO', 'OperationsReportUserDTO',
  'OverviewMovementDTO', 'OverviewRoomMixDTO', 'OverviewAttentionDTO', 'AllocationInput', 'BatchPreviewRowDTO', 'BatchPreviewDTO', 'BatchItemDTO',
  'BatchResultDTO', 'BatchLogRowDTO', 'SuggestionRowDTO', 'SuggestionDTO', 'ImportRowDTO', 'ImportPreviewDTO', 'ReservationUserRefDTO',
  'ReservationFeeResultDTO', 'ReservationStatusCountDTO', 'RevenueReportUserDTO', 'RoomTypeOptionDTO', 'RoomPlanSaveResultDTO', 'ShiftCashLinesQuery',
  'StockCountWarehouseDTO', 'StockCountProductOptionDTO', 'StockReceiptFilterOptionDTO', 'StockReceiptWarehouseDTO', 'StockReceiptProductDTO',
  'StockReceiptNegativeDTO', 'StockTransferWarehouseDTO',
];

/** Ngưỡng chống xanh giả: số interface tối thiểu phải ghép được với lớp C#. */
const MIN_MATCHED = 450;

// ── C# ───────────────────────────────────────────────────────────────────────

/**
 * Bỏ chú thích và nội dung chuỗi của mã C# (giữ tên trong JsonProperty / JsonPropertyName).
 * @param text mã nguồn C#
 * @returns mã đã làm sạch
 */
function stripCs(text) {
  const token = /\/\/[^\n]*|\/\*[\s\S]*?\*\/|("""[\s\S]*?""")|@"(?:[^"]|"")*"|\$?"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n])+'/g;
  return text.replace(token, (match, _raw, offset) => {
    if (match.startsWith('/')) return ' ';
    return /JsonProperty(Name)?\s*\(\s*(PropertyName\s*=\s*)?$/.test(text.slice(Math.max(0, offset - 60), offset)) ? match : '""';
  });
}

/**
 * Cắt chuỗi theo dấu phẩy ở mức ngoài cùng (bỏ qua ngoặc lồng).
 * @param text danh sách
 * @returns các phần đã cắt khoảng trắng
 */
function splitTop(text) {
  const parts = [];
  let depth = 0;
  let last = 0;
  for (let i = 0; i < text.length; i++) {
    const c = text[i];
    if ('<([{'.includes(c)) depth++;
    else if ('>)]}'.includes(c) && !(c === '>' && text[i - 1] === '=')) depth--;
    else if (c === ',' && depth === 0) { parts.push(text.slice(last, i)); last = i + 1; }
  }
  parts.push(text.slice(last));
  return parts.map((p) => p.trim()).filter(Boolean);
}

/**
 * Tên JSON (camelCase kiểu Newtonsoft / System.Text.Json) của một thuộc tính C#.
 * @param name tên PascalCase
 * @returns tên camelCase
 */
export function camel(name) {
  const chars = [...name];
  for (let i = 0; i < chars.length; i++) {
    if (i > 0 && i + 1 < chars.length && !/[A-Z]/.test(chars[i + 1])) break;
    if (!/[A-Z]/.test(chars[i])) break;
    chars[i] = chars[i].toLowerCase();
  }
  return chars.join('');
}

/**
 * Tên JSON của một thành viên theo thuộc tính (attribute) đứng trước nó.
 * @param attributes khối `[..]` đứng trước
 * @param name tên C#
 * @returns tên JSON, hoặc null khi `[JsonIgnore]`
 */
function jsonName(attributes, name) {
  // JsonIgnore ở BẤT KỲ vị trí nào trong khối ([Required, JsonIgnore], [property: JsonIgnore]); có Condition khác Always (WhenWritingNull…) thì VẪN gửi.
  const ignore = attributes.match(/[[,]\s*(?:(?:property|field)\s*:\s*)?(?:System\.Text\.Json\.Serialization\.|Newtonsoft\.Json\.)?JsonIgnore(?:Attribute)?\s*(\([^)]*\))?\s*(?=[\],])/);
  if (ignore && (!/\bCondition\b/.test(ignore[1] ?? '') || /JsonIgnoreCondition\.Always\b/.test(ignore[1]))) return null;
  const renamed = attributes.match(/JsonProperty(?:Name)?\s*\(\s*(?:PropertyName\s*=\s*)?"([^"]+)"/);
  return renamed ? renamed[1] : camel(name);
}

/**
 * Chỉ giữ phần thân ở mức ngoài cùng của một kiểu (nội dung khối lồng bị bỏ).
 * @param code mã đã làm sạch
 * @param open vị trí dấu `{` mở thân
 * @returns thân với mỗi khối con còn `{}`
 */
function topLevelBody(code, open) {
  let depth = 0;
  let body = '';
  for (let i = open; i < code.length; i++) {
    const c = code[i];
    if (c === '{') { if (++depth === 2) body += '{'; continue; }
    if (c === '}') { if (--depth === 0) break; if (depth === 1) body += '}'; continue; }
    if (depth === 1) body += c;
  }
  return body;
}

/**
 * Đọc mọi lớp / record / struct của các tệp C#.
 * @param files `[{ path, text }]`
 * @returns Map tên → `{ fields: Set, bases: Set }` (các khai báo cùng tên được gộp — partial)
 */
export function parseCs(files) {
  const types = new Map();
  const header = /\b(?:record\s+(?:class\s+|struct\s+)?|class\s+|struct\s+)([A-Z]\w*)\s*(?:<[^<>{(]*(?:<[^<>]*>)?[^<>{(]*>)?\s*(\((?:[^()]|\((?:[^()]|\([^()]*\))*\))*\))?\s*(?::\s*([^{;]+?))?\s*(?:\bwhere\b[^{;]+?)?\s*([{;])/g;
  for (const file of files) {
    const code = stripCs(file.text);
    for (const match of code.matchAll(header)) {
      const [whole, name, positional, baseList, end] = match;
      const type = types.get(name) ?? { fields: new Set(), bases: new Set() };
      types.set(name, type);
      for (const base of splitTop((baseList ?? '').replace(/\bwhere\b[\s\S]*$/, ''))) {
        const baseName = base.replace(/[(<][\s\S]*$/, '').trim().split('.').pop();
        if (baseName && !/^I[A-Z]/.test(baseName)) type.bases.add(baseName);
      }
      for (const parameter of splitTop((positional ?? '').slice(1, -1))) {
        const attributes = (parameter.match(/^(\s*\[(?:[^\[\]]|\[[^\]]*\])*\]\s*)+/) ?? [''])[0];
        const id = parameter.slice(attributes.length).split('=')[0].trim().match(/([A-Za-z_]\w*)$/);
        const json = id && jsonName(attributes, id[1]);
        if (json) type.fields.add(json);
      }
      if (end !== '{') continue;
      const body = topLevelBody(code, match.index + whole.length - 1);
      const property = /((?:\[(?:[^\[\]]|\[[^\]]*\])*\]\s*)*)\bpublic\s+(?!static\b|const\b|class\b|record\b|struct\b|enum\b|delegate\b|event\b)(?:(?:required|virtual|override|new|sealed|abstract)\s+)*[\w.?<>\[\], ]+?\s+([A-Za-z_]\w*)\s*(?:\{\}|=>)/g;
      for (const [, attributes, propertyName] of body.matchAll(property)) {
        const json = jsonName(attributes, propertyName);
        if (json) type.fields.add(json);
      }
    }
  }
  return types;
}

/**
 * Mọi trường JSON của một kiểu kể cả lớp cơ sở.
 * @param types kết quả parseCs
 * @param name tên kiểu
 * @param seen chống vòng lặp
 * @returns `{ fields: Set, unknownBase: string[] }`
 */
function allFields(types, name, seen = new Set()) {
  const fields = new Set();
  const unknownBase = [];
  if (seen.has(name)) return { fields, unknownBase };
  seen.add(name);
  const type = types.get(name);
  if (!type) return { fields, unknownBase: [name] };
  type.fields.forEach((f) => fields.add(f));
  for (const base of type.bases) {
    const inherited = allFields(types, base, seen);
    inherited.fields.forEach((f) => fields.add(f));
    unknownBase.push(...inherited.unknownBase);
  }
  return { fields, unknownBase };
}

// ── TypeScript ───────────────────────────────────────────────────────────────

/**
 * Đọc mọi interface của các tệp model.
 * @param files `[{ path, text }]`
 * @returns `[{ name, path, fields: string[], bases: [{ name, omit: Set, pick: Set|null }] }]`
 */
export function parseTs(files) {
  const found = [];
  for (const file of files) {
    const source = ts.createSourceFile(file.path, file.text, ts.ScriptTarget.Latest, true);
    const visit = (node) => {
      if (ts.isInterfaceDeclaration(node)) {
        const fields = node.members.filter((m) => ts.isPropertySignature(m) && m.name && (ts.isIdentifier(m.name) || ts.isStringLiteral(m.name))).map((m) => m.name.text);
        const bases = (node.heritageClauses ?? []).flatMap((c) => c.types).map((t) => {
          let name = t.expression.getText(source);
          const args = t.typeArguments ?? [];
          const literals = () => new Set([...(args[1]?.getText(source) ?? '').matchAll(/['"]([^'"]+)['"]/g)].map((m) => m[1]));
          let omit = new Set();
          let pick = null;
          if (name === 'Omit' || name === 'Pick' || name === 'Partial') {
            if (name === 'Omit') omit = literals();
            if (name === 'Pick') pick = literals();
            name = (args[0]?.getText(source) ?? '').replace(/<[\s\S]*$/, '');
          }
          return { name, omit, pick };
        });
        found.push({ name: node.name.text, path: file.path, fields, bases });
      }
      ts.forEachChild(node, visit);
    };
    visit(source);
  }
  return found;
}

// ── So sánh ──────────────────────────────────────────────────────────────────

/**
 * So interface giao diện với lớp C# cùng tên.
 * @param input `{ tsFiles, appCs, coreCs, exempt, knownUnmatched }` — mỗi mảng tệp là `[{ path, text }]`; bỏ `knownUnmatched` thì không khoá danh sách
 * @returns `{ violations: string[], matched: number, unmatched: [{name, path}] }`
 */
export function compare({ tsFiles, appCs, coreCs = [], exempt = {}, knownUnmatched = null }) {
  const app = parseCs(appCs);
  const types = parseCs(coreCs);
  for (const [name, type] of app) types.set(name, type);   // lớp của phần mềm thắng lớp lõi cùng tên

  const interfaces = parseTs(tsFiles);
  const byName = new Map(interfaces.map((i) => [i.name, i]));
  const violations = [];
  const unmatched = [];
  const used = new Set();
  let matched = 0;

  // Trường thừa hưởng từ interface KHÔNG có lớp C# cùng tên (không được so ở đâu khác).
  const inherited = (item, seen = new Set()) => item.bases.flatMap((base) => {
    const parent = byName.get(base.name);
    if (!parent || types.has(base.name) || seen.has(base.name)) return [];
    seen.add(base.name);
    return [...parent.fields, ...inherited(parent, seen)].filter((f) => !base.omit.has(f) && (!base.pick || base.pick.has(f)));
  });

  for (const item of interfaces.filter((i) => /(DTO|Command|Query|Input)$/.test(i.name))) {
    if (!types.has(item.name)) { unmatched.push({ name: item.name, path: item.path }); continue; }
    matched++;
    const { fields, unknownBase } = allFields(types, item.name);
    for (const field of new Set([...item.fields, ...inherited(item)])) {
      if (fields.has(field)) continue;
      const id = `${item.name}.${field}`;
      if (Object.hasOwn(exempt, id)) { used.add(id); continue; }
      const hint = unknownBase.length ? ` (lớp cơ sở không đọc được: ${unknownBase.join(', ')})` : '';
      violations.push(`DP-01 ${id} — ${item.path}: máy chủ không có trường này${hint}`);
    }
  }
  for (const id of Object.keys(exempt)) if (!used.has(id)) violations.push(`DP-02 EXEMPT «${id}» không còn cần — gỡ khỏi danh sách miễn`);
  if (knownUnmatched) {
    const known = new Set(knownUnmatched);
    const names = new Set(unmatched.map((u) => u.name));
    for (const u of unmatched) if (!known.has(u.name)) violations.push(`DP-03 ${u.name} — ${u.path}: không có lớp C# cùng tên — đặt đúng tên lớp máy chủ, hoặc khai vào UNMATCHED`);
    for (const name of known) if (!names.has(name)) violations.push(`DP-04 UNMATCHED «${name}» nay đã ghép được hoặc không còn — gỡ khỏi danh sách`);
  }
  return { violations, matched, unmatched };
}

// ── Chạy ─────────────────────────────────────────────────────────────────────

/**
 * Đọc đệ quy các tệp có đuôi cho trước (bỏ bin / obj / node_modules / Tests).
 * @param dir thư mục gốc
 * @param suffix đuôi tệp
 * @param base gốc để ghi đường dẫn tương đối
 * @returns `[{ path, text }]`
 */
function readTree(dir, suffix, base = dir) {
  if (!existsSync(dir)) return [];
  return readdirSync(dir, { withFileTypes: true }).flatMap((entry) => {
    const full = join(dir, entry.name);
    if (entry.isDirectory()) return ['bin', 'obj', 'node_modules', 'Tests'].includes(entry.name) ? [] : readTree(full, suffix, base);
    return entry.name.endsWith(suffix) ? [{ path: relative(base, full).replaceAll('\\', '/'), text: readFileSync(full, 'utf8') }] : [];
  });
}

/**
 * Chạy gate trên cây mã thật.
 * @param root thư mục FE
 * @returns mã thoát
 */
async function main(root) {
  const { KIT_ROOT } = await import('../../../../0.Core/src/Core/FE/tools/fe-overlay-fs.mjs');
  // features/sample: bản mẫu UI dữ liệu giả, không có BE theo định nghĩa.
  const tsFiles = readTree(join(root, 'src', 'app'), '.model.ts', root).filter((f) => !f.path.startsWith('src/app/features/sample/'));
  const appCs = readTree(join(root, '..', 'BE', 'Modules'), '.cs');
  const coreCs = ['Framework', 'Modules'].flatMap((d) => readTree(join(KIT_ROOT, '..', d), '.cs'));
  if (!tsFiles.length || !appCs.length || !coreCs.length) {
    console.error(`✗ [check:dto-parity] thiếu nguồn: model.ts=${tsFiles.length} · C# phần mềm=${appCs.length} · C# lõi=${coreCs.length}`);
    return 1;
  }
  const { violations, matched, unmatched } = compare({ tsFiles, appCs, coreCs, exempt: EXEMPT, knownUnmatched: UNMATCHED });
  if (unmatched.length) console.log(`[check:dto-parity] ${unmatched.length} interface không có lớp C# cùng tên (không so): ${unmatched.map((u) => u.name).join(', ')}`);
  if (matched < MIN_MATCHED) violations.push(`chỉ ghép được ${matched} interface (< ${MIN_MATCHED}) — bộ đọc hỏng, xanh giả`);
  if (violations.length) {
    console.error(`✗ [check:dto-parity] ${violations.length} lệch:`);
    for (const v of violations) console.error('  ' + v);
    return 1;
  }
  console.log(`[check:dto-parity] ✓ ${matched} interface *DTO / *Command / *Query / *Input khớp trường với lớp C# (${Object.keys(EXEMPT).length} trường miễn)`);
  return 0;
}

if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href)
  process.exitCode = await main(resolve(fileURLToPath(new URL('..', import.meta.url))));
