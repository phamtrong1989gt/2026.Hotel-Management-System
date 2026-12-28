// =============================================================================
// _cluster-g-harness.mjs — chạy ĐÚNG lớp màn của cụm G (Báo cáo vận hành, Nhật ký thông báo) trong `node --test`, KHÔNG dựng Angular (review độc lập 2026-12-24: R8, R12-G b).
//   Dùng thêm cho trang Thanh toán của khách và lớp nền Báo cáo doanh thu (`report-drill.test.mjs` — trang nhận `?date=` của Dashboard).
//   Mã thật: lớp màn (`OperationsReportArrivalComponent` / `OperationsReportLedgerComponent` + lớp nền `OperationsReportPageBase`, `NotificationLogComponent`) và HÀM THUẦN của module (util, model).
//   Giả: lớp nền của LÕI `BaseMainModuleComponent` (chỉ phần màn dùng: `searchPage` HUỶ lượt cũ rồi nạp lượt mới, ghi `listData` / `loadError`, `openEditDialogAny` — cùng nghĩa
//   với `ui/base/base-main-module.component.ts` dòng 706-768 và 979-998), DI, dịch, hộp thoại, DỊCH VỤ (mỗi lần đọc trả MỘT `Subject` để test tự cho phản hồi về sớm / muộn / lỗi).
//   KHÔNG mô phỏng: Angular change detection, mẫu .html, quyền thật (`hasRole` luôn true), lõi nhật ký / chip trạng thái.
// Đột biến thử trên BẢN SAO: `OPERATIONS_REPORT_DIR` / `NOTIFICATION_LOG_DIR` = thư mục module đã bị phá (các import ra ngoài module đều là stub nên bản sao chỉ cần chính thư mục module).
// Tên tệp bắt đầu bằng `_` nên `node --test` không coi là tệp test.
// =============================================================================

import * as rx from 'rxjs';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP, loadTs } from './_ts-loader.mjs';

const MAIN = join(APP, 'features', 'main');
export const OPS_DIR = process.env.OPERATIONS_REPORT_DIR || join(MAIN, 'operations-report');
export const NOTI_DIR = process.env.NOTIFICATION_LOG_DIR || join(MAIN, 'notification-log');

export { rx };

const exportNames = (mod) => Object.keys(mod).filter((k) => k !== 'default' && /^[A-Za-z_$][\w$]*$/.test(k));
const reexportRx = () => exportNames(rx).map((n) => `export const ${n} = (globalThis as any).__clusterG.rx.${n};`).join('\n');
const classes = (...names) => names.map((n) => `export class ${n} {}`).join('\n');

/** Lớp nền GIẢ của lõi — xem đầu tệp. `__clusterG` = thế giới giả của test. */
const FAKE_BASE = `
const world = () => (globalThis as any).__clusterG;
export class BaseMainModuleComponent {
  moduleName = ''; modulePrefix = ''; tableColumnSettingKey = ''; pageSizeOptions: number[] = [];
  params: any = {}; listData: any[] = []; loadError = false; searchRejection = ''; filterIgnoreKeys: string[] = [];
  isProcess: any = { listDataTable: false };
  roleKey: any; roleContext: any; translate: any; cdr: any; dialog: any; gSnack: any; responseAdapter: any; service: any; categoryData: any = {};
  baseHelpAction: any = { id: 'help' }; basePageActions: any[] = [];
  _searchSub: any = null;
  constructor(_injector: any, _serviceToken: any) {
    const w = world();
    this.service = w.service; this.roleContext = w.roleContext; this.translate = w.translate; this.cdr = w.cdr;
    this.dialog = w.dialog; this.gSnack = w.gSnack; this.responseAdapter = w.adapter; this.roleKey = w.roleKey;
  }
  ngOnInit() {}
  initGetRoleKey() {}
  initParams() {}
  initStatusChips(..._a: any[]) {}
  hasRole(_k: unknown) { return true; }
  get defaultPageSize() { return 50; }
  onContextChanged(_c: any) {}
  afterLoadData() {}
  getParamKey(c: any) { return c?.key; }
  search() { this.params.pageIndex = 1; this.searchPage(); }
  searchPage() {
    this._searchSub?.unsubscribe();
    this.isProcess.listDataTable = true;
    this.loadError = false;
    this._searchSub = this.searchPageApi().subscribe({
      next: (res: any) => { const paged = this.responseAdapter.paged(res); this.listData = paged.rows; this.isProcess.listDataTable = false; this.afterLoadData(); },
      error: () => { this.isProcess.listDataTable = false; this.loadError = true; },
    });
  }
  searchPageApi() { world().calls.push(['searchPaged', { ...this.params }]); return this.service.searchPaged(this.params); }
  openEditDialogAny(component: any, data: any, panelClass: string, afterClose: (d: any) => void, extraParams?: any, dialogOptions?: any) {
    const dialogData = { dto: data, roleKey: this.roleKey, modulePrefix: this.modulePrefix, moduleName: this.moduleName, command: null, ...(extraParams || {}) };
    this.dialog.open(component, { data: dialogData, disableClose: true, autoFocus: false, panelClass: panelClass ?? 'dialog-lg', ...(dialogOptions || {}) }).afterClosed().subscribe(afterClose);
  }
}
const cell = (..._a: any[]) => ({});
export const col = (key: string, o: any = {}) => ({ key, ...o });
export const colStt = () => ({ key: 'stt' });
export const colAction = () => ({ key: 'action' });
export const cellText = cell; export const cellDateTime = cell; export const cellNumber = cell; export const cellPill = cell; export const rowBtn = cell;
`;

/** Stub theo đặc tả import (khoá = đúng chuỗi trong câu `import … from '<khoá>'` của tệp thật). */
function stubs() {
  return {
    '@angular/core': `export const Component = () => (t: any) => t; export const Directive = () => (t: any) => t; export const ChangeDetectionStrategy = { Eager: 0 };
      export class Injector {} export class DestroyRef {} export const Injectable = () => (t: any) => t; export class ElementRef {} export const Input = () => () => undefined; export const inject = () => ({});`,
    '@angular/router': 'export class ActivatedRoute {}',
    rxjs: reexportRx(),
    '@ui/base/base-main-module.component': FAKE_BASE,
    '@ui/shared.module': classes('SharedModule'),
    '@ui/states': classes('GEmptyStateComponent', 'GErrorStateComponent', 'GSkeletonComponent'),
    '@ui/tabs/g-tabs.component': classes('GTabsComponent'),
    '@ui/base/object-history': 'export const roleKeyOf = (_c: unknown, _m: string, _a: string) => null;',
    '@ui/forms/ct-select-for-api/ct-select-for-api.component': classes('CtSelectForApiComponent'),
    '@core/utils/download.util': 'export const downloadBlob = () => undefined; export const fileNameFromContentDisposition = () => "";',
    '@core/utils/number-format.util': 'export const formatNumberText = (n: number) => String(n); export const resolveNumberLocale = () => "vi";',
    // — Báo cáo vận hành —
    '../../../shared/stable-day-date.util': 'export const stableDayDate = () => null;',
    '../../../shared/report-pdf.util': 'export const printReportPdf = () => undefined;',
    '../../../shared/report-drill.util': readFileSync(join(APP, 'features', 'shared', 'report-drill.util.ts'), 'utf8'),   // mã THẬT (không phụ thuộc Angular)
    '../operations-report.service': classes('OperationsReportService'),
    '../parts/operations-report-columns': 'export const arrivalColumns = () => []; export const arrivalGroupColumns = () => []; export const guestLedgerColumns = () => []; export const depositColumns = () => []; export const cityLedgerColumns = () => [];',
    '../parts/operations-report-back.component': classes('OperationsReportBackComponent'),
    '../parts/operations-report-toolbar.component': classes('OperationsReportToolbarComponent'),
    '../parts/operations-report-print.component': classes('OperationsReportPrintComponent'),
    '../arrival-rooms/operations-report-arrival-rooms.component': classes('OperationsReportArrivalRoomsComponent'),
    '../deposit-detail/operations-report-deposit-detail.component': classes('OperationsReportDepositDetailComponent'),
    '../city-ledger-detail/operations-report-city-ledger-detail.component': classes('OperationsReportCityLedgerDetailComponent'),
    '../../reservation/detail/reservation-detail.component': classes('ReservationDetailComponent'),
    '../../reservation/reservation.model': 'export const RESERVATION_ROLE_ACTIONS: string[] = [];',
    '../../folio/main/folio-main.component': classes('FolioMainComponent'),
    '../../folio/folio.model': 'export const FOLIO_ROLE_ACTIONS: string[] = [];',
    // — Báo cáo khách (trang Thanh toán của khách) + lớp nền Báo cáo doanh thu —
    '../../../shared/report-view.util': 'export const openReportViewer = () => undefined;',
    '../revenue-report.service': classes('RevenueReportService'),
    '../guest-report.service': classes('GuestReportService'),
    '../parts/guest-report-columns': 'export const paymentColumns = () => []; export const methodColumns = () => []; export const shiftColumns = () => [];',
    '../parts/guest-report-tabs.component': classes('GuestReportTabsComponent'),
    '../parts/guest-report-toolbar.component': classes('GuestReportToolbarComponent'),
    '../parts/guest-report-print.component': classes('GuestReportPrintComponent'),
    // — Nhật ký thông báo —
    './notification-log.service': classes('NotificationLogService'),
    './parts/notification-log-tabs.component': classes('NotificationLogTabsComponent'),
    './detail/notification-log-detail.component': classes('NotificationLogDetailComponent'),
  };
}

/** Phong bì thành công của máy chủ giả. */
export const ok = (data) => ({ status: true, data });

/** Phong bì danh sách (đã qua `toListEnvelope` của màn) KHÔNG dùng ở đây — dịch vụ giả trả phong bì MÁY CHỦ `{ status, data: trang }`. */
export const serverPage = (rows, extra = {}) => ok({ rows, totalRows: rows.length, pageIndex: 1, ...extra });

/**
 * Dựng thế giới giả (đặt vào `globalThis.__clusterG`). `world.requests` = các lượt đọc đã gửi (`{ name, query, subject }`); `world.dialogs` = các hộp đã mở.
 * @param opts.context ngữ cảnh GetContext trả về (mặc định D = 2026-12-24).
 */
export function newWorld(opts = {}) {
  const world = {
    rx, calls: [], requests: [], dialogs: [], destroyCbs: [], query: {},
    roleContext: { currentDepartment: 11 },
    roleKey: { Index: 'k-index', Detail: 'k-detail', Export: 'k-export', Print: 'k-print' },
    cdr: { markForCheck: () => undefined },
    gSnack: { error: () => undefined, warn: () => undefined, success: () => undefined },
    translate: { instant: (k) => k, getCurrentLang: () => 'vi' },
    adapter: {
      mutation: (r) => ({ ok: r?.status === true, message: r?.message }),
      payload: (r) => r?.data,
      paged: (r) => ({ rows: r?.data ?? [], total: r?.totalRecord ?? 0, page: r?.page ?? 1 }),
    },
    context: opts.context ?? { systemDate: '2026-12-24', roomTypes: [] },
  };
  /** Mỗi lần đọc: ghi lại và trả MỘT Subject — test cho phản hồi bằng `req.subject.next(...)`. */
  const pending = (name) => (query) => { const subject = new rx.Subject(); world.requests.push({ name, query, subject }); return subject; };
  world.service = {
    context: () => rx.of(ok(world.context)),
    partners: () => rx.of(ok([])),
    partnersUrl: '',
    arrivalDeparture: pending('arrivalDeparture'),
    guestLedger: pending('guestLedger'),
    deposits: pending('deposits'),
    cityLedger: pending('cityLedger'),
    guestPayments: pending('guestPayments'),
    revenue: pending('revenue'),
    // Nhật ký thông báo: lưới đọc qua `searchPaged`; ô lọc Lý do đọc `catalog`.
    catalog: () => rx.of(ok({ reasonCodes: [] })),
    searchPaged: (params) => { world.searchCount = (world.searchCount ?? 0) + 1; return rx.of({ status: true, data: [], totalRecord: 0, page: params?.pageIndex ?? 1 }); },
  };
  world.dialog = {
    open: (component, config) => {
      const closed = new rx.Subject();
      const box = { component, config, data: config.data, close: (value) => { closed.next(value); closed.complete(); } };
      world.dialogs.push(box);
      return { afterClosed: () => closed };
    },
  };
  globalThis.__clusterG = world;
  return world;
}

/** Injector giả: chỉ `DestroyRef` (gom hàm dọn) và `ActivatedRoute` (query lấy từ `world.query`). */
export function fakeInjector(world) {
  return {
    get(token, fallback) {
      const name = token?.name;
      if (name === 'DestroyRef') return { onDestroy: (cb) => world.destroyCbs.push(cb) };
      if (name === 'ActivatedRoute') return { snapshot: { queryParamMap: { get: (k) => world.query[k] ?? null } } };
      return fallback ?? null;
    },
  };
}

/** Rời màn: chạy các hàm dọn đã đăng ký (như `DestroyRef.onDestroy`). */
export function destroy(world) { world.destroyCbs.splice(0).forEach((cb) => cb()); }

/**
 * Nạp lớp màn thật của cụm G.
 * @param file đường dẫn tuyệt đối tới tệp .ts của lớp màn
 * @param className tên lớp xuất ra
 * @returns `{ Cls, cleanup }`
 */
export async function loadScreen(file, className) {
  const loaded = await loadTs(file, { stubs: stubs() });
  const Cls = loaded.mod[className];
  if (typeof Cls !== 'function') throw new Error(`Không thấy lớp ${className} trong ${file}`);
  return { Cls, cleanup: loaded.cleanup };
}

/** Mở trang báo cáo: tạo lớp, chạy vòng đời (nạp ngữ cảnh — dịch vụ giả trả ngay). */
export function openPage(Cls, world) {
  const page = new Cls(fakeInjector(world));
  page.ngOnInit();
  return page;
}
