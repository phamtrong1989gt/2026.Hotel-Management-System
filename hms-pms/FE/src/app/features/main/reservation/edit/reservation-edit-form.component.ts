// edit/reservation-edit-form.component.ts — F-06-04 «Sửa thông tin đơn» (khối I, II) + «Xác nhận đặt phòng» (M6, khi IsHold). Dev chốt 2026-12-03 (nhóm B, ui-review-ve-tinh-B.md mục 1; decisions #93):
// hộp RIÊNG dialog-xl theo khuôn `.g-sidebar` của Tạo đơn (D1) — dải ngữ cảnh P1 · khối 1 Nguồn đặt phòng · khối 3 Tùy chọn thêm (trái) · khối 2 Người đặt (phải, thứ tự Tab như Tạo đơn).
// Điện thoại / Email CHỈ kiểm định dạng khi ô ĐỔI (R-06-04-6, E1); trống cả hai khi bản đọc có ⇒ lỗi trên CẢ HAI ô (#115 — luật «một trong hai»); chỉ có điện thoại ⇒ cảnh báo mềm trên ô Email (E4).
// Lỗi đỏ dưới ĐÚNG ô (validator mang câu); nút không khoá vì lỗi — bấm ⇒ hiện lỗi + đặt con trỏ ô lỗi đầu (P5). Nạp đơn MỚI NHẤT + ngữ cảnh TRƯỚC (lessons #27); gửi ĐỦ mọi ô (lessons #13)
// kèm ExpectedStatus + ExpectedUpdatedDate NGUYÊN VĂN (R-06-04-7). ERR-STATE ⇒ Tải lại: ô đã sửa giữ, ô chưa chạm lấy bản đọc lại (lessons #20). RequestId theo ý định (lessons #22).
// ĐỢT 3 UI (decisions #124 — bản mẫu dev chốt 2026-12-09, ui-design «v3-Đ3»; thay bố cục khối 1 / 2 / 3 ở trên): dải ô đầu hộp (Trạng thái · Hình thức thuê · Lưu trú · Giữ phòng đến khi quá hạn)
// + badge «Ngày HT»; thẻ «Đối tác và nguồn đặt» có Nhóm đối tác / Đối tác KHOÁ (Đ3-1 — form riêng, không gửi đi); «Tên đặt phòng» dưới công tắc «Khách đoàn» (Đ3-2).
// SỬA SAU RÀ ĐỘC LẬP #125: nạp LẠI (sau Lưu không đóng / Xác nhận đặt phòng / «Tải lại») GIỮ thân + ô đang sống (khung xương chỉ ở lượt đầu; mờ nhẹ theo `reloadView`; nút ghi khoá bằng `reloading`);
// mỗi lượt nạp xoá dải báo cũ; khoá ô theo bản đọc CẢ HAI chiều (chỉ xem ⇄ sửa được) ở control VÀ options (`withDisabled` của reservation.ui.util.ts); lỗi nạp lại không xoá thân.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { Subject, catchError, debounceTime, distinctUntilChanged, forkJoin, map, of, switchMap } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { GColorSwatchesComponent } from '@ui/pickers/g-color-swatches/g-color-swatches.component';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { ReservationDetailDTO } from '../reservation.model';
import { ReservationFormContextDTO, ReservationSaveResultDTO } from '../reservation.command.model';
import { RESERVATION_NOTE_MAX } from '../reservation.edit.model';
import { buildConfirmHold, buildUpdate, canConfirmHold, clean, mergeReloaded } from '../reservation.edit.util';
import { stampToDate, toStamp } from '../reservation.form.util';
import { TimeMarks, liveBusinessNow, receiveMarks } from '../time-marks.util';
import { CreateCustomerOption, customerFill, customerKey } from '../reservation.create.util';
import { contactCleared, contactFieldError, legacyColorText, phoneOnly } from '../reservation.satellite.util';
import { ReservationService } from '../reservation.service';
import { ReservationWriteBase, ReservationWriteData } from '../reservation.write-base';
import { ReloadView, ReservationChoice, ReservationUnsubscribe, reloadView, watchControls, withCurrentChoice, withDisabled } from '../reservation.ui.util';
import { BAND_FORMAT, ReservationContextBandComponent } from '../context-band/reservation-context-band.component';
import { type BandCell, bandCell } from '../reservation.band.util';
import { systemDayText } from '../reservation.detail.util';
import { LoadGate, takeReady } from '../../../shared/stable-load.util';

export interface ReservationEditData extends ReservationWriteData {
  id: number;
}

/** Các ô của form sửa đơn — thứ tự = thứ tự trên màn (cột trái: nguồn đặt → công tắc → Tên đặt phòng → tạm giữ → màu → ghi chú; cột phải: Họ tên → Điện thoại → Email → Thanh toán). */
const EDIT_FIELDS = ['bookingStatusId', 'onlineCode', 'isBreakfast', 'autoMoveToMain', 'isVisitors', 'bookingName', 'holdUntil', 'colorVisitors', 'note', 'ordererFullName', 'ordererPhone', 'ordererEmail', 'paymentId', 'ordererCustomerId'] as const;

@Component({
  selector: 'app-reservation-edit-form',
  templateUrl: './reservation-edit-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, GColorSwatchesComponent, ReservationContextBandComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationEditFormComponent extends ReservationWriteBase implements OnInit, OnDestroy {
  /** Trạng thái nạp. Gán 'loading' ⇒ bật `loadGate` (khung xương có trễ — chống nháy, features/shared/stable-load.util.ts), gán khác ⇒ tắt. */
  get loadState(): 'loading' | 'ready' | 'failed' { return this.loadStateValue; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: trạng thái mới. Trả về: không. */
  set loadState(value: 'loading' | 'ready' | 'failed') { this.loadStateValue = value; this.loadGate.set(value === 'loading'); }
  private loadStateValue: 'loading' | 'ready' | 'failed' = 'loading';
  /** Nạp LẠI khi đã có bản đọc (sau Lưu không đóng / Xác nhận đặt phòng / «Tải lại»): thân GIỮ nguyên (ô, con trỏ, vị trí cuộn), chỉ mờ nhẹ khi chờ quá 250 ms; nút ghi khoá theo cờ này. Lượt nạp ĐẦU dùng `loadState` + khung xương. */
  reloading = false;
  /** Cổng chống nháy RIÊNG của lượt nạp lại (cùng khuôn #110 B3 / B4) — không đụng `loadGate` của lượt đầu nên khung xương không quay lại. */
  readonly reloadGate = new LoadGate(() => this.cdr.markForCheck());
  dto: ReservationDetailDTO | null = null;
  context: ReservationFormContextDTO | null = null;
  /** Mốc giờ máy chủ của ngữ cảnh đang dùng (A-233). */
  private marks: TimeMarks | null = null;
  /** Nguồn ô Hình thức thanh toán / Nguồn đặt phòng: danh sách đang Sử dụng + (nếu đã Ngừng) mục HIỆN TẠI của đơn «(Ngừng)» bị khoá — ô không trống (review R4 A-146). */
  paymentChoices: ReservationChoice[] = [];
  bookingStatusChoices: ReservationChoice[] = [];
  /** Hồ sơ khách gợi ý theo ô Họ tên / Điện thoại (≤ 3 — như Tạo đơn, R-06-04-4); đã gắn hồ sơ ⇒ rỗng. */
  customerHits: CreateCustomerOption[] = [];
  /** Tên hồ sơ khách đang gắn (pill «Đã gắn hồ sơ khách»). */
  linkedCustomerName: string | null = null;
  /** Dải ngữ cảnh ở đầu hộp: «—» tới khi có bản đọc của đơn (dải đứng sẵn nên hộp không nhảy). */
  band: BandCell[] = [];
  /** Đ3-1: Nhóm đối tác / Đối tác CHỈ ĐỌC trong thẻ đầu — form RIÊNG đã khoá, không nằm trong `form` nên không vào lệnh sửa đơn / cờ «đã sửa». */
  readonly partnerForm: FormGroup;
  partnerOptions: any = {};
  partnerGroupChoices: { id: number; name: string }[] = [];
  partnerChoices: { id: number; name: string }[] = [];
  private readonly intent: RequestIntent;
  private readonly holdIntent: RequestIntent;
  private readonly customerSearch$ = new Subject<string | null>();
  private readonly subscriptions: ReservationUnsubscribe[] = [];

  /** Dựng form + validator mang câu (lỗi dưới đúng ô) + hai bộ giữ mã (Sửa đơn / Xác nhận đặt phòng) theo người dùng + khách sạn + đơn. */
  constructor(
    dialogRef: MatDialogRef<ReservationEditFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationEditData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.intent = this.newIntent(`edit:${data.id}`);
    this.holdIntent = this.newIntent(`confirm-hold:${data.id}`);
    this.form = this.fb.group(Object.fromEntries(EDIT_FIELDS.map((name) => [name, [null]])));
    this.partnerForm = this.fb.group({ partnerGroupId: [{ value: null, disabled: true }], partnerId: [{ value: null, disabled: true }] });
    // FORM-REQ-DYN: đặt trong constructor TRƯỚC initFormWithDto() ở ngOnInit — controlOptions dựng sau nên dấu * đúng
    this.form.get('ordererFullName')!.setValidators([Validators.required, Validators.maxLength(100)]);
    this.form.get('paymentId')!.setValidators(Validators.required);
    this.form.get('note')!.setValidators(Validators.maxLength(RESERVATION_NOTE_MAX));
    this.form.get('onlineCode')!.setValidators(Validators.maxLength(100));
    this.form.get('bookingName')!.setValidators(Validators.maxLength(100));
    this.form.get('colorVisitors')!.setValidators(Validators.maxLength(20));
    this.form.get('ordererPhone')!.setValidators((c) => this.phoneIssue(c));
    this.form.get('ordererEmail')!.setValidators((c) => this.emailIssue(c));
    this.form.get('holdUntil')!.setValidators((c) => this.holdIssue(c));
  }

  /** Khởi tạo hộp: nhãn ô, nối kiểm chéo Điện thoại ↔ Email, gợi ý hồ sơ người đặt, rồi nạp đơn mới nhất + ngữ cảnh. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of EDIT_FIELDS) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `reservation.edit.form.${name}`;
    }
    // Hai ô khoá lấy đúng nhãn của hộp Tạo đơn.
    this.partnerOptions = this.appCommon.getAllControlOptions(this.partnerForm, 'reservation.edit.form');
    this.partnerOptions.partnerGroupId.label = 'reservation.form.partnerGroupId';
    this.partnerOptions.partnerId.label = 'reservation.create.partner';
    this.band = this.buildBand();

    // Trống cả hai (R-06-04-6) phụ thuộc HAI ô ⇒ đổi một ô thì kiểm lại ô kia; gõ Họ tên / Điện thoại ⇒ tìm hồ sơ gợi ý (như Tạo đơn).
    const who = (): void => { const v = this.form.getRawValue(); this.customerSearch$.next(customerKey(v.ordererFullName, v.ordererPhone, v.ordererCustomerId)); };
    this.subscriptions.push(watchControls(this.form, {
      ordererPhone: () => { this.form.get('ordererEmail')!.updateValueAndValidity({ emitEvent: false }); if (this.form.get('ordererPhone')!.dirty) who(); },
      ordererEmail: () => this.form.get('ordererPhone')!.updateValueAndValidity({ emitEvent: false }),
      ordererFullName: () => { if (this.form.get('ordererFullName')!.dirty) who(); },
    }));
    const search = this.customerSearch$.pipe(
      debounceTime(350),
      distinctUntilChanged(),
      switchMap((key) => (key ? this.service.searchCustomers(key).pipe(map((res) => this.responseAdapter.payload<CreateCustomerOption[]>(res) ?? []), catchError(() => of([]))) : of([]))),
    ).subscribe((hits) => {
      if (this.destroyed) return;
      this.customerHits = this.form.get('ordererCustomerId')?.value ? [] : hits.slice(0, 3);
      this.cdr.markForCheck();
    });
    this.subscriptions.push(search);
    this.load();
  }

  /** Huỷ các lượt theo dõi ô / tìm hồ sơ. */
  ngOnDestroy(): void {
    for (const s of this.subscriptions) s.unsubscribe();
    this.reloadGate.dispose();
  }

  /** Cách vẽ thân khi nạp lại: giữ nội dung cũ, quá 250 ms mới mờ nhẹ (`is-loading` của lõi) — hàm chung `reloadView` của #110 B3 / B4. */
  get bodyView(): ReloadView { return reloadView(this.reloadGate.pending, this.reloadGate.shown, true); }

  /** Tiêu đề hộp kèm mã đặt phòng. */
  get titleText(): string { return this.translate.instant('reservation.edit.title', { ref: this.dto?.bookingReference ?? '' }); }

  /** Nút «Xác nhận đặt phòng» chỉ khi đơn đang tạm giữ và có quyền Edit (R-06-04-24, UI-06-04-6). */
  get holdConfirmAllowed(): boolean { return canConfirmHold(this.dto, this.dto?.readOnly ?? true) && this.hasRole(this.data.roleKey.Edit); }

  /** Chữ badge «Ngày HT» của đầu hộp (ngày hệ thống của ngữ cảnh form — cùng ngày dùng cho luật «Giữ phòng đến»). */
  get systemDay(): string | null {
    return systemDayText(this.context?.systemDate ? String(this.context.systemDate) : null, (i) => this.translate.instant(`reservation.grid.dow.${i}`));
  }

  /**
   * Ô của dải đầu hộp (F-06-04 khối I / II, E2): Trạng thái đơn (dòng phụ «Chỉ xem») · Hình thức thuê · Lưu trú; quá hạn giữ phòng ⇒ thêm ô cảnh báo. Nhóm đối tác / Đối tác
   * đã đứng trong thẻ «Đối tác và nguồn đặt» (Đ3-1) nên không lặp ở dải.
   */
  private buildBand(): BandCell[] {
    const d = this.dto;
    const t = (key: string): string => this.translate.instant(key);
    const day = (value: string | null | undefined): string => (value ? BAND_FORMAT.day(value) : '—');
    const cells = [
      bandCell(t('reservation.status'), d ? t(`reservation.statusName.${['noShow', 'booked', 'cancel', 'checkin', 'checkout'][d.status] ?? 'unknown'}`) : null, { sub: d?.readOnly ? t('reservation.ctx.readOnly') : undefined }),
      bandCell(t('reservation.rentalType'), d ? t(d.rentalType === 1 ? 'reservation.rental.hour' : 'reservation.rental.day') : null),
      bandCell(t('reservation.ctx.stay'), d ? `${day(d.arrival)} → ${day(d.departure)}` : null, { flex: 1.4 }),
    ];
    if (d?.isHoldOverdue) cells.push(bandCell(t('reservation.edit.form.holdUntil'), t('reservation.ctx.holdOverdue'), { tone: 'warn' }));
    return cells;
  }

  /** Q6: giá trị «Màu hiển thị lịch» cũ không phải mã màu ⇒ hiện thành chữ (giữ nguyên khi lưu nếu không chọn màu khác). */
  get legacyColor(): string | null { return legacyColorText(this.form.get('colorVisitors')?.value); }

  /** Control của ô màu (g-color-swatches nhận FormControl). */
  get colorControl(): FormControl { return this.form.get('colorVisitors') as FormControl; }

  /** E4: chỉ có điện thoại, chưa có email ⇒ cảnh báo mềm trên ô Email (không chặn lưu). */
  get emailWarning(): string | null {
    const v = this.form.getRawValue();
    return phoneOnly(v.ordererPhone, v.ordererEmail) ? 'reservation.edit.warn.phoneOnly' : null;
  }

  /** Lượt nạp đầu của hộp: đơn MỚI NHẤT + ngữ cảnh SONG SONG — hộp đơn gọi trước khi mở (`openWhenReady`), hộp tự gọi khi Thử lại / Tải lại. */
  static source(service: ReservationService, data: ReservationEditData) {
    return forkJoin([service.detail(data.id), service.formContext()]);
  }

  /**
   * Nạp đơn MỚI NHẤT + ngữ cảnh; lần đầu điền form, lần sau (Tải lại) chỉ đè ô chưa sửa (lessons #20). Lần đầu dùng kết quả nạp trước (`takeReady`).
   * Lần ĐẦU (chưa có bản đọc): khung xương thay thân. Lần SAU: GIỮ thân + ô đang sống, mờ nhẹ khi chờ lâu, khoá nút ghi bằng `reloading` (Nạp mượt #110). Mỗi lượt xoá dải báo cũ.
   */
  load(): void {
    if (this.hotelChanged) return;   // chốt 1 A-146: khách sạn đã đổi sau khi mở hộp ⇒ không nạp dữ liệu khách sạn mới vào hộp cũ
    this.topNote = null;             // dải của lần Lưu / nạp trước (ERR-STATE, «Thử lại» lỗi) hết hiệu lực khi nạp lại; lượt này lỗi thì đặt lại
    this.reloadable = false;
    if (this.dto === null) {
      this.loadState = 'loading';
    } else {
      this.reloading = true;
      this.reloadGate.start();
    }
    const turn = this.roleContext.currentDepartment;
    takeReady(this.data, () => ReservationEditFormComponent.source(this.service, this.data)).subscribe({
      next: ([detailRes, contextRes]) => {
        if (this.settle(turn)) return;
        const outcome = this.responseAdapter.mutation(detailRes);
        const dto = outcome.ok ? this.responseAdapter.payload<ReservationDetailDTO>(detailRes) : null;
        const context = this.responseAdapter.payload<ReservationFormContextDTO>(contextRes);
        if (!dto || !context) {
          this.failLoad(outcome.message || this.translate.instant('reservation.edit.loadError'));
        } else {
          const first = this.dto === null;
          this.context = context;
          this.marks = receiveMarks(context.timeMarks);
          this.dto = dto;
          const stopped = this.translate.instant('reservation.stoppedSuffix');
          this.paymentChoices = withCurrentChoice(this.context.payments, dto.paymentId, dto.paymentName, stopped);
          this.bookingStatusChoices = withCurrentChoice(this.context.bookingStatuses, dto.bookingStatusId, dto.bookingStatusName, stopped);
          this.partnerGroupChoices = dto.partnerGroupId ? [{ id: dto.partnerGroupId, name: dto.partnerGroupName ?? '—' }] : [];
          this.partnerChoices = dto.partnerId ? [{ id: dto.partnerId, name: dto.partnerName ?? '—' }] : [];
          this.partnerForm.setValue({ partnerGroupId: dto.partnerGroupId ?? null, partnerId: dto.partnerId ?? null });
          this.band = this.buildBand();
          const fresh = this.valuesOf(dto);
          const dirty = new Set(first ? [] : EDIT_FIELDS.filter((n) => this.form.get(n)!.dirty));
          this.form.patchValue(mergeReloaded(this.form.getRawValue(), fresh, dirty), { emitEvent: false });
          if (first || !dirty.has('ordererCustomerId')) this.linkedCustomerName = dto.ordererCustomerId ? dto.ordererFullName : null;
          // Khoá theo bản đọc, CẢ HAI chiều (đơn chỉ xem ⇄ sửa được lúc «Tải lại»): control (g-color-swatches nhận FormControl nên chỉ khoá nhờ đây) rồi «Giữ phòng đến» theo IsHold — THỨ TỰ này, vì enable() mở cả ô đó.
          if (dto.readOnly) this.form.disable({ emitEvent: false }); else this.form.enable({ emitEvent: false });
          if (!dto.readOnly && !dto.isHold) this.form.get('holdUntil')!.disable({ emitEvent: false });
          // Ô của lõi mở / khoá control theo `options.disabled` lúc được DỰNG và khi options ĐỔI THAM CHIẾU ⇒ ghi khoá cả vào options (`withDisabled`: đổi trạng thái ⇒ đối tượng MỚI, giữ nguyên ⇒ cùng đối tượng).
          for (const name of EDIT_FIELDS) {
            const options = this.controlOptions?.[name];
            if (options) this.controlOptions[name] = withDisabled(options, !!dto.readOnly || (name === 'holdUntil' && !dto.isHold));
          }
          // Mở hộp KHÔNG có lỗi đỏ (dev 2026-12-03, P5): kiểm lại theo bản đọc mới rồi bỏ cờ đã chạm.
          for (const name of EDIT_FIELDS) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
          if (first) this.form.markAsUntouched();
          this.loadState = 'ready';   // mở hộp KHÔNG tự đặt con trỏ (UL31 — lõi lo focus)
        }

        this.cdr.markForCheck();
      },
      error: () => {
        if (this.settle(turn)) return;
        this.failLoad(this.translate.instant('reservation.edit.loadError'), true);
        this.cdr.markForCheck();
      },
    });
  }

  /** Hết một lượt nạp: tắt cờ nạp lại + cổng chống nháy (hộp đã đóng thì không chạm cổng). Trả về true khi kết quả phải BỎ (hộp đóng / khách sạn đổi — `readStopped`). */
  private settle(turn: unknown): boolean {
    this.reloading = false;
    if (!this.destroyed) this.reloadGate.stop();
    return this.readStopped(turn);
  }

  /**
   * Nạp lỗi. Chưa có bản đọc ⇒ khối lỗi «Thử lại» thay thân (kèm dải báo với câu máy chủ, trừ lỗi mạng `bare`). Đã có bản đọc (nạp lại) ⇒ GIỮ thân + ô đã sửa, chỉ hiện dải báo kèm «Tải lại»
   * — không xoá thân vì một lần nạp lại lỗi.
   */
  private failLoad(text: string, bare = false): void {
    if (this.dto === null) {
      this.loadState = 'failed';
      if (!bare) this.topNote = { tone: 'error', text };
      return;
    }
    this.topNote = { tone: 'error', text };
    this.reloadable = true;
  }

  /** Lỗi ô Điện thoại: định dạng CHỈ khi đổi (R-06-04-6 — E1); bản đọc có liên hệ mà sửa trống cả hai ⇒ «Hãy nhập điện thoại hoặc email». */
  private phoneIssue(control: AbstractControl): ValidationErrors | null {
    const dto = this.dto;
    if (!dto || !this.form) return null;
    if (contactFieldError('phone', control.value, dto.ordererPhone)) return { phoneFormat: { messageKey: 'reservation.edit.err.phone' } };
    return contactCleared(control.value, this.form.get('ordererEmail')?.value, dto.ordererPhone, dto.ordererEmail) ? { contactRequired: { messageKey: 'reservation.edit.err.contact' } } : null;
  }

  /**
   * Lỗi ô Email: định dạng CHỈ khi đổi (R-06-04-6 — E1); trống cả hai khi bản đọc có ⇒ CÙNG lỗi «Hãy nhập điện thoại hoặc email» như ô Điện thoại
   * (#115 — form-dialog.md «Validate chuẩn form» mục 2: luật «một trong hai ô» đỏ trên CẢ HAI ô; đổi một ô thì ô kia kiểm lại ở watchControls).
   */
  private emailIssue(control: AbstractControl): ValidationErrors | null {
    const dto = this.dto;
    if (!dto || !this.form) return null;
    if (contactFieldError('email', control.value, dto.ordererEmail)) return { emailFormat: { messageKey: 'reservation.edit.err.email' } };
    return contactCleared(this.form.get('ordererPhone')?.value, control.value, dto.ordererPhone, dto.ordererEmail) ? { contactRequired: { messageKey: 'reservation.edit.err.contact' } } : null;
  }

  /** Lỗi ô Giữ phòng đến: không sớm hơn bây giờ THEO NGÀY HỆ THỐNG (ĐỔI 2026-12-04 theo dev, decisions #102 mục 5 — cùng luật máy chủ) — CHỈ khi đổi (R-06-04-5). */
  private holdIssue(control: AbstractControl): ValidationErrors | null {
    const dto = this.dto;
    const until = toStamp(control.value);
    if (!dto?.isHold || !until || until === toStamp(dto.holdUntil)) return null;
    return until < (liveBusinessNow(this.marks) ?? '') ? { holdPast: { messageKey: 'reservation.edit.err.holdPast' } } : null;
  }

  /** Đổi hoặc xoá mã đặt phòng trực tuyến đang có ⇒ hỏi «Tiếp tục?» trước khi lưu (M6, R-06-04-25). */
  private get onlineCodeChanged(): boolean {
    return !!this.dto?.onlineCode && clean(this.form.get('onlineCode')?.value) !== this.dto.onlineCode;
  }

  /** Dùng hồ sơ khách gợi ý ⇒ gắn mã hồ sơ + điền họ tên / điện thoại / email (`customerFill` của Tạo đơn — R-06-04-4). */
  useCustomer(item: CreateCustomerOption): void {
    const v = this.form.getRawValue();
    const fill = customerFill(item.id, [item], { ordererFullName: v.ordererFullName, ordererPhone: v.ordererPhone, ordererEmail: v.ordererEmail });
    if (!fill) return;
    this.form.get('ordererCustomerId')?.setValue(item.id);
    this.form.get('ordererCustomerId')?.markAsDirty();
    this.form.patchValue(fill);
    this.linkedCustomerName = item.fullName ?? null;
    this.customerHits = [];
  }

  /** Bỏ gắn hồ sơ khách (giữ chữ đã nhập — người đặt thành khách chưa có hồ sơ). */
  unlinkCustomer(): void {
    this.form.get('ordererCustomerId')?.setValue(null);
    this.form.get('ordererCustomerId')?.markAsDirty();
    this.linkedCustomerName = null;
  }

  /** LƯU (giữ hộp, nạp lại) / LƯU & ĐÓNG. Còn lỗi ⇒ mọi ô hiện lỗi đỏ + nhảy tới ô lỗi đầu (focusFirstInvalid của lõi — P5, nút không khoá vì lỗi), không gửi. */
  async save(closeAfter: boolean): Promise<void> {
    const dto = this.dto;
    if (!dto || this.busy || this.hotelChanged || !this.hasRole(this.data.roleKey.Edit)) return;
    if (this.loadState !== 'ready' || this.reloading || dto.readOnly) return;   // chưa nạp xong / đang nạp lại / đơn chỉ xem (lessons #27)
    if (this.form.invalid) { await this.revealFieldErrors(); return; }
    const turn = this.turn;
    if (this.onlineCodeChanged && !(await this.askConfirm({
      title: this.translate.instant('reservation.edit.onlineTitle'), message: this.translate.instant('reservation.edit.onlineMessage', { code: dto.onlineCode }),
      icon: 'warning', variant: 'warn', okLabel: this.translate.instant('reservation.edit.continue'), cancelLabel: this.translate.instant('reservation.cancel'),
    }))) return;
    if (this.afterAwaitStopped(turn)) return;   // lessons #25: hộp xác nhận mở lúc đổi khách sạn / rời trang ⇒ KHÔNG gửi
    const v = this.form.getRawValue();
    const draft = buildUpdate(dto, v, toStamp(v.holdUntil), '');
    const result = await this.write<ReservationSaveResultDTO>(this.intent, draft, (requestId) => this.service.editReservation({ ...draft, requestId }), (saved) => saved?.reservationId === dto.id, 'reservation.edit.failed');
    if (!result.done) return;
    this.notifyDone('reservation.edit.saved', result.saved?.warnings);
    this.data.onChanged?.();
    if (closeAfter) { this.close(true); return; }
    this.form.markAsPristine();
    this.form.markAsUntouched();
    this.load();
  }

  /** «Xác nhận đặt phòng» (hộp xác nhận ngắn, không lý do — M6): đơn hết tạm giữ. */
  async confirmHold(): Promise<void> {
    const dto = this.dto;
    if (!dto || !this.holdConfirmAllowed || this.busy || this.reloading || this.loadState !== 'ready') return;
    const turn = this.turn;
    const ok = await this.askConfirm({
      title: this.translate.instant('reservation.edit.holdTitle', { ref: dto.bookingReference }), message: this.translate.instant('reservation.edit.holdMessage'),
      icon: 'event_available', variant: 'info', okLabel: this.translate.instant('reservation.edit.holdConfirm'), cancelLabel: this.translate.instant('reservation.cancel'), focusOk: true,
    });
    if (!ok || this.afterAwaitStopped(turn)) return;
    const draft = buildConfirmHold(dto, '');
    const result = await this.write<ReservationSaveResultDTO>(this.holdIntent, draft, (requestId) => this.service.confirmHold({ ...draft, requestId }), (saved) => saved?.reservationId === dto.id, 'reservation.edit.failed');
    if (!result.done) return;
    this.notifyDone('reservation.edit.holdDone', result.saved?.warnings);
    this.data.onChanged?.();
    this.load();
  }

  /** Giá trị form từ một bản đọc của đơn. */
  private valuesOf(dto: ReservationDetailDTO): Record<string, unknown> {
    const hold = toStamp(dto.holdUntil);
    return {
      ordererFullName: dto.ordererFullName ?? '', ordererPhone: dto.ordererPhone ?? '', ordererEmail: dto.ordererEmail ?? '', ordererCustomerId: dto.ordererCustomerId ?? null,
      paymentId: dto.paymentId ?? null, bookingStatusId: dto.bookingStatusId ?? null, onlineCode: dto.onlineCode ?? '', isVisitors: dto.isVisitors, bookingName: dto.bookingName ?? '',
      colorVisitors: dto.colorVisitors ?? '', isBreakfast: dto.isBreakfast, autoMoveToMain: dto.autoMoveToMain, holdUntil: hold ? stampToDate(hold) : null, note: dto.note ?? '',
    };
  }
}
