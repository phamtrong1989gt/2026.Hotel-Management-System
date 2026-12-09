// reservation.sample.component.ts — TRANG MẪU «Đặt phòng» (ui-design.md «v3 — thiết kế lại toàn bộ»): ba màn khung `?view=list|detail|create` + 9 màn vận hành phòng đợt 2 + `?state=<ca>`. Chỉ ĐIỀU PHỐI: nền = Danh sách đơn;
// Chi tiết đơn / Tạo đơn là MatDialog thật phủ lên (đóng bằng × ⇒ về Danh sách). «Máy chủ giả» của danh sách (chip + ô lọc + phân trang) nằm ở đây; khối giao diện ở `parts/`, dữ liệu giả ở `*.sample-data.ts`.
// Chỉ FE: không API, không BaseMainModuleComponent. `?bar=0` ẩn thanh dev (chụp ảnh).
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import type { MatDialogRef } from '@angular/material/dialog';
import type { PageEvent } from '@angular/material/paginator';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { StatusChipsState } from '@ui/status-chips/status-chips.state';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import type { ReservationDTO } from '../../main/reservation/reservation.model';
import { RESERVATION_SHORTCUTS, shortcutOptions } from '../../main/reservation/reservation.list.util';
import { LIST_LONG, LIST_MANY, LIST_ROWS, detailCase, shortcutMatch } from './reservation.sample-data';
import { sampleStateOf, sampleViewOf } from './reservation-sample.nav';
import type { OpView, SampleNav, SampleView } from './reservation-sample.nav';
import { openOp } from './reservation-sample.open';
import type { RsvOpData } from './parts/rsv-op.base';
import { RsvCreateBoxComponent } from './parts/rsv-create-box.component';
import { RsvDetailBoxComponent } from './parts/rsv-detail-box.component';
import { RsvListScreenComponent } from './parts/rsv-list-screen.component';
import type { ListVariant } from './parts/rsv-list-screen.component';
import { RsvSampleBarComponent } from './parts/rsv-sample-bar.component';
import { SAMPLE_OPEN_NEW_GUEST } from './parts/rsv-guest-box.component';

@Component({
  selector: 'app-reservation-sample',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.Eager,
  imports: [SharedModule, RsvListScreenComponent, RsvSampleBarComponent],
  templateUrl: './reservation.sample.component.html',
  styles: [`:host { display: flex; flex-direction: column; block-size: calc(100vh - var(--app-toolbar-h)); min-block-size: 0; }`],
})
export class ReservationSampleComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);
  private generation = 0;

  readonly nav: SampleNav = {
    view: 'list', state: 'default', bar: true,
    go: (view, state) => { void this.router.navigate([], { relativeTo: this.route, queryParams: { view, state: state ?? 'default' }, queryParamsHandling: 'merge' }); },
    reset: () => this.rebuild(),
  };

  rev = 0;
  variant: ListVariant = 'compact';
  listState = 'default';
  all: ReservationDTO[] = [];
  rows: ReservationDTO[] = [];
  total = 0;
  phase: 'ready' | 'loading' | 'error' = 'ready';
  params: Record<string, unknown> = { pageIndex: 1, pageSize: 50 };

  readonly chipState = new StatusChipsState({ param: 'shortcut', multi: true, highlightMulti: true, order: RESERVATION_SHORTCUTS.map((s) => s.id) }, () => shortcutOptions((key) => this.translate.instant(key)));
  readonly isChipActive = (chip: StatusChip): boolean => this.chipState.isActive(chip, this.params);

  ngOnInit(): void {
    this.destroyRef.onDestroy(() => { this.generation++; this.dialog.closeAll(); });
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((q) => {
      const view: SampleView = sampleViewOf(q.get('view'));
      this.nav.view = view;
      this.nav.state = sampleStateOf(view, q.get('state'));
      this.nav.bar = q.get('bar') !== '0';
      // chờ bộ chữ của module nạp xong rồi mới dựng (các khối đọc chữ bằng instant)
      this.translate.get('reservation.title').pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.rebuild());
    });
  }

  private rebuild(): void {
    const mine = ++this.generation;
    this.dialog.closeAll();
    const { view, state } = this.nav;
    this.bootList(view === 'list' ? state : 'default');
    this.rev++;
    this.cdr.detectChanges();
    if (view === 'list') return;
    const ref = view === 'detail' || view === 'batch-log'
      ? this.openDetail(view === 'batch-log' ? 'tab-ls' : state, view === 'batch-log' ? (state === 'tat-ca' ? 'all' : 'BATCH') : 'all')
      : view === 'create'
        ? this.dialog.open(RsvCreateBoxComponent, { data: { nav: this.nav, state }, autoFocus: false, panelClass: ['dialog-2xl'], disableClose: true })
        : openOp(this.dialog, view, { nav: this.nav, state });
    // Hộp đợt 2 / 3 mở thẳng bằng `?view=` đóng xong về Chi tiết đơn (chỗ mở thật của chúng); ba màn khung đóng xong về Danh sách. «Khách mới» trong hộp Khách cũ mở tiếp hộp Khách mới.
    ref.afterClosed().subscribe((result) => { if (mine === this.generation) this.nav.go(result === SAMPLE_OPEN_NEW_GUEST ? 'guest-new' : view === 'detail' || view === 'create' ? 'list' : 'detail', 'default'); });
  }

  /** Chi tiết đơn: nút ở bảng phòng, menu ⋮, chân lưới, tab Lịch sử mở hộp đợt 2 CHỒNG LÊN như màn thật (thanh dev của hộp chồng ẩn). */
  private openDetail(state: string, historyKind: string): MatDialogRef<unknown> {
    const open = (view: OpView, opState: string, extra: Partial<RsvOpData> = {}): void => {
      openOp(this.dialog, view, { nav: { ...this.nav, bar: false }, state: opState, ...extra }).afterClosed()
        .subscribe((result) => { if (result === SAMPLE_OPEN_NEW_GUEST) open('guest-new', 'default', extra); });
    };
    return this.dialog.open(RsvDetailBoxComponent, { data: { nav: this.nav, detail: detailCase(state), openOp: open, historyKind }, autoFocus: false, panelClass: ['dialog-fullscreen'], disableClose: true });
  }

  private bootList(state: string): void {
    this.listState = state;
    this.variant = state === 'cot-day-du' ? 'full' : 'compact';
    this.phase = state === 'loading' ? 'loading' : state === 'error' ? 'error' : 'ready';
    this.all = state === 'one' ? [LIST_ROWS[0]] : state === 'long' ? LIST_LONG : state === 'nhieu' ? LIST_MANY : state === 'empty' ? [] : LIST_ROWS;
    this.params = { pageIndex: 1, pageSize: 50, ...(state === 'loc-rong' ? { bookingReference: 'BK-2025-99999' } : {}) };
    this.chipState.build();
    this.refresh();
  }

  private matches(row: ReservationDTO): boolean {
    const text = (key: string): string => String(this.params[key] ?? '').trim().toLowerCase();
    const list = (key: string): number[] => String(this.params[key] ?? '').split(',').filter((x) => x !== '').map(Number);
    const code = text('bookingReference');
    const who = text('ordererFullName');
    const status = list('status');
    const shortcuts = list('shortcut');
    return (!code || row.bookingReference.toLowerCase().includes(code))
      && (!who || `${row.ordererFullName ?? ''} ${row.ordererPhone ?? ''}`.toLowerCase().includes(who))
      && (!status.length || status.includes(row.status))
      && (!shortcuts.length || shortcuts.some((id) => shortcutMatch(row, id)));
  }

  private refresh(): void {
    const hits = this.all.filter((r) => this.matches(r));
    const many = this.listState === 'nhieu' && !this.filtered;
    this.total = many ? 124 : hits.length;
    const size = Number(this.params['pageSize']);
    const start = many ? 0 : (Number(this.params['pageIndex']) - 1) * size;
    this.rows = hits.slice(start, start + size);
    this.chipState.applyCounts([
      { status: null, count: many ? 124 : this.all.length },
      ...RESERVATION_SHORTCUTS.map((s) => ({ status: s.id, count: this.all.filter((r) => shortcutMatch(r, s.id)).length })),
    ]);
  }

  get filtered(): boolean { return Object.keys(this.params).some((k) => k !== 'pageIndex' && k !== 'pageSize' && String(this.params[k] ?? '') !== ''); }

  chipSelect(chip: StatusChip): void { this.chipState.select(chip, this.params); this.search(); }
  find(change: { key: string; value: unknown }): void { this.params = { ...this.params, [change.key]: change.value }; }
  search(): void { this.params = { ...this.params, pageIndex: 1 }; this.refresh(); }
  clear(): void { this.params = { pageIndex: 1, pageSize: this.params['pageSize'] }; this.refresh(); }
  page(e: PageEvent): void { this.params = { ...this.params, pageIndex: e.pageIndex + 1, pageSize: e.pageSize }; this.refresh(); }
  retry(): void { this.phase = 'ready'; this.refresh(); }
  open(_row: ReservationDTO): void { this.nav.go('detail', 'default'); }
  add(): void { this.nav.go('create', 'default'); }
}
