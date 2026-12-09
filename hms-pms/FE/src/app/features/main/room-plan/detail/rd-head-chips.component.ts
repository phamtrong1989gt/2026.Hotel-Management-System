// detail/rd-head-chips.component.ts — NHÃN TRẠNG THÁI ở đầu hộp «Chi tiết phòng» (khe [title-suffix] của g-dialog-header) và ở dải của hộp «Cập nhật buồng phòng»: pill trạng thái hiển thị + «Đến hôm nay».
// Pill dùng ĐÚNG tông + icon của ô phòng trên Sơ đồ phòng (bấm ô xanh dương ⇒ hộp cũng xanh dương). Chỉ Input.
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { ROOM_PLAN_DISPLAY_KEYS } from '../room-plan.model';
import type { RoomPlanRoomDetailDTO } from '../room-plan.model';
import { displayTone } from '../room-plan.util';
import { displayPalette } from '../parts/room-plan-tones';

@Component({
  selector: 'app-rd-head-chips',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let s = status();
    <span [class]="'rp-chip rp-tone--' + s.tone"><mat-icon aria-hidden="true">{{ s.icon }}</mat-icon>{{ s.key | translate }}</span>
    @if (room().arrivalToday) {
      <span class="g-badge g-badge--info"><mat-icon aria-hidden="true">login</mat-icon>{{ 'room-plan.arrivalToday' | translate }}</span>
    }
  `,
  styleUrl: './rd-head-chips.component.scss',
})
export class RdHeadChipsComponent {
  readonly room = input.required<Pick<RoomPlanRoomDetailDTO, 'displayStatus' | 'arrivalToday'>>();

  /** Hàm làm gì: tông, icon và khoá chữ của trạng thái hiển thị (cùng bảng với ô phòng). */
  readonly status = computed(() => {
    const display = this.room().displayStatus;
    return { tone: displayPalette(display), icon: displayTone(display).icon, key: `room-plan.display.${ROOM_PLAN_DISPLAY_KEYS[display] ?? 'unknown'}` };
  });
}
