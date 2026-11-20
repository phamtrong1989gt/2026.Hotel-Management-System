// Ghép MỘT luồng đã nháp (tệp _session/gd2-nhap-luong.md) vào tệp luồng chuẩn + _config.json.
//   node merge-luong.mjs --draft <gd2-nhap-luong.md> --flow <16_NEW_BusinessFlow.md> --config <sql-table/_config.json> --n <số luồng> [--write]
// Không --write: chỉ in tóm tắt (không ghi gì).
import fs from 'node:fs';

const arg = (n) => { const i = process.argv.indexOf(n); return i > 0 ? process.argv[i + 1] : null; };
const N = Number(arg('--n'));
const write = process.argv.includes('--write');
const rd = (p) => fs.readFileSync(p, 'utf8').replace(/\r\n/g, '\n');
const draft = rd(arg('--draft')).split('\n');
let flow = rd(arg('--flow')).split('\n');
const cfgPath = arg('--config');
const cfg = JSON.parse(rd(cfgPath));
const OPEN = '⟦', CLOSE = '⟧';

/** Các dòng của một mục (từ dòng sau tiêu đề khớp `re` tới tiêu đề `#`…`####` kế tiếp). */
function blockAfter(lines, re, stopRe = /^#{2,4}\s/) {
  const i = lines.findIndex((l) => re.test(l));
  if (i < 0) throw new Error(`Không thấy mục ${re}`);
  const out = [];
  for (let j = i + 1; j < lines.length; j++) { if (stopRe.test(lines[j])) break; out.push(lines[j]); }
  return out;
}
const tableRows = (block) => block.filter((l) => l.startsWith('|')).slice(2);   // bỏ dòng tiêu đề và dòng ---
const tableLines = (block) => block.filter((l) => l.startsWith('|'));
const firstCell = (l) => l.split('|')[1]?.trim() ?? '';

// ── 1. Lấy các phần từ bản nháp ──
const introRow = tableRows(blockAfter(draft, /^#### Cập nhật §2 \(/))[0];
const stateRows = tableRows(blockAfter(draft, /^#### Cập nhật §2\.4/));
const keyRows = tableRows(blockAfter(draft, /^#### Cập nhật §3/));
const supportRows = tableRows(blockAfter(draft, /^#### Cập nhật §4/));
const counts = tableLines(blockAfter(draft, /^#### Cập nhật §5/));
const bullets = blockAfter(draft, /^#### Thêm vào §2\.5/).filter((l) => l.startsWith('- '));
const jsonText = blockAfter(draft, /^#### Cập nhật `flow`/, /^####\s/).join('\n').replace(/```json|```/g, '');
const cfgPatch = JSON.parse(jsonText);
// phần lưu đồ: từ tiêu đề "### 2.x Luồng N —" tới tiêu đề "####" đầu tiên
const si = draft.findIndex((l) => new RegExp(`^### \\S+ Luồng ${N} —`).test(l));
if (si < 0) throw new Error(`Không thấy "### 2.x Luồng ${N} —" trong bản nháp`);
let ei = si + 1; while (ei < draft.length && !/^#### /.test(draft[ei])) ei++;
const flowSection = draft.slice(si, ei);
while (flowSection.length && flowSection[flowSection.length - 1].trim() === '') flowSection.pop();
const flowName = introRow.split('|')[2].trim().replace(/\s*\(.*$/, '');

// ── 2. Ghép vào tệp luồng ──
const sectionIdx = (n) => flow.findIndex((l) => new RegExp(`^## ${n}\\.\\s`).test(l));
const idxOf = (re, from = 0) => { for (let i = from; i < flow.length; i++) if (re.test(flow[i])) return i; return -1; };

// 2a. dòng của bảng luồng ở §2
let k = flow.findIndex((l) => l.startsWith(`| ${N} | `));
if (k < 0) throw new Error(`Không thấy dòng "| ${N} | " ở bảng luồng §2`);
flow[k] = introRow;

// 2b. mục lưu đồ: chèn trước tiêu đề giữ chỗ các luồng chưa nháp, đổi tiêu đề giữ chỗ
k = flow.findIndex((l) => /^### \S+ (Luồng \d+…\d+|Các luồng chưa nháp) — /.test(l));
if (k < 0) throw new Error('Không thấy tiêu đề giữ chỗ các luồng chưa nháp');
flow.splice(k, 1,
  ...flowSection, '',
  `### 2.x Các luồng chưa nháp — ${OPEN}chưa nháp — xem \`_session/gd2-nhap-luong.md\`; mỗi luồng một mục con \`### 2.n Luồng k — Tên\` có khối mermaid${CLOSE}`);

// 2c. bảng trạng thái
const th = idxOf(/^### \S+ Bảng trạng thái/);
if (th < 0) throw new Error('Không thấy mục Bảng trạng thái');
let ts = th + 1; while (!flow[ts].startsWith('|')) ts++;
let te = ts; while (te < flow.length && flow[te].startsWith('|')) te++;
const header = flow.slice(ts, ts + 2);
let rows = flow.slice(ts + 2, te);
const placeholder = rows.filter((r) => r.includes(OPEN));
rows = rows.filter((r) => !r.includes(OPEN));
for (const r of stateRows) {
  const j = rows.findIndex((x) => firstCell(x) === firstCell(r));
  if (j >= 0) rows[j] = r; else rows.push(r);
}
flow.splice(ts, te - ts, ...header, ...rows, ...placeholder);

// 2d. bảng key (§3): chèn sau hàng K cuối
const s3 = sectionIdx(3), s4 = sectionIdx(4), s5 = sectionIdx(5), s6 = sectionIdx(6);
let lastK = -1; for (let i = s3; i < s4; i++) if (/^\| K\d+ \|/.test(flow[i])) lastK = i;
flow.splice(lastK + 1, 0, ...keyRows);

// 2e. §4: chèn sau hàng F cuối
const s4b = sectionIdx(4), s5b = sectionIdx(5);
let lastF = -1; for (let i = s4b; i < s5b; i++) if (/^\| F-\d{2}-\d{2} \|/.test(flow[i])) lastF = i;
flow.splice(lastF + 1, 0, ...supportRows);

// 2f. §5: thay bảng đếm
const s5c = sectionIdx(5);
let cs = flow.findIndex((l, i) => i > s5c && l.startsWith('| Chỉ số | Số |'));
let ce = cs; while (ce < flow.length && flow[ce].startsWith('|')) ce++;
flow.splice(cs, ce - cs, ...counts);

// 2g. §2.5: thêm gạch đầu dòng trước "## 3."
const s3b = sectionIdx(3);
let at = s3b - 1; while (flow[at].trim() === '') at--;
flow.splice(at + 1, 0, ...bullets);

// 2h. chữ ở §3 và §4
let text = flow.join('\n');
text = text.replace(new RegExp(`${OPEN}[^${CLOSE}]*thêm khi nháp${CLOSE}`), `**${N}** ${flowName} · ${OPEN}còn lại thêm khi nháp${CLOSE}`);
text = text.replace(/mới có chức năng của luồng ([\d, ]+);/, `mới có chức năng của luồng $1, ${N};`);

// ── 3. Cấu hình ──
for (const a of cfgPatch.actors ?? []) if (!cfg.flow.actors.some((x) => x.code === a.code)) cfg.flow.actors.push(a);
for (const s of cfgPatch.states ?? []) if (!cfg.flow.states.includes(s)) cfg.flow.states.push(s);

console.log(`Luồng ${N} (${flowName}): +${keyRows.length} key · +${supportRows.length} chức năng ở §4 · +${stateRows.length} hàng bảng trạng thái · +${bullets.length} điểm cần nhớ`);
console.log(`flow.actors = ${cfg.flow.actors.map((a) => a.code).join(', ')} · flow.states = ${cfg.flow.states.join(', ')}`);
if (write) {
  fs.writeFileSync(arg('--flow'), text);
  // chỉ thay đúng hai dòng "actors" và "states" (mỗi dòng một mảng) để không đổi định dạng phần còn lại của _config.json
  const actorsLine = `[${cfg.flow.actors.map((a) => `{ "code": ${JSON.stringify(a.code)}, "label": ${JSON.stringify(a.label)} }`).join(', ')}]`;
  const statesLine = `[${cfg.flow.states.map((s) => JSON.stringify(s)).join(', ')}]`;
  let raw = rd(cfgPath);
  const before = raw;
  raw = raw.replace(/("actors":\s*)\[[^\n]*\](,?)/, (_, a, c) => `${a}${actorsLine}${c}`)
           .replace(/("states":\s*)\[[^\n]*\](,?)/, (_, a, c) => `${a}${statesLine}${c}`);
  if (raw === before && (cfgPatch.actors?.length || cfgPatch.states?.length)) throw new Error('Không thay được dòng actors/states trong _config.json');
  JSON.parse(raw);   // phải còn là JSON hợp lệ
  fs.writeFileSync(cfgPath, raw);
  console.log('ĐÃ GHI.');
} else console.log('(chưa ghi — thêm --write)');
