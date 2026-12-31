// channel-config-util.test.mjs — HÀM THUẦN của trang «Cấu hình Hotel Link» (MOD-16 · F-16-01, F-16-02).
import test from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import '@angular/compiler';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { APP, loadTs } from './_ts-loader.mjs';

const { mod: u, cleanup } = await loadTs(join(process.env.CHANNEL_CONFIG_UTIL_DIR || join(APP, 'features', 'main', 'channel-config'), 'channel-config.util.ts'));
test.after(cleanup);

const rows = [
  { roomTypeId: 1, roomTypeName: 'Standard', roomCount: 10, channelRoomCode: 'A', channelRoomName: 'Alpha', reserveRooms: 1 },
  { roomTypeId: 2, roomTypeName: 'Superior', roomCount: 8, channelRoomCode: 'OLD', channelRoomName: 'Tên đã lưu', reserveRooms: 0 },
  { roomTypeId: 3, roomTypeName: 'Suite', roomCount: 1, channelRoomCode: null, reserveRooms: 0 },
];

test('giới hạn ô đúng R-16-01-5 và R-16-01-12', () => {
  assert.deepEqual(u.CHANNEL_LIMITS, {
    propertyCode: 100, authKey: 200,
    pushIntervalMinutes: { min: 1, max: 1440 }, pushDays: { min: 1, max: 720 },
    pullIntervalMinutes: { min: 1, max: 1440 }, pullLookbackDays: { min: 1, max: 30 },
  });
});

test('ô số: nguyên hoặc trống', () => {
  for (const ok of [null, undefined, '', 0, 5, '7']) assert.equal(u.isWholeOrEmpty(ok), true, String(ok));
  for (const bad of [1.5, '2.5', 'x']) assert.equal(u.isWholeOrEmpty(bad), false, String(bad));
});

test('dải trạng thái: sáu mức, mức lạ rơi về tắt', () => {
  assert.deepEqual(['off', 'unset', 'failed', 'test', 'noPush', 'ok'].map((b) => u.bandLookOf(b).tone), [null, 'warn', 'error', 'warn', 'warn', 'ok']);
  assert.equal(u.bandLookOf('zzz').key, 'off');
});

test('khoá đã lưu không bao giờ đổ vào ô; bắt buộc khi chưa có hoặc không đọc được', () => {
  assert.equal(u.connectValuesOf({ propertyCode: '24587', mode: 1, hasAuthKey: true }).authKey, '');
  assert.equal(u.isKeyRequired({ hasAuthKey: true, authKeyUnreadable: false }), false);
  assert.equal(u.isKeyRequired({ hasAuthKey: false, authKeyUnreadable: false }), true);
  assert.equal(u.isKeyRequired({ hasAuthKey: true, authKeyUnreadable: true }), true);
});

test('đang sửa mã / khoá thì kết quả kiểm tra cũ không hiện', () => {
  assert.equal(u.authStateOf(true, false), true);
  assert.equal(u.authStateOf(false, false), false);
  assert.equal(u.authStateOf(true, true), null);
  assert.equal(u.authStateOf(undefined, false), null);
});

test('ô chọn: «Không đồng bộ» đầu tiên, mã đang ghép mà danh sách mới không còn vẫn hiện tên đã lưu (R-16-02-2)', () => {
  const choices = u.channelChoicesOf({ channelRooms: [{ code: 'A', name: 'Alpha' }], roomTypes: rows }, 'Không đồng bộ');
  assert.deepEqual(choices, [{ id: '-', name: 'Không đồng bộ' }, { id: 'A', name: 'Alpha' }, { id: 'OLD', name: 'Tên đã lưu' }]);
});

test('lưu ghép gửi cả bảng; «-» là bỏ ghép; bỏ ghép chỉ tính dòng đang ghép (R-16-02-5)', () => {
  const values = { code_1: '-', keep_1: 1, code_2: 'OLD', keep_2: null, code_3: '-', keep_3: 0 };
  assert.deepEqual(u.roomMapLinesOf(rows, values), [
    { roomTypeId: 1, channelRoomCode: null, reserveRooms: 0 },
    { roomTypeId: 2, channelRoomCode: 'OLD', reserveRooms: null },
    { roomTypeId: 3, channelRoomCode: null, reserveRooms: 0 },
  ]);
  assert.deepEqual(u.unmappedNamesOf(rows, values), ['Standard']);
});

test('đổi mã ghép: mã cũ không còn ai đẩy thì phải hỏi; hai loại đổi mã cho nhau thì không (R-16-02-5)', () => {
  const rows = [{ roomTypeId: 1, roomTypeName: 'Standard', channelRoomCode: 'A', roomCount: 4 }, { roomTypeId: 2, roomTypeName: 'Deluxe', channelRoomCode: 'B', roomCount: 4 }];
  assert.deepEqual(u.unmappedNamesOf(rows, { code_1: 'C', code_2: 'B', keep_1: '0', keep_2: '0' }), ['Standard']);
  assert.deepEqual(u.unmappedNamesOf(rows, { code_1: 'B', code_2: 'A', keep_1: '0', keep_2: '0' }), []);
});

test('giảm số ngày đẩy khi đang chạy thật thì phải hỏi (R-16-01-12)', () => {
  assert.equal(u.losesPushDays(true, 365, 30), true);
  assert.equal(u.losesPushDays(true, 365, 365), false);
  assert.equal(u.losesPushDays(true, 30, 365), false);
  assert.equal(u.losesPushDays(false, 365, 30), false);
  assert.equal(u.losesPushDays(true, null, 30), false);
});

test('trùng loại Hotel Link: máy chủ báo một dòng ⇒ tìm ra dòng còn lại (R-16-02-1)', () => {
  const values = { code_1: 'A', code_2: 'A', code_3: 'B', keep_1: 'A' };
  assert.deepEqual(u.sameCodeFields(values, 'code_2'), ['code_1']);
  assert.deepEqual(u.sameCodeFields(values, 'code_3'), []);
  assert.deepEqual(u.sameCodeFields({ code_1: '-', code_2: '-' }, 'code_1'), []);
  assert.deepEqual(u.sameCodeFields(values, 'keep_1'), []);
});

test('lần chạy gần nhất: «dd/MM HH:mm», chưa chạy ⇒ null', () => {
  assert.equal(u.dayTimeOf('2026-12-16T10:42:05.123'), '16/12 10:42');
  assert.equal(u.dayTimeOf(null), '');
  assert.equal(u.runOf(null, true, 'x', 1), null);
  assert.deepEqual(u.runOf(null, false, 'Hotel Link chưa trả lời', 0), { at: '', ok: false, message: 'Hotel Link chưa trả lời', count: 0 }, 'chưa nhận được lần nào mà đang lỗi: vẫn phải báo');
  assert.deepEqual(u.runOf('2026-12-16T10:42:00', false, '  ', 4), { at: '16/12 10:42', ok: false, message: null, count: 4 });
});

// ── Sau review: hành vi của lỗi máy chủ, nạp lại hỏng, công tắc, dòng «Không đồng bộ» ──

test('lỗi máy chủ không chặn lần gửi sau; lỗi của chính ô vẫn còn', () => {
  const form = new FormGroup({ mode: new FormControl(1), code: new FormControl('', [Validators.required]) });
  form.controls.mode.setErrors({ server: 'Chưa chuyển sang Chạy thật được' });
  form.controls.code.setErrors({ required: true, server: 'x' });
  assert.equal(form.valid, false);
  u.dropServerErrors(Object.values(form.controls));
  assert.equal(form.controls.mode.errors, null);
  assert.deepEqual(form.controls.code.errors, { required: true });
  form.controls.code.setValue('A');
  assert.equal(form.valid, true);
});

test('kiểm tra / lấy loại phòng chỉ cần cấu hình ĐÃ LƯU; chưa lưu hoặc đang sửa mã / khoá thì nhắc lưu', () => {
  const base = { canEdit: true, busy: false, savedCode: true, savedKey: true, editing: false };
  assert.equal(u.linkCallStep(base), 'call');
  assert.equal(u.linkCallStep({ ...base, editing: true }), 'saveFirst');
  assert.equal(u.linkCallStep({ ...base, savedCode: false }), 'saveFirst');
  assert.equal(u.linkCallStep({ ...base, savedKey: false }), 'saveFirst');
  assert.equal(u.linkCallStep({ ...base, busy: true }), 'ignore');
  assert.equal(u.linkCallStep({ ...base, canEdit: false }), 'ignore');
});

test('nạp lại hỏng: ý «bỏ thay đổi» không giữ sang lượt sau, nút Lưu và công tắc khoá tới khi nạp được', () => {
  assert.deepEqual(u.finishLoad(false), { discardTyped: false, loadFailed: true });
  assert.deepEqual(u.finishLoad(true), { discardTyped: false, loadFailed: false });
  const idle = { saving: false, switching: false, reloading: false, loadFailed: false };
  assert.equal(u.isSaveBlocked(idle), false);
  for (const key of Object.keys(idle)) assert.equal(u.isSaveBlocked({ ...idle, [key]: true }), true, key);
});

test('công tắc khoá khi chỉ xem, máy chủ chưa có tài khoản, đang gửi, đang lưu thẻ, màn đang cũ', () => {
  const open = { canEdit: true, unavailable: false, saving: false, switching: false, loadFailed: false };
  assert.equal(u.isSwitchLocked(open), false);
  assert.equal(u.isSwitchLocked({ ...open, canEdit: false }), true);
  for (const key of ['unavailable', 'saving', 'switching', 'loadFailed']) assert.equal(u.isSwitchLocked({ ...open, [key]: true }), true, key);
});

const toggle = async (state, answers) => {
  const calls = [];
  const result = await u.runSwitch(state, {
    confirmDiscard: async () => { calls.push('askDiscard'); return answers.discard; },
    confirmOff: async () => { calls.push('askOff'); return answers.off; },
    discard: () => calls.push('discard'),
    send: async (active) => { calls.push(`send:${active}`); },
    restore: () => calls.push('restore'),
  });
  return [result, calls];
};

test('bật gửi ngay, không hỏi', async () => {
  assert.deepEqual(await toggle({ desired: true, dirty: true }, {}), ['sent', ['send:true']]);
});

test('tắt khi còn sửa dở: hỏi bỏ thay đổi trước, đồng ý cả hai mới xoá rồi gửi', async () => {
  assert.deepEqual(await toggle({ desired: false, dirty: true }, { discard: true, off: true }), ['sent', ['askDiscard', 'askOff', 'discard', 'send:false']]);
  assert.deepEqual(await toggle({ desired: false, dirty: true }, { discard: false }), ['restored', ['askDiscard', 'restore']]);
  assert.deepEqual(await toggle({ desired: false, dirty: true }, { discard: true, off: false }), ['restored', ['askDiscard', 'askOff', 'restore']]);
  assert.deepEqual(await toggle({ desired: false, dirty: false }, { off: true }), ['sent', ['askOff', 'send:false']]);
});

test('«Không đồng bộ»: ô Giữ lại không bị kiểm và gửi 0; dòng đang ghép bắt buộc và bị trần quỹ phòng', () => {
  assert.equal(u.keepLimitOf('-', 8), null);
  assert.equal(u.keepLimitOf(null, 8), null);
  assert.deepEqual(u.keepLimitOf('A', 8), { min: 0, max: 8 });
  const lines = u.roomMapLinesOf(rows, { code_1: '-', keep_1: 99, code_2: 'OLD', keep_2: 3, code_3: '-', keep_3: null });
  assert.deepEqual(lines.map((l) => l.reserveRooms), [0, 3, 0]);
});
