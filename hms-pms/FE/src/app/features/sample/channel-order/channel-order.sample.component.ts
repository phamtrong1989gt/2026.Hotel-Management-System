// channel-order.sample.component.ts — BẢN MẪU «Đơn từ Hotel Link» (decisions A-202): màn theo dõi đơn kéo từ API. Đơn tự vào đặt phòng; đơn vướng ở trạng thái «Cần xử lý» / «Lỗi».
// Chỉ FE, dữ liệu giả ở `channel-order.sample-data.ts`; khung danh sách ghép như màn thật (g-header → g-table-template → g-table-footer + paginator).
import { SelectionModel } from '@angular/cdk/collections';
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import { PageEvent } from '@angular/material/paginator';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { GListToolbarComponent } from '@ui/advanced-search/g-list-toolbar.component';
import { cellDate, cellDateTime, cellMoney, cellName, cellPill, cellText, col, colAction, colStt, pageBtn, rowBtn } from '@ui/base/table-builders';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { selectedStatusIds, StatusChipsState } from '@ui/status-chips/status-chips.state';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import { findDateRange, findText } from '@ui/table/g-cell-find/find.model';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import { ChannelOrderDetailDialogSampleComponent } from './channel-order-detail.dialog.sample.component';
import type { SampleOrderDetailData, SampleOrderDetailResult } from './channel-order-detail.dialog.sample.component';
import { ORDER_STATUS as S, ORDER_STATUS_PILL, ORDER_TYPE_PILL, SAMPLE_CASES, SAMPLE_SOURCES, caseOf, pulledOrder, sampleOrders } from './channel-order.sample-data';
import type { SampleCase, SampleOrderRow } from './channel-order.sample-data';

const STATUS_ORDER = [S.NeedAction, S.Failed, S.Applied, S.Handled, S.TestOnly];
const PAGE_SIZES = [10, 20, 50];

@Component({
  selector: 'app-channel-order-sample',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GListToolbarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './channel-order.sample.component.html',
  styleUrl: './channel-order.sample.component.scss',
})
export class ChannelOrderSampleComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly snack = inject(GSnackbarService);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly cases = SAMPLE_CASES;
  state: SampleCase = 'default';

  readonly columnConfigs = [
    colStt(),
    col('code', { label: 'channel-order.code', sortable: false, codeLength: 18, sticky: true, cell: cellText(), find: { ...findText({ maxLength: 100 }), param: 'code' } }),
    col('guestName', { label: 'channel-order.guestName', width: '180px', sortable: false, sticky: true, cell: cellName(), find: { ...findText({ maxLength: 200 }), param: 'guestName' } }),
    col('status', { label: 'channel-order.status', sortable: false, cell: cellPill(ORDER_STATUS_PILL), find: { type: 'select', items: () => this.statusItems, isNumber: true, multi: true, param: 'status' } }),
    col('reason', { label: 'channel-order.reason', width: '240px', sortable: false, cell: cellText() }),
    col('arrival', { label: 'channel-order.arrival', width: '110px', sortable: false, cell: cellDate(), find: { ...findDateRange({ compact: true }), param: 'arrival' } }),
    col('departure', { label: 'channel-order.departure', width: '110px', sortable: false, cell: cellDate() }),
    col('roomsText', { label: 'channel-order.rooms', width: '170px', sortable: false, cell: cellText() }),
    col('source', { label: 'channel-order.source', width: '120px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.sourceItems, param: 'source' } }),
    // WIDTH-OK: nhãn ngắn nhưng ô lọc ở cột cần đủ chỗ cho «Tất cả» — để lõi tự tính thì bị cắt
    col('type', { label: 'channel-order.type', width: '120px', sortable: false, cell: cellPill(ORDER_TYPE_PILL), find: { type: 'select', items: () => this.typeItems, isNumber: true, param: 'type' } }),
    col('totalAmount', { label: 'channel-order.totalAmount', width: '120px', sortable: false, align: 'right', cell: cellMoney() }),
    col('reservationCode', { label: 'channel-order.reservationCode', sortable: false, codeLength: 13, cell: cellText(), find: { ...findText({ maxLength: 50 }), param: 'reservationCode' } }),
    col('receivedAt', { label: 'channel-order.receivedAt', width: '150px', sortable: false, cell: cellDateTime() }),
    colAction(),
  ];
  statusItems: { id: number; name: string }[] = [];
  typeItems: { id: number; name: string }[] = [];
  readonly sourceItems = SAMPLE_SOURCES.map((name) => ({ id: name, name }));
  readonly displayedColumns = this.columnConfigs.map((c) => c.key);
  readonly displayedColumnsFind = this.columnConfigs.map((c) => c.key + '_find');
  readonly findColumnConfigs = this.columnConfigs.map((c) => ({ ...c, key: c.key + '_find' }));

  params: Record<string, unknown> = { pageIndex: 1, pageSize: 20 };
  private all: SampleOrderRow[] = [];
  listData: SampleOrderRow[] = [];
  total = 0;
  phase: 'ready' | 'loading' | 'error' = 'ready';
  pulling = false;
  lastPull = '16/12 10:36';
  readonly pageSizeOptions = PAGE_SIZES;
  readonly selection = new SelectionModel<SampleOrderRow>(true, []);

  readonly chips = new StatusChipsState({ param: 'status', multi: true, highlightMulti: true, order: STATUS_ORDER }, () => this.statusItems);
  readonly isChipActive = (chip: StatusChip): boolean => this.chips.isActive(chip, this.params);

  readonly allow = (): boolean => true;
  readonly runSearch = (): void => { this.params['pageIndex'] = 1; this.refresh(); };
  readonly headerActions = { action: [{ icon: 'refresh', tooltip: 'Tải lại', click: () => this.boot() }] };

  pageActions: HeaderAction[] = [];
  rowActions: ReturnType<typeof rowBtn>[] = [];

  ngOnInit(): void {
    this.statusItems = STATUS_ORDER.map((id) => ({ id, name: this.translate.instant(`channel-order.statuses.${id}`) }));
    this.typeItems = [1, 2, 3].map((id) => ({ id, name: this.translate.instant(`channel-order.types.${id}`) }));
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
    this.all = ['empty', 'loading', 'error'].includes(this.state) ? [] : sampleOrders();
    this.pulling = false;
    this.lastPull = '16/12 10:36';
    this.params = { pageIndex: 1, pageSize: 20 };
    if (this.state === 'need-action') this.params['status'] = [S.NeedAction];
    this.pageActions = this.buildPageActions(viewer);
    this.rowActions = this.buildRowActions(viewer);
    this.chips.build();
    this.refresh();
    this.cdr.markForCheck();
    if (this.state === 'detail') this.openDetail(this.all[0]);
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

  private matches(r: SampleOrderRow): boolean {
    const text = (value: string, key: string) => value.toLocaleLowerCase('vi').includes(String(this.params[key] ?? '').trim().toLocaleLowerCase('vi'));
    const day = (value: unknown) => (value instanceof Date ? `${value.getFullYear()}-${String(value.getMonth() + 1).padStart(2, '0')}-${String(value.getDate()).padStart(2, '0')}` : String(value ?? '').slice(0, 10));
    const from = day(this.params['arrivalFrom']);
    const to = day(this.params['arrivalTo']);
    const source = String(this.params['source'] ?? '');
    const type = Number(this.params['type'] ?? 0);
    return text(r.code, 'code') && text(r.guestName, 'guestName') && text(r.reservationCode, 'reservationCode')
      && (!from || r.arrival >= from) && (!to || r.arrival <= to) && (!source || r.source === source) && (!type || r.type === type);
  }

  get filtered(): boolean { return Object.keys(this.params).some((k) => k !== 'pageIndex' && k !== 'pageSize' && String(this.params[k] ?? '') !== ''); }

  chipSelect(chip: StatusChip): void { this.chips.select(chip, this.params); this.params['pageIndex'] = 1; this.refresh(); }
  setDefaultFind(): void { this.params = { pageIndex: 1, pageSize: Number(this.params['pageSize']) }; this.refresh(); }
  handlePage(e: PageEvent): void { this.params['pageIndex'] = e.pageIndex + 1; this.params['pageSize'] = e.pageSize; this.refresh(); }
  retry(): void { this.go('default'); }
  go(state: SampleCase): void { void this.router.navigate([], { relativeTo: this.route, queryParams: { state } }); }

  findKey(column: { key: string; find?: { param?: string }; field?: string }): string { return column.find?.param || column.field || column.key.replace('_find', ''); }
  setFindValue(column: { key: string; find?: { param?: string }; field?: string }, value: unknown): void { this.params[this.findKey(column)] = value; }

  private t(key: string, params?: Record<string, unknown>): string { return this.translate.instant(key, params); }

  private buildPageActions(viewer: boolean): HeaderAction[] {
    const pull = viewer ? [] : [pageBtn('cloud_download', this.t('channel-order.pullNow'), () => this.pullNow(), { primary: true })];
    return [
      ...pull,
      { label: this.t('channel-order.reload'), icon: 'refresh', readSafe: true, click: () => this.boot() },
      { label: this.t('channel-order.clearFilter'), icon: 'filter_alt_off', readSafe: true, click: () => this.setDefaultFind() },
    ];
  }

  private buildRowActions(viewer: boolean): ReturnType<typeof rowBtn>[] {
    const pending = (r: SampleOrderRow) => !viewer && (r.status === S.NeedAction || r.status === S.Failed);
    const act = (icon: string, key: string, click: (r: SampleOrderRow) => void, show: (r: SampleOrderRow) => boolean, out = true) =>
      rowBtn(icon, click, { label: this.t(key), tooltip: this.t(key), out, show });
    return [
      act('replay', 'channel-order.retry', (r) => this.retryOrder(r), pending),
      act('done_all', 'channel-order.markHandled', (r) => this.markHandled(r), pending),
      act('visibility', 'channel-order.viewDetail', (r) => this.openDetail(r), () => true),
      act('open_in_new', 'channel-order.openReservation', (r) => this.openReservation(r), (r) => !!r.reservationCode, false),
    ];
  }

  /** Kéo ngay: giả lập một đơn mới về. */
  pullNow(): void {
    if (this.pulling) return;
    this.pulling = true;
    this.cdr.markForCheck();
    setTimeout(() => {
      this.pulling = false;
      this.lastPull = '16/12 10:41';
      const exists = this.all.some((r) => r.code === pulledOrder(0).code);
      if (!exists) this.all = [pulledOrder(Math.max(0, ...this.all.map((r) => r.id)) + 1), ...this.all];
      this.snack.success({ title: this.t('channel-order.pulled', { n: exists ? 0 : 1 }) });
      this.refresh();
      this.cdr.markForCheck();
    }, 900);
  }

  /** Thử lại: đơn hết phòng / chưa ghép vẫn vướng, đơn khác vào đặt phòng. */
  retryOrder(row: SampleOrderRow): void {
    const stillBlocked = row.status === S.NeedAction;
    if (stillBlocked) {
      this.snack.warn({ title: row.reason });
    } else {
      row.status = S.Applied;
      row.reason = '';
      row.reservationCode = 'BK-2026-00043';
      this.snack.success({ title: this.t('channel-order.applied', { no: row.reservationCode }) });
    }
    this.refresh();
    this.cdr.markForCheck();
  }

  markHandled(row: SampleOrderRow): void {
    const ref = this.dialog.open(ConfirmationDialogComponent, {
      data: { title: this.t('channel-order.markHandled'), message: this.t('channel-order.markHandledConfirm', { code: row.code }), variant: 'warn', okLabel: this.t('channel-order.markHandled') },
      panelClass: ['dialog-md', 'dialog-confirmation'],
    });
    ref.afterClosed().subscribe((ok) => {
      if (ok !== true) return;
      row.status = S.Handled;
      this.refresh();
      this.cdr.markForCheck();
    });
  }

  openDetail(row: SampleOrderRow): void {
    const data: SampleOrderDetailData = { row, viewer: this.state === 'viewer' };
    const ref = this.dialog.open<ChannelOrderDetailDialogSampleComponent, SampleOrderDetailData, SampleOrderDetailResult>(ChannelOrderDetailDialogSampleComponent, { data, autoFocus: false, panelClass: ['dialog-2xl'] });
    ref.afterClosed().subscribe((result) => {
      if (result === 'retry') this.retryOrder(row);
      if (result === 'handled') this.markHandled(row);
      if (result === 'reservation') this.openReservation(row);
    });
  }

  advancedFilter(): void { this.snack.info({ title: this.t('channel-order.sample.advancedNotDrawn') }); }

  openReservation(row: SampleOrderRow): void { this.snack.info({ title: this.t('channel-order.sample.notDrawn', { no: row.reservationCode }) }); }
}
