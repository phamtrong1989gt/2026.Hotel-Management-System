// parts/tpel-room-list.component.ts — CỘT TRÁI: tab dọc loại phòng (cùng kiểu màn «Giá theo giờ»): tên + biểu tượng trạng thái, số mốc đến sớm / về muộn ở chú giải; đầu cột nhận ô chọn nhóm. KHỐI HIỂN THỊ THUẦN.
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import type { TpelRoomStatus, TpelRoomView } from './tpel-board.model';

/** Màu biểu tượng theo trạng thái. */
const STATUS_TONE: Record<TpelRoomStatus, string> = {
  ok: 'g-text--success',
  off: 'g-text--muted',
  none: 'g-text--warn',
  gap: 'g-text--warn',
};

/** Biểu tượng theo trạng thái — tab chỉ để tên loại phòng, câu đầy đủ (kèm số mốc) hiện ở chú giải (cùng kiểu màn «Giá theo giờ»). */
const STATUS_ICON: Record<TpelRoomStatus, string> = {
  ok: 'check_circle',
  off: 'pause_circle',
  none: 'radio_button_unchecked',
  gap: 'warning',
};

@Component({
  selector: 'app-tpel-room-list',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './tpel-room-list.component.html',
  styleUrl: './tpel-room-list.component.scss',
  host: { class: 'g-fill' },
})
export class TpelRoomListComponent {
  readonly rooms = input<readonly TpelRoomView[]>([]);
  readonly selectedId = input<number | null>(null);
  /** Đang ghi / đang hiện dữ liệu cũ ⇒ khoá các tab (ô chọn nhóm ở đầu cột do màn tự khoá). */
  readonly locked = input(false);
  readonly pick = output<number>();

  readonly statusTone = STATUS_TONE;
  readonly statusIcon = STATUS_ICON;
  /** Số loại phòng đang thu được phụ phí (có bảng đang áp dụng). */
  readonly priced = computed(() => this.rooms().filter((r) => r.status === 'ok' || r.status === 'gap').length);

  /** Phím mũi tên / Home / End chuyển con trỏ giữa các tab; Enter / Space mới mở (đổi loại phòng có thể phải hỏi «Bỏ thay đổi?»). */
  onKeys(event: KeyboardEvent): void {
    const tabs = Array.from((event.currentTarget as HTMLElement).querySelectorAll<HTMLElement>('[role="tab"]'));
    const at = tabs.indexOf(event.target as HTMLElement);
    const next = event.key === 'ArrowDown' ? at + 1 : event.key === 'ArrowUp' ? at - 1 : event.key === 'Home' ? 0 : event.key === 'End' ? tabs.length - 1 : null;
    if (at < 0 || next === null) return;
    event.preventDefault();
    tabs[(next + tabs.length) % tabs.length]?.focus();
  }
}
