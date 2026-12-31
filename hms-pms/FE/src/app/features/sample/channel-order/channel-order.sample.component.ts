// channel-order.sample.component.ts — BẢN MẪU «Đơn từ Hotel Link» (decisions A-202): chỉ dữ liệu giả và bộ chọn ca. Cột, ô, hành động dòng, dải báo, hộp lý do, thân hộp chi tiết và luồng xử lý đơn
// là ĐÚNG các khối của màn thật (`features/main/channel-order`), để không có hai bản. «Máy chủ giả» nằm ở `fakeService`.
import { SelectionModel } from '@angular/cdk/collections';
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import { PageEvent } from '@angular/material/paginator';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { Observable, of } from 'rxjs';
import { RESPONSE_ADAPTER } from '@core/base/response-adapter';
import { SurfacedHttpErrors } from '@core/http/error-notifier';
import { GListToolbarComponent } from '@ui/advanced-search/g-list-toolbar.component';
import { pageBtn, rowBtn } from '@ui/base/table-builders';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { selectedStatusIds, StatusChipsState } from '@ui/status-chips/status-chips.state';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import { ChannelOrderActions, OrderRunning } from '../../main/channel-order/channel-order.actions';
import { CHANNEL_ORDER_PAGE_SIZE, CHANNEL_ORDER_PAGE_SIZES, ORDER_STATUS as S } from '../../main/channel-order/channel-order.model';
import type { ChannelOrderDetailDTO, ChannelOrderDTO, ChannelOrderStatusDTO } from '../../main/channel-order/channel-order.model';
import type { ChannelOrderService } from '../../main/channel-order/channel-order.service';
import { STATUS_FILTER_ORDER, STATUS_ORDER, TYPE_ORDER, canPullNow, isPending } from '../../main/channel-order/channel-order.util';
import { ChannelOrderCellComponent } from '../../main/channel-order/parts/channel-order-cell.component';
import { channelOrderColumns, channelOrderRowActions } from '../../main/channel-order/parts/channel-order.columns';
import { ChannelOrderLastPullComponent, ChannelOrderNoticeComponent } from '../../main/channel-order/parts/channel-order-notice.component';
import { ChannelOrderDetailDialogSampleComponent } from './channel-order-detail.dialog.sample.component';
import type { SampleOrderDetailData, SampleOrderDetailResult } from './channel-order-detail.dialog.sample.component';
import { SAMPLE_CASES, SAMPLE_SOURCES, caseOf, pulledOrder, sampleOrders, sampleStatus } from './channel-order.sample-data';
import type { SampleCase } from './channel-order.sample-data';

const ok = (data: unknown, message: string) => of({ status: true, message, data });

@Component({
  selector: 'app-channel-order-sample',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GListToolbarComponent, ChannelOrderCellComponent, ChannelOrderNoticeComponent, ChannelOrderLastPullComponent],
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
  status: ChannelOrderStatusDTO | null = null;
  statusItems: { id: number; name: string }[] = [];
  statusFilterItems: { id: number; name: string }[] = [];
  typeItems: { id: number; name: string }[] = [];
  readonly sourceItems = SAMPLE_SOURCES.map((name) => ({ id: name, name }));

  readonly columnConfigs = channelOrderColumns({ status: () => this.statusFilterItems, type: () => this.typeItems, source: () => this.sourceItems });
  readonly displayedColumns = this.columnConfigs.map((c) => c.key);
  readonly displayedColumnsFind = this.columnConfigs.map((c) => c.key + '_find');
  readonly findColumnConfigs = this.columnConfigs.map((c) => ({ ...c, key: c.key + '_find' }));

  params: Record<string, unknown> = { pageIndex: 1, pageSize: CHANNEL_ORDER_PAGE_SIZE };
  private all: ChannelOrderDetailDTO[] = [];
  listData: ChannelOrderDetailDTO[] = [];
  total = 0;
  phase: 'ready' | 'loading' | 'error' = 'ready';
  pulling = false;
  readonly pageSizeOptions = CHANNEL_ORDER_PAGE_SIZES;
  readonly selection = new SelectionModel<ChannelOrderDetailDTO>(true, []);

  readonly chips = new StatusChipsState({ param: 'status', multi: true, highlightMulti: true, order: [...STATUS_ORDER] }, () => this.statusItems);
  readonly isChipActive = (chip: StatusChip): boolean => this.chips.isActive(chip, this.params);

  readonly allow = (): boolean => true;
  readonly runSearch = (): void => { this.params['pageIndex'] = 1; this.refresh(); };
  readonly headerActions = { action: [{ icon: 'refresh', tooltip: 'Tải lại', click: () => this.boot() }] };

  pageActions: HeaderAction[] = [];
  rowActions: ReturnType<typeof rowBtn>[] = [];

  private readonly running = new OrderRunning();

  private readonly actions = new ChannelOrderActions({
    running: this.running,
    service: this.fakeService(), dialog: this.dialog, snack: this.snack, translate: this.translate, adapter: inject(RESPONSE_ADAPTER), surfaced: inject(SurfacedHttpErrors),
    destroyed: () => false, department: () => null,
    done: () => { this.refresh(); this.cdr.markForCheck(); },
  });

  ngOnInit(): void {
    this.statusItems = STATUS_ORDER.map((id) => ({ id, name: this.translate.instant(`channel-order.statuses.${id}`) }));
    this.statusFilterItems = STATUS_FILTER_ORDER.map((id) => ({ id, name: this.translate.instant(`channel-order.statuses.${id}`) }));
    this.typeItems = TYPE_ORDER.map((id) => ({ id, name: this.translate.instant(`channel-order.types.${id}`) }));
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
    this.status = this.state === 'loading' || this.state === 'error' ? null : sampleStatus(this.state);
    this.pulling = false;
    this.params = { pageIndex: 1, pageSize: CHANNEL_ORDER_PAGE_SIZE };
    if (this.state === 'need-action') this.params['status'] = [S.NeedAction];
    this.pageActions = this.buildPageActions(viewer);
    this.rowActions = channelOrderRowActions((key) => this.translate.instant(key), { detail: true, handle: !viewer, overbook: !viewer }, {
      view: (row) => this.openDetail(row as ChannelOrderDetailDTO),
      retry: (row) => void this.actions.retry(row),
      overbook: (row) => this.actions.overbook(row),
      markHandled: (row) => this.actions.markHandled(row),
      ignore: (row) => this.actions.ignore(row),
    }, (id) => this.running.has(id));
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
    const hits = (statuses.length ? base.filter((r) => statuses.includes(r.status)) : [...base])
      .sort((a, b) => Number(isPending(b)) - Number(isPending(a)) || b.receivedAt.localeCompare(a.receivedAt));
    this.total = hits.length;
    const size = Number(this.params['pageSize']);
    const start = (Number(this.params['pageIndex']) - 1) * size;
    this.listData = hits.slice(start, start + size);
  }

  private matches(r: ChannelOrderDetailDTO): boolean {
    const text = (value: string | null, key: string) => (value ?? '').toLocaleLowerCase('vi').includes(String(this.params[key] ?? '').trim().toLocaleLowerCase('vi'));
    const day = (value: unknown) => (value instanceof Date ? `${value.getFullYear()}-${String(value.getMonth() + 1).padStart(2, '0')}-${String(value.getDate()).padStart(2, '0')}` : String(value ?? '').slice(0, 10));
    const from = day(this.params['arrivalFrom']);
    const to = day(this.params['arrivalTo']);
    const source = String(this.params['source'] ?? '');
    const type = String(this.params['type'] ?? '');
    return text(r.code, 'code') && text(r.guestName, 'guestName') && text(r.reservationCode, 'reservationCode')
      && (!from || r.arrivalDate >= from) && (!to || r.arrivalDate <= to) && (!source || r.source === source) && (!type || String(r.type) === type);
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
    const pull = viewer ? [] : [pageBtn('cloud_download', this.t('channel-order.pullNow'), () => this.pullNow(), { primary: true, disabled: !canPullNow(this.status) })];
    return [
      ...pull,
      { label: this.t('channel-order.reload'), icon: 'refresh', readSafe: true, click: () => this.boot() },
      { label: this.t('channel-order.clearFilter'), icon: 'filter_alt_off', readSafe: true, click: () => this.setDefaultFind() },
    ];
  }

  /** Kéo ngay: giả lập một đơn mới về. */
  pullNow(): void {
    if (this.pulling) return;
    this.pulling = true;
    this.cdr.markForCheck();
    setTimeout(() => {
      this.pulling = false;
      const exists = this.all.some((r) => r.code === pulledOrder(0).code);
      if (!exists) this.all = [pulledOrder(Math.max(0, ...this.all.map((r) => r.id)) + 1), ...this.all];
      if (this.status) this.status = { ...this.status, lastPullAt: '2026-12-16T10:41:00' };
      this.snack.success({ title: this.t('channel-order.pulled', { n: exists ? 0 : 1 }) });
      this.refresh();
      this.cdr.markForCheck();
    }, 900);
  }

  openDetail(row: ChannelOrderDetailDTO): void {
    const data: SampleOrderDetailData = { row, viewer: this.state === 'viewer' };
    const ref = this.dialog.open<ChannelOrderDetailDialogSampleComponent, SampleOrderDetailData, SampleOrderDetailResult>(ChannelOrderDetailDialogSampleComponent, { data, autoFocus: false, panelClass: ['dialog-2xl'] });
    ref.afterClosed().subscribe((result) => {
      if (result === 'retry') void this.actions.retry(row);
      if (result === 'overbook') this.actions.overbook(row);
      if (result === 'markHandled') this.actions.markHandled(row);
      if (result === 'ignore') this.actions.ignore(row);
      if (result === 'reservation') this.snack.info({ title: this.t('channel-order.sample.notDrawn', { no: row.reservationCode }) });
    });
  }

  /** Trả lời giả của bốn lệnh trên đơn, đổi thẳng dòng đang giữ. Đơn hết phòng / chưa ghép «Thử lại» vẫn vướng. */
  private fakeService(): ChannelOrderService {
    const row = (id: number) => this.all.find((r) => r.id === id)!;
    const close = (id: number, status: number, reservationCode?: string) => {
      // Trả dòng MỚI (khối ô của lưới là OnPush).
      this.all = this.all.map((r) => (r.id === id ? { ...r, status, reasonShort: null, reasonMessage: null, canOverbook: false, reservationCode: reservationCode ?? r.reservationCode } : r));
    };
    const fake = {
      retry: (id: number): Observable<unknown> => {
        const target = row(id);
        if (target.status === S.NeedAction) return ok({ status: S.NeedAction, reasonMessage: target.reasonMessage }, target.reasonMessage ?? '');
        close(id, S.Applied, 'BK-2026-00043');
        return ok({ status: S.Applied }, 'Đơn đã vào đặt phòng');
      },
      applyOverbook: ({ id }: { id: number }) => { close(id, S.Applied, 'BK-2026-00044'); return ok({ status: S.Applied }, 'Đơn đã vào đặt phòng'); },
      markHandled: ({ id, bookingCode }: { id: number; bookingCode?: string }) => { close(id, S.Handled, bookingCode); return ok(true, 'Đã đánh dấu xử lý tay'); },
      ignore: ({ id }: { id: number }) => { close(id, S.Ignored); return ok(true, 'Đã bỏ qua đơn'); },
    };
    return fake as unknown as ChannelOrderService;
  }
}
