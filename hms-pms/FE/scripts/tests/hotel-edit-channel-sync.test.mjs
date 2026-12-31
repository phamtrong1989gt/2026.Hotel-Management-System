// =============================================================================
// hotel-edit-channel-sync.test.mjs — canh công tắc «Kết nối kênh bán» của hộp khách sạn (M6 → ChannelSync) sau rereview đợt 2 (A-143, Hotel decisions #22):
//   (1) lệnh ChannelSync mang `expectedUpdatedDate: editStamp(dto)` (mốc của bản hộp đang hiện) — FE model + BE command + api.yaml cùng khai;
//   (2) ERR-STATE (`isStaleReply`) ⇒ đóng M6 rồi `reload()` bản mới nhất (không ghi, không giữ form cũ);
//   (3) thành công ⇒ `data.dto` = bản mới VÀ đổ lại form (`applyDto`) — KHÔNG bao giờ «form cũ + mốc mới» (Lưu sau đó vượt khoá lạc quan, đè thuế / phí người khác);
//   (4) A-145: luật một cú gạt nằm ở hàm THUẦN `runChannelToggle` / `channelToggleStep` (hotel-channel-sync.util.ts) — test HÀNH VI: đang Lưu ⇒ bỏ qua; BẬT khi khách sạn Ngừng sử dụng ⇒ báo chặn, không mở M6;
//       form bẩn ⇒ hỏi «Bỏ thay đổi chưa lưu?» TRƯỚC (Quay lại ⇒ không bỏ, không mở; đồng ý ⇒ bỏ NGAY rồi mở); form sạch ⇒ mở ngay. `channelToggleLocked`: khoá khi Thêm / thiếu quyền / Ngừng mà kênh Tắt.
//       Phần nối dây (component gọi đúng hàm thuần với đúng trạng thái / việc) vẫn soi chuỗi — mỗi ca có đột biến chứng minh bắt được (lessons #3).
//   Giới hạn nói thẳng: KHÔNG dựng hộp / gọi BE thật (BE có test hành vi HotelStampAndIsolationTests, ChannelSyncTests).
//   Đột biến: đặt HOTEL_EDIT_DIR trỏ tới BẢN SAO thư mục `features/main/hotel` ngoài cây git.
//   Chạy: `node --test scripts/tests/hotel-edit-channel-sync.test.mjs`.
// =============================================================================

import test, { after } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { APP, ROOT, loadTs } from './_ts-loader.mjs';

const DIR = process.env.HOTEL_EDIT_DIR || join(APP, 'features', 'main', 'hotel');
const raw = (...p) => readFileSync(join(...p), 'utf8').replace(/\r\n/g, '\n');
// Bỏ chú thích để chỉ soi MÃ.
const code = (text) => text.replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const bodyOf = (text, signature) => new RegExp(`${signature}[\\s\\S]*?\\n  \\}`).exec(text)?.[0] ?? '';

const edit = code(raw(DIR, 'edit', 'hotel-edit.component.ts'));
const model = code(raw(DIR, 'hotel.model.ts'));

test('ChannelSync gửi mốc của bản hộp đang hiện (editStamp(dto)) — payload FE có khoá expectedUpdatedDate', () => {
  const open = bodyOf(edit, 'private openChannelSyncConfirm\\(desired: boolean\\): void \\{');
  assert.ok(open, 'không tìm thấy openChannelSyncConfirm');
  assert.match(open, /this\.service\.channelSync\(\{[^}]*expectedUpdatedDate: editStamp\(dto\)[^}]*\}\)/, 'thiếu mốc ⇒ máy chủ không so được bản hộp đang hiện');
  assert.match(/export interface HotelChannelSyncPayload \{[^}]*\}/.exec(model)?.[0] ?? '', /expectedUpdatedDate: string \| null;/);
});

test('ERR-STATE của ChannelSync ⇒ đóng M6 và nạp lại bản mới nhất', () => {
  const open = bodyOf(edit, 'private openChannelSyncConfirm\\(desired: boolean\\): void \\{');
  assert.match(open, /\.pipe\(tap\(\(rs\) => \{\s*if \(!isStaleReply\(this\.responseAdapter\.mutation\(rs\)\)\) return;\s*ref\.close\(\);\s*this\.reload\(\);\s*\}\)\)/);
  assert.match(open, /const ref: MatDialogRef<BatchConfirmDialogComponent, BatchConfirmResult> = this\.dialog\.open\(BatchConfirmDialogComponent,/);
});

test('ChannelSync thành công ⇒ data.dto = bản mới VÀ đổ lại form (applyDto) — không «form cũ + mốc mới»', () => {
  const apply = bodyOf(edit, 'private applyChannelResult\\(result: unknown\\): void \\{');
  assert.ok(apply, 'không tìm thấy applyChannelResult');
  assert.match(apply, /if \(!dto\?\.id\) return;\s*this\.data\.dto = dto;\s*this\.applyDto\(\);/);
  assert.match(bodyOf(edit, 'private applyDto\\(\\): void \\{'), /this\.setFormFromDto\(\);\s*this\.acceptedLogo = [^\n]*;\s*this\.form\.markAsPristine\(\);/, 'applyDto phải đổ form từ data.dto');
});

// ── Hàm THUẦN của cú gạt (A-145) — chạy thật bằng node ─────────────────────────────────────────────
const util = await loadTs(join(DIR, 'hotel-channel-sync.util.ts'));
const { channelToggleStep, runChannelToggle, channelToggleLocked } = util.mod;
after(() => util.cleanup());

/** Việc giả của component: ghi lại thứ tự gọi; `answer` = người dùng đồng ý bỏ thay đổi hay không. */
function deps(answer = true) {
  const calls = [];
  return {
    calls,
    confirmDiscard: async () => { calls.push('confirm'); return answer; },
    discard: () => calls.push('discard'),
    warnInactive: () => calls.push('warnInactive'),
    open: (next) => calls.push(`open:${next}`),
  };
}
const state = (over = {}) => ({ desired: true, saving: false, dirty: false, hotelActive: true, ...over });

test('Cú gạt — đang Lưu ⇒ bỏ qua hoàn toàn (không hỏi, không mở M6), kể cả form bẩn / khách sạn Ngừng (decisions #26)', async () => {
  for (const over of [{}, { dirty: true }, { hotelActive: false }, { desired: false, hotelActive: false }]) {
    const d = deps();
    assert.equal(await runChannelToggle(state({ saving: true, ...over }), d), 'ignore');
    assert.deepEqual(d.calls, [], JSON.stringify(over));
  }
});

test('Cú gạt — form SẠCH ⇒ mở M6 ngay với giá trị muốn, không hỏi bỏ thay đổi', async () => {
  const on = deps();
  assert.equal(await runChannelToggle(state(), on), 'open');
  assert.deepEqual(on.calls, ['open:true']);
  const off = deps();
  await runChannelToggle(state({ desired: false }), off);
  assert.deepEqual(off.calls, ['open:false']);
});

test('Cú gạt — form BẨN ⇒ hỏi «Bỏ thay đổi chưa lưu?» TRƯỚC; đồng ý ⇒ bỏ NGAY rồi mới mở M6; «Quay lại» ⇒ giữ form, KHÔNG mở M6 (A-143 decisions #22 / #26)', async () => {
  const yes = deps(true);
  assert.equal(await runChannelToggle(state({ dirty: true }), yes), 'confirmDiscard');
  assert.deepEqual(yes.calls, ['confirm', 'discard', 'open:true'], 'bỏ thật TRƯỚC khi mở M6 — Hủy ở M6 cũng không còn sửa dở');
  const no = deps(false);
  assert.equal(await runChannelToggle(state({ dirty: true }), no), 'cancelled');
  assert.deepEqual(no.calls, ['confirm']);
});

test('Cú gạt — khách sạn Ngừng sử dụng: BẬT ⇒ báo chặn, không hỏi, không mở M6; TẮT ⇒ vẫn mở M6 (PRD 5.6 «để tắt», A-145)', async () => {
  const on = deps();
  assert.equal(await runChannelToggle(state({ hotelActive: false, dirty: true }), on), 'blockedInactive');
  assert.deepEqual(on.calls, ['warnInactive']);
  const off = deps();
  assert.equal(await runChannelToggle(state({ desired: false, hotelActive: false }), off), 'open');
  assert.deepEqual(off.calls, ['open:false']);
  assert.equal(channelToggleStep(state({ desired: false, hotelActive: false, dirty: true })), 'confirmDiscard');
});

test('Khoá công tắc — Thêm mới · thiếu quyền ChannelSync · khách sạn Ngừng mà kênh Tắt ⇒ khoá; Ngừng mà kênh còn Bật ⇒ MỞ (để tắt); Sử dụng + có quyền ⇒ mở', () => {
  const base = { isCreate: false, canChannelSync: true, hotelActive: true, channelOn: false, channelAvailable: true };
  assert.equal(channelToggleLocked(base), false);
  assert.equal(channelToggleLocked({ ...base, isCreate: true }), true);
  assert.equal(channelToggleLocked({ ...base, canChannelSync: false }), true);
  assert.equal(channelToggleLocked({ ...base, hotelActive: false }), true, 'chiều duy nhất còn lại là Bật — bị cấm');
  assert.equal(channelToggleLocked({ ...base, hotelActive: false, channelOn: true }), false, 'dữ liệu cũ: Ngừng mà kênh còn Bật ⇒ phải tắt được');
});

test('Khoá công tắc — phần mềm chưa nối được với kênh (A-251): kênh Tắt ⇒ khoá; kênh còn Bật ⇒ MỞ để tắt; thiếu quyền / Thêm mới vẫn khoá', () => {
  const base = { isCreate: false, canChannelSync: true, hotelActive: true, channelOn: false, channelAvailable: false };
  assert.equal(channelToggleLocked(base), true);
  assert.equal(channelToggleLocked({ ...base, channelOn: true }), false, 'khách sạn đã bật từ trước phải tắt được');
  assert.equal(channelToggleLocked({ ...base, channelOn: true, canChannelSync: false }), true);
  assert.equal(channelToggleLocked({ ...base, channelOn: true, isCreate: true }), true);
});

test('NỐI DÂY A-251: cờ lấy từ DTO máy chủ, vắng cờ ⇒ coi như chưa nối được; câu lý do thay câu hướng dẫn bật; BE có cờ và câu chặn; i18n vi / en đủ khoá', () => {
  const lock = bodyOf(edit, 'private syncChannelLock\\(rebuildOptions = true\\): void \\{');
  assert.match(lock, /channelAvailable: this\.data\?\.dto\?\.channelSyncAvailable === true,/);
  assert.match(bodyOf(edit, 'get channelUnavailable\\(\\): boolean \\{'), /return !this\.isCreate && this\.data\?\.dto\?\.channelSyncAvailable !== true;/);
  assert.match(raw(DIR, 'edit', 'hotel-edit.component.html'), /<app-hotel-form-tabs\b[^>]*\[channelUnavailable\]="channelUnavailable"/);
  assert.match(raw(DIR, 'parts', 'hotel-form-tabs.component.html'), /@if \(channelUnavailable\(\)\) \{\s*<p class="g-field__note">\{\{ 'hotel\.note\.channelUnavailable' \| translate \}\}<\/p>\s*\} @else \{\s*<p class="g-field__note">\{\{ 'hotel\.note\.channel' \| translate \}\}<\/p>/);
  const app = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application');
  if (existsSync(app)) {
    assert.match(raw(app, 'DTO', 'HotelDTO.cs'), /public bool ChannelSyncAvailable \{ get; set; \}/);
    assert.match(raw(app, 'HotelService.ChannelSwitch.cs'), /if \(enabled && !_channelAvailable\)\s*return [^\n]*HotelRules\.ChannelSyncUnavailableMessage/);
  }
  for (const lang of ['vi', 'en']) assert.equal(typeof JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).hotel.note.channelUnavailable, 'string', lang);
});

test('NỐI DÂY onChannelToggle: trả công tắc về giá trị cũ rồi giao HẾT cho runChannelToggle với đúng trạng thái (saving · form.dirty · dto.status) và đúng việc (confirmClose · applyDto · M6)', () => {
  const toggle = bodyOf(edit, 'private async onChannelToggle\\(desired: boolean\\): Promise<void> \\{');
  assert.ok(toggle, 'onChannelToggle phải là async');
  assert.match(toggle, /ctrl\.setValue\(current, \{ emitEvent: false \}\);[\s\S]*await runChannelToggle\(/, 'công tắc về giá trị cũ TRƯỚC (chỉ đổi sau khi máy chủ xác nhận — R-02-01-41)');
  assert.match(toggle, /\{ desired, saving: this\.saving, dirty: this\.form\.dirty, hotelActive: this\.data\?\.dto\?\.status !== false \}/);
  assert.match(toggle, /confirmDiscard: \(\) => this\.confirmClose\(\),/);
  assert.match(toggle, /discard: \(\) => this\.applyDto\(\),/);
  assert.match(toggle, /warnInactive: \(\) => this\.gSnack\.warn\(\{ title: this\.translate\.instant\('hotel\.channelOnInactive'\) \}\),/);
  assert.match(toggle, /open: \(next\) => this\.openChannelSyncConfirm\(next\),/);
  assert.match(edit, /this\.saving = true;\s*return this\.submit\(isEdit\)\.finally\(\(\) => \{ this\.saving = false; \}\);/, 'saveApi phải bật / tắt cờ saving quanh submit (finally — cả khi lỗi)');
});

test('NỐI DÂY khoá công tắc: syncChannelLock dùng channelToggleLocked (quyền · Trạng thái · kênh của bản ĐANG LƯU), gọi trước khi dựng channelOptions và mỗi lần applyDto; mẫu hiện câu channelInactive; i18n vi / en đủ khoá', () => {
  const lock = bodyOf(edit, 'private syncChannelLock\\(rebuildOptions = true\\): void \\{');
  assert.ok(lock, 'thiếu syncChannelLock');
  assert.match(lock, /canChannelSync: this\.hasRole\(this\.data\?\.roleKey\?\.ChannelSync\),\s*hotelActive: this\.data\?\.dto\?\.status !== false,\s*channelOn: this\.data\?\.dto\?\.channelSyncEnabled === true,/);
  assert.match(edit, /this\.syncChannelLock\(false\);[^\n]*\n\s*this\.channelOptions = this\.appCommon\.getAllControlOptions\(this\.channelForm, this\.modulePrefix\);/);
  assert.match(bodyOf(edit, 'private applyDto\\(\\): void \\{'), /this\.syncChannelLock\(\);/);
  assert.match(raw(DIR, 'edit', 'hotel-edit.component.html'), /<app-hotel-form-tabs\b[^>]*\[channelInactive\]="channelInactive"/);
  assert.match(raw(DIR, 'parts', 'hotel-form-tabs.component.html'), /@if \(channelInactive\(\)\) \{\s*<p class="g-field__note">\{\{ 'hotel\.note\.channelInactive' \| translate \}\}<\/p>/);
  for (const lang of ['vi', 'en']) {
    const j = JSON.parse(raw(DIR, 'i18n', `${lang}.json`)).hotel;
    assert.equal(typeof j.channelOnInactive, 'string', lang);
    assert.equal(typeof j.note.channelInactive, 'string', lang);
  }
});

test('Hợp đồng: BE HotelChannelSyncCommand + api.yaml khai ExpectedUpdatedDate bắt buộc', () => {
  const be = join(ROOT, '..', 'BE', 'Modules', 'App.Modules.PMS', 'Application', 'Command', 'HotelChannelSyncCommand.cs');
  if (existsSync(be)) assert.match(raw(be), /\[Required\(ErrorMessage = CatalogEditStamp\.ExpectedRequiredMessage\)\]\s*public DateTime\? ExpectedUpdatedDate \{ get; set; \}/);
  const api = join(ROOT, '..', '_contracts', 'modules', 'Hotel', 'api.yaml');
  if (existsSync(api)) assert.match(raw(api), /HotelChannelSyncCommand:[\s\S]*?fields: \[Id, ChannelSyncEnabled, ChannelSyncReason, ExpectedUpdatedDate\]/);
});
