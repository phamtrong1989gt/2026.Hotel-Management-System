// remembered-linked-apps.test.mjs — «Phần mềm ▾» ở thanh trên hiện NGAY theo danh sách đọc lần trước, không mọc muộn rồi đẩy ô «Ngày HT» (dev 2026-12-28).
// Chạy lớp THẬT với lớp cha giả (lời gọi API) và ngữ cảnh vai trò giả.
//
//   Chạy: node --test scripts/tests/remembered-linked-apps.test.mjs

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import * as rx from 'rxjs';
import { APP, loadTs } from './_ts-loader.mjs';

const DIR = join(APP, 'features', 'shared', 'workplace');
const list = (...names) => ({ unavailable: false, apps: names.map((name, i) => ({ appId: i + 1, name })) });

let mod, cleanup, requests, kept, scope, context;

before(async () => {
  globalThis.__la = { rx, api: () => new rx.Observable((observer) => { const r = { observer, cancelled: false }; requests.push(r); return () => { r.cancelled = true; }; }),
    context: () => context, area: { getItem: (k) => kept[k] ?? null, setItem: (k, v) => { kept[k] = v; } } };
  ({ mod, cleanup } = await loadTs(join(DIR, 'remembered-linked-apps.service.ts'), {
    stubs: {
      '@angular/core': 'export const Injectable = () => (c: any) => c; export const inject = () => (globalThis as any).__la.context();',
      rxjs: 'export const { defer, filter, map, merge, shareReplay, startWith, take, takeUntil, tap } = (globalThis as any).__la.rx;',
      '@modules/sso-client/linked-apps/linked-apps.model': 'export {};',
      '@modules/sso-client/linked-apps/linked-apps.service': 'export class SsoLinkedAppsService { apps() { return (globalThis as any).__la.api(); } }',
      '@core/services/role-context.service': 'export const RoleContextService = 0;',
      '@core/storage/ns-storage': 'export const appSessionStorage = (globalThis as any).__la.area;',
    },
  }));
});
after(() => { cleanup?.(); delete globalThis.__la; });

const reset = (account) => { requests = []; kept = {}; scope = new rx.Subject(); context = { scope$: scope, accountInfo: account ? { id: account } : null }; };

/** Mở lại ứng dụng (F5): dựng dịch vụ mới rồi nghe; `seen` = các danh sách đã phát theo thứ tự. */
const open = () => {
  const seen = [];
  const state = { seen, error: null };
  state.sub = new mod.RememberedLinkedAppsService().apps().subscribe({ next: (r) => seen.push(r.apps.map((a) => a.name).join()), error: (e) => { state.error = e; } });
  return state;
};

test('lần đầu chờ API; F5 phát ngay danh sách lần trước rồi danh sách mới — mỗi lần mở đúng một lượt gọi', () => {
  reset(7);
  const first = open();
  assert.deepEqual([first.seen, requests.length], [[], 1]);
  requests[0].observer.next(list('SSO', 'BDS'));
  assert.deepEqual(first.seen, ['SSO,BDS']);

  const again = open();
  assert.deepEqual([again.seen, requests.length, requests[1].cancelled], [['SSO,BDS'], 2, false]);
  requests[1].observer.next(list('SSO'));
  assert.deepEqual(again.seen, ['SSO,BDS', 'SSO']);
});

test('chưa biết tài khoản thì đợi; tài khoản khác không thấy danh sách của người trước', () => {
  reset(7);
  open();
  requests[0].observer.next(list('SSO'));
  context.accountInfo = null;
  const booting = open();
  assert.deepEqual(booting.seen, []);
  context.accountInfo = { id: 7 };
  scope.next();
  scope.next();
  assert.deepEqual([booting.seen, requests.length], [['SSO'], 2], 'phát một lần, không gọi thêm');
  context.accountInfo = { id: 8 };
  assert.deepEqual(open().seen, []);
});

test('danh sách mới về rồi thì bản cũ không được phát sau; lượt lỗi vẫn báo lỗi và xoá bản nhớ', () => {
  reset(7);
  open();
  requests[0].observer.next(list('SSO', 'BDS'));
  context.accountInfo = null;
  const late = open();
  requests[1].observer.next(list('SSO'));
  context.accountInfo = { id: 7 };
  scope.next();
  assert.deepEqual(late.seen, ['SSO']);

  const failing = open();
  requests[2].observer.error(new Error('404'));
  assert.equal(failing.error?.message, '404');
  assert.deepEqual(open().seen, [''], 'lần sau: không còn phần mềm nào để vẽ');
});

test('bỏ khung trang thì bỏ luôn lượt gọi đang bay', () => {
  reset(7);
  open().sub.unsubscribe();
  assert.equal(requests[0].cancelled, true);
});

test('nút ở thanh trên dùng nguồn có bản nhớ', () => {
  assert.match(readFileSync(join(DIR, 'software-menu.component.ts'), 'utf8'),
    /providers: \[\{ provide: SsoLinkedAppsService, useClass: RememberedLinkedAppsService \}\]/);
});
