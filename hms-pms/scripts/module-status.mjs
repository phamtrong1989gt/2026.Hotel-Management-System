#!/usr/bin/env node
// Bảng THEO DÕI module của PMS — HAI cột trạng thái:
//   (1) «Kế hoạch»  : đọc cột trạng thái ở _contracts/_plan/MODULES.md (✔ xong · 🔄 một phần · ⬜ chưa làm · ⏸ tạm dừng).
//   (2) «Chuỗi máy» : đọc _contracts/modules/<Module>/logs/gen-module.state.md (chỉ có khi một lượt /gen-module đang mở; Bước 5 xoá tệp):
//        ĐANG CHẠY (bước hiện tại = dòng 🔄 đầu tiên, hoặc bước ⬜ kế tiếp) · — (không có chuỗi mở).
// Gộp ra NHÓM: XONG · ĐANG CHẠY · DỞ, CHƯA CHẠY (một phần, không có chuỗi) · CHƯA LÀM · TẠM DỪNG.
// Dùng: node scripts/module-status.mjs [--md <tệp ra>]   (mặc định chỉ in; --md ghi bảng markdown, vd _contracts/_plan/TRACKING.md)
// Lưu ý: «ĐANG CHẠY» dựa trên tệp state, không biết agent còn sống hay đã dừng vì giới hạn — đối chiếu danh sách agent của phiên điều phối.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const plan = fs.readFileSync(path.join(root, '_contracts/_plan/MODULES.md'), 'utf8').split(/\r?\n/);
const modDir = path.join(root, '_contracts/modules');
const args = process.argv.slice(2);
const mdOut = args.includes('--md') ? args[args.indexOf('--md') + 1] : null;

const rows = [];
for (const line of plan) {
  const m = /^\| (\d{1,2}) \| \*\*([^*]+)\*\*([^|]*)\|/.exec(line);
  if (!m) continue;
  const cells = line.split('|').map((c) => c.trim());
  const status = cells[cells.length - 2];
  const no = Number(m[1]);
  const name = m[2].trim();
  if (!/^[A-Z][A-Za-z]+$/.test(name) || rows.some((r) => r.no === no)) continue;   // chỉ bảng module §2 (bỏ bảng chia đợt, hạ tầng)
  let plan = status.startsWith('✔') ? 'xong' : status.startsWith('🔄') ? 'một phần' : status.startsWith('⏸') ? 'tạm dừng' : status.startsWith('⬜') ? 'chưa làm' : status;
  const detail = (/\(([^)]*)\)/.exec(status)?.[1] ?? '').slice(0, 40);
  const stateFile = path.join(modDir, name, 'logs', 'gen-module.state.md');
  let run = '—';
  let step = '';
  if (fs.existsSync(stateFile)) {
    const st = fs.readFileSync(stateFile, 'utf8');
    const head = /^# gen-module state — .*?(ĐỢT \d)/m.exec(st)?.[1] ?? '';
    const lines = st.split(/\r?\n/).filter((l) => /^\| [^|]+ \| /.test(l) && !/^\| Bước|^\|---/.test(l));
    const cur = lines.find((l) => /\| 🔄/.test(l)) ?? lines.find((l) => /\| ⬜ \|/.test(l));
    if (cur) { step = cur.split('|')[1].trim(); run = 'ĐANG CHẠY'; }
    else { step = 'tệp state cũ đã xong mọi bước (nên dọn)'; run = 'STATE CŨ'; }
    if (head) step = `${head.toLowerCase()} · ${step}`;
  }
  rows.push({ no, name, plan, detail, run, step });
}

const group = (r) => (r.run === 'ĐANG CHẠY' ? 'ĐANG CHẠY' : r.plan === 'xong' ? 'XONG' : r.plan === 'một phần' ? 'DỞ, CHƯA CHẠY' : r.plan === 'tạm dừng' ? 'TẠM DỪNG' : 'CHƯA LÀM');
const order = ['ĐANG CHẠY', 'DỞ, CHƯA CHẠY', 'CHƯA LÀM', 'TẠM DỪNG', 'XONG'];
const out = [];
out.push(`# Theo dõi module PMS — ${new Date().toLocaleString('vi-VN')}`);
out.push('');
out.push('| Nhóm | Số lượng |');
out.push('|---|---|');
for (const g of order) out.push(`| ${g} | ${rows.filter((r) => group(r) === g).length} |`);
out.push(`| **Tổng** | **${rows.length}** |`);
for (const g of order) {
  const list = rows.filter((r) => group(r) === g);
  if (!list.length) continue;
  out.push('');
  out.push(`## ${g} (${list.length})`);
  out.push('');
  out.push('| # | Module | Kế hoạch (MODULES.md) | Chuỗi máy |');
  out.push('|---|---|---|---|');
  for (const r of list) out.push(`| ${r.no} | ${r.name} | ${r.plan}${r.detail ? ' (' + r.detail + ')' : ''} | ${r.run === 'ĐANG CHẠY' ? 'đang chạy — ' + r.step : r.run === 'STATE CŨ' ? r.step : '—'} |`);
}
const text = out.join('\n') + '\n';
if (mdOut) { fs.writeFileSync(path.resolve(root, mdOut), text); console.log('Đã ghi ' + mdOut); }
process.stdout.write(text);
