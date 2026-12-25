// parts/room-plan-hk-quick.component.ts — HÀNG NĂM NÚT ĐỔI NHANH buồng phòng của dòng bảng gọn (dev góp ý #15 mục 4; thứ tự Bẩn · Đang dọn · Sạch · Đã kiểm · Không làm phiền — R-05-03-14):
// mỗi nút icon + tooltip tên + `aria-pressed` (kiểu Material 3: nút viên không viền; ĐANG HIỆN = tô nền «tonal» + chữ đậm — không chỉ màu; có gợn sóng khi bấm), bấm = đổi ngay (cùng bộ xử lý với menu ở ô phòng). Khoá có lý do như nút ở ô phòng.
// CHỈ @Input / @Output. Tooltip đặt ở VỎ `.rp-hkq__cell` (lõi gán `pointer-events: none` cho `[aria-disabled='true']` ⇒ nút khoá không nhận chuột).

import { ChangeDetectionStrategy, Component, EventEmitter, Input, OnChanges, Output, inject } from '@angular/core';
import { MatRippleModule } from '@angular/material/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { HK_STATUS_ICONS } from '../../housekeeping/housekeeping.model';
import type { RoomPlanRoomDTO } from '../room-plan.model';
import { canEditHousekeeping, HK_DISPLAY_BASE, HK_NAME_KEYS, HK_VALUES, type HkEditability } from './room-plan-hk.util';
import { displayPalette } from './room-plan-tones';

/** Một nút (đã dịch). */
interface QuickView { value: number; icon: string; name: string; short: string; tone: string; pressed: boolean; aria: string; }

@Component({
  selector: 'app-room-plan-hk-quick',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [SharedModule, MatRippleModule],
  template: `
    <span class="rp-hkq" role="group" [attr.aria-label]="groupLabel">
      @for (b of buttons; track b.value) {
        <span class="rp-hkq__cell" [class.is-locked]="!canPress" [matTooltip]="lock.ok ? b.name : lockText" #tt="matTooltip">
          <button type="button" class="rp-hkq__btn" matRipple [matRippleDisabled]="!canPress" [class]="'rp-hkq__btn ' + b.tone" [class.is-pressed]="b.pressed" [class.is-locked]="!canPress"
                  [attr.aria-pressed]="b.pressed" [attr.aria-disabled]="canPress ? null : 'true'" [attr.aria-label]="b.aria"
                  (click)="press(b)" (focus)="$any($event.target).matches(':focus-visible') && tt.show()" (blur)="tt.hide()">
            <mat-icon aria-hidden="true" [class.rp-spin]="pending && b.pressed">{{ pending && b.pressed ? 'progress_activity' : b.icon }}</mat-icon>
            <!-- Nhãn NGẮN (ui-review R-08): icon một mình khó đoán trên màn nhỏ / cảm ứng — tên đầy đủ vẫn ở tooltip + aria. -->
            <span class="rp-hkq__short" aria-hidden="true">{{ b.short }}</span>
          </button>
        </span>
      }
    </span>
  `,
  styleUrl: './room-plan-hk-quick.component.scss',
})
export class RoomPlanHkQuickComponent implements OnChanges {
  @Input({ required: true }) room!: RoomPlanRoomDTO;
  @Input() allowed = true;
  @Input() pending = false;
  @Output() readonly pick = new EventEmitter<number>();

  buttons: QuickView[] = [];
  lock: HkEditability = { ok: true, reason: '' };
  lockText = '';
  groupLabel = '';

  private readonly translate = inject(TranslateService);

  /** Đổi phòng / quyền ⇒ tính lại khoá + câu giải thích + nhãn nhóm nút (đọc `room`, `allowed`). Tác dụng phụ: không. */
  ngOnChanges(): void {
    this.lock = canEditHousekeeping(this.room, this.allowed);
    this.lockText = this.lock.ok ? '' : this.translate.instant(`room-plan.hk.lock.${this.lock.reason}`);
    this.groupLabel = this.translate.instant('room-plan.hk.quickLabel', { room: this.room.code });
    this.buttons = HK_VALUES.map((value) => {
      const name = this.translate.instant(`room-plan.tile.${HK_NAME_KEYS[value]}`);
      const short = this.translate.instant(`room-plan.hk.short.${HK_NAME_KEYS[value]}`);
      const pressed = value === this.room.housekeepingStatus;
      return {
        value, icon: HK_STATUS_ICONS[value], name, short, pressed, tone: `rp-tone--${displayPalette(HK_DISPLAY_BASE + value)}`,
        aria: this.lock.ok ? this.translate.instant('room-plan.hk.quickAria', { room: this.room.code, status: name }) : `${name}. ${this.lockText}`,
      };
    });
  }

  /** Bấm khi sửa được và không đang ghi; đúng giá trị hiện có thì trang báo «Không có thay đổi». */
  get canPress(): boolean {
    return this.lock.ok && !this.pending;
  }

  /**
   * Hàm làm gì: bấm một nút ⇒ phát giá trị (khoá ⇒ không làm gì; lý do ở tooltip / aria).
   * @param b nút. Tác dụng phụ: phát `pick`.
   */
  press(b: QuickView): void {
    if (this.canPress) this.pick.emit(b.value);
  }
}
