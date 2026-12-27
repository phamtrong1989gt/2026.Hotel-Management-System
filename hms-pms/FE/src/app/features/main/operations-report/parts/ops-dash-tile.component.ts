// parts/ops-dash-tile.component.ts — MỘT Ô SỐ GỌN của Dashboard gói một màn (doc-v3 `cards/cards-stat-tile` — lớp lõi `.g-stat-tile`; ô bấm được theo `cards/cards-a11y-clickable`).
// Đọc từ trên xuống: nhãn (biểu tượng + tên ngắn) → số lớn + đơn vị → MỘT dòng phụ. Mức màu theo nghĩa: `warn` = cần xử lý · `error` = quá hạn / bị chặn (vạch trái của lõi + chữ dòng phụ).
// Bốn dạng: có `link` ⇒ CẢ Ô là liên kết thật sang màn khác · có `link` và `popup` ⇒ cả ô là nút mở hộp chi tiết (`detail`; `link` là báo cáo đầy đủ mở từ hộp) · `failed` ⇒ cả ô là nút «thử lại» · không có gì ⇒ ô chỉ để đọc. `hint` = câu đầy đủ khi rê chuột (tên dài, chi tiết).
// Khối thuần Input / Output.
import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SharedModule } from '@ui/shared.module';
import type { DashLink } from './ops-dash-compact.model';

@Component({
  selector: 'ops-dash-tile',
  standalone: true,
  imports: [SharedModule, RouterLink, NgTemplateOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './ops-dash-tile.component.scss',
  template: `
    @if (link() && popup()) {
      <button type="button" class="g-stat-tile opsc-tile opsc-tile--live" [ngClass]="toneClass()" aria-haspopup="dialog" [matTooltip]="hint()" (click)="detail.emit()">
        <ng-container [ngTemplateOutlet]="body" />
      </button>
    } @else if (link(); as l) {
      <a class="g-link-bare g-stat-tile opsc-tile opsc-tile--live" [ngClass]="toneClass()" [routerLink]="l.commands" [queryParams]="l.query ?? null" [matTooltip]="hint()">
        <ng-container [ngTemplateOutlet]="body" />
      </a>
    } @else if (failed()) {
      <button type="button" class="g-stat-tile opsc-tile opsc-tile--live" [ngClass]="toneClass()" [matTooltip]="hint()" (click)="retry.emit()">
        <ng-container [ngTemplateOutlet]="body" />
      </button>
    } @else {
      <div class="g-stat-tile opsc-tile" [ngClass]="toneClass()" [matTooltip]="hint()">
        <ng-container [ngTemplateOutlet]="body" />
      </div>
    }
    <ng-template #body>
      <span class="g-meta-list__row opsc-tile__head">
        <mat-icon aria-hidden="true">{{ icon() }}</mat-icon>
        <span class="g-flex-1 g-text--truncate">{{ label() }}</span>
        @if (failed()) { <mat-icon aria-hidden="true">refresh</mat-icon><span class="g-sr-only">{{ 'operations-report.retry' | translate }}</span> }
      </span>
      <span class="opsc-tile__value">
        <span class="g-stat-tile__value">{{ value() }}</span>
        @if (aside()) { <span class="g-text--sm g-text--muted g-text--truncate">{{ aside() }}</span> }
      </span>
      @if (sub()) {
        <span class="g-stat-tile__label g-text--truncate" [class.g-text--warn]="tone() === 'warn'" [class.g-text--error]="tone() === 'error'">{{ sub() }}</span>
      }
    </ng-template>
  `,
})
export class OpsDashTileComponent {
  readonly icon = input.required<string>();
  /** Tên ô ĐÃ DỊCH (ngắn — ô hẹp). */
  readonly label = input.required<string>();
  /** Số lớn đã định dạng («—» khi chưa có). */
  readonly value = input('—');
  /** Chữ nhỏ cạnh số (đơn vị, «/ 12 phòng») — đã dịch. */
  readonly aside = input('');
  /** MỘT dòng phụ đã dịch. */
  readonly sub = input('');
  /** Câu đầy đủ khi rê chuột (đã dịch); rỗng = không gợi ý. */
  readonly hint = input('');
  readonly tone = input<'' | 'warn' | 'error'>('');
  /** Có ⇒ ô bấm được: liên kết sang màn khác, hoặc (với `popup`) nút mở hộp chi tiết. */
  readonly link = input<DashLink | null>(null);
  /** Bấm ô thì mở hộp chi tiết ngay trên Dashboard (`detail`) thay vì chuyển màn (R-15-10-47). */
  readonly popup = input(false);
  readonly detail = output<void>();
  /** Đọc lỗi (không có `link`): cả ô là nút «thử lại». */
  readonly failed = input(false);
  readonly retry = output<void>();

  protected readonly toneClass = computed(() => (this.tone() ? `g-stat-tile--${this.tone()}` : ''));
}
