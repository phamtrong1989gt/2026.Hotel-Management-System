// =============================================================================
// balance-tone.test.mjs — MỘT quy ước màu cho số dư (A-237 mục 6, K4-4): còn nợ đỏ · thừa cam · cân xanh lá · chưa phát sinh mờ; tổng tiền không phải số dư thì không tô.
//   Chạy: `node --test scripts/tests/balance-tone.test.mjs`.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync } from 'node:fs';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const read = (...p) => readFileSync(join(APP, 'features', ...p), 'utf8');

let u;
let loaded;
before(async () => { loaded = await loadTs(join(APP, 'features', 'shared', 'balance-tone.util.ts')); u = loaded.mod; });
after(() => loaded.cleanup());

test('tông theo dấu số dư; không có số ⇒ null / không lớp', () => {
  assert.equal(u.balanceTone(1), 'error');
  assert.equal(u.balanceTone(-1), 'warn');
  assert.equal(u.balanceTone(0), 'success');
  for (const bad of [null, undefined, NaN, Infinity]) {
    assert.equal(u.balanceTone(bad), null);
    assert.equal(u.balanceToneClass(bad), '');
  }
  assert.equal(u.balanceToneClass(5), 'g-text--error');
  assert.equal(u.balanceToneClass(-5), 'g-text--warn');
  assert.equal(u.balanceToneClass(0), 'g-text--success');
});

test('chưa phát sinh gì ⇒ số dư 0 chữ mờ; số dư khác 0 vẫn tô', () => {
  assert.equal(u.balanceToneClass(0, true), 'g-text--muted');
  assert.equal(u.balanceToneClass(7, true), 'g-text--error');
  assert.equal(u.nothingPosted(0, null, undefined), true);
  assert.equal(u.nothingPosted(0, -1), false);
  assert.equal(u.nothingPosted(2, 0), false);
});

test('ô «số dư các bill» của hộp Check-out / Huỷ phòng: theo dấu tổng; tổng 0 còn bill chặn vẫn đỏ', () => {
  assert.equal(u.billsTone(10, true), 'error');
  assert.equal(u.billsTone(-10, true), 'warn');
  assert.equal(u.billsTone(0, true), 'error');
  assert.equal(u.billsTone(0, false), 'success');
  assert.match(read('main', 'reservation', 'check-out', 'reservation-check-out-form.component.ts'), /tone: money \? billsTone\(this\.total, this\.bills\.length > 0\) : undefined/);
  assert.match(read('main', 'reservation', 'cancel', 'reservation-cancel-form.component.ts'), /billsTone\(billTotal\(blockingBills\(money\.bills, money\.reservationRoomId\)\), this\.billsBlocking\)/);
});

test('Folio, Đặt phòng dùng CHUNG một hàm — không còn bản riêng', () => {
  for (const file of [['main', 'folio', 'folio.util.ts'], ['main', 'reservation', 'reservation.detail.util.ts']]) {
    assert.doesNotMatch(read(...file), /function balanceTone\(/, file.join('/'));
    assert.match(read(...file), /shared\/balance-tone\.util';/);
  }
  assert.match(read('main', 'folio', 'folio.component.ts'), /return balanceToneClass\(row\.folioBalance \?\? 0, this\.untouched\(row\)\);/);
  const main = read('main', 'folio', 'main', 'folio-main.component.ts');
  assert.match(main, /nothingPosted\(this\.chargeTotal, this\.overview\.totalPaid, this\.overview\.totalBalance\)/);
  assert.equal(read('main', 'folio', 'main', 'folio-main.component.html').match(/bandUntouched/g).length, 3);
});

test('các ô số dư ở mẫu HTML lấy màu từ hàm chung', () => {
  assert.match(read('main', 'folio', 'checkout-condition', 'folio-checkout-condition.component.html'), /\[ngClass\]="toneClass\(dto\.orderBalance\)"[\s\S]*\[ngClass\]="toneClass\(bill\.balance, nothingPosted\(bill\.revenueTotal, bill\.paymentTotal\)\)"[\s\S]*\[class\.g-badge--error\]="bill\.balance > 0" \[class\.g-badge--warn\]="bill\.balance < 0"/);
  assert.match(read('main', 'folio', 'pay-all', 'folio-pay-all-form.component.html'), /\[ngClass\]="toneClass\(row\.balance\)"/);
  assert.match(read('main', 'folio', 'adjust-after', 'folio-adjust-after-form.component.html'), /\[ngClass\]="toneClass\(b\.balanceAfter\)"/);
  assert.match(read('main', 'reservation', 'detail', 'reservation-transactions-tab.component.html'), /\[ngClass\]="balanceToneClass\(row\.totals\.balance, !row\.totals\.service && !row\.totals\.paid\)"/);
  assert.match(read('main', 'reservation', 'reservation.component.html'), /listTotalView\(element\.totalAmount, !element\.serviceAmount && !element\.paidAmount\)/);
  const detail = read('main', 'reservation', 'detail', 'reservation-detail.component.ts');
  assert.match(detail, /const value = this\.moneyFailed \? null : m\?\.balance \?\? 0;\s*return \{ \.\.\.totalView\(value, nothingPosted\(m\?\.balance, m\?\.paidNet\)\)/);
  assert.match(detail, /balanceToneClass\(balance, nothingPosted\(view\?\.grid\.folioCharges \?\? r\.folioCharges, view\?\.grid\.folioPaid \?\? r\.folioPaid\)\)/);
  assert.match(detail, /folioColumnTone\(folio, nothingPosted\(row\.folioCharges \?\? room\?\.folioCharges, row\.folioPaid \?\? room\?\.folioPaid\)\)/);
  assert.match(read('main', 'reservation', 'detail', 'reservation-detail.component.html'), /\[class\.rv-band__bal--error\]="balanceClass === 'g-text--error'"/);
});

test('hoá đơn điện tử: tổng tiền / tiền thuế không phải số dư ⇒ không dùng ô `money` (chữ đỏ) của lõi', () => {
  for (const dir of ['e-invoice', 'e-invoice-log']) {
    for (const name of readdirSync(join(APP, 'features', 'main', dir), { recursive: true }).map(String).filter((f) => f.endsWith('.ts'))) {
      assert.doesNotMatch(read('main', dir, name), /cellMoney\(|type: 'money'/, `${dir}/${name}`);
    }
  }
});

test('thẻ Folio dùng hàm màu số dư: đã phát sinh mà cân = xanh, đơn chưa phát sinh = mờ', () => {
  const ts = read('main', 'folio', 'main', 'folio-main.component.ts');
  assert.match(read('main', 'folio', 'main', 'folio-main.component.html'), /<span class="g-num" \[ngClass\]="cardTone\(c\.balance\)">/);
  const body = /cardTone\(balance: number\): string \{ (return [^}]*) \}/.exec(ts)[1];
  const cardTone = new Function('balanceToneClass', 'balance', body);
  const tone = (bandUntouched, balance) => cardTone.call({ bandUntouched }, u.balanceToneClass, balance);
  assert.equal(tone(false, 0), 'g-text--success');
  assert.equal(tone(true, 0), 'g-text--muted');
  assert.equal(tone(false, 10), 'g-text--error');
  assert.equal(tone(false, -10), 'g-text--warn');
});
