// channel-stop-sell.sample.component.ts — BẢN MẪU «Đóng bán» (đặc tả MOD-16 F03, decisions A-207): danh sách quy tắc đóng bán trên kênh; thêm, sửa, mở bán lại (đòi lý do). Không có nút xoá (BR-M16-053).
// Mặc định lọc «Sắp hiệu lực» + «Đang đóng» (BR-M16-055). Ca «unsupported»: kênh chưa nhận lệnh đóng bán ⇒ khoá ghi, vẫn xem (BR-M16-148). Chỉ FE, dữ liệu giả.
import { SelectionModel } from '@angular/cdk/collections';
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import { PageEvent } from '@angular/material/paginator';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { of } from 'rxjs';
import { cellDate, cellDateTime, cellPill, cellText, col, colAction, colStt, pageBtn, rowBtn } from '@ui/base/table-builders';
import { isConfirmWithNoteDone, openConfirmWithNote } from '@ui/dialogs/confirm-with-note/confirm-with-note';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent } from '@ui/states';
import { findDateRange, findText } from '@ui/table/g-cell-find/find.model';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import { ChannelStopSellDialogSampleComponent } from './channel-stop-sell.dialog.sample.component';
import type { StopSellData, StopSellResult } from './channel-stop-sell.dialog.sample.component';
import { SAMPLE_CASES, STOP_ROOMS, STOP_STATUS as S, STOP_STATUS_PILL, WINDOW_DAYS, caseOf, closedDays, sampleRules, statusOf } from './channel-stop-sell.sample-data';
import type { SampleCase, SampleStopRule } from './channel-stop-sell.sample-data';

type StopRow = SampleStopRule & { roomName: string; status: number };

const PAGE_SIZES = [20, 50, 100];
const DEFAULT_STATUS = [S.Upcoming, S.Active];

@Component({
  selector: 'app-channel-stop-sell-sample',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './channel-stop-sell.sample.component.html',
})
export class ChannelStopSellSampleComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly snack = inject(GSnackbarService);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly cases = SAMPLE_CASES;
  state: SampleCase = 'default';

  statusItems: { id: number; name: string }[] = [];
  roomItems: { id: number; name: string }[] = [];
  readonly columnConfigs = [
    colStt(),
    col('roomName', { label: 'channel-stop-sell.roomType', width: '220px', sortable: false, cell: cellText(), find: { type: 'select', items: () => this.roomItems, isNumber: true, param: 'roomTypeId' } }),
    col('from', { label: 'channel-stop-sell.fromDate', width: '130px', sortable: false, cell: cellDate(), find: { ...findDateRange({ compact: true }), param: 'from' } }),
    col('to', { label: 'channel-stop-sell.toDate', width: '110px', sortable: false, cell: cellDate() }),
    col('reason', { label: 'channel-stop-sell.reason', width: '280px', sortable: false, cell: cellText(), find: { ...findText({ maxLength: 200 }), param: 'reason' } }),
    col('status', { label: 'channel-stop-sell.status', sortable: false, cell: cellPill(STOP_STATUS_PILL), find: { type: 'select', items: () => this.statusItems, isNumber: true, multi: true, param: 'status' } }),
    col('createdBy', { label: 'channel-stop-sell.createdBy', width: '160px', sortable: false, cell: cellText() }),
    col('createdAt', { label: 'channel-stop-sell.createdAt', width: '150px', sortable: false, cell: cellDateTime() }),
    col('reopenedBy', { label: 'channel-stop-sell.reopenedBy', width: '160px', sortable: false, cell: cellText() }),
    colAction(),
  ];
  readonly displayedColumns = this.columnConfigs.map((c) => c.key);
  readonly displayedColumnsFind = this.columnConfigs.map((c) => c.key + '_find');
  readonly findColumnConfigs = this.columnConfigs.map((c) => ({ ...c, key: c.key + '_find' }));

  params: Record<string, unknown> = { pageIndex: 1, pageSize: PAGE_SIZES[0], status: DEFAULT_STATUS };
  private all: SampleStopRule[] = [];
  listData: StopRow[] = [];
  total = 0;
  closed: { id: number; name: string; days: number }[] = [];
  readonly windowDays = WINDOW_DAYS;
  phase: 'ready' | 'loading' | 'error' = 'ready';
  readonly pageSizeOptions = PAGE_SIZES;
  readonly selection = new SelectionModel<StopRow>(true, []);
  pageActions: HeaderAction[] = [];
  rowActions: ReturnType<typeof rowBtn>[] = [];

  readonly allow = (): boolean => true;
  readonly runSearch = (): void => { this.params['pageIndex'] = 1; this.refresh(); };

  /** Kênh chưa nhận lệnh đóng bán từ PMS ⇒ không ghi được gì. */
  get unsupported(): boolean { return this.state === 'unsupported'; }

  ngOnInit(): void {
    this.statusItems = [S.Upcoming, S.Active, S.Expired, S.Reopened].map((id) => ({ id, name: this.translate.instant(`channel-stop-sell.statuses.${id}`) }));
    this.roomItems = [{ id: 0, name: this.translate.instant('channel-stop-sell.allRooms') }, ...STOP_ROOMS];
    this.destroyRef.onDestroy(() => this.dialog.closeAll());
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((q) => {
      this.state = caseOf(q.get('state'));
      this.boot();
    });
  }

  boot(): void {
    this.dialog.closeAll();
    const locked = this.state === 'viewer';
    this.phase = this.state === 'loading' ? 'loading' : this.state === 'error' ? 'error' : 'ready';
    this.all = ['empty', 'loading', 'error'].includes(this.state) ? [] : sampleRules();
    this.params = { pageIndex: 1, pageSize: PAGE_SIZES[0], status: DEFAULT_STATUS };
    const add = locked ? [] : [{ ...pageBtn('add', this.t('channel-stop-sell.add'), () => this.open(null), { primary: true }), disabled: this.unsupported }];
    this.pageActions = [
      ...add,
      { label: this.t('channel-stop-sell.reload'), icon: 'refresh', readSafe: true, click: () => this.boot() },
      { label: this.t('channel-stop-sell.clearFilter'), icon: 'filter_alt_off', readSafe: true, click: () => this.setDefaultFind() },
    ];
    const open = (r: StopRow) => !locked && !this.unsupported && (r.status === S.Upcoming || r.status === S.Active);
    this.rowActions = [
      rowBtn('edit', (r: StopRow) => this.open(r), { label: this.t('channel-stop-sell.edit'), tooltip: this.t('channel-stop-sell.edit'), out: true, show: open }),
      rowBtn('lock_open', (r: StopRow) => this.reopen(r), { label: this.t('channel-stop-sell.reopen'), tooltip: this.t('channel-stop-sell.reopen'), out: true, show: open }),
    ];
    this.refresh();
    this.cdr.markForCheck();
  }

  private roomName(id: number): string { return this.roomItems.find((r) => r.id === id)?.name ?? ''; }

  /** «Máy chủ giả»: lọc theo ô lọc ở cột rồi cắt trang. */
  refresh(): void {
    this.selection.clear();
    this.closed = STOP_ROOMS.map((room) => ({ ...room, days: closedDays(this.all, room.id) }));
    const statuses = (this.params['status'] as number[] | undefined) ?? [];
    const day = (value: unknown) => (value instanceof Date ? `${value.getFullYear()}-${String(value.getMonth() + 1).padStart(2, '0')}-${String(value.getDate()).padStart(2, '0')}` : String(value ?? '').slice(0, 10));
    const from = day(this.params['fromFrom']);
    const to = day(this.params['fromTo']);
    const room = this.params['roomTypeId'];
    const reason = String(this.params['reason'] ?? '').trim().toLocaleLowerCase('vi');
    const hits = this.all
      .map((r): StopRow => ({ ...r, roomName: this.roomName(r.roomTypeId), status: statusOf(r) }))
      .filter((r) => (!statuses.length || statuses.includes(r.status)) && (!from || r.from >= from) && (!to || r.from <= to)
        && (room === undefined || room === null || room === '' || r.roomTypeId === Number(room)) && (!reason || r.reason.toLocaleLowerCase('vi').includes(reason)))
      .sort((a, b) => a.from.localeCompare(b.from));
    this.total = hits.length;
    const size = Number(this.params['pageSize']);
    const start = (Number(this.params['pageIndex']) - 1) * size;
    this.listData = hits.slice(start, start + size);
  }

  setDefaultFind(): void { this.params = { pageIndex: 1, pageSize: Number(this.params['pageSize']), status: DEFAULT_STATUS }; this.refresh(); }
  handlePage(e: PageEvent): void { this.params['pageIndex'] = e.pageIndex + 1; this.params['pageSize'] = e.pageSize; this.refresh(); }
  retry(): void { this.go('default'); }
  go(state: SampleCase): void { void this.router.navigate([], { relativeTo: this.route, queryParams: { state } }); }
  findKey(column: { key: string; find?: { param?: string }; field?: string }): string { return column.find?.param || column.field || column.key.replace('_find', ''); }
  setFindValue(column: { key: string; find?: { param?: string }; field?: string }, value: unknown): void { this.params[this.findKey(column)] = value; }

  private t(key: string, params?: Record<string, unknown>): string { return this.translate.instant(key, params); }

  open(row: StopRow | null): void {
    const data: StopSellData = { rule: row, rules: this.all };
    const ref = this.dialog.open<ChannelStopSellDialogSampleComponent, StopSellData, StopSellResult>(ChannelStopSellDialogSampleComponent, { data, autoFocus: false, panelClass: ['dialog-md'] });
    ref.afterClosed().subscribe((result) => {
      if (!result) return;
      if (row) this.all = this.all.map((r) => (r.id === row.id ? { ...r, ...result } : r));
      else this.all = [...this.all, { ...result, id: Math.max(0, ...this.all.map((r) => r.id)) + 1, active: true, createdBy: 'Bạn', createdAt: '2026-12-16T10:45:00' }];
      this.snack.success({ title: this.t('channel-stop-sell.saved') });
      this.refresh();
      this.cdr.markForCheck();
    });
  }

  reopen(row: StopRow): void {
    openConfirmWithNote(this.dialog, {
      title: this.t('channel-stop-sell.reopen'),
      message: this.t('channel-stop-sell.reopenMessage'),
      itemName: `${row.roomName} · ${row.from.slice(8)}/${row.from.slice(5, 7)} – ${row.to.slice(8)}/${row.to.slice(5, 7)}`,
      noteRequired: true,
      noteLabel: this.t('channel-stop-sell.reopenReason'),
      confirmLabel: this.t('channel-stop-sell.reopen'),
      confirmColor: 'warn',
    }, () => of({ status: true, message: this.t('channel-stop-sell.reopened') })).subscribe((res) => {
      if (!isConfirmWithNoteDone(res)) return;
      this.all = this.all.map((r) => (r.id === row.id ? { ...r, active: false, reopenedBy: 'Bạn' } : r));
      this.refresh();
      this.cdr.markForCheck();
    });
  }
}
