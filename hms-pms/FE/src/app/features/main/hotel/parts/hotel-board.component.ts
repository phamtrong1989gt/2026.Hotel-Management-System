// parts/hotel-board.component.ts — THÂN trang Khách sạn: một khách sạn thì hồ sơ chiếm cả trang; từ hai khách sạn mới có cột tab dọc bên trái để chọn. KHỐI HIỂN THỊ THUẦN.
import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslateService } from '@ngx-translate/core';
import { SharedModule } from '@ui/shared.module';
import type { HotelDTO } from '../hotel.model';
import type { HotelGroupId } from './hotel-groups';
import { HotelProfileComponent } from './hotel-profile.component';
import type { HotelSetupLink } from './hotel-setup-links';
import { HotelSideTab, HotelSideTabsComponent } from './hotel-side-tabs.component';

@Component({
  selector: 'app-hotel-board',
  standalone: true,
  imports: [SharedModule, HotelProfileComponent, HotelSideTabsComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './hotel-board.component.html',
  styleUrl: './hotel-board.component.scss',
})
export class HotelBoardComponent {
  private readonly translate = inject(TranslateService);
  private readonly lang = toSignal(this.translate.onLangChange);

  readonly hotels = input.required<readonly HotelDTO[]>();
  /** Khách sạn đang xem; `null` = đang nạp. */
  readonly hotel = input.required<HotelDTO | null>();
  readonly logoPending = input(false);
  readonly canEdit = input(false);
  readonly canHistory = input(false);
  readonly links = input<readonly HotelSetupLink[]>([]);
  readonly otherRole = input(false);

  readonly pick = output<number>();
  readonly edit = output<HotelGroupId>();
  readonly history = output<void>();
  readonly openLink = output<HotelSetupLink>();

  readonly tabs = computed<HotelSideTab[]>(() => {
    this.lang();
    return this.hotels().map((h) => ({
      id: String(h.id),
      label: h.name,
      sub: h.code,
      controls: 'hotel-profile',
      muted: !h.status,
      mark: h.status ? undefined : { icon: 'block', tone: 'muted', text: this.translate.instant('hotel.chipOff') as string },
    }));
  });

  readonly selectedId = computed(() => String(this.hotel()?.id ?? ''));

  /** Chọn khách sạn khác ở cột trái: phát mã số để trang nạp bản chi tiết. */
  onPick(id: string): void { this.pick.emit(Number(id)); }
}
