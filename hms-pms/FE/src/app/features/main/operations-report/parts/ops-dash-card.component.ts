// parts/ops-dash-card.component.ts — VỎ MỘT KHỐI của Dashboard: thẻ `g-card g-card--titled` (tiêu đề + biểu tượng, nhãn cơ sở «Hiện tại», lời phụ) và BA TRẠNG THÁI của khối
// (ux-global §1: đang nạp = g-skeleton — chưa quá ngưỡng trễ thì vô hình để giữ chỗ (`pending`, stable-load.util) · lỗi = g-error-state kèm «Thử lại» · rỗng = g-empty-state). Mỗi khối tự có trạng thái — một khối lỗi không kéo cả trang (analytics-dashboard.md).
// Nội dung chỉ được chiếu khi `phase = 'ready'` và không rỗng; khối cha bọc nội dung trong `@if (phase() === 'ready')` để biểu đồ KHÔNG khởi tạo trong khung chờ.
// `scroll` (vòng 2): thân thẻ cuộn trong khung khi cha giới hạn chiều cao (chuỗi `min-block-size: 0` host → thẻ → thân cho phép co lại).
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { DashPhase } from './operations-dashboard.model';

@Component({
  selector: 'ops-dash-card',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="g-card g-card--titled opsd-card" [attr.aria-label]="title() | translate" [attr.aria-busy]="phase() === 'loading' || phase() === 'pending'">
      <div class="g-card__header opsd-card__header">
        <h3 class="g-card__title g-cluster">
          <mat-icon class="g-icon-baseline">{{ icon() }}</mat-icon>
          <span>{{ title() | translate }}</span>
          @if (basis()) {
            <span class="g-badge g-badge--info" [matTooltip]="'operations-report.dashboard.basis.currentHint' | translate">{{ basis() | translate }}</span>
          }
        </h3>
        <ng-content select="[card-action]" />
      </div>
      @if (subtitle()) { <p class="g-card__subtitle">{{ subtitle() }}</p> }
      <div class="g-card__body opsd-card__body" [class.opsd-card__body--chart]="chart()" [class.opsd-card__body--scroll]="scroll()" [class.g-scroll]="scroll()">
        @switch (phase()) {
          @case ('pending') { <g-skeleton class="is-invisible" [rows]="skeletonRows()" /> }
          @case ('loading') { <g-skeleton [rows]="skeletonRows()" /> }
          @case ('error') {
            <g-error-state compact [title]="'operations-report.dashboard.blockFailed' | translate" [retryLabel]="'operations-report.retry' | translate" (retry)="retry.emit()" />
          }
          @default {
            @if (empty()) {
              <g-empty-state compact [icon]="emptyIcon()" [title]="emptyKey()" />
            } @else {
              <ng-content />
            }
          }
        }
      </div>
      <ng-content select="[card-footer]" />
    </section>
  `,
  styleUrl: './ops-dash-card.component.scss',
})
export class OpsDashCardComponent {
  /** Khoá i18n tiêu đề. */
  readonly title = input.required<string>();
  readonly icon = input('dashboard');
  /** Khoá i18n nhãn cơ sở (vd «Hiện tại» — khối KHÔNG theo Ngày xem); rỗng = không nhãn. */
  readonly basis = input('');
  /** Lời phụ ĐÃ DỊCH (vd khoảng ngày). */
  readonly subtitle = input('');
  readonly phase = input<DashPhase>('ready');
  /** Khối không có dữ liệu để vẽ (hiện g-empty-state thay nội dung). */
  readonly empty = input(false);
  readonly emptyIcon = input('inbox');
  /** Khoá i18n câu trạng thái rỗng. */
  readonly emptyKey = input('operations-report.empty');
  /** Khối biểu đồ: nội dung lấp phần còn lại dưới tiêu đề; khung chờ / lỗi / rỗng nằm giữa thân thẻ. */
  readonly chart = input(false);
  /**
   * Thân thẻ CUỘN TRONG KHUNG khi nội dung dài hơn chỗ thẻ được phép chiếm (thanh tiêu đề và chân thẻ đứng yên) — dùng khi cha giới hạn chiều cao thẻ
   * (vd ray phải «Cần chú ý»: thẻ không được kéo cao các thẻ bên cạnh). Cha không giới hạn thì thẻ cao theo nội dung, không có thanh cuộn.
   */
  readonly scroll = input(false);
  readonly skeletonRows = input(4);
  /** «Thử lại» của riêng khối. */
  readonly retry = output<void>();
}
