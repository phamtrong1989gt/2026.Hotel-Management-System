// parts/room-plan-hk-button.component.ts — NÚT «BUỒNG PHÒNG» nhỏ trong ô phòng (Lịch: cuối ô «Phòng» · Bảng phòng: góc ô phòng) + menu năm trạng thái (dev góp ý #15 «cho phòng có thể sửa trạng thái buồng phòng»).
// Chỉ HIỂN THỊ + phát sự kiện: `pick` (đổi ngay sang giá trị chọn — trang ghi LẠC QUAN) · `edit` («Sửa kèm ghi chú…» mở hộp). Khoá có LÝ DO (không quyền / ngoài tập cho thuê): nút vẫn tab tới được
// (`aria-disabled`, không dùng `disabled`) để tooltip + trình đọc màn hình nói lý do. Đang ghi ⇒ icon xoay thay icon cũ, cùng cỡ (không dời bố cục — #16). Menu = MatMenu lõi `g-action-menu` (`aria-haspopup="menu"`).

import { ChangeDetectionStrategy, Component, EventEmitter, Input, OnChanges, Output, inject } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import { HK_STATUS_ICONS } from '../../housekeeping/housekeeping.model';
import type { RoomPlanRoomDTO } from '../room-plan.model';
import { canEditHousekeeping, HK_DISPLAY_BASE, HK_NAME_KEYS, HK_VALUES, type HkEditability } from './room-plan-hk.util';
import { displayPalette } from './room-plan-tones';

/** Một dòng của menu (đã dịch). */
interface HkMenuRow { value: number; icon: string; name: string; current: boolean; tone: string; }

@Component({
  selector: 'app-room-plan-hk-button',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [SharedModule],
  templateUrl: './room-plan-hk-button.component.html',
  styleUrl: './room-plan-hk-button.component.scss',
})
export class RoomPlanHkButtonComponent implements OnChanges {
  @Input({ required: true }) room!: RoomPlanRoomDTO;
  /** Có quyền `Housekeeping/Update`. */
  @Input() allowed = true;
  /** Đang ghi (lạc quan) ⇒ icon xoay, khoá nút. */
  @Input() pending = false;

  /** Chọn một trạng thái trong menu (giá trị 0–4; đúng giá trị hiện có ⇒ trang báo «Không có thay đổi»). */
  @Output() readonly pick = new EventEmitter<number>();
  /** «Sửa kèm ghi chú…». */
  @Output() readonly edit = new EventEmitter<void>();

  lock: HkEditability = { ok: true, reason: '' };
  rows: HkMenuRow[] = [];
  icon = '';
  tone = '';
  tip = '';
  aria = '';
  menuLabel = '';

  private readonly translate = inject(TranslateService);

  /** Đổi phòng / quyền ⇒ tính lại khoá, câu giải thích khoá, nhãn nút (đọc `room`, `allowed`, `pending`). Tác dụng phụ: không. */
  ngOnChanges(): void {
    const hk = this.room.housekeepingStatus;
    const name = this.nameOf(hk);
    this.lock = canEditHousekeeping(this.room, this.allowed);
    // Thiếu quyền ⇒ icon KHOÁ (thấy ngay vì sao nút không bấm được, kể cả trên cảm ứng — ui-review R-18); các khoá khác giữ icon buồng phòng + tooltip lý do.
    this.icon = this.lock.reason === 'noPermission' ? 'lock' : (HK_STATUS_ICONS[hk] ?? 'cleaning_services');
    this.tone = `rp-tone--${displayPalette(HK_DISPLAY_BASE + hk)}`;
    this.rows = HK_VALUES.map((value) => ({ value, icon: HK_STATUS_ICONS[value], name: this.nameOf(value), current: value === hk, tone: `rp-tone--${displayPalette(HK_DISPLAY_BASE + value)}` }));
    this.menuLabel = this.translate.instant('room-plan.hk.menuLabel', { room: this.room.code });
    if (this.pending) {
      this.tip = this.translate.instant('room-plan.hk.saving');
      this.aria = this.translate.instant('room-plan.hk.savingAria', { room: this.room.code, status: name });
    } else if (!this.lock.ok) {
      this.tip = this.translate.instant(`room-plan.hk.lock.${this.lock.reason}`);
      this.aria = this.translate.instant('room-plan.hk.lockedAria', { room: this.room.code, status: name, reason: this.tip });
    } else {
      this.tip = this.translate.instant('room-plan.hk.buttonTip', { status: name });
      this.aria = this.translate.instant('room-plan.hk.buttonAria', { room: this.room.code, status: name });
    }
  }

  /** Mở menu chỉ khi sửa được và không đang ghi. */
  get canOpen(): boolean {
    return this.lock.ok && !this.pending;
  }

  /**
   * Hàm làm gì: tên trạng thái buồng phòng đã dịch.
   * @param hk 0–4. @returns tên. Tác dụng phụ: không.
   */
  private nameOf(hk: number): string {
    return this.translate.instant(`room-plan.tile.${HK_NAME_KEYS[hk] ?? 'dirty'}`);
  }
}
