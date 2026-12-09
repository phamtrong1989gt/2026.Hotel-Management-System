// guest/reservation-guest-form.component.ts — M22 «Thêm khách có sẵn» · M23 «Thêm khách mới» (+ M24 hồ sơ trùng) · M25 «Sửa giờ» · M27 «Gỡ khách» (F-06-09, TX-10) trong MỘT hộp theo `mode`.
// Dev chốt 2026-12-03 (nhóm B, ui-review-ve-tinh-B.md mục 4; decisions #93): dải ngữ cảnh P1 (phòng · loại · trạng thái · số khách) + tiêu đề có động từ / khách / phòng; ô chọn khách hiện «Họ tên · số giấy tờ · SĐT»
// (SearchGuestCustomers — GAP-1b); thêm khách mới ba nhóm (Thông tin chính · Giấy tờ · Liên hệ), Số giấy tờ TRƯỚC Loại (D5 — Loại khoá + xoá khi Số trống, R-06-09-13), Hạng khách + Ghi chú (Q8),
// Quốc tịch mặc định Việt Nam (Q9), MỘT công tắc đồng ý (Q5 — R-06-09-15); hồ sơ trùng = BƯỚC riêng cùng hộp (không chèn đầu form — G7) với tóm tắt ứng viên của máy chủ (GAP-1, R-06-09-10 / -11);
// sửa giờ cặp [Ngày][Giờ] (dialog-lg — D6); gỡ khách KHÔNG có ô Giờ vào, giờ rời mặc định theo R-06-09-18 (G2). Lỗi đỏ dưới đúng ô, không lỗi khi vừa mở (G6); «Đóng» cho hộp form, «Huỷ» cho hộp gỡ (G8).
// Mọi lệnh mang ExpectedStatus + RequestId theo ý định (lessons #22); `forceCreate` là ý định MỚI; dừng sau await khi hộp đóng / khách sạn đổi / hộp «bỏ thay đổi» mở (lessons #25).
// THIẾT KẾ LẠI #110 (ui-design-guest.md — dev chốt 2026-12-05 theo mặc định): G-1 ô tìm URL TUYỆT ĐỐI · G-2 g-errors-inline · G-3 (thay bằng #112: Giới tính Ô CHỌN) · G-4 lỗi máy chủ có field ⇒ đúng ô,
// không field ⇒ cuối thân · G-5 ct-select-for-api thẳng · G-6 «Khách mới» trong hộp cũ · G-7 dải «Giờ vào» · G-8 hai nhóm · G-9 tự điền Loại giấy tờ · G-10 gợi ý «Khách có hồ sơ» ⇒ bước
// hồ sơ trùng sẵn có · G-11 điền sẵn theo ĐƠN (hộp đơn quyết) + dải báo · G-12 tiêu đề theo chữ nút.
// #112 (dev báo 2026-12-05 «Khách mới không lưu»; ui-design-guest.md mục 13) — HAI nguyên nhân gốc, tái hiện thật bằng CDP: (1) chưa chọn Giới tính ⇒ save() dừng ở errorKey
// 'sex' (0 yêu cầu) vì ô bắt buộc là nhóm nút ẩn nhãn, không *, không viền đỏ ⇒ Giới tính = Ô CHỌN bắt buộc (danh mục `sexs` của lõi, lỗi dưới ô, con trỏ tới ô);
// (2) đã chọn ⇒ máy chủ trả «Created» mà KHÔNG gán (AddNewGuest gọi CMD-04 thiếu Mode = Apply — sửa ở BE) và hộp đóng như đã lưu ⇒ newGuestLanded: không có dòng
// khách ⇒ giữ hộp + báo. Nút ghi không thoát im lặng (thiếu quyền ⇒ dải báo — guestSaveBlock).
// #114 (dev CHỐT 2026-12-05 «validate dạng này chỉ cần core»; ui-design-guest.md mục 14): bỏ luồng lỗi TỰ VIẾT (getter errorKey · cờ attempted · revealError · focusFirst
// + tự đặt con trỏ khi mở) ⇒ CHỈ bộ của lõi: validator trên control + g-errors-inline + bấm nút chính còn lỗi ⇒ markAllAsTouched + focusFirstInvalid của lõi (ô lỗi ĐẦU theo DOM).
// Giữ nút tự dựng (không g-dialog-footer): «Huỷ» + nút đỏ của hộp gỡ, bước hồ sơ trùng ba nút, luồng kết quả Existing / Duplicate / newGuestLanded giữ hộp — DialogSaveFlow sẽ toast + đóng.
// ĐỢT 3 UI (decisions #124 — bản mẫu dev chốt 2026-12-09, ui-design «v3-Đ3»; thay phần tiêu đề / dải ở trên): tiêu đề chỉ còn động từ; phòng / khách / mốc giờ ở dải ô đầu hộp + badge «Ngày HT»;
// «Điền sẵn từ người đặt» đứng cạnh tiêu đề thẻ «Khách».
import { ChangeDetectionStrategy, Component, ElementRef, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { Subject, firstValueFrom, of } from 'rxjs';
import { catchError, debounceTime, distinctUntilChanged, map, switchMap } from 'rxjs/operators';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import type { ContextChange } from '@core/services/role-context.service';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { ReservationDTO, ReservationGuestDTO, ReservationRoomDTO } from '../reservation.model';
import { ReservationGuestCandidateDTO, ReservationGuestCustomerOption, ReservationGuestSaveResultDTO } from '../reservation.command.model';
import { ReservationService } from '../reservation.service';
import { dupAccepted, fingerprintOf, mustStop, outcomeKind } from '../reservation.util';
import { buildAddGuest, buildAddNewGuest, buildRemove, buildUpdateTime, cleaned, emailError, guestTimeError, isLastGuest, phoneError, stampToDate, toStamp } from '../reservation.form.util';
import { businessNow, businessStamp } from '../reservation.dialog.util';
import { dateKey, timeKey } from '../reservation.create.util';
import { autoIdType, birthdayOutOfRange, defaultNationalityId, guestHitKey, idDocTypeOf, removeDefaultOut } from '../reservation.satellite.util';
import { newReservationIntent, sendWithIntent } from '../reservation.intent';
import { ReservationUnsubscribe, dialogContextReaction, watchControls } from '../reservation.ui.util';
import { BAND_FORMAT, ReservationContextBandComponent } from '../context-band/reservation-context-band.component';
import { type BandCell, bandCell, roomBandCell } from '../reservation.band.util';
import { systemDayText } from '../reservation.detail.util';
import { GUEST_MODE_FIELDS, GUEST_REQUIRED, type GuestDialogMode, firstInvalidField, guestSaveBlock, newGuestLanded } from './reservation-guest.util';

export type ReservationGuestMode = GuestDialogMode;

/** Kết quả đóng hộp «Khách cũ» khi bấm «Khách mới» (G-6): hộp đơn mở hộp Khách mới cho CÙNG phòng-đơn (khuôn `CHECK_IN_OPEN_GUESTS`). */
export const GUEST_OPEN_NEW = 'openNewGuest';

export interface ReservationGuestData {
  mode: ReservationGuestMode;
  room: ReservationRoomDTO;
  guest?: ReservationGuestDTO;
  allGuests?: ReservationGuestDTO[];
  prefill?: { fullName?: string | null; phone?: string | null; email?: string | null } | null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
  /** Ngày hệ thống hộp đơn đã biết (ĐỔI 2026-12-04 theo dev, decisions #102 mục 5): giờ vào / rời MẶC ĐỊNH = ngày hệ thống + giờ hiện tại, cận «không sau hiện tại» theo ngày hệ thống; trống ⇒ giờ máy khách (máy chủ kiểm lại). */
  systemDate?: string | null;
}

@Component({
  selector: 'app-reservation-guest-form',
  templateUrl: './reservation-guest-form.component.html',
  imports: [SharedModule, CtSelectForApiComponent, ReservationContextBandComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationGuestFormComponent extends BaseDialogModuleComponent<ReservationDTO, unknown, ReservationService> implements OnInit, OnDestroy {
  override moduleName = 'Reservation';
  override modulePrefix = 'reservation';

  busy = false;
  /** Dải ngữ cảnh ở đầu hộp (đợt 3): dựng một lần lúc mở — mọi giá trị lấy từ phòng-đơn / khách hộp đơn truyền xuống. */
  band: BandCell[] = [];
  /** G-4: lỗi KHÔNG gắn ô (không field / mất phản hồi / khách sạn đổi) — hiện ở CUỐI thân, sát chân hộp. */
  serverNote: { tone: 'warn' | 'error'; text: string } | null = null;
  /** G-10: ≤ 3 hồ sơ khách đã có khớp Số giấy tờ / SĐT / Họ tên đang gõ (SearchGuestCustomers). */
  hits: ReservationGuestCustomerOption[] = [];
  /** G-9: Loại giấy tờ hiện tại do MÀN tự điền (true) — người dùng chọn tay ⇒ false, không bao giờ đè. */
  private idTypeAuto = false;
  private readonly hitKey$ = new Subject<string | null>();
  /** Bước của hộp Thêm khách mới: nhập ⇒ hồ sơ trùng (M4 — cùng hộp, cùng cỡ, không nhảy). */
  step: 'form' | 'duplicate' = 'form';
  candidates: ReservationGuestCandidateDTO[] = [];
  outcome: string | null = null;
  nameMismatch = false;
  /** Hạng khách (Q8) — lỗi / thiếu quyền ⇒ ẩn ô. */
  guestClasses: { id: number; name: string }[] = [];
  /** #110 B2: Hạng khách đã nạp xong (được / lỗi) — trong lúc nạp Địa chỉ GIỮ bề rộng g-col-2 (chỗ của Hạng khách để trống) ⇒ ô không nhảy khi danh mục về. */
  guestClassesLoaded = false;
  /** Khách sạn đã đổi sau khi mở hộp ⇒ giữ hộp + giá trị đã nhập, khoá nút ghi (chốt 1 A-146). */
  hotelChanged = false;
  /** Cận ô Ngày sinh (G3): không sau hôm nay, không trước 01/01/1900. */
  readonly today = new Date();
  readonly minBirthday = new Date(1900, 0, 1);
  private readonly intent: RequestIntent;
  private readonly forceIntent: RequestIntent;
  private destroyed = false;
  private asking = false;
  private readonly subscriptions: ReservationUnsubscribe[] = [];
  /** Đơn vị của vai trò LÚC MỞ hộp (A-83). */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Dựng form theo `mode` (cặp ngày + giờ; giờ rời mặc định R-06-09-18) và bộ giữ mã lệnh (mỗi việc một ý định; «vẫn tạo mới» một ý định riêng). */
  constructor(
    dialogRef: MatDialogRef<ReservationGuestFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationGuestData,
    injector: Injector,
    private readonly host: ElementRef<HTMLElement>,
  ) {
    super(injector, ReservationService, dialogRef);
    const scope = `${data.mode}:${data.guest?.id ?? data.room.id}`;
    this.intent = newReservationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `guest-${scope}`);
    this.forceIntent = newReservationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `guest-force-${scope}`);
    const clock = toStamp(new Date())!;   // ngày THẬT — chỉ cho ngày sinh (không phải dữ liệu lưu trú)
    const now = businessStamp(data.systemDate, new Date());   // giờ vào / rời mặc định = NGÀY HỆ THỐNG + giờ hiện tại (#102 mục 5)
    const inStamp = data.guest ? (toStamp(data.guest.checkInTime) ?? now) : null;
    const outStamp = data.guest?.checkOutTime ? toStamp(data.guest.checkOutTime) : data.mode === 'remove' ? removeDefaultOut(data.room.status, inStamp, now) : null;
    const dateOf = (s: string | null) => (s ? stampToDate(s.slice(0, 10) + 'T00:00') : null);
    this.form = this.fb.group({
      customerId: [null], inDate: [dateOf(inStamp)], inTime: [inStamp ? inStamp.slice(11, 16) : null], outDate: [dateOf(outStamp)], outTime: [outStamp ? outStamp.slice(11, 16) : null],
      fullName: [data.prefill?.fullName ?? ''], sex: [null], nationalityId: [null], identificationCard: [''], identificationType: [{ value: null, disabled: true }], birthday: [null], guestClassId: [null],
      phone: [data.prefill?.phone ?? ''], email: [data.prefill?.email ?? ''], address: [''], note: [''], grantConsent: [false], candidateId: [null],
    });
    // FORM-REQ-DYN: đặt trong constructor TRƯỚC initFormWithDto() ở ngOnInit — controlOptions dựng sau nên dấu * đúng
    // #112: Giới tính bắt buộc là Ô CHỌN ⇒ dấu * + lỗi «bắt buộc» dưới ô do ct-field select tự vẽ (options.required đọc từ Validators.required)
    for (const name of GUEST_REQUIRED[data.mode]) this.form.get(name)!.setValidators(Validators.required);
    // #114: bước hồ sơ trùng — «Dùng hồ sơ này» cần một hồ sơ ⇒ validator trên control (lỗi dưới ô radio của lõi); ô không thuộc GUEST_MODE_FIELDS ⇒ không chặn bước form
    this.form.get('candidateId')!.setValidators(Validators.required);
    this.form.get('fullName')!.addValidators(Validators.maxLength(100));
    this.form.get('note')!.setValidators(Validators.maxLength(2000));
    this.form.get('identificationType')!.setValidators((c) => (cleaned(this.form?.get('identificationCard')?.value) !== null && (c.value === null || c.value === '') ? { idType: { messageKey: 'reservation.guest.err.idType' } } : null));
    this.form.get('phone')!.setValidators((c) => (phoneError(c.value) ? { phoneFormat: { messageKey: 'reservation.guest.err.phone' } } : null));
    this.form.get('email')!.setValidators((c) => (emailError(c.value) ? { emailFormat: { messageKey: 'reservation.guest.err.email' } } : null));
    this.form.get('birthday')!.setValidators((c) => (birthdayOutOfRange(dateKey(c.value), clock) ? { birthday: { messageKey: 'reservation.guest.err.birthday' } } : null));
    for (const name of ['inTime', 'outTime', 'outDate']) this.form.get(name)!.addValidators((c) => this.timeIssue(name, c));
  }

  /** Khởi tạo: nhãn ô, Quốc tịch mặc định Việt Nam (Q9), khoá / xoá Loại giấy tờ theo Số (R-06-09-13), kiểm chéo giờ; thêm mới ⇒ nạp Hạng khách. */
  ngOnInit(): void {
    this.initFormWithDto();
    // Nhãn ô = 'reservation.guest.form.<ô>' (toggle: hậu tố -label) — dựng lại bằng tiền tố riêng của hộp thay vòng gán tay (UI-11 — decisions #106 mục 6; cùng kết quả)
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, 'reservation.guest.form');
    this.band = this.buildBand();

    if (this.mode === 'new') {
      const vn = defaultNationalityId(this.nationalityOptions);
      if (vn !== null) this.form.get('nationalityId')!.setValue(vn, { emitEvent: false });
      this.service.guestClasses().subscribe({
        next: (res) => { if (!this.destroyed) { this.guestClasses = this.responseAdapter.payload<{ id: number; name: string }[]>(res) ?? []; this.guestClassesLoaded = true; this.cdr.markForCheck(); } },
        error: () => { this.guestClasses = []; this.guestClassesLoaded = true; this.cdr.markForCheck(); },
      });
      // G-10: gợi ý hồ sơ đã có theo Số giấy tờ ▸ SĐT ▸ Họ tên (guestHitKey) — chờ 350 ms, bỏ lượt cũ (switchMap), lỗi ⇒ không gợi ý (khuôn «Khách có hồ sơ» của Tạo đơn)
      this.subscriptions.push(this.hitKey$.pipe(
        debounceTime(350),
        distinctUntilChanged(),
        switchMap((key) => (key ? this.service.searchGuestCustomers(key).pipe(map((res) => this.responseAdapter.payload<ReservationGuestCustomerOption[]>(res) ?? []), catchError(() => of([]))) : of([]))),
      ).subscribe((hits) => {
        if (this.destroyed) return;
        this.hits = hits.slice(0, 3);
        this.cdr.markForCheck();
      }));
    }
    const times = (): void => { for (const n of ['inTime', 'outTime', 'outDate']) this.form.get(n)!.updateValueAndValidity({ emitEvent: false }); };
    const who = (): void => { if (this.mode === 'new') { const v = this.form.getRawValue(); this.hitKey$.next(guestHitKey(v.identificationCard, v.phone, v.fullName)); } };
    this.subscriptions.push(watchControls(this.form, {
      identificationCard: () => { this.onCardChanged(); who(); }, nationalityId: () => this.onCardChanged(),
      identificationType: () => { this.idTypeAuto = false; },   // G-9: người dùng chọn tay (mọi lần màn tự điền đều emitEvent: false) ⇒ không bao giờ đè
      fullName: who, phone: who, inDate: times, inTime: times, outDate: times, outTime: times,
    }));
    who();   // điền sẵn người đặt (G-11) ⇒ gợi ý ngay từ đầu
    this.form.markAsUntouched();   // G6: mở hộp KHÔNG có lỗi đỏ; #114: KHÔNG tự đặt con trỏ vào ô nào (hộp mở với autoFocus: false)
  }

  /** Đánh dấu hộp đã huỷ (lessons #25) + huỷ theo dõi ô. */
  ngOnDestroy(): void {
    this.destroyed = true;
    for (const s of this.subscriptions) s.unsubscribe();
    this.hitKey$.complete();
  }

  /** Ngữ cảnh đổi khi hộp mở (chốt 1 A-146): CHỈ tài khoản đổi + khách sạn khác lúc mở ⇒ GIỮ hộp và giá trị đã nhập, khoá nút ghi, báo; danh mục / làm mới cùng khách sạn ⇒ bỏ qua. */
  protected override onContextChanged(change: ContextChange): void {
    if (dialogContextReaction(change, this.openedDepartment, this.roleContext.currentDepartment) !== 'lock') return;
    this.hotelChanged = true;
    this.serverNote = { tone: 'error', text: this.translate.instant('reservation.hotelChanged') };
    this.cdr.markForCheck();
  }

  /** Chế độ của hộp. */
  get mode(): ReservationGuestMode { return this.data.mode; }

  /** Tiêu đề chỉ có động từ (G-12 theo đúng chữ nút; gỡ khách là hộp xác nhận nên có «?»): phòng và tên khách đã ở dải — hộp 480px không đủ chỗ cho cả huy hiệu «Ngày HT». */
  get titleText(): string { return this.translate.instant(`reservation.guest.titleShort.${this.data.mode}`); }

  /** Chữ badge «Ngày HT» của đầu hộp (ngày hộp đơn truyền xuống; chưa có ⇒ không vẽ). */
  get systemDay(): string | null { return systemDayText(this.data.systemDate, (i) => this.translate.instant(`reservation.grid.dow.${i}`)); }

  /**
   * Ô của dải đầu hộp. Thêm khách (pick / new): Phòng (trạng thái phòng-đơn · số khách: Đang ở ⇒ «n khách đang ở», còn lại «n khách» — G-7) + «Giờ vào»: Đã đặt = giờ nhận dự kiến, Đang ở =
   * «lúc thêm (ngày HT)» (R-06-09-8 / -18). Sửa giờ / gỡ: Khách (số giấy tờ) · Phòng · Vào thực («—» khi chưa nhận phòng) · Trả dự kiến — hai cận dùng định dạng ngày giờ của lõi.
   */
  private buildBand(): BandCell[] {
    const r = this.data.room;
    const t = (key: string, p?: Record<string, unknown>): string => this.translate.instant(key, p);
    const status = t(`reservation.statusName.${['noShow', 'booked', 'cancel', 'checkin', 'checkout'][r.status] ?? 'unknown'}`);
    const staying = (this.data.allGuests ?? []).filter((g) => !g.checkOutTime).length;
    const checkedIn = r.status === 3;   // EReservationRoomStatus.Checkin
    const room = roomBandCell(r, [status, t(checkedIn ? 'reservation.ctx.staying' : 'reservation.ctx.guests', { n: staying })], t, 1.1);
    if (this.mode === 'pick' || this.mode === 'new') {
      return [room, bandCell(t('reservation.ctx.plannedIn'), checkedIn ? t('reservation.ctx.inOnAdd') : BAND_FORMAT.stamp(r.checkInTime))];
    }
    return [
      bandCell(t('reservation.dlg.fact.guest'), this.data.guest?.fullName, { sub: this.data.guest?.identificationCard || undefined, flex: 1.2 }),
      room,
      bandCell(t('reservation.ctx.actualIn'), r.actualCheckInTime ? BAND_FORMAT.stamp(r.actualCheckInTime) : null),
      bandCell(t('reservation.ctx.plannedOut'), BAND_FORMAT.stamp(r.checkOutTime)),
    ];
  }

  /** Danh mục giới tính của lõi (`sexs` — mục enum `{ id, name, code }` của EnumDiscovery; id 0 = Nam là giá trị HỢP LỆ) cho Ô CHỌN Giới tính (#112). */
  get sexOptions(): any[] { return this.categoryData?.['sexs'] ?? []; }
  /** Quốc tịch ĐANG Sử dụng của lõi (bắt buộc, R-06-09-9). */
  get nationalityOptions(): any[] { return (this.categoryData?.['nationalities'] ?? []).filter((x: any) => x?.status !== false); }
  /** Danh mục loại giấy tờ của lõi (bắt buộc khi có số giấy tờ, R-06-09-13). */
  get idTypeOptions(): any[] { return this.categoryData?.['identificationTypes'] ?? []; }

  /** R-06-09-16: chưa có email hoặc điện thoại ⇒ chú thích ô đồng ý nêu kênh không ghi được. */
  get consentTip(): string {
    const v = this.form.getRawValue();
    return cleaned(v.email) === null || cleaned(v.phone) === null ? 'reservation.guest.hint.consentMissing' : 'reservation.guest.hint.consent';
  }

  /** Nguồn chọn ứng viên trùng: nhãn «Họ tên · Số giấy tờ · Quốc tịch · ĐT · Email». */
  get candidateOptions(): { id: number; name: string }[] {
    const nat = (id: number | null | undefined) => this.nationalityOptions.find((x: any) => x?.id === id)?.name ?? null;
    return this.candidates.map((c) => ({ id: c.id, name: [c.fullName, c.identificationCard, nat(c.nationalityId), c.phone, c.email].filter((x) => !!x).join(' · ') || `#${c.id}` }));
  }

  /** URL TUYỆT ĐỐI ô tìm «Khách cũ» (G-1 — B-1: đường tương đối đi tới máy chủ FE, luôn «Không có kết quả»). */
  get guestSearchUrl(): string { return this.service.guestSearchUrl; }

  /** Câu lỗi của ô Khách (ct-select-for-api không phải CVA ⇒ màn truyền `errorText`): theo `touched` của control (chọn / bấm nút chính — #114 không cờ riêng); lỗi máy chủ (`server`) ưu tiên. */
  get customerError(): string | null {
    const c = this.form.get('customerId');
    if (!c || c.valid || !c.touched) return null;
    const server = c.errors?.['server'];
    return typeof server === 'string' && server.trim() ? server : this.translate.instant('reservation.guest.err.customer');
  }

  /** Tên loại giấy tờ của lõi cho cảnh báo mềm định dạng số (`kind="idNumber"`). */
  get idDocType(): ReturnType<typeof idDocTypeOf> { return idDocTypeOf(this.form.get('identificationType')?.value); }

  /** Chọn khách ở ô tìm (G-5): ghi vào control + đánh dấu đã chạm (lỗi bắt buộc / máy chủ tự xoá khi đổi giá trị). */
  onCustomerPicked(value: unknown): void {
    const c = this.form.get('customerId')!;
    c.setValue(value === '' || value === undefined ? null : value);
    c.markAsTouched();
    this.cdr.markForCheck();
  }

  /** G-6: «Khách mới» ⇒ đóng hộp Khách cũ với GUEST_OPEN_NEW; hộp đơn mở hộp Khách mới cho cùng phòng-đơn. */
  switchToNew(): void {
    if (this.busy) return;
    this.close(GUEST_OPEN_NEW);
  }

  /**
   * G-10: chọn một hồ sơ trong gợi ý ⇒ vào BƯỚC «Hồ sơ trùng» SẴN CÓ với đúng hồ sơ đó đã chọn (outcome 'Hit'): «Dùng hồ sơ này» gán qua AddGuest (`useCandidate`) · «Quay lại sửa».
   */
  pickHit(hit: ReservationGuestCustomerOption): void {
    if (this.busy || this.hotelChanged) return;
    this.candidates = [{ id: hit.id, fullName: hit.fullName, identificationCard: hit.identificationCard, identificationType: hit.identificationType, nationalityId: hit.nationalityId, phone: hit.phone, email: hit.email }];
    this.outcome = 'Hit';
    this.nameMismatch = false;
    this.serverNote = null;
    this.form.get('candidateId')?.setValue(hit.id, { emitEvent: false });
    this.step = 'duplicate';
    this.cdr.markForCheck();
  }

  /**
   * Số giấy tờ trống ⇒ khoá + xoá Loại giấy tờ; có ⇒ mở (R-06-09-13, D5). G-9 (UI-06-09-12): Loại đang TRỐNG hoặc do màn tự điền ⇒ tự điền theo Số + Quốc tịch (`autoIdType`);
   * người dùng đã chọn tay ⇒ giữ nguyên. Gọi cả khi đổi Quốc tịch.
   */
  private onCardChanged(): void {
    const type = this.form.get('identificationType')!;
    if (cleaned(this.form.get('identificationCard')?.value) === null) {
      type.setValue(null, { emitEvent: false });
      type.disable({ emitEvent: false });
      this.idTypeAuto = false;
    } else {
      if (type.disabled) type.enable({ emitEvent: false });
      const empty = type.value === null || type.value === undefined || type.value === '';
      if (empty || this.idTypeAuto) {
        const v = this.form.getRawValue();
        const guess = autoIdType(v.nationalityId, defaultNationalityId(this.nationalityOptions), v.identificationCard);
        if (guess !== null || this.idTypeAuto) {
          type.setValue(guess, { emitEvent: false });
          this.idTypeAuto = guess !== null;
        }
      }
    }
    type.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Mốc «yyyy-MM-ddTHH:mm» ghép từ ô ngày + ô giờ; thiếu ⇒ null. */
  private stampOf(dateName: string, timeName: string): string | null {
    const d = dateKey(this.form.get(dateName)?.value);
    const t = timeKey(this.form.get(timeName)?.value);
    return d && t ? `${d}T${t}` : null;
  }

  /** Giờ vào / rời đang nhập (gỡ khách: giờ vào lấy của dòng — không sửa, không gửi). */
  private get times(): { checkIn: string | null; checkOut: string | null } {
    const checkIn = this.mode === 'remove' ? toStamp(this.data.guest?.checkInTime) : this.stampOf('inDate', 'inTime');
    return { checkIn, checkOut: this.stampOf('outDate', 'outTime') };
  }

  /** Lỗi cận giờ (R-06-09-17) đặt ĐÚNG ô: in* ⇒ Giờ vào; out* ⇒ Giờ rời; khách cuối của phòng Checkin ⇒ Giờ rời (R-06-09-19); ngày rời có mà thiếu giờ ⇒ Giờ rời. */
  private timeIssue(name: string, control: AbstractControl): ValidationErrors | null {
    if (!this.form || (this.mode !== 'time' && this.mode !== 'remove')) return null;
    const { checkIn, checkOut } = this.times;
    if (name === 'outDate') return null;
    if (name === 'outTime' && dateKey(this.form.get('outDate')?.value) && !timeKey(control.value)) return { required: true };
    if (!checkIn) return null;
    const error = guestTimeError(this.data.room, checkIn, checkOut, businessNow(this.data.systemDate, new Date()));   // «không sau hiện tại» theo NGÀY HỆ THỐNG (#102 mục 5)
    const onIn = error?.startsWith('in') ?? false;
    if (error && (name === 'inTime') === onIn) return { [error]: { messageKey: `reservation.guest.err.time.${error}` } };
    if (name === 'outTime' && checkOut && this.data.guest && isLastGuest(this.data.allGuests ?? [], this.data.guest.id, this.data.room.status)) return { lastGuest: { messageKey: 'reservation.guest.err.lastGuest' } };
    return null;
  }

  /** Ô CỦA CHẾ ĐỘ còn lỗi (bỏ ô khoá; ô của chế độ khác — vd Giờ vào khi gỡ — không chặn). Chỉ để quyết có gửi không; ô lỗi đầu do focusFirstInvalid của lõi tìm theo DOM. */
  private modeInvalid(): boolean {
    return firstInvalidField(GUEST_MODE_FIELDS[this.mode], (name) => this.form.get(name)) !== null;
  }

  /** #112: nút ghi KHÔNG thoát im lặng — khách sạn đổi / đang gửi ⇒ nút đã khoá (+ dải báo); thiếu quyền ManageGuest ⇒ dải báo cuối thân. true = dừng. */
  private blocked(): boolean {
    const why = guestSaveBlock({ hotelChanged: this.hotelChanged, busy: this.busy, allowed: this.hasRole(this.data.roleKey?.ManageGuest) });
    if (why === 'right') {
      this.serverNote = { tone: 'error', text: this.translate.instant('reservation.guest.noRight') };
      this.cdr.markForCheck();
    }
    return why !== null;
  }

  /**
   * #114 — bộ của LÕI (doc-v3 form-standard-validation): hiện MỌI lỗi dưới ô (`markAllAsTouched`) rồi con trỏ tới ô lỗi ĐẦU theo DOM (`focusFirstInvalid`).
   * `detectChanges` trước: ô Khách (ct-select-for-api, không CVA) chỉ mang `ng-invalid` khi `errorText` đã vẽ; thân form hết `inert` (busy) trước khi đặt con trỏ.
   */
  private async revealErrors(): Promise<void> {
    if (this.destroyed) return;
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.host.nativeElement);
  }

  /** «Quay lại sửa» từ bước hồ sơ trùng (giữ mọi ô đã nhập). */
  backToForm(): void {
    this.step = 'form';
    this.candidates = [];
    this.outcome = null;
    this.form.get('candidateId')?.setValue(null, { emitEvent: false });
    this.cdr.markForCheck();
  }

  /** «Vẫn tạo hồ sơ mới» (chỉ Duplicate — R-06-09-11): hỏi xác nhận rồi gửi lại với forceCreate (ý định riêng). */
  async forceCreate(): Promise<void> {
    if (this.outcome !== 'Duplicate' || this.busy || this.hotelChanged) return;
    const turn = this.roleContext.currentDepartment;
    if (!(await this.askConfirm({
      title: this.translate.instant('reservation.guest.forceTitle'), message: this.translate.instant('reservation.guest.forceMessage'), icon: 'person_add', variant: 'warn',
      okLabel: this.translate.instant('reservation.guest.forceCreate'), cancelLabel: this.translate.instant('reservation.cancel'),
    }))) return;
    if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
    await this.save(true);
  }

  /** Hộp xác nhận ngắn của lõi; bấm hai lần không mở hai hộp. */
  private async askConfirm(data: ConfirmationDialogData): Promise<boolean> {
    if (this.asking) return false;
    this.asking = true;
    try {
      const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-sm', 'dialog-confirmation'] });
      return !!(await firstValueFrom(ref.afterClosed()));
    } finally {
      this.asking = false;
    }
  }

  /** Gửi lệnh của hộp theo `mode`; còn lỗi ⇒ lỗi dưới ô; lỗi máy chủ giữ hộp và giá trị (CMD-04 báo lỗi thì hiện nguyên văn, không gán khách). */
  async save(force = false): Promise<void> {
    if (this.blocked()) return;
    if (this.step === 'duplicate' && !force) { await this.useCandidate(); return; }
    if (!force && this.modeInvalid()) { await this.revealErrors(); return; }
    this.busy = true;
    this.serverNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const v = this.form.getRawValue();
      const status = this.data.room.status;
      const { checkIn, checkOut } = this.times;
      const room = this.data.room.id;
      const intent = force ? this.forceIntent : this.intent;
      let draft: object;
      let call: (id: string) => any;
      switch (this.mode) {
        case 'pick': { const d = buildAddGuest(room, Number(v.customerId), null, status, ''); draft = d; call = (id) => this.service.addGuest({ ...d, requestId: id }); break; }
        case 'new': {
          const d = buildAddNewGuest(room, { ...v, checkInTime: null, birthday: dateKey(v.birthday), grantEmailConsent: v.grantConsent === true, grantSmsConsent: v.grantConsent === true }, status, force, '');
          draft = d; call = (id) => this.service.addNewGuest({ ...d, requestId: id }); break;
        }
        case 'time': { const d = buildUpdateTime(this.data.guest!.id, checkIn, checkOut, status, ''); draft = d; call = (id) => this.service.updateGuestTime({ ...d, requestId: id }); break; }
        default: { const d = buildRemove(this.data.guest!.id, checkOut, status, ''); draft = d; call = (id) => this.service.removeGuest({ ...d, requestId: id }); break; }
      }

      const sent = await sendWithIntent(intent, fingerprintOf(draft), call);
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const result = this.responseAdapter.payload<ReservationGuestSaveResultDTO>(sent.res);
      const expectedCustomer = this.mode === 'pick' ? Number(v.customerId) : null;
      const matches = this.mode === 'time' || this.mode === 'remove' ? result?.reservationRoomCustomerId === this.data.guest?.id : expectedCustomer !== null ? result?.customerId === expectedCustomer : (result?.reservationRoomCustomerId ?? 0) > 0 || !!result?.outcome;
      if (kind === 'ok' || (kind === 'dup' && dupAccepted(sent.attempt, matches))) {
        if (result?.outcome === 'Existing' || result?.outcome === 'Duplicate') {
          // M4: chuyển sang BƯỚC hồ sơ trùng (cùng hộp) — tóm tắt ứng viên của máy chủ (GAP-1); máy chủ cũ chỉ có mã ⇒ dòng «Hồ sơ khách số …».
          this.outcome = result.outcome;
          this.nameMismatch = result.nameMismatch;
          const ids = result.outcome === 'Existing' && result.customerId ? [result.customerId] : result.candidateIds;
          this.candidates = result.candidates?.length ? result.candidates : ids.map((id) => ({ id, fullName: this.translate.instant('reservation.guest.candidate', { id }) }));
          this.form.get('candidateId')?.setValue(this.candidates.length === 1 ? this.candidates[0].id : null, { emitEvent: false });
          this.form.get('candidateId')?.markAsUntouched();   // #114: bước mới mở KHÔNG đỏ (lần bấm trước đã markAllAsTouched)
          this.step = 'duplicate';
          return;
        }
        if (this.mode === 'new' && !newGuestLanded(result)) {
          // #112: máy chủ báo «Created» mà KHÔNG có dòng khách (CMD-04 chạy chế độ dự kiến) ⇒ KHÔNG đóng hộp im lặng — giữ giá trị, báo chưa ghi
          this.serverNote = { tone: 'error', text: this.translate.instant('reservation.guest.failed') };
          return;
        }

        if (result?.messages?.length) this.gSnack.info({ title: this.translate.instant('reservation.guest.saved'), description: result.messages.join(' '), duration: 7000 });
        this.data.onChanged?.();
        this.close(true);
        return;
      }
      if (kind === 'dup') {
        // ERR-DUP KHÔNG tự coi là thành công: chỉ khi đúng lần đang làm — còn lại giữ hộp và cảnh báo (isSameDuplicate, lessons #22).
        this.serverNote = { tone: 'warn', text: this.translate.instant('reservation.dupWarn') };
        this.data.onChanged?.();
        return;
      }
      const message = sent.outcome.message || this.translate.instant('reservation.guest.failed');
      // G-4 (B-5): lỗi CMD-04 / lệnh có `field` ⇒ ĐÚNG ô (lõi placeServerFieldError — như Tạo đơn) + con trỏ vào ô (focusFirstInvalid — #114); field lạ / không field ⇒ dải cuối thân
      if (kind === 'field' && placeServerFieldError(this.form, sent.outcome.field, message)) {
        this.busy = false;
        await this.revealErrors();
        return;
      }
      this.serverNote = { tone: kind === 'state' || kind === 'busy' ? 'warn' : 'error', text: message };
      if (kind === 'state') this.data.onChanged?.();
    } catch {
      // mất phản hồi: giữ giá trị + mã chờ — báo rõ, không im lặng
      this.serverNote = { tone: 'warn', text: this.translate.instant('reservation.lost') };
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }

  /** «Dùng hồ sơ này» (bước hồ sơ trùng): gán qua lệnh gán khách có sẵn, một ý định riêng theo hồ sơ. */
  async useCandidate(): Promise<void> {
    const customerId = Number(this.form.get('candidateId')?.value);
    if (this.blocked()) return;
    if (!customerId) { await this.revealErrors(); return; }   // #114: lỗi «bắt buộc» dưới ô hồ sơ (validator) + con trỏ — lõi
    this.busy = true;
    const turn = this.roleContext.currentDepartment;
    try {
      const d = buildAddGuest(this.data.room.id, customerId, null, this.data.room.status, '');
      const intent = newReservationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `guest-use:${this.data.room.id}:${customerId}`);
      const sent = await sendWithIntent(intent, fingerprintOf(d), (id) => this.service.addGuest({ ...d, requestId: id }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const used = this.responseAdapter.payload<ReservationGuestSaveResultDTO>(sent.res);
      if (kind === 'ok' || (kind === 'dup' && dupAccepted(sent.attempt, used?.customerId === customerId))) {
        this.data.onChanged?.();
        this.close(true);
        return;
      }
      if (kind === 'dup') {
        // ERR-DUP KHÔNG tự coi là thành công: chỉ khi đúng lần đang làm — còn lại giữ hộp và cảnh báo (isSameDuplicate, lessons #22).
        this.serverNote = { tone: 'warn', text: this.translate.instant('reservation.dupWarn') };
        this.data.onChanged?.();
        return;
      }
      this.serverNote = { tone: 'error', text: sent.outcome.message || this.translate.instant('reservation.guest.failed') };
    } catch {
      // mất phản hồi: giữ hộp + mã chờ — báo rõ
      this.serverNote = { tone: 'warn', text: this.translate.instant('reservation.lost') };
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }
}
