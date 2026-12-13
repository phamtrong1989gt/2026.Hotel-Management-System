// parts/declaration-quick-filters.component.ts — ba nút bật / tắt đứng bên phải hàng chip: «Quá hạn (n)» · «Hết hiệu lực» · «Cần huỷ khai báo». Thay dải ba thẻ quá hạn của màn cũ.
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';

export type DeclarationQuickKey = 'overdueOnly' | 'showObsolete' | 'onlyReverted';

@Component({
  selector: 'app-dcs-quick-filters',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="g-cluster g-gap-2" role="group" [attr.aria-label]="'declaration.merged.quickLabel' | translate">
      <g-button type="outlined" size="sm" shape="pill" icon="schedule" toggle [pressed]="overdueOnly()" [color]="overdueOnly() ? 'primary' : (overdueCount() ?? 0) > 0 ? 'danger' : 'neutral'"
        [matTooltip]="overdueTip()" (click)="filterToggle.emit('overdueOnly')">{{ 'declaration.merged.overdue' | translate: { n: overdueCount() ?? '—' } }}</g-button>
      <g-button type="outlined" size="sm" shape="pill" icon="history_toggle_off" toggle [pressed]="showObsolete()" [color]="showObsolete() ? 'primary' : 'neutral'"
        [matTooltip]="'declaration.quick.showObsolete' | translate" (click)="filterToggle.emit('showObsolete')">{{ 'declaration.merged.obsolete' | translate }}</g-button>
      <g-button type="outlined" size="sm" shape="pill" icon="undo" toggle [pressed]="onlyReverted()" [color]="onlyReverted() ? 'primary' : 'neutral'"
        (click)="filterToggle.emit('onlyReverted')">{{ 'declaration.quick.onlyCheckinReverted' | translate }}</g-button>
    </div>
  `,
})
export class DeclarationQuickFiltersComponent {
  /** null = chưa có số (đang tải / tải lỗi) ⇒ hiện «—», không hiện 0. */
  readonly overdueCount = input<number | null>(null);
  readonly overdueTip = input('');
  readonly overdueOnly = input(false);
  readonly showObsolete = input(false);
  readonly onlyReverted = input(false);
  readonly filterToggle = output<DeclarationQuickKey>();
}
