// parts/tpfh-room-list.component.ts — CỘT TRÁI: tab dọc loại phòng (kiểu Folio) kèm trạng thái giá giờ của nhóm đối tác đang chọn; đầu cột nhận ô chọn nhóm do màn chiếu vào. KHỐI HIỂN THỊ THUẦN.
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import type { TpfhRoomStatus, TpfhRoomView } from './tpfh-board.model';

/** Màu theo trạng thái. Trạng thái hiện bằng BIỂU TƯỢNG (hình khác nhau, không chỉ màu), câu đầy đủ ở chú giải rê chuột + aria-label. */
const STATUS_TONE: Record<TpfhRoomStatus, string> = {
  ok: 'g-text--success',
  off: 'g-text--muted',
  none: 'g-text--warn',
  gap: 'g-text--warn',
  noTier: 'g-text--warn',
};

const STATUS_ICON: Record<TpfhRoomStatus, string> = {
  ok: 'check_circle',
  off: 'pause_circle',
  none: 'radio_button_unchecked',
  gap: 'warning',
  noTier: 'warning',
};

@Component({
  selector: 'app-tpfh-room-list',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './tpfh-room-list.component.html',
  styleUrl: './tpfh-room-list.component.scss',
  host: { class: 'g-fill' },
})
export class TpfhRoomListComponent {
  readonly rooms = input<readonly TpfhRoomView[]>([]);
  readonly selectedId = input<number | null>(null);
  /** Đang ghi / đang hiện dữ liệu cũ ⇒ khoá các tab (ô chọn nhóm ở đầu cột do màn tự khoá). */
  readonly locked = input(false);
  readonly pick = output<number>();

  readonly statusTone = STATUS_TONE;
  readonly statusIcon = STATUS_ICON;
  /** Số loại phòng đang thuê giờ được (bảng đang áp dụng). */
  readonly priced = computed(() => this.rooms().filter((r) => r.status === 'ok' || r.status === 'gap').length);   // «chưa có mốc» không tính là đã có giá

  /** Phím mũi tên / Home / End chuyển con trỏ giữa các tab; Enter / Space mới mở (đổi loại phòng có thể phải hỏi «Bỏ thay đổi?»). */
  onKeys(event: KeyboardEvent): void {
    const tabs = Array.from((event.currentTarget as HTMLElement).querySelectorAll<HTMLElement>('[role="tab"]'));
    const at = tabs.indexOf(event.target as HTMLElement);
    const next = event.key === 'ArrowDown' || event.key === 'ArrowRight' ? at + 1 : event.key === 'ArrowUp' || event.key === 'ArrowLeft' ? at - 1 : event.key === 'Home' ? 0 : event.key === 'End' ? tabs.length - 1 : null;
    if (at < 0 || next === null) return;
    event.preventDefault();
    tabs[(next + tabs.length) % tabs.length]?.focus();
  }
}
