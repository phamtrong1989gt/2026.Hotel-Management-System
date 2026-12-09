// parts/rsv-create-box.component.ts — HỘP «Tạo đơn đặt phòng» (M5, dialog-2xl) VẼ TRÊN KHUNG THẬT `create/reservation-create-form.component.html`: lưới hai cột .g-sidebar, khối .g-card.g-fg, thứ tự Tab = thứ tự mắt đọc.
// ĐỔI để «Tóm tắt đơn» vào khung 1366×768: khối «Thời gian lưu trú» và khối «Đối tác và nguồn đặt» mỗi khối một hàng 4 ô, chung khuôn cột (số đêm lên đầu khối) · Ghi chú không tiêu đề khối · Điện thoại | Email một hàng · cột phải xếp sát hơn · Tóm tắt gọn một dòng «phòng · khách». Dev 2026-12-08: 3 công tắc
// «Có bữa sáng» · «Khách đoàn» · «Tạm giữ phòng» (kèm ô phụ thuộc đứng cạnh) ở ĐẦU khối «Chọn phòng»; khối dưới còn Ghi chú.
// Luật ô = validator + hàm lỗi THẬT (reservation.create.util); lỗi hiện trên ô do lõi. Không API: ô Nhóm đối tác / Đối tác dùng ct-field select tĩnh (màn thật là ct-select-for-api).
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, ElementRef, OnDestroy, OnInit, inject } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { ControlOptions } from '@core/models/app.model';
import { AppCommonService } from '@core/services/app.common.service';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { moneyText } from '../../../main/reservation/reservation.list.util';
import { systemDayText } from '../../../main/reservation/reservation.detail.util';
import { CREATE_COLUMN_WIDTHS, availableView, createFieldError, depositRefShown, ordererEmailIssue, ordererPhoneIssue, rowCountOverIssue, withDisabled } from '../../../main/reservation/reservation.create.util';
import { BOOKING_SOURCES, DEPOSIT_SERVICES, PARTNERS, PARTNER_GROUPS, PAYMENT_TYPES, ROOM_TYPES, ROOM_TYPES_MANY, ROOM_TYPES_WARN, SERVER_ERROR, SYSTEM_DATE, addDays } from '../reservation.sample-data';
import type { SampleRoomType } from '../reservation.sample-data';
import type { SampleNav } from '../reservation-sample.nav';
import { RsvSampleBarComponent } from './rsv-sample-bar.component';

export interface RsvCreateBoxData { nav: SampleNav; state: string }
interface RoomRow extends SampleRoomType { form: FormGroup; options: Record<string, ControlOptions> }

const day = (iso: string): Date => new Date(+iso.slice(0, 4), +iso.slice(5, 7) - 1, +iso.slice(8, 10));

@Component({
  selector: 'app-rsv-create-box',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, RsvSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-create-box.component.html',
  styleUrl: './rsv-create-box.component.scss',
})
export class RsvCreateBoxComponent implements OnInit, OnDestroy {
  private readonly fb = inject(FormBuilder);
  private readonly appCommon = inject(AppCommonService);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly ref = inject<MatDialogRef<RsvCreateBoxComponent>>(MatDialogRef);
  readonly data = inject<RsvCreateBoxData>(MAT_DIALOG_DATA);

  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  rows: RoomRow[] = [];
  columns: SimpleTableColumn<RoomRow>[] = [];
  phase: 'ready' | 'loading' | 'error' = 'ready';
  canCreate = true;
  saving: 'open' | 'close' | null = null;
  needRoomAlert = false;
  /** Các tình huống của máy chủ / cấu hình (ca chụp): lỗi không gắn ô ở chân hộp · thiếu ngày hệ thống · chưa gán dịch vụ Tiền phòng · trần số phòng mỗi đơn · hồ sơ khách đang gắn · cảnh báo SĐT. */
  footerNote = '';
  noSystemDate = false;
  noBinding = false;
  roomLimit = 100;
  linkedCustomer: string | null = null;
  phoneWarning: string | null = null;
  private subs: Subscription[] = [];

  readonly rentalOptions = [{ id: 0, name: this.translate.instant('reservation.rental.day') }, { id: 1, name: this.translate.instant('reservation.rental.hour') }];
  readonly rentalIcons: Record<number, string> = { 0: 'calendar_month', 1: 'schedule' };
  readonly groups = PARTNER_GROUPS;
  readonly partners = PARTNERS;
  readonly sources = BOOKING_SOURCES;
  readonly payments = PAYMENT_TYPES;
  readonly depositServices = DEPOSIT_SERVICES;
  readonly money = moneyText;
  readonly minCheckIn = day(SYSTEM_DATE);
  readonly closeFn = (): void => this.ref.close();
  readonly trackRoom = (_i: number, row: RoomRow): number => row.roomTypeId;

  get systemDayBadge(): string | null { return systemDayText(SYSTEM_DATE, (i) => this.translate.instant(`reservation.grid.dow.${i}`)); }

  ngOnInit(): void {
    const state = this.data.state;
    this.phase = state === 'loading' ? 'loading' : state === 'error' ? 'error' : 'ready';
    this.canCreate = state !== 'locked';
    this.footerNote = state === 'loi-may-chu' ? SERVER_ERROR : '';
    this.noSystemDate = state === 'thieu-ngay-ht';
    this.noBinding = state === 'canh-bao';
    this.roomLimit = state === 'canh-bao' ? 2 : 100;
    this.linkedCustomer = state === 'doan' ? 'Lê Hoàng Long' : null;
    this.build(state);
  }

  get tooManyRooms(): boolean { return this.summary.rooms > this.roomLimit; }
  unlinkCustomer(): void { this.linkedCustomer = null; this.cdr.markForCheck(); }
  /** Giá đang áp cho dòng: giá tay thay giá bảng giá. */
  priceOf(r: RoomRow): number | null { return r.manual ? r.manual.price : r.price; }

  ngOnDestroy(): void { this.subs.forEach((s) => s.unsubscribe()); }

  private build(state: string): void {
    const noGroup = state === 'chua-nhom';   // khách sạn không có đối tác mặc định
    const fresh = state === 'moi' || noGroup;
    const bad = state === 'loi';
    const group = state === 'doan';
    const hour = state === 'theo-gio';
    const warn = state === 'canh-bao';
    this.form = this.fb.group({
      rentalType: [hour ? 1 : 0], stayFrom: [day(SYSTEM_DATE), Validators.required], timeIn: ['14:00', Validators.required],
      stayTo: [day(addDays(SYSTEM_DATE, group ? 4 : 2)), Validators.required], timeOut: ['12:00', Validators.required], stayHours: [3],
      partnerGroupId: [noGroup ? null : fresh ? 1 : group ? 3 : 2, Validators.required], partnerId: [noGroup ? null : fresh ? 1 : group ? 4 : 2, Validators.required],   // mở mới: điền sẵn «Khách lẻ» như màn thật
      bookingStatusId: [fresh ? null : 3], onlineCode: [fresh || group ? '' : 'BDC-88213456'],
      isBreakfast: [!fresh], isVisitors: [group], isHold: [group], holdUntil: [group ? day(addDays(SYSTEM_DATE, 0)) : null],
      bookingName: [group ? 'Đoàn Công ty Hoa Sen' : ''], note: [group ? 'Xe đến lúc 15:30, cần giữ hành lý và xếp phòng cùng tầng.' : ''],
      ordererFullName: [fresh || bad ? '' : group ? 'Lê Hoàng Long' : 'Trần Thị Bích', [Validators.required, (c: AbstractControl) => ((c.value ?? '').trim() ? null : createFieldError('name', 'required'))]],
      ordererPhone: [fresh || bad ? '' : warn ? '0987 11' : '0987 111 222', (c: AbstractControl) => ordererPhoneIssue(c.value, this.form?.get('ordererEmail')?.value)],
      ordererEmail: [fresh || bad ? '' : 'bich.tran@vidu.vn', (c: AbstractControl) => ordererEmailIssue(c.value, this.form?.get('ordererPhone')?.value)],
      paymentId: [fresh ? 1 : bad ? null : 1, Validators.required],
      depositAmount: [fresh || bad ? null : group ? 20000000 : 500000], depositServiceId: [fresh || bad ? null : group ? 2 : 1], depositPaymentRef: [group ? 'CK-0112-88213' : ''],
    });
    this.options = this.appCommon.getAllControlOptions(this.form, 'reservation.form');
    if (warn) this.phoneWarning = this.translate.instant('reservation.create.phoneWarn', { n: 6 });
    this.lockPartner();
    this.subs.push(this.form.get('partnerGroupId')!.valueChanges.subscribe(() => { this.form.get('partnerId')!.setValue(null); this.lockPartner(); }));
    this.subs.push(this.form.get('ordererPhone')!.valueChanges.subscribe(() => this.form.get('ordererEmail')!.updateValueAndValidity({ emitEvent: false })));
    this.subs.push(this.form.get('ordererEmail')!.valueChanges.subscribe(() => this.form.get('ordererPhone')!.updateValueAndValidity({ emitEvent: false })));

    // Ca đoàn: thêm một dòng giá tay và một dòng giá «từ x» để thấy chỗ đứng của chúng.
    const types = state === 'doan' ? ROOM_TYPES_MANY.map((r) => (r.roomTypeId === 2 ? { ...r, manual: { price: 600000, reason: 'Giá hợp đồng đoàn' } } : r.roomTypeId === 4 ? { ...r, from: true } : r)) : warn ? ROOM_TYPES_WARN : ROOM_TYPES;
    const picked: Record<number, [number, number]> = fresh ? {} : bad ? { 3: [3, 6] } : group ? { 2: [8, 16], 4: [4, 8], 6: [2, 4] } : warn ? { 1: [2, 4], 4: [1, 2] } : { 2: [2, 4], 4: [1, 2] };
    this.rows = types.map((type) => this.row(type, picked[type.roomTypeId] ?? [0, 0]));
    this.columns = [
      { key: 'name', label: 'reservation.create.col.roomType', ellipsis: true, cellTone: this.tone },
      { key: 'available', label: 'reservation.create.col.available', type: 'number', width: CREATE_COLUMN_WIDTHS.available, value: (r) => r.available, cellTone: this.tone },
      { key: 'price', label: hour ? 'reservation.create.col.priceHour' : 'reservation.create.col.price', type: 'number', width: CREATE_COLUMN_WIDTHS.price, cellTone: this.tone },
      { key: 'count', label: 'reservation.create.col.count', type: 'number', align: 'start', width: '9rem', cellTone: this.tone },
      { key: 'guests', label: 'reservation.create.col.guests', type: 'number', align: 'center', width: '9rem', cellTone: this.tone },
    ];
    if (bad) {
      this.needRoomAlert = true;
      setTimeout(() => { this.form.markAllAsTouched(); this.rows.forEach((r) => r.form.markAllAsTouched()); this.cdr.detectChanges(); }, 0);
    }
  }

  private readonly tone = (_v: unknown, r: RoomRow): 'primary' | 'muted' | null => (this.count(r) > 0 ? 'primary' : r.available <= 0 ? 'muted' : null);

  private row(type: SampleRoomType, [count, guests]: [number, number]): RoomRow {
    const form = this.fb.group({ count: [count, (c: AbstractControl) => rowCountOverIssue(c.value, type.available)], guests: [guests] });
    const options = this.appCommon.getAllControlOptions(form, 'reservation');
    for (const name of ['count', 'guests']) { options[name].label = ''; options[name].min = 0; }
    options['guests'].disabled = count === 0;
    this.subs.push(form.get('count')!.valueChanges.subscribe((v) => {
      const n = Number(v) || 0;
      form.get('guests')!.setValue(n * Math.min(2, type.capacity), { emitEvent: false });
      const row = this.rows.find((r) => r.roomTypeId === type.roomTypeId);
      if (row) row.options = { ...row.options, guests: withDisabled(row.options['guests'], n === 0) };
      this.columns = [...this.columns];
    }));
    return { ...type, form, options };
  }

  /** Chưa chọn nhóm đối tác ⇒ khoá ô Đối tác (đổi tham chiếu options để control lõi nhận). */
  private lockPartner(): void {
    const locked = !this.form.get('partnerGroupId')!.value;
    const partner = this.form.get('partnerId')!;
    if (locked) partner.disable({ emitEvent: false }); else partner.enable({ emitEvent: false });
    this.options = { ...this.options, partnerId: withDisabled(this.options['partnerId'], locked) };
  }

  /** Mã tham chiếu chỉ hiện khi dịch vụ cọc đòi mã — cùng hàm thuần của màn thật. */
  get refShown(): boolean { return depositRefShown(DEPOSIT_SERVICES, this.form.get('depositServiceId')!.value); }
  /** Có gõ tên người đặt ⇒ gợi ý «Khách có hồ sơ» ở đầu khối (giả: một hồ sơ khớp). */
  get customerHits(): number { return this.canCreate && String(this.form.get('ordererFullName')!.value ?? '').trim() ? 1 : 0; }

  get isHour(): boolean { return this.form.get('rentalType')!.value === 1; }
  get hasGroup(): boolean { return !!this.form.get('partnerGroupId')!.value; }
  get nights(): number {
    const from = this.form.get('stayFrom')!.value as Date | null;
    const to = this.form.get('stayTo')!.value as Date | null;
    return from && to ? Math.max(0, Math.round((to.getTime() - from.getTime()) / 86_400_000)) : 0;
  }
  get lengthText(): string { return this.isHour ? '' : this.translate.instant('reservation.create.nights', { n: this.nights }); }
  get hourOut(): string {
    const h = Number(this.form.get('stayHours')!.value) || 0;
    const [hh, mm] = String(this.form.get('timeIn')!.value || '14:00').split(':').map(Number);
    return this.translate.instant('reservation.create.checkOutAt', { t: `${String((hh + h) % 24).padStart(2, '0')}:${String(mm).padStart(2, '0')}` });
  }
  get stockTotal(): number { return this.rows.reduce((a, r) => a + Math.max(0, r.available), 0); }
  get missingPrices(): number { return this.rows.filter((r) => r.price === null).length; }
  count(r: RoomRow): number { return Number(r.form?.get('count')?.value) || 0; }
  guestsOf(r: RoomRow): number { return Number(r.form.get('guests')?.value) || 0; }
  overCapacity(r: RoomRow): boolean { return this.count(r) > 0 && this.guestsOf(r) > r.capacity * this.count(r); }
  /** Trần nút + = số còn trống thật (số đang chọn vượt trần thì giữ để ô báo lỗi). */
  maxCount(r: RoomRow): number { return Math.max(this.count(r), r.available, 0); }
  stock(r: RoomRow) { return availableView(r.available, r.total); }
  percent(r: RoomRow): number { return r.total ? Math.round((Math.max(0, r.available) / r.total) * 100) : 0; }

  get summary(): { stay: string; rooms: number; guests: number; total: number | null } {
    const rooms = this.rows.reduce((a, r) => a + this.count(r), 0);
    const guests = this.rows.reduce((a, r) => a + (this.count(r) ? this.guestsOf(r) : 0), 0);
    const chosen = this.rows.filter((r) => this.count(r) > 0);
    const total = !rooms || this.isHour || chosen.some((r) => this.priceOf(r) === null) ? null : chosen.reduce((a, r) => a + this.count(r) * (this.priceOf(r) ?? 0) * this.nights, 0);
    const fmt = (d: Date | null): string => (d ? `${String(d.getDate()).padStart(2, '0')}/${String(d.getMonth() + 1).padStart(2, '0')}` : '—');
    const stay = this.isHour
      ? `${fmt(this.form.get('stayFrom')!.value)} ${this.form.get('timeIn')!.value} · ${this.translate.instant('reservation.create.hours', { n: this.form.get('stayHours')!.value })}`
      : `${fmt(this.form.get('stayFrom')!.value)} → ${fmt(this.form.get('stayTo')!.value)} · ${this.lengthText}`;
    return { stay, rooms, guests, total };
  }
  get deposit(): { amount: number; remaining: number | null } | null {
    const amount = Number(this.form.get('depositAmount')!.value) || 0;
    if (amount <= 0) return null;
    const total = this.summary.total;
    return { amount, remaining: total === null ? null : total - amount };
  }

  /** Bấm Đặt phòng: lỗi hiện trên ô (lõi), nhảy tới ô sai đầu tiên theo thứ tự đọc; hợp lệ ⇒ quay nút rồi đóng (giả). */
  save(open: boolean): void {
    this.form.markAllAsTouched();
    this.rows.forEach((r) => r.form.markAllAsTouched());
    this.needRoomAlert = this.summary.rooms === 0;
    if (this.form.invalid || this.rows.some((r) => r.form.invalid) || this.needRoomAlert) {
      void focusFirstInvalid(this.host.nativeElement);
      return;
    }
    this.saving = open ? 'open' : 'close';
    setTimeout(() => this.ref.close(), 700);
  }

  retry(): void { this.phase = 'ready'; this.cdr.markForCheck(); }
}
