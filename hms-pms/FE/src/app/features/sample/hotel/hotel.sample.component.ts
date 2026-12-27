// hotel.sample.component.ts — BẢN MẪU trang «Khách sạn» dạng HỒ SƠ (dev 2026-12-27) + hộp Thêm / Sửa tab dọc. Khối giao diện là khối THẬT ở `main/hotel/parts/`; tệp này chỉ cấp dữ liệu giả và chuyển ca.
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { MatDialog } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent } from '@ui/states';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import type { HotelDTO } from '../../main/hotel/hotel.model';
import { HotelBoardComponent } from '../../main/hotel/parts/hotel-board.component';
import { HOTEL_GROUPS, HotelGroupId } from '../../main/hotel/parts/hotel-groups';
import { HOTEL_SETUP_LINKS } from '../../main/hotel/parts/hotel-setup-links';
import { HotelFormDialogSampleComponent, HotelFormSampleData } from './hotel-form.dialog.sample.component';
import { SAMPLE_BAR, SAMPLE_CASES, SampleCase, caseOf, sampleHotels } from './hotel.sample-data';

@Component({
  selector: 'app-hotel-sample',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, HotelBoardComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './hotel.sample.component.html',
  styleUrl: './hotel.sample.component.scss',
})
export class HotelSampleComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly snack = inject(GSnackbarService);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly bar = SAMPLE_BAR;
  readonly cases = SAMPLE_CASES;
  readonly links = HOTEL_SETUP_LINKS;
  readonly allow = (): boolean => true;
  /** Khách sạn của vai trò đang dùng: xem khách sạn khác thì các nút thiết lập khoá kèm câu nhắc. */
  readonly roleHotelId = 1;

  state: SampleCase = 'one';
  /** `&group=<nhóm>`: hộp Thêm / Sửa mở sẵn nhóm đó. */
  private group: HotelGroupId = 'general';
  hotels: HotelDTO[] = [];
  hotel: HotelDTO | null = null;
  pageActions: HeaderAction[] = [];

  get canEdit(): boolean { return this.state !== 'viewer'; }
  get caseName(): string { return this.cases.find((c) => c.id === this.state)?.name ?? ''; }

  ngOnInit(): void {
    this.destroyRef.onDestroy(() => this.dialog.closeAll());
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((q) => {
      this.state = caseOf(q.get('state'));
      this.group = HOTEL_GROUPS.find((g) => g.id === q.get('group'))?.id ?? 'general';
      this.boot();
    });
  }

  go(state: SampleCase): void { void this.router.navigate([], { relativeTo: this.route, queryParams: { state } }); }

  boot(): void {
    this.dialog.closeAll();
    this.hotels = sampleHotels(this.state);
    this.hotel = (this.state === 'off' ? this.hotels.find((h) => !h.status) : this.hotels[0]) ?? null;
    if (this.hotels.length === 1 && this.hotel) this.hotel = { ...this.hotel, id: this.roleHotelId };
    this.pageActions = [
      { label: this.translate.instant('hotel.modal-create'), icon: 'add', out: true, primary: true, show: this.canEdit, click: () => this.openForm(null) },
      { label: this.translate.instant('hotel.profile.export'), icon: 'file_download', out: true, readSafe: true, click: () => this.notify() },
    ];
    this.cdr.markForCheck();
    if (this.state === 'add') this.openForm(null, this.group);
    if (this.state === 'edit') this.openForm(this.hotel, this.group);
    if (this.state === 'bad') this.openForm(this.hotel, 'company', true);
  }

  pick(id: number): void { this.hotel = this.hotels.find((h) => h.id === id) ?? this.hotel; }

  notify(): void { this.snack.info({ title: this.bar.done }); }

  openForm(hotel: HotelDTO | null, group: HotelGroupId = 'general', broken = false): void {
    const data: HotelFormSampleData = { command: hotel ? { id: hotel.id } : null, hotel, group, broken };
    this.dialog.open(HotelFormDialogSampleComponent, { data, autoFocus: false, disableClose: true, panelClass: 'dialog-2xl' });
  }
}
