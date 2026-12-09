// =============================================================================
// declaration-setting-util.test.mjs — HÀM THUẦN của trang «Hạn khai báo và thời hạn lưu» (src/app/features/main/declaration-setting/declaration-setting.util.ts; MOD-07 · F-07-05):
//   đổi DTO ↔ form, «đã đổi» theo giá trị, cặp giờ (R-07-05-9), bật nút Lưu (UI-07-05-8, R-07-05-22), gộp ô chưa chạm trước khi Lưu (lessons #20),
//   payload ĐỦ trường (ô trống ⇒ null không thành 0; bộ mặc định ⇒ formatCode null — R-07-05-10), requestId theo ý định `SaveIntent`, mô phỏng đủ chuỗi: chưa ghi · đã ghi · bấm lại · tải lại · kho ném lỗi (R-07-05-20).
//   Nạp bằng `typescript.transpileModule` (scripts/tests/_ts-loader.mjs). Nối dây vào màn do declaration-setting-wiring.test.mjs canh.
//   Chạy: `node --test scripts/tests/declaration-setting-util.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

let util;
let cleanup;

before(async () => {
  const dir = process.env.DECLARATION_SETTING_UTIL_DIR || join(APP, 'features', 'main', 'declaration-setting');   // đột biến thử trên BẢN SAO (lessons #3)
  const u = await loadTs(join(dir, 'declaration-setting.util.ts'));
  util = u.mod;
  cleanup = u.cleanup;
});

after(() => cleanup?.());

const DEFAULT = '__default__';
const server = {
  domesticCutoffTime: '23:00', domesticNextDayDeadlineTime: '08:00', foreignDeadlineHours: 12,
  exportFileRetentionHours: 4, recordRetentionYears: 10, noIdAgeThreshold: 12, formatCode: null,
};
const form = () => util.formValuesOf(server);

test('formValuesOf / formatChoicesOf: formatCode null ⇒ mục mặc định có giá trị khác rỗng; ô chọn lấy danh sách của máy chủ', () => {
  assert.equal(form().formatCode, DEFAULT);
  assert.equal(util.formValuesOf({ ...server, formatCode: 'X1' }).formatCode, 'X1');
  assert.deepEqual(util.formatChoicesOf([{ code: null, name: 'Mặc định (chạy thử)' }]), [{ id: DEFAULT, name: 'Mặc định (chạy thử)' }]);
  assert.deepEqual(util.formatChoicesOf(null), []);
});

test('isChanged: so theo GIÁ TRỊ (đổi rồi đổi lại là chưa đổi; "12" ≡ 12; null ≡ mục mặc định); chưa có bản so ⇒ false', () => {
  const saved = form();
  assert.equal(util.isChanged(form(), saved), false);
  assert.equal(util.isChanged({ ...saved, foreignDeadlineHours: '12', domesticCutoffTime: '23:00', formatCode: null }, saved), false);
  assert.equal(util.isChanged({ ...saved, foreignDeadlineHours: 13 }, saved), true);
  assert.equal(util.isChanged({ ...saved, noIdAgeThreshold: null }, saved), true);
  assert.equal(util.isChanged({ ...saved, noIdAgeThreshold: 0 }, { ...saved, noIdAgeThreshold: null }), true, '0 khác ô trống');
  assert.equal(util.isChanged({ ...saved, domesticCutoffTime: 'abc' }, saved), true);
  assert.equal(util.isChanged(saved, null), false);
});

test('cặp giờ (R-07-05-9): hôm sau bằng hoặc muộn hơn ⇒ sai; sớm hơn một phút ⇒ đúng; thiếu / sai định dạng ⇒ không báo ở luật này', () => {
  assert.equal(util.isPairInvalid('23:00', '08:00'), false);
  assert.equal(util.isPairInvalid('08:01', '08:00'), false);
  assert.equal(util.isPairInvalid('08:00', '08:00'), true);
  assert.equal(util.isPairInvalid('08:00', '08:01'), true);
  assert.equal(util.isPairInvalid('', '08:00'), false);
  assert.equal(util.isPairInvalid('23:00', '8h'), false);
});

test('canSave (UI-07-05-8): chưa có hàng ⇒ bật khi chưa đổi; có hàng ⇒ phải đổi; thiếu quyền / chưa nạp / không hợp lệ / đang lưu ⇒ khoá', () => {
  const base = { canEdit: true, loaded: true, valid: true, saving: false, isDefault: false, changed: true };
  assert.equal(util.canSave(base), true);
  assert.equal(util.canSave({ ...base, changed: false }), false);
  assert.equal(util.canSave({ ...base, changed: false, isDefault: true }), true);
  for (const off of [{ canEdit: false }, { loaded: false }, { valid: false }, { saving: true }]) {
    assert.equal(util.canSave({ ...base, isDefault: true, ...off }), false, JSON.stringify(off));
  }
});

test('mergeUntouched (lessons #20): ô chưa đổi lấy giá trị MỚI của máy chủ; ô đã đổi giữ giá trị người dùng', () => {
  const loaded = form();
  const current = { ...loaded, foreignDeadlineHours: 24 };
  const fresh = { ...loaded, foreignDeadlineHours: 48, recordRetentionYears: 20, formatCode: 'X1' };
  const merged = util.mergeUntouched(current, loaded, fresh);
  assert.equal(merged.foreignDeadlineHours, 24, 'ô đã đổi giữ của người dùng');
  assert.equal(merged.recordRetentionYears, 20, 'ô chưa chạm lấy giá trị mới — không lặng lẽ hoàn lại');
  assert.equal(merged.formatCode, 'X1');
  assert.equal(current.recordRetentionYears, 10, 'không sửa đầu vào');
});

test('buildPayload: ĐỦ bảy trường + requestId; giờ chuẩn HH:mm; số từ chuỗi; ô trống ⇒ null (không thành 0); 0 giữ nguyên; bộ mặc định ⇒ formatCode null', () => {
  const p = util.buildPayload({ ...form(), domesticCutoffTime: '9:05', foreignDeadlineHours: '24', noIdAgeThreshold: 0 }, '  r-1  ');
  assert.deepEqual(p, {
    domesticCutoffTime: '09:05', domesticNextDayDeadlineTime: '08:00', foreignDeadlineHours: 24,
    exportFileRetentionHours: 4, recordRetentionYears: 10, noIdAgeThreshold: 0, formatCode: null, requestId: 'r-1',
  });
  const empty = util.buildPayload({ ...form(), noIdAgeThreshold: null, foreignDeadlineHours: '', formatCode: 'X1' }, 'x'.repeat(80));
  assert.equal(empty.noIdAgeThreshold, null);
  assert.equal(empty.foreignDeadlineHours, null);
  assert.equal(empty.formatCode, 'X1');
  assert.equal(empty.requestId.length, 64);
});

// ─── RequestId theo ý định (R-07-05-20) ─────────────────────────────────────
// MÔ PHỎNG đúng thứ tự của component.save() / apply() bằng hàm thật (SaveIntent · mergeUntouched · serverMarkOf · buildPayload); component có gọi đúng thứ tự đó hay không do test nối dây canh.

/** Kho phiên giả; `broken`: setItem / removeItem ném, getItem trả null (trình duyệt chặn / đầy bộ nhớ). */
const memoryStorage = (broken = false) => {
  const map = new Map();
  const refuse = () => { throw new Error('QuotaExceededError'); };
  return {
    map,
    getItem: (k) => (broken ? null : map.get(k) ?? null),
    setItem: broken ? refuse : (k, v) => { map.set(k, v); },
    removeItem: broken ? refuse : (k) => { map.delete(k); },
  };
};
/** Bộ sinh mã đếm tăng — mỗi mã một khác. */
const ids = (prefix = 'id') => { let n = 0; return () => `${prefix}-${++n}`; };
const noRow = { ...server, isDefault: true, updatedDate: null };
const row0 = { ...server, isDefault: false, updatedDate: '2026-11-28T06:00:00.0000001' };

/** Máy chủ giả: một hàng cấu hình + sổ lệnh tra TRƯỚC khi ghi (cùng `requestId` đã Thành công ⇒ ERR-DUP, không ghi). `writes` = ai đã ghi. */
function fakeServer(initial = row0) {
  let row = { ...initial };
  let clock = 0;
  const done = new Set();
  const api = {
    writes: [],
    get: () => ({ ...row }),
    write(patch, who) { row = { ...row, ...patch, isDefault: false, updatedDate: `t${++clock}` }; api.writes.push(who); },
    put(payload) {
      if (done.has(payload.requestId)) return { isDuplicate: true };
      done.add(payload.requestId);
      const values = { ...payload };
      delete values.requestId;
      api.write(values, 'A');
      return { isDuplicate: false };
    },
  };
  return api;
}

/** Mở trang của người A (nạp = `apply`). `save(net)`: 'ok' · 'lostBeforeServer' (chưa ghi) · 'lostAfterCommit' (đã ghi, mất phản hồi). */
function openPage(api, storage, prefix) {
  const intent = new util.SaveIntent(storage, 'k', ids(prefix));
  const page = {
    form: null,
    saved: null,
    load() { const dto = api.get(); intent.observe(util.serverMarkOf(dto)); page.saved = util.formValuesOf(dto); page.form = { ...page.saved }; },
    edit(patch) { page.form = { ...page.form, ...patch }; },
    save(net = 'ok') {
      const held = util.fingerprintOf(page.form);
      const fresh = api.get();
      const latest = util.formValuesOf(fresh);
      page.form = util.mergeUntouched(page.form, page.saved, latest);
      page.saved = latest;
      const requestId = intent.next(held, util.fingerprintOf(page.form), util.serverMarkOf(fresh));
      const payload = util.buildPayload(page.form, requestId);
      if (net === 'lostBeforeServer') return { requestId, payload };
      const result = api.put(payload);
      if (net === 'lostAfterCommit') return { requestId, payload, ...result };
      intent.finish();
      page.load();
      return { requestId, payload, ...result };
    },
  };
  page.load();
  return page;
}

/** A mở trang, đổi số giờ khách nước ngoài 12 → 24, bấm Lưu với đường mạng `net`. */
function sent(net, { storage = memoryStorage(), api = fakeServer() } = {}) {
  const page = openPage(api, storage, 'a');
  page.edit({ foreignDeadlineHours: 24 });
  return { api, storage, page, first: page.save(net) };
}

test('serverMarkOf: cùng cấu hình ⇒ cùng mốc; đổi một trong ba (tạo hàng · updatedDate · giá trị) ⇒ khác mốc', () => {
  const mark = util.serverMarkOf(row0);
  assert.equal(util.serverMarkOf({ ...row0 }), mark);
  assert.notEqual(util.serverMarkOf({ ...row0, updatedDate: '2026-11-28T06:00:00.0000002' }), mark);
  assert.notEqual(util.serverMarkOf({ ...row0, foreignDeadlineHours: 48 }), mark, 'cùng giây vẫn nhận ra nhờ giá trị');
  assert.notEqual(util.serverMarkOf({ ...noRow }), util.serverMarkOf({ ...noRow, isDefault: false }), 'hàng vừa tạo: updatedDate còn trống, giá trị bằng mặc định');
});

test('đã ghi, mất phản hồi, BẤM LẠI trong trang ⇒ CÙNG mã ⇒ ERR-DUP, đúng một lần ghi', () => {
  const { api, page, first } = sent('lostAfterCommit');
  const again = page.save();
  assert.equal(again.requestId, first.requestId);
  assert.equal(again.isDuplicate, true);
  assert.deepEqual(api.writes, ['A']);
});

test('B sửa CÙNG ô sau lần ghi đã mất phản hồi của A, A bấm lại ⇒ ERR-DUP, KHÔNG đè 48; form sau nạp = máy chủ', () => {
  const { api, page, first } = sent('lostAfterCommit');
  api.write({ foreignDeadlineHours: 48 }, 'B');
  const again = page.save();
  assert.equal(again.requestId, first.requestId);
  assert.equal(again.isDuplicate, true);
  assert.equal(api.get().foreignDeadlineHours, 48);
  assert.equal(page.form.foreignDeadlineHours, 48);
  assert.deepEqual(api.writes, ['A', 'B']);
});

test('B sửa cùng ô VÀ một ô A không chạm ⇒ vẫn CÙNG mã (so nội dung đang cầm, không so bản đã gộp) ⇒ không đè', () => {
  const { api, page, first } = sent('lostAfterCommit');
  api.write({ foreignDeadlineHours: 48, recordRetentionYears: 20 }, 'B');
  const again = page.save();
  assert.equal(again.payload.recordRetentionYears, 20, 'bản gộp mang ô mới của B');
  assert.equal(again.requestId, first.requestId);
  assert.equal(api.get().foreignDeadlineHours, 48);
  assert.deepEqual(api.writes, ['A', 'B']);
});

test('mất phản hồi HAI lần liên tiếp, B đổi xen giữa ⇒ lần ba vẫn cùng mã, không đè', () => {
  const { api, page, first } = sent('lostAfterCommit');
  api.write({ foreignDeadlineHours: 48, recordRetentionYears: 20 }, 'B');
  assert.equal(page.save('lostAfterCommit').requestId, first.requestId);
  api.write({ exportFileRetentionHours: 8 }, 'B');
  assert.equal(page.save().requestId, first.requestId);
  assert.equal(api.get().foreignDeadlineHours, 48);
  assert.deepEqual(api.writes, ['A', 'B', 'B']);
});

test('CHƯA ghi, mất phản hồi: bấm lại ⇒ cùng mã, ghi đúng một lần; ô A không chạm giữ giá trị mới của B', () => {
  const { api, page, first } = sent('lostBeforeServer');
  api.write({ recordRetentionYears: 20 }, 'B');
  const again = page.save();
  assert.equal(again.requestId, first.requestId);
  assert.equal(again.isDuplicate, false);
  assert.equal(api.get().foreignDeadlineHours, 24);
  assert.equal(api.get().recordRetentionYears, 20);
  assert.deepEqual(api.writes, ['B', 'A']);
});

test('đang chờ mà người dùng ĐỔI nội dung ⇒ thao tác khác: mã MỚI, ghi; sau Thành công cùng nội dung cũng là mã mới', () => {
  const { api, page, first } = sent('lostAfterCommit');
  page.edit({ foreignDeadlineHours: 30 });
  const second = page.save();
  assert.notEqual(second.requestId, first.requestId);
  assert.equal(api.get().foreignDeadlineHours, 30);
  const third = page.save();
  assert.notEqual(third.requestId, second.requestId);
  assert.notEqual(third.requestId, first.requestId);
});

test('tải lại trang khi máy chủ CHƯA ghi ⇒ giữ mã (gửi lại cùng nội dung)', () => {
  const { api, storage, first } = sent('lostBeforeServer');
  const reloaded = openPage(api, storage, 'b');
  reloaded.edit({ foreignDeadlineHours: 24 });
  const again = reloaded.save();
  assert.equal(again.requestId, first.requestId);
  assert.deepEqual(api.writes, ['A']);
});

test('tải lại / «Tải lại» sau khi ĐÃ ghi ⇒ bỏ lần chờ; B đổi V2, A đặt lại đúng V1 ⇒ mã MỚI, V1 được ghi', () => {
  for (const how of ['tải lại trang', '«Tải lại»']) {
    const { api, storage, page, first } = sent('lostAfterCommit');
    let current = page;
    if (how === 'tải lại trang') current = openPage(api, storage, 'b');
    else current.load();
    assert.equal(storage.map.size, 0, how);
    api.write({ foreignDeadlineHours: 48 }, 'B');
    current.load();
    current.edit({ foreignDeadlineHours: 24 });
    assert.notEqual(current.save().requestId, first.requestId, how);
    assert.equal(api.get().foreignDeadlineHours, 24, how);
  }
});

test('HAI lần mất phản hồi rồi tải lại ⇒ mốc của lần gửi ĐẦU được giữ nên lần chờ bị bỏ, lỗi ERR-DUP giả không quay lại', () => {
  const { api, storage, page, first } = sent('lostAfterCommit');
  const firstMark = util.parsePending(storage.map.get('k')).serverMark;
  assert.equal(page.save('lostAfterCommit').requestId, first.requestId);
  assert.equal(util.parsePending(storage.map.get('k')).serverMark, firstMark, 'gửi lại không đổi mốc');
  const reloaded = openPage(api, storage, 'b');
  assert.equal(storage.map.size, 0);
  api.write({ foreignDeadlineHours: 48 }, 'B');
  reloaded.load();
  reloaded.edit({ foreignDeadlineHours: 24 });
  assert.notEqual(reloaded.save().requestId, first.requestId);
  assert.equal(api.get().foreignDeadlineHours, 24);
});

test('khách sạn CHƯA có hàng, hàng vừa được tạo mà mất phản hồi: bấm lại ⇒ ERR-DUP; tải lại ⇒ bỏ lần chờ; chưa ghi + tải lại ⇒ giữ mã', () => {
  for (const net of ['lostAfterCommit', 'lostBeforeServer']) {
    const api = fakeServer(noRow);
    const storage = memoryStorage();
    const page = openPage(api, storage, 'a');
    const first = page.save(net);   // Lưu đầu không đổi ô nào
    openPage(api, storage, 'b');
    assert.equal(storage.map.size, net === 'lostAfterCommit' ? 0 : 1, net);
    if (net === 'lostAfterCommit') assert.equal(page.save().isDuplicate, true, 'trang cũ (chưa tải lại) bấm lại');
    else assert.equal(openPage(api, storage, 'c').save().requestId, first.requestId);
    assert.deepEqual(api.writes, ['A'], net);
  }
});

test('kho ném lỗi: bấm lại giữ mã (ERR-DUP, không đè B), đổi nội dung ⇒ mã mới; getItem ném không làm hỏng trang', () => {
  const { api, page, first } = sent('lostAfterCommit', { storage: memoryStorage(true) });
  api.write({ foreignDeadlineHours: 48 }, 'B');
  assert.equal(page.save('lostAfterCommit').requestId, first.requestId);
  page.edit({ foreignDeadlineHours: 30 });
  assert.notEqual(page.save().requestId, first.requestId, 'V2 không được nhận kết quả của V1');
  assert.equal(api.get().foreignDeadlineHours, 30);
  const throwing = { getItem: () => { throw new Error('SecurityError'); }, setItem: () => {}, removeItem: () => {} };
  assert.equal(new util.SaveIntent(throwing, 'k', () => 'mo').next('f', 'f', 'm'), 'mo');
});

test('đường CÒN LẠI (đúng bảng Ngoại lệ ERR-DUP): lệnh đang bay vào SAU lần nạp lại, B đổi tiếp, gửi lại cùng nội dung ⇒ ERR-DUP, không ghi, form sau nạp = máy chủ', () => {
  const { api, storage, first } = sent('lostBeforeServer');
  const reloaded = openPage(api, storage, 'b');   // mốc chưa đổi ⇒ giữ lần chờ
  api.put(first.payload);                         // lệnh đầu giờ mới vào
  api.write({ foreignDeadlineHours: 48 }, 'B');
  reloaded.edit({ foreignDeadlineHours: 24 });
  const again = reloaded.save();
  assert.equal(again.requestId, first.requestId);
  assert.equal(again.isDuplicate, true);
  assert.equal(reloaded.form.foreignDeadlineHours, 48);
  assert.deepEqual(api.writes, ['A', 'B']);
});

test('parsePending: vắng / hỏng / thiếu trường (kể cả mốc máy chủ) / mã quá dài ⇒ null', () => {
  const full = { requestId: 'a', fingerprint: 'f', serverMark: 'm' };
  for (const bad of [null, undefined, '', '{', 'null', '{}', '{"requestId":"a"}', '{"requestId":"a","fingerprint":"f"}', JSON.stringify({ ...full, requestId: 'x'.repeat(65) }), JSON.stringify({ ...full, serverMark: '' })]) {
    assert.equal(util.parsePending(bad), null, String(bad));
  }
  assert.deepEqual(util.parsePending(JSON.stringify({ ...full, them: 1 })), full);
});

test('isSameHotel (A-145): chỉ đúng khi CÙNG mã khách sạn dương; thiếu / 0 ở một bên ⇒ false (thà dừng Lưu còn hơn ghi sang khách sạn khác)', () => {
  assert.equal(util.isSameHotel(1, 1), true);
  assert.equal(util.isSameHotel(1, 2), false);
  for (const [a, b] of [[undefined, undefined], [null, null], [0, 0], [1, undefined], [undefined, 1], [-1, -1], ['1', 1]]) assert.equal(util.isSameHotel(a, b), false, `${a} / ${b}`);
});
