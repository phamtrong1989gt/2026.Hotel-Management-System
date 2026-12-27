// parts/ops-dash-attention-list.component.ts — KHỐI «Cần chú ý» GỌN của Dashboard gói một màn (TẠI THỜI ĐIỂM XEM): mỗi việc MỘT dòng «biểu tượng mức · câu việc · ›», cả dòng là liên kết sang màn xử lý (riêng dòng tồn kho mở hộp chi tiết: báo cáo tồn kho không có trong menu — R-15-10-47).
// Cùng danh sách, thứ tự độ gấp và mức màu với khối đang có (`buildAttention` · `attentionSummary` của module — R-15-10-42): chỉ hiện hàng CÓ việc; tích xanh «Không có việc cần xử lý» chỉ khi đã kiểm đủ nguồn.
// Khác khối đang có: dòng chi tiết thứ hai chuyển vào gợi ý khi rê chuột (chi tiết đầy đủ ở màn đích); nút «Đi tới» thay bằng cả dòng bấm được; số việc đứng ở tiêu đề thẻ;
// câu «Không có việc ở: …» là dòng cuối của danh sách (không chiếm chân thẻ).
// `exclude`: nhóm đã có Ô TRẠNG THÁI riêng (Đóng ngày · Ca làm việc) không lặp lại ở danh sách này. Danh sách dài thì CUỘN TRONG KHUNG (thẻ không đẩy trang dài ra).
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { GSkeletonComponent } from '@ui/states';
import type {
  AttentionGoto, AttentionItem, AttentionKey, AttentionResult, AttentionSummary, DashPermissions, DashPhase, OperationsReportDashboardDTO, OverviewAttentionDTO,
} from './operations-dashboard.model';
import { attentionSummary, buildAttention } from './operations-dashboard.util';
import { OpsDashCardComponent } from './ops-dash-card.component';
import { injectDashFmt } from './ops-dash-fmt';
import type { DashLink } from './ops-dash-compact.model';

const A = 'operations-report.dashboard.attention';

/** Một dòng đã dựng chữ. */
interface AttentionRow { item: AttentionItem; text: string; detail: string; level: 'error' | 'warn' | 'info'; link: DashLink | null; }

@Component({
  selector: 'ops-dash-attention-list',
  standalone: true,
  imports: [SharedModule, RouterLink, GSkeletonComponent, OpsDashCardComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './ops-dash-attention-list.component.scss',
  template: `
    <ops-dash-card title="operations-report.dashboard.attention.title" icon="notification_important" basis="operations-report.dashboard.basis.current" [phase]="phase()"
      [empty]="phase() === 'ready' && summary().noData" emptyIcon="hourglass_empty" emptyKey="operations-report.dashboard.attention.noData" [skeletonRows]="4" [scroll]="true" (retry)="retry.emit()">
      @if (phase() === 'ready' && todo() > 0) {
        <span card-action class="g-badge g-badge--warn">{{ 'operations-report.dashboard.compact.todo' | translate: { n: todo() } }}</span>
      }
      @if (phase() === 'ready' && summary().allClear) {
        <p class="g-cluster g-text--success g-m-0"><mat-icon class="g-icon-baseline" aria-hidden="true">check_circle</mat-icon>{{ 'operations-report.dashboard.attention.none' | translate }}</p>
      }
      @if (phase() === 'ready' && restClear()) {
        <p class="g-text--muted g-m-0">{{ 'operations-report.dashboard.attention.noneElse' | translate }}</p>
      }
      @if (phase() === 'ready' && (rows().length || overviewPhase() === 'error')) {
        <ul class="g-meta-list opsc-att g-m-0">
          @for (r of rows(); track r.item.key) {
            <li>
              @if (r.item.failed) {
                <button type="button" class="g-meta-list__row g-meta-list__row--warn opsc-att__row opsc-att__row--live" (click)="retry.emit()">
                  <mat-icon aria-hidden="true">sync_problem</mat-icon>
                  <span class="g-flex-1 g-text--truncate g-meta-list__value">{{ r.text }}</span>
                  <mat-icon aria-hidden="true">refresh</mat-icon>
                </button>
              } @else if (r.link && r.item.goto === 'stock') {
                <button type="button" class="g-meta-list__row opsc-att__row opsc-att__row--live" [ngClass]="'g-meta-list__row--' + r.level" aria-haspopup="dialog" [matTooltip]="r.detail" (click)="detail.emit('stock')">
                  <mat-icon aria-hidden="true">{{ r.item.icon }}</mat-icon>
                  <span class="g-sr-only">{{ levelText(r.level) }}:</span>
                  <span class="g-flex-1 g-text--truncate g-meta-list__value g-text--strong">{{ r.text }}</span>
                  <mat-icon aria-hidden="true">chevron_right</mat-icon>
                </button>
              } @else if (r.link; as l) {
                <a class="g-link-bare g-meta-list__row opsc-att__row opsc-att__row--live" [ngClass]="'g-meta-list__row--' + r.level" [routerLink]="l.commands" [queryParams]="l.query ?? null" [matTooltip]="r.detail">
                  <mat-icon aria-hidden="true">{{ r.item.icon }}</mat-icon>
                  <span class="g-sr-only">{{ levelText(r.level) }}:</span>
                  <span class="g-flex-1 g-text--truncate g-meta-list__value g-text--strong">{{ r.text }}</span>
                  <mat-icon aria-hidden="true">chevron_right</mat-icon>
                </a>
              } @else {
                <div class="g-meta-list__row opsc-att__row" [ngClass]="r.item.infoOnly ? '' : 'g-meta-list__row--' + r.level" [matTooltip]="r.detail">
                  <mat-icon aria-hidden="true">{{ r.item.icon }}</mat-icon>
                  <span class="g-sr-only">{{ levelText(r.level) }}:</span>
                  <span class="g-flex-1 g-text--truncate g-meta-list__value" [class.g-text--strong]="!r.item.infoOnly">{{ r.text }}</span>
                </div>
              }
            </li>
          }
          <!-- GetOverview lỗi: MỘT dòng cho cả phần còn lại (R-15-10-42). -->
          @if (overviewPhase() === 'error') {
            <li>
              <button type="button" class="g-meta-list__row g-meta-list__row--warn opsc-att__row opsc-att__row--live" (click)="retryOverview.emit()">
                <mat-icon aria-hidden="true">sync_problem</mat-icon>
                <span class="g-flex-1 g-text--truncate g-meta-list__value">{{ 'operations-report.dashboard.attention.restFailed' | translate }}</span>
                <mat-icon aria-hidden="true">refresh</mat-icon>
              </button>
            </li>
          }
          <!-- «Không có việc ở: …» là dòng CUỐI của danh sách (cuộn cùng danh sách) — không chiếm chân thẻ. -->
          @if (rows().length && !summary().allClear && !restClear() && clearText()) {
            <li class="g-meta-list__row opsc-att__row g-text--xs" [matTooltip]="clearText()">
              <mat-icon aria-hidden="true">check_circle</mat-icon><span class="g-flex-1 g-text--truncate">{{ clearText() }}</span>
            </li>
          }
        </ul>
      }
      @if (phase() === 'ready' && overviewPhase() === 'loading') { <g-skeleton [rows]="2" /> }
    </ops-dash-card>
  `,
})
export class OpsDashAttentionListComponent {
  /** GetDashboard — khai báo quá hạn + đặt vượt đêm mai + chưa ghi tiền phòng. */
  readonly dashboard = input<OperationsReportDashboardDTO | null>(null);
  readonly dashboardFailed = input(false);
  /** Bộ đếm «cần chú ý» của GetOverview (thiếu thuộc tính = thiếu quyền nguồn đó); null = chưa về. */
  readonly attention = input<OverviewAttentionDTO | null>(null);
  /** Pha riêng của GetOverview. */
  readonly overviewPhase = input<DashPhase>('ready');
  /** CẢ HAI lệnh của lượt đang áp đã về (R-15-10-42); false ⇒ không câu sạch nào. */
  readonly fresh = input(false);
  readonly can = input.required<DashPermissions>();
  readonly phase = input<DashPhase>('ready');
  readonly systemDate = input<string | null>(null);
  readonly showMoney = input(true);
  readonly hasData = input(true);
  /** Màn xử lý của từng việc; việc không có đích (vai trò không mở được) thì dòng không bấm được. */
  readonly links = input<Partial<Record<AttentionGoto, DashLink>>>({});
  /** Nhóm đã có ô trạng thái riêng trên trang ⇒ không vào danh sách này. */
  readonly exclude = input<readonly AttentionKey[]>([]);
  /** Bấm dòng tồn kho: trang mở hộp chi tiết. */
  readonly detail = output<'stock'>();
  /** «Thử lại» GetDashboard. */
  readonly retry = output<void>();
  /** «Thử lại» GetOverview. */
  readonly retryOverview = output<void>();

  private readonly fmt = injectDashFmt();
  private readonly translate = inject(TranslateService);

  /** Mọi việc, KỂ CẢ nhóm có ô trạng thái riêng — căn cứ của câu «Không có việc cần xử lý» (đóng ngày chậm thì không được nói sạch). */
  private readonly all = computed<AttentionResult>(() => buildAttention({
    dashboard: this.dashboard(), dashboardFailed: this.dashboardFailed(), attention: this.attention(), can: this.can(), fmt: this.fmt(), systemDate: this.systemDate(), showMoney: this.showMoney(),
  }));

  /** Phần vẽ trong danh sách này (bỏ nhóm `exclude`). */
  private readonly result = computed<AttentionResult>(() => {
    const all = this.all();
    const skip = this.exclude();
    return { items: all.items.filter((i) => !skip.includes(i.key)), clear: all.clear.filter((k) => !skip.includes(k)) };
  });

  protected readonly rows = computed<AttentionRow[]>(() => {
    const links = this.links();
    const t = (key: string, params?: Record<string, string>): string => this.translate.instant(key, params);
    return this.result().items.map((item) => ({
      item,
      text: item.failed ? t(`${A}.failed`, { name: t(`${A}.group.${item.key}`) }) : t(item.textKey, item.params),
      detail: item.detailKey ? t(item.detailKey, item.detailParams) : '',
      level: item.failed ? 'warn' : item.level,
      link: item.goto && !item.infoOnly ? links[item.goto] ?? null : null,
    }));
  });

  /** Số việc phải xử lý (không tính dòng chỉ để biết và dòng chưa tải được). */
  protected readonly todo = computed(() => this.result().items.filter((i) => !i.infoOnly && !i.failed).length);

  protected readonly summary = computed<AttentionSummary>(() => {
    const full = this.fresh() && this.attention() !== null;
    return { ...attentionSummary(this.result(), full, this.hasData()), allClear: attentionSummary(this.all(), full, this.hasData()).allClear };
  });

  /** Danh sách này không có việc nhưng ô «Đóng ngày» / «Ca làm việc» còn việc hoặc chưa đọc được ⇒ nói «các mục khác», không tích xanh. */
  protected readonly restClear = computed(() => !this.summary().allClear && attentionSummary(this.result(), this.fresh() && this.attention() !== null, this.hasData()).allClear);

  /** «Không có việc ở: …» — CHỈ khi đủ nguồn (R-15-10-42). */
  protected readonly clearText = computed(() => {
    this.fmt();
    if (this.summary().partial) return '';
    const groups = this.result().clear.map((k) => this.translate.instant(`${A}.group.${k}`));
    return groups.length ? this.translate.instant(`${A}.clear`, { list: groups.join(' · ') }) : '';
  });

  /** Tên mức cho trình đọc màn hình (màu không phải kênh duy nhất). */
  protected levelText(level: 'error' | 'warn' | 'info'): string {
    return this.translate.instant(`${A}.level.${level}`);
  }
}
