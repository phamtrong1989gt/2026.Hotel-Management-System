#!/usr/bin/env node
// scripts/ui-snap-jpg.mjs — vỏ PMS quanh công cụ chụp màn thật của LÕI (src/Core/FE/tools/ui-snap.mjs).
// Mặc định theo dev (2026-12-03): chụp FULL HD 1920×1080 và lưu JPEG (nhẹ hơn PNG nhiều lần, đỡ tốn khi agent đọc ảnh).
// Lõi chỉ ghi PNG ⇒ chụp xong đổi sang JPEG (chất lượng 85) bằng System.Drawing của Windows, xoá PNG, sửa liên kết trong report.md.
// (Đề nghị lõi thêm --format jpeg: _bmad/_pending.)
//
// Dùng (từ thư mục hms-pms):
//   node scripts/ui-snap-jpg.mjs --routes "/manage/QUAN_TRI-2038/reservation" [--open-add] [--open-edit] [--focus "<css>"] [--widths 1366,1920] [--quality 85]
// Mặc định: --base https://localhost:4900 · --widths 1920 (viewport 1920×1080) · --cred-file .local/ui-snap.cred · --out .local/ui-snap/<YYYYMMDD-HHmm>
// Ra: thư mục ảnh .jpg + report.md / report.json. Mã thoát = mã của công cụ lõi (0 sạch · 1 có vấn đề · 2 sai đối số · 3 cần người).
import { spawnSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const app = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const core = path.resolve(app, '..', '..', '0.Core');
const tool = path.join(core, 'src', 'Core', 'FE', 'tools', 'ui-snap.mjs');
if (!fs.existsSync(tool)) { console.error(`Không thấy công cụ lõi: ${tool}`); process.exit(2); }

const argv = process.argv.slice(2);
const has = (flag) => argv.includes(flag);
const take = (flag) => { const i = argv.indexOf(flag); if (i < 0) return null; const v = argv[i + 1]; argv.splice(i, 2); return v; };
const quality = Number(take('--quality') ?? 85);
// Git Bash đổi "/manage/…" thành "C:/Program Files/Git/manage/…" — trả lại đường dẫn web (mỗi route trong danh sách phẩy).
const ri = argv.indexOf('--routes');
if (ri >= 0 && argv[ri + 1]) argv[ri + 1] = argv[ri + 1].split(',').map((r) => r.replace(/^[A-Za-z]:[\\/].*?[\\/]Git(?=[\\/])/i, '').replace(/\\/g, '/')).join(',');
const now = new Date();
const two = (n) => String(n).padStart(2, '0');
const stamp = `${now.getFullYear()}${two(now.getMonth() + 1)}${two(now.getDate())}-${two(now.getHours())}${two(now.getMinutes())}`;   // giờ máy
if (!has('--base')) argv.push('--base', 'https://localhost:4900');
if (!has('--widths')) argv.push('--widths', '1920');
if (!has('--cred-file')) argv.push('--cred-file', path.join(app, '.local', 'ui-snap.cred'));
if (!has('--out')) argv.push('--out', path.join(app, '.local', 'ui-snap', stamp));
const out = argv[argv.indexOf('--out') + 1];

const run = spawnSync(process.execPath, [tool, ...argv], { cwd: core, stdio: 'inherit', env: { ...process.env, MSYS_NO_PATHCONV: '1' } });
const code = run.status ?? 2;
if (!fs.existsSync(out)) process.exit(code);

const pngs = fs.readdirSync(out).filter((f) => f.toLowerCase().endsWith('.png'));
if (pngs.length) {
  // Một lượt PowerShell cho mọi ảnh: nạp PNG → ghi JPEG chất lượng `quality` → xoá PNG.
  const ps = `
Add-Type -AssemblyName System.Drawing
$enc = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
$p = New-Object System.Drawing.Imaging.EncoderParameters 1
$p.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter([System.Drawing.Imaging.Encoder]::Quality, [long]${Math.min(100, Math.max(30, quality))})
Get-ChildItem -LiteralPath '${out.replace(/'/g, "''")}' -Filter *.png | ForEach-Object {
  $img = [System.Drawing.Image]::FromFile($_.FullName)
  try { $img.Save(($_.FullName -replace '\\.png$', '.jpg'), $enc, $p) } finally { $img.Dispose() }
  Remove-Item -LiteralPath $_.FullName
}`;
  const conv = spawnSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command', ps], { stdio: 'inherit' });
  if (conv.status !== 0) console.error('Đổi sang JPEG thất bại — giữ ảnh PNG.');
  for (const name of ['report.md', 'report.json']) {
    const f = path.join(out, name);
    if (fs.existsSync(f)) fs.writeFileSync(f, fs.readFileSync(f, 'utf8').replace(/\.png\b/g, '.jpg'));
  }
}
const jpgs = fs.readdirSync(out).filter((f) => f.endsWith('.jpg'));
console.log(`\nẢnh JPEG (${jpgs.length}): ${out}\n${jpgs.map((f) => '  ' + f).join('\n')}`);
process.exit(code);
