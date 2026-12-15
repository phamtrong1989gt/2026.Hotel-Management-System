// e-invoice-list.sample.component.ts — BẢN MẪU «Hoá đơn điện tử» (decisions #35): MỘT danh sách hoá đơn mọi trạng thái + nút «Thêm hoá đơn» mở hộp chọn dữ liệu phát sinh dịch vụ.
// Thay cho 5 tab hiện có. Chỉ FE, dữ liệu giả ở `e-invoice-list.sample-data.ts`; khung danh sách ghép đúng như màn thật (g-header → g-table-template → g-table-footer + paginator).
// Nút trên dòng theo trạng thái dùng CHÍNH quy tắc của màn thật (`signActions` / `issuedActions`); các hộp đã có (sửa nháp, ký, lý do, chi tiết) không vẽ lại — bấm chỉ báo tên hộp.
import { SelectionModel } from '@angular/cdk/collections';
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import { PageEvent } from '@angular/material/paginator';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { GListToolbarComponent } from '@ui/advanced-search/g-list-toolbar.component';
import { bulkBtn, cellDate, cellMoney, cellName, cellPill, cellText, col, colAction, colSelect, colStt, pageBtn, rowBtn } from '@ui/base/table-builders';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { selectedStatusIds, StatusChipsState } from '@ui/status-chips/status-chips.state';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import { findDateRange, findText } from '@ui/table/g-cell-find/find.model';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import { EINVOICE_STATUS as S } from '../../main/e-invoice/e-invoice.model';
import { isAdjustmentDraft, issuedActions, signActions, toDateOnly } from '../../main/e-invoice/e-invoice.util';
import { EINVOICE_STATUS_PILL } from '../../main/e-invoice/parts/e-invoice-pills';
import { EInvoiceBillPickDialogSampleComponent } from './e-invoice-bill-pick.dialog.sample.component';
import type { SampleBillPickData } from './e-invoice-bill-pick.dialog.sample.component';
import { EInvoiceDetailDialogSampleComponent } from './e-invoice-detail.dialog.sample.component';
import type { SampleDetailData, SampleDetailResult } from './e-invoice-detail.dialog.sample.component';
import { SAMPLE_CASES, SAMPLE_CONTEXT, SAMPLE_WARNING, billsOfInvoice, caseOf, sampleBills, sampleInvoices } from './e-invoice-list.sample-data';
import type { SampleBillRow, SampleCase, SampleInvoiceRow } from './e-invoice-list.sample-data';

const STATUS_ORDER = [S.Draft, S.Signed, S.Issued, S.Adjusted, S.Replaced, S.Cancelled];
const PAGE_SIZES = [10, 20, 50];

@Component({
  selector: 'app-e-invoice-list-sample',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GListToolbarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './e-invoice-list.sample.component.html',
  styleUrl: './e-invoice-list.sample.component.scss',
})
export class EInvoiceListSampleComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly snack = inject(GSnackbarService);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly cases = SAMPLE_CASES;
  state: SampleCase = 'default';
  readonly context = SAMPLE_CONTEXT;
  warning = '';

  readonly columnConfigs = [
    colSelect(),
    colStt(),
    col('displayNumber', { label: 'e-invoice.displayNumber', width: '136px', sortable: false, cell: cellText(), find: { ...findText({ maxLength: 20, placeholder: 'e-invoice.pick.findNo' }), param: 'invoiceNumber' } }),
    // WIDTH-OK: lõi tự tính ra ~155px, đẩy cột tiền khuất dưới cột hành động ở màn 1366.
    col('status', { label: 'e-invoice.status', width: '136px', sortable: false, cell: cellPill(EINVOICE_STATUS_PILL), find: { type: 'select', items: () => this.statusItems, isNumber: true, multi: true, param: 'status' } }),
    col('invoiceDate', { label: 'e-invoice.unified.invoiceDate', width: '110px', sortable: false, cell: cellDate(), find: { ...findDateRange({ compact: true }), param: 'invoiceDate' } }),
    // Màn hẹp: cột tên giữ 180px (bảng cuộn ngang trong khung); màn rộng: không khai width để nhận phần dư, cột hành động không bị giãn.
    col('buyerName', { label: 'e-invoice.buyerName', ...(window.innerWidth >= 1700 ? {} : { width: '180px' }), sortable: false, cell: cellName(), find: { ...findText({ maxLength: 200 }), param: 'keyword' } }),
    // Tiền đứng ngay sau người mua: ở 1366 vẫn thấy không phải cuộn ngang.
    col('totalAmount', { label: 'e-invoice.totalAmount', width: '120px', sortable: false, align: 'right', cell: cellMoney() }),
    col('bookingReferences', { label: 'e-invoice.bookingReference', width: '150px', sortable: false, cell: cellText(), find: { ...findText({ maxLength: 50, placeholder: 'e-invoice.pick.findRef' }), param: 'bookingReference' } }),
    col('legalInvoiceDate', { label: 'e-invoice.unified.legalDate', width: '120px', sortable: false, cell: cellDate(), find: { ...findDateRange({ compact: true }), param: 'legalInvoiceDate' } }),
    col('lookupCode', { label: 'e-invoice.lookupCode', width: '130px', hidden: true, sortable: false, codeLength: 12, cell: cellText() }),
    col('relationText', { label: 'e-invoice.relationText', width: '200px', hidden: true, sortable: false, cell: cellText() }),
    col('billCount', { label: 'e-invoice.billCount', width: '90px', hidden: true, sortable: false, cell: cellText() }),
    col('createdUserName', { label: 'e-invoice.createdUserName', width: '150px', hidden: true, sortable: false, cell: cellText() }),
    // WIDTH-OK: mỗi dòng hiện tối đa 2 nút + ⋮; lõi tự tính thì chừa chỗ cho cả 5 nút khai `out` (~210px).
    colAction('132px'),
  ];
  statusItems: { id: number; name: string }[] = [];
  readonly shownColumns = this.columnConfigs.filter((c) => c.visible !== false);
  readonly displayedColumns = this.shownColumns.map((c) => c.key);
  readonly displayedColumnsFind = this.shownColumns.map((c) => c.key + '_find');
  readonly findColumnConfigs = this.columnConfigs.map((c) => ({ ...c, key: c.key + '_find' }));

  params: Record<string, unknown> = { pageIndex: 1, pageSize: 20 };
  private all: SampleInvoiceRow[] = [];
  listData: SampleInvoiceRow[] = [];
  total = 0;
  phase: 'ready' | 'loading' | 'error' = 'ready';
  readonly pageSizeOptions = PAGE_SIZES;
  readonly selection = new SelectionModel<SampleInvoiceRow>(true, []);

  readonly chips = new StatusChipsState({ param: 'status', multi: true, highlightMulti: true, order: STATUS_ORDER }, () => this.statusItems);
  readonly isChipActive = (chip: StatusChip): boolean => this.chips.isActive(chip, this.params);

  readonly allow = (): boolean => true;
  readonly runSearch = (): void => { this.params['pageIndex'] = 1; this.refresh(); };
  readonly headerActions = { action: [{ icon: 'refresh', tooltip: 'Tải lại', click: () => this.boot() }] };

  pageActions: HeaderAction[] = [];
  rowActions: ReturnType<typeof rowBtn>[] = [];

  ngOnInit(): void {
    this.statusItems = STATUS_ORDER.map((id) => ({ id, name: this.translate.instant(`e-invoice.statuses.${id}`) }));
    this.destroyRef.onDestroy(() => this.dialog.closeAll());
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((q) => {
      this.state = caseOf(q.get('state'));
      this.boot();
    });
  }

  /** Dựng lại ca đang xem. */
  boot(): void {
    this.dialog.closeAll();
    const viewer = this.state === 'viewer';
    this.phase = this.state === 'loading' ? 'loading' : this.state === 'error' ? 'error' : 'ready';
    this.all = ['empty', 'loading', 'error'].includes(this.state) ? [] : sampleInvoices();
    this.warning = this.state === 'warning' ? SAMPLE_WARNING : '';
    this.params = { pageIndex: 1, pageSize: 20 };
    this.pageActions = this.buildPageActions(viewer);
    this.rowActions = this.buildRowActions(viewer);
    this.chips.build();
    this.refresh();
    this.cdr.markForCheck();
    if (this.state.startsWith('pick')) this.openPicker(this.state === 'pick-add' ? this.all.find((r) => r.id === 11) : undefined);
    if (this.state === 'detail-new') this.openDetail(sampleBills().filter((b) => b.bookingReference === 'BK-2026-00020'));
    if (this.state === 'detail-draft') this.openInvoice(this.all.find((r) => r.id === 11)!);
    if (this.state === 'detail-adjust') this.openDetail(sampleBills().filter((b) => b.bookingReference === 'BK-2026-00020'), undefined, true);
    if (this.state === 'detail-unit') this.openDetail(sampleBills().filter((b) => b.bookingReference === 'BK-2026-00023'), undefined, false, { name: '', address: '' });
    if (this.state === 'detail-issued') this.openInvoice(this.all.find((r) => r.id === 8)!);
  }

  /** «Máy chủ giả»: lọc theo chip + ô lọc ở cột, đếm lại chip, cắt trang. */
  refresh(): void {
    this.selection.clear();
    const statuses = selectedStatusIds(this.params['status']);
    const base = this.all.filter((r) => this.matches(r));
    this.chips.applyCounts([{ status: null, count: base.length }, ...STATUS_ORDER.map((id) => ({ status: id, count: base.filter((r) => r.status === id).length }))]);
    const hits = statuses.length ? base.filter((r) => statuses.includes(r.status)) : base;
    this.total = hits.length;
    const size = Number(this.params['pageSize']);
    const start = (Number(this.params['pageIndex']) - 1) * size;
    this.listData = hits.slice(start, start + size);
  }

  private matches(r: SampleInvoiceRow): boolean {
    const has = (value: string, key: string) => value.toLocaleLowerCase('vi').includes(String(this.params[key] ?? '').trim().toLocaleLowerCase('vi'));
    const within = (value: string | null | undefined, key: string) => {
      const from = toDateOnly(this.params[`${key}From`]);
      const to = toDateOnly(this.params[`${key}To`]);
      return (!from || (!!value && value >= from)) && (!to || (!!value && value <= to));
    };
    return has(r.displayNumber, 'invoiceNumber') && has(`${r.buyerName} ${r.buyerTaxCode ?? ''}`, 'keyword') && has(r.bookingReferences.join(' '), 'bookingReference')
      && within(r.invoiceDate, 'invoiceDate') && within(r.legalInvoiceDate, 'legalInvoiceDate');
  }

  get filtered(): boolean { return Object.keys(this.params).some((k) => k !== 'pageIndex' && k !== 'pageSize' && String(this.params[k] ?? '') !== ''); }

  chipSelect(chip: StatusChip): void { this.chips.select(chip, this.params); this.params['pageIndex'] = 1; this.refresh(); }
  setDefaultFind(): void { this.params = { pageIndex: 1, pageSize: Number(this.params['pageSize']) }; this.refresh(); }
  handlePage(e: PageEvent): void { this.params['pageIndex'] = e.pageIndex + 1; this.params['pageSize'] = e.pageSize; this.refresh(); }
  retry(): void { this.go('default'); }
  go(state: SampleCase): void { void this.router.navigate([], { relativeTo: this.route, queryParams: { state } }); }

  findKey(column: { key: string; find?: { param?: string }; field?: string }): string { return column.find?.param || column.field || column.key.replace('_find', ''); }
  setFindValue(column: { key: string; find?: { param?: string }; field?: string }, value: unknown): void { this.params[this.findKey(column)] = value; }

  references(row: SampleInvoiceRow): string { return row.bookingReferences[0] ?? '—'; }
  moreReferences(row: SampleInvoiceRow): number { return Math.max(0, row.bookingReferences.length - 1); }

  // ── Nút ──
  private t(key: string, params?: Record<string, unknown>): string { return this.translate.instant(key, params); }

  private buildPageActions(viewer: boolean): HeaderAction[] {
    const add = viewer ? [] : [pageBtn('add', this.t('e-invoice.unified.add'), () => this.openPicker(), { primary: true })];
    return [
      ...add,
      pageBtn('file_download', 'Xuất Excel', () => this.notDrawn('Xuất Excel')),
      { label: 'Lịch sử', icon: 'history', readSafe: true, click: () => this.notDrawn('Lịch sử') },
      { label: 'Tải lại', icon: 'refresh', readSafe: true, click: () => this.boot() },
      { label: 'Xóa bộ lọc', icon: 'filter_alt_off', readSafe: true, click: () => this.setDefaultFind() },
      { label: 'Cấu hình cột', icon: 'view_column', readSafe: true, click: () => this.notDrawn('Cấu hình cột') },
    ];
  }

  private buildRowActions(viewer: boolean): ReturnType<typeof rowBtn>[] {
    const act = (icon: string, key: string, show: (r: SampleInvoiceRow) => boolean, opts: { out?: boolean; click?: (r: SampleInvoiceRow) => void } = {}) =>
      rowBtn(icon, opts.click ?? (() => this.notDrawn(this.t(key))), { label: this.t(key), tooltip: this.t(key), out: opts.out, show });
    const draft = (r: SampleInvoiceRow) => !viewer && r.status === S.Draft;
    const sign = (r: SampleInvoiceRow) => signActions(r, this.context);
    const done = (r: SampleInvoiceRow) => issuedActions(r, this.context);
    return [
      // Nút hiện thẳng: việc kế tiếp của từng trạng thái.
      act('edit', 'e-invoice.edit', draft, { out: true, click: (r) => this.openInvoice(r) }),
      act('draw', 'e-invoice.signAction', (r) => !viewer && sign(r).sign, { out: true }),
      act('publish', 'e-invoice.issue', (r) => !viewer && sign(r).issue, { out: true }),
      act('replay', 'e-invoice.retry', (r) => !viewer && sign(r).retry && !sign(r).retryLocked, { out: true }),
      act('visibility', 'e-invoice.viewDetail', (r) => r.status !== S.Draft || viewer, { out: true, click: (r) => this.openInvoice(r) }),
      // Còn lại vào ⋮.
      act('post_add', 'e-invoice.addBill', (r) => draft(r) && !isAdjustmentDraft(r) && !r.manualLines, { click: (r) => this.openPicker(r) }),
      act('rule', 'e-invoice.validate', draft),
      act('picture_as_pdf', 'e-invoice.preview', (r) => draft(r) && r.relatedInvoiceId == null),
      act('sync', 'e-invoice.reconcile', (r) => !viewer && sign(r).reconcile),
      act('tune', 'e-invoice.adjust', (r) => !viewer && done(r).adjust),
      act('swap_horiz', 'e-invoice.replace', (r) => !viewer && done(r).replace),
      act('block', 'e-invoice.cancelSigned', (r) => !viewer && sign(r).cancelSigned),
      act('block', 'e-invoice.cancelIssued', (r) => !viewer && done(r).cancel),
      act('delete', 'e-invoice.deleteDraft', draft),
      act('history', 'e-invoice.history', () => true),
    ];
  }

  get bulkActions() {
    const n = this.selection.selected.filter((r) => signActions(r, this.context).sign).length;
    const drafts = this.selection.selected.filter((r) => r.status === S.Draft).length;
    if (this.state === 'viewer') return [bulkBtn('file_download', 'Xuất dòng chọn', () => this.notDrawn('Xuất dòng chọn'))];
    return [
      bulkBtn('draw', this.t('e-invoice.signN', { n }), () => this.notDrawn(this.t('e-invoice.signAction')), { disabled: n === 0 }),
      bulkBtn('file_download', 'Xuất dòng chọn', () => this.notDrawn('Xuất dòng chọn')),
      bulkBtn('delete', this.t('e-invoice.deleteDraftN', { n: drafts }), () => this.notDrawn(this.t('e-invoice.deleteDraft')), { disabled: drafts === 0 }),
    ];
  }

  notDrawn(name: string): void { this.snack.info({ title: this.t('e-invoice.sample.notDrawn', { name }) }); }

  // ── Hộp «Thêm hoá đơn» ──
  openPicker(draft?: SampleInvoiceRow): void {
    const data: SampleBillPickData = { mode: draft ? 'add' : 'new', draftNo: draft?.displayNumber, state: this.state, exclude: draft ? billsOfInvoice(draft).map((b) => b.id) : [] };
    const ref = this.dialog.open(EInvoiceBillPickDialogSampleComponent, { data, autoFocus: false, panelClass: ['dialog-2xl', 'pms-dialog-tall'] });
    ref.afterClosed().subscribe((bills?: SampleBillRow[]) => {
      if (!bills?.length) return;
      if (draft) this.openInvoice(draft, bills);
      else this.openDetail(bills);
    });
  }

  /** Mở chi tiết một hoá đơn có trong danh sách (`added` = bill vừa chọn thêm, chưa lưu). */
  openInvoice(row: SampleInvoiceRow, added: SampleBillRow[] = []): void {
    this.openDetail([...billsOfInvoice(row), ...added], row);
  }

  openDetail(bills: SampleBillRow[], invoice?: SampleInvoiceRow, editing = false, buyer?: SampleDetailData['buyer']): void {
    const data: SampleDetailData = { invoice, bills, viewer: this.state === 'viewer', editing, buyer };
    const ref = this.dialog.open<EInvoiceDetailDialogSampleComponent, SampleDetailData, SampleDetailResult>(EInvoiceDetailDialogSampleComponent, { data, autoFocus: false, panelClass: ['dialog-2xl', 'pms-dialog-tall'] });
    ref.afterClosed().subscribe((result) => { if (result) this.apply(result, invoice); });
  }

  /** Thay cho lưu ở máy chủ: cập nhật / thêm dòng danh sách để thấy kết quả. */
  private apply(result: SampleDetailResult, invoice?: SampleInvoiceRow): void {
    const references = [...new Set(result.bills.map((b) => b.bookingReference))];
    const change = { buyerName: result.buyerName, bookingReferences: references, billCount: result.bills.length, orderCount: references.length, totalAmount: result.total, bills: result.bills, manualLines: result.manualLines };
    let no = invoice?.displayNumber ?? '';
    if (invoice) {
      Object.assign(invoice, change);
    } else {
      const id = Math.max(0, ...this.all.map((r) => r.id)) + 1;
      no = `Nháp số ${id}`;
      this.all = [{ ...sampleInvoices()[0], id, displayNumber: no, ...change }, ...this.all];
      this.params = { pageIndex: 1, pageSize: Number(this.params['pageSize']) };
    }
    this.snack.success({ title: this.t('e-invoice.sample.saved', { no }) });
    this.refresh();
    this.cdr.markForCheck();
  }
}
