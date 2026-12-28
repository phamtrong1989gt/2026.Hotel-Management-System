// parts/hotel-side-tabs.component.ts — TAB DỌC kiểu Folio dùng ở hai chỗ của module Khách sạn: cột chọn khách sạn (trang hồ sơ) và cột nhóm ô (hộp Thêm / Sửa). KHỐI HIỂN THỊ THUẦN.
import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { BreakpointObserver } from '@angular/cdk/layout';
import { toSignal } from '@angular/core/rxjs-interop';
import { map } from 'rxjs';
import { SharedModule } from '@ui/shared.module';

/** Bề rộng mà tab xếp thành hàng ngang — PHẢI khớp `@media` ở hotel-side-tabs.component.scss. */
const NARROW_QUERY = '(max-width: 960px)';

/** Một tab. Chữ đã dịch sẵn (nơi chứa dựng lại khi đổi ngôn ngữ). */
export interface HotelSideTab {
  id: string;
  label: string;
  /** Dòng phụ nhỏ dưới tên (mã khách sạn). */
  sub?: string;
  icon?: string;
  /** Dấu cuối tab: biểu tượng + tông + câu đọc (chú giải rê chuột, trình đọc màn hình). */
  mark?: { icon: string; tone: 'warn' | 'error' | 'muted'; text: string };
  /** Tab mờ (khách sạn đã ngừng sử dụng). */
  muted?: boolean;
  /** Id khối nội dung mà tab điều khiển. */
  controls: string;
}

@Component({
  selector: 'app-hotel-side-tabs',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './hotel-side-tabs.component.html',
  styleUrl: './hotel-side-tabs.component.scss',
})
export class HotelSideTabsComponent {
  readonly tabs = input<readonly HotelSideTab[]>([]);
  readonly selectedId = input<string | null>(null);
  /** Tên nhóm tab cho trình đọc màn hình (đã dịch). */
  readonly label = input('');
  readonly pick = output<string>();

  /** Màn hẹp: tab đang nằm ngang ⇒ báo đúng hướng cho trình đọc màn hình. */
  readonly narrow = toSignal(inject(BreakpointObserver).observe(NARROW_QUERY).pipe(map((s) => s.matches)), { initialValue: false });

  /** Phím mũi tên / Home / End chuyển con trỏ giữa các tab; Enter / Space mới mở. */
  onKeys(event: KeyboardEvent): void {
    const tabs = Array.from((event.currentTarget as HTMLElement).querySelectorAll<HTMLElement>('[role="tab"]'));
    const at = tabs.indexOf(event.target as HTMLElement);
    const next = event.key === 'ArrowDown' || event.key === 'ArrowRight' ? at + 1 : event.key === 'ArrowUp' || event.key === 'ArrowLeft' ? at - 1 : event.key === 'Home' ? 0 : event.key === 'End' ? tabs.length - 1 : null;
    if (at < 0 || next === null) return;
    event.preventDefault();
    tabs[(next + tabs.length) % tabs.length]?.focus();
  }
}
