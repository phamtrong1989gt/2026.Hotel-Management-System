// folio-adjust-preview.sample.component.ts — TRANG MẪU «Folio»: vẽ lại vòng 5 (ui-design.md v2.6) theo màn THẬT — List chọn đơn → «Màn Folio của đơn» (hộp toàn màn hình) → hộp Chi tiết · Điều chỉnh · Thêm dịch vụ ·
// Thanh toán (hộp thật `MatDialog` phủ lên Màn Folio). Trang này chỉ ĐIỀU PHỐI: đọc `?view=` · `?state=`, dựng chồng hộp tương ứng, đóng Màn Folio ⇒ về List. KHÔNG khung giả, KHÔNG dữ liệu ở đây
// (dữ liệu giả ở `*.sample-data.ts`, khối giao diện ở `parts/`). Chỉ FE: không API, không BaseMainModuleComponent. Thanh dev mỏng «Bản mẫu» nằm trong từng màn / hộp (`parts/folio-sample-bar`).
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, Router } from '@angular/router';
import { SharedModule } from '@ui/shared.module';
import { detailStateOf, mainStateOf } from './folio-main.sample-data';
import { POST_PANEL, listStateOf, payStateOf, postStateOf } from './folio-write.sample-data';
import type { ListState } from './folio-write.sample-data';
import { sampleLayoutOf, samplePagesOf, sampleTypesOf, sampleViewOf, statesOf } from './folio-sample.nav';
import type { SampleLayout, SampleNav, SamplePages, SampleTypes, SampleView } from './folio-sample.nav';
import { FolioCompensationBoxComponent } from './parts/folio-compensation-box.component';
import { FolioDetailBoxComponent } from './parts/folio-detail-box.component';
import { FolioDiscountBoxComponent } from './parts/folio-discount-box.component';
import { FolioOnBehalfBoxComponent } from './parts/folio-onbehalf-box.component';
import { FolioListScreenComponent } from './parts/folio-list-screen.component';
import { FolioMainScreenComponent } from './parts/folio-main-screen.component';
import { FolioPayBoxComponent } from './parts/folio-pay-box.component';
import { FolioPostBoxComponent } from './parts/folio-post-box.component';
import type { FolioListRow } from './parts/folio-write.model';

@Component({
  selector: 'app-folio-adjust-preview-sample',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.Eager,
  imports: [SharedModule, FolioListScreenComponent],
  templateUrl: './folio-adjust-preview.sample.component.html',
})
export class FolioAdjustPreviewSampleComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);
  private generation = 0;

  /** Điều hướng đưa vào mọi màn / hộp (thanh dev). */
  readonly nav: SampleNav = {
    view: 'list', state: 'default', layout: 'tabs', pages: 'always', types: 'few',
    setPages: (pages: SamplePages) => { void this.router.navigate([], { relativeTo: this.route, queryParams: { pages }, queryParamsHandling: 'merge' }); },
    setTypes: (types: SampleTypes) => { void this.router.navigate([], { relativeTo: this.route, queryParams: { types }, queryParamsHandling: 'merge' }); },
    setLayout: (layout: SampleLayout) => { void this.router.navigate([], { relativeTo: this.route, queryParams: { layout }, queryParamsHandling: 'merge' }); },
    go: (view, state) => { void this.router.navigate([], { relativeTo: this.route, queryParams: { view, state }, queryParamsHandling: 'merge' }); },
    reset: () => this.rebuild(),
  };

  /** Ca của List (nền của mọi khung nhìn: Màn Folio mở từ List). Tăng `rev` ⇒ dựng lại List. */
  listState: ListState = 'default';
  rev = 0;

  /** Mở Màn Folio của một đơn (bản mẫu chỉ có đơn BK-2026-00018). */
  readonly openRow = (_row: FolioListRow): void => { this.nav.go('folio', 'default'); };

  ngOnInit(): void {
    this.destroyRef.onDestroy(() => { this.generation++; this.dialog.closeAll(); });
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((q) => {
      const view: SampleView = sampleViewOf(q.get('view'));
      this.nav.view = view;
      this.nav.state = this.stateOf(view, q.get('state'));
      this.nav.layout = sampleLayoutOf(q.get('layout'));
      this.nav.pages = samplePagesOf(q.get('pages'));
      this.nav.types = sampleTypesOf(q.get('types'));
      this.listState = view === 'list' ? (this.nav.state as ListState) : 'default';
      this.rebuild();
    });
  }

  /** Ca hợp lệ của khung nhìn (lạ ⇒ ca đầu). */
  private stateOf(view: SampleView, raw: string | null): string {
    switch (view) {
      case 'list': return listStateOf(raw);
      case 'folio': return mainStateOf(raw);
      case 'detail': return detailStateOf(raw);
      case 'post': return postStateOf(raw);
      case 'pay': return payStateOf(raw);
      default: return raw && statesOf(view).includes(raw) ? raw : statesOf(view)[0];
    }
  }

  /** Dựng lại chồng hộp của khung nhìn đang xem: đóng hết → (khác List) mở Màn Folio fullscreen → mở hộp con của khung nhìn. Đóng Màn Folio bằng × ⇒ về List. */
  private rebuild(): void {
    const mine = ++this.generation;
    this.dialog.closeAll();
    this.rev++;
    const { view, state } = this.nav;
    if (view !== 'list') {
      const base = { nav: this.nav };
      const main = this.dialog.open(FolioMainScreenComponent, { data: { ...base, state: view === 'folio' ? mainStateOf(state) : 'default' }, autoFocus: false, panelClass: ['dialog-fullscreen'], disableClose: true });
      main.afterClosed().subscribe(() => { if (mine === this.generation) this.nav.go('list', 'default'); });
      const child = (component: unknown, data: object, size: string | string[]): void => { this.dialog.open(component as never, { data: { ...base, ...data }, autoFocus: false, panelClass: [size].flat(), disableClose: true }); };
      if (view === 'detail') child(FolioDetailBoxComponent, { state: detailStateOf(state) }, 'dialog-xl');
      else if (view === 'post') child(FolioPostBoxComponent, { state: postStateOf(state) }, POST_PANEL);
      else if (view === 'pay') child(FolioPayBoxComponent, { state: payStateOf(state) }, 'dialog-lg');
      else if (view === 'compensation') child(FolioCompensationBoxComponent, { state }, 'dialog-lg');
      else if (view === 'discount') child(FolioDiscountBoxComponent, { state }, 'dialog-lg');
      else if (view === 'onbehalf') child(FolioOnBehalfBoxComponent, { state }, 'dialog-lg');
    }
    this.cdr.markForCheck();
  }
}
