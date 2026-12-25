// report-view.sample.component.ts — BẢN MẪU màn «Báo cáo» (xem báo cáo quản lý, D-CORE-206 đợt 3). Chỉ FE, dữ liệu giả ở `report-view.sample-data.ts`; mỗi ca đặt `?state=<ca>`.
// Trái: danh sách theo loại. Phải: tên + mô tả → hàng điều kiện SINH TỪ tham số → «Xem» → vùng nội dung (màn thật đặt trình xem DevExpress vào đó). Khối hiển thị ở `parts/`.
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormGroup } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { Subscription } from 'rxjs';
import { pageBtn } from '@ui/base/table-builders';
import { SharedModule } from '@ui/shared.module';
import { UI_STATES } from '@ui/states';
import { ReportContentComponent } from './parts/report-content.component';
import type { ReportContentState } from './parts/report-content.component';
import { ReportFilterBarComponent } from './parts/report-filter-bar.component';
import { ReportListPanelComponent } from './parts/report-list-panel.component';
import { buildParamForm } from './parts/report-param-form';
import type { ReportItem, ReportParam } from './parts/report.model';
import { ReportSampleBarComponent } from './report-sample-bar.component';
import { ReportViewerPlaceholderSampleComponent } from './report-viewer-placeholder.sample.component';
import { SAMPLE_TODAY, datasetOf, manyReports, sampleCategories, sampleReports } from './report-view.sample-data';

const VIEW_CASES = ['none', 'ready', 'loading', 'loaded', 'empty', 'error', 'fail', 'invalid', 'preset', 'many', 'list-loading', 'no-access'] as const;
type ViewCase = (typeof VIEW_CASES)[number];

/** Báo cáo mở sẵn theo ca. */
const OPEN_BY_CASE: Partial<Record<ViewCase, string>> = {
  ready: 'tong-hop-doanh-thu',
  loading: 'doanh-thu-theo-ngay',
  loaded: 'doanh-thu-theo-ngay',
  empty: 'thu-tien-trong-ngay',
  error: 'doanh-thu-theo-ngay',
  fail: 'cong-suat-loai-phong',
  invalid: 'doanh-thu-theo-ngay',
  preset: 'thu-tien-mat-ca-dem',
  many: 'bao-cao-minh-hoa-01',
};
const RUN_AT = '10:15 20/12/2026';

const two = (n: number): string => String(n).padStart(2, '0');

function dayText(value: unknown): string {
  if (!value) return '';
  const date = value instanceof Date ? value : new Date(value as string);
  return Number.isNaN(date.getTime()) ? '' : `${two(date.getDate())}/${two(date.getMonth() + 1)}/${date.getFullYear()}`;
}

@Component({
  selector: 'app-report-view-sample',
  standalone: true,
  imports: [SharedModule, ...UI_STATES, ReportListPanelComponent, ReportFilterBarComponent, ReportContentComponent, ReportViewerPlaceholderSampleComponent, ReportSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-view.sample.component.html',
  styleUrl: './report-view.sample.component.scss',
})
export class ReportViewSampleComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly cases = VIEW_CASES;
  readonly categories = sampleCategories();
  readonly caseName = signal<ViewCase>('none');
  readonly reports = signal<ReportItem[]>([]);
  readonly listLoading = signal(false);
  readonly selectedCode = signal<string | null>(null);
  readonly selected = computed(() => this.reports().find((r) => r.code === this.selectedCode()) ?? null);
  readonly params = signal<ReportParam[]>([]);
  readonly form = signal<FormGroup | null>(null);
  readonly contentState = signal<ReportContentState>('ready');
  readonly stale = signal(false);
  readonly runAt = signal('');
  /** Điều kiện của lần «Xem» gần nhất, dạng đọc được. */
  readonly conditions = signal<string[]>([]);

  readonly pageActions = [pageBtn('refresh', 'Tải lại', () => this.boot(), { out: false })];

  private timer: ReturnType<typeof setTimeout> | undefined;
  private formSub: Subscription | undefined;

  ngOnInit(): void {
    this.destroyRef.onDestroy(() => clearTimeout(this.timer));
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((q) => {
      const wanted = q.get('state') as ViewCase;
      this.caseName.set(VIEW_CASES.includes(wanted) ? wanted : 'none');
      this.boot();
    });
  }

  /** Dựng lại ca đang xem. */
  boot(): void {
    clearTimeout(this.timer);
    const name = this.caseName();
    this.listLoading.set(name === 'list-loading');
    this.reports.set(name === 'no-access' || name === 'list-loading' ? [] : name === 'many' ? manyReports() : sampleReports().filter((r) => r.active));
    this.selectedCode.set(null);
    this.form.set(null);
    this.contentState.set('ready');
    this.stale.set(false);

    const open = OPEN_BY_CASE[name];
    if (open) this.select(open);
    if (name === 'loading') this.contentState.set('loading');
    if (name === 'loaded') this.finish('loaded');
    if (name === 'empty') this.finish('empty');
    if (name === 'error') this.finish('too-many');
    if (name === 'fail') this.finish('fail');
    if (name === 'invalid') {
      this.form()?.patchValue({ periodFrom: null, periodTo: null });
      this.form()?.markAllAsTouched();
    }
  }

  select(code: string): void {
    clearTimeout(this.timer);
    const report = this.reports().find((r) => r.code === code);
    if (!report) return;
    this.selectedCode.set(code);
    this.buildForm(report);
  }

  resetFilter(): void {
    const report = this.selected();
    if (report) this.buildForm(report);
  }

  run(outcome: ReportContentState = this.outcome()): void {
    clearTimeout(this.timer);
    this.contentState.set('loading');
    this.timer = setTimeout(() => this.finish(outcome), 900);
  }

  go(state: string): void {
    void this.router.navigate([], { relativeTo: this.route, queryParams: { state } });
  }

  private outcome(): ReportContentState {
    const name = this.caseName();
    return name === 'empty' ? 'empty' : name === 'error' ? 'too-many' : name === 'fail' ? 'fail' : 'loaded';
  }

  private finish(state: ReportContentState): void {
    this.conditions.set(this.describe());
    this.runAt.set(RUN_AT);
    this.stale.set(false);
    this.contentState.set(state);
  }

  private buildForm(report: ReportItem): void {
    this.formSub?.unsubscribe();
    const params = datasetOf(report.datasetCode).params;
    const form = buildParamForm(params, report.preset, SAMPLE_TODAY, 'filter');
    // So bằng chữ đọc được: control tự chuẩn hoá giá trị lúc dựng không bị tính là «đã đổi».
    this.formSub = form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.stale.set(this.contentState() === 'loaded' && this.describe().join('|') !== this.conditions().join('|'));
    });
    this.params.set(params);
    this.form.set(form);
    this.contentState.set('ready');
    this.stale.set(false);
  }

  private describe(): string[] {
    const form = this.form();
    if (!form) return [];
    const value = (key: string): unknown => form.get(key)?.value;
    const t = (key: string): string => this.translate.instant(key) as string;
    return this.params().flatMap((p) => {
      if (p.type === 'date-range') {
        const from = dayText(value(`${p.name}From`));
        const to = dayText(value(`${p.name}To`));
        return from || to ? [`${p.label}: ${from} – ${to}`] : [];
      }
      const v = value(p.name);
      if (p.type === 'checkbox') return [`${p.label}: ${t(v ? 'report-view.param.yes' : 'report-view.param.no')}`];
      if (p.type === 'select') return [`${p.label}: ${p.options?.find((o) => o.id === v)?.name ?? t('report-view.param.all')}`];
      if (p.type === 'date') return v ? [`${p.label}: ${dayText(v)}`] : [];
      return v === null || v === undefined || v === '' ? [] : [`${p.label}: ${v}`];
    });
  }
}
