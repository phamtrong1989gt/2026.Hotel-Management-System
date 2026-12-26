// create/room-plan-create.component.ts — M5 «Tạo đơn từ sơ đồ phòng» (screens.yaml RoomPlanCreateDialog: form-dialog, dialog-2xl, CHỈ tạo; F-05-04 M1, key K02 RoomPlan/CreateReservation).
// ĐỔI 2026-12-08 theo dev («bố cục nên giống tạo mới», bản mẫu đã chốt): bố cục = hộp Tạo đơn «Thêm mới» của Đặt phòng, khác DUY NHẤT là khối «Chọn phòng» liệt kê phòng ĐÃ CHỌN trên Lịch
// (số người + giá tay TỪNG PHÒNG). Giá tham khảo, đặt cọc, tạm giữ, gắn hồ sơ khách, «Khách đoàn». Dữ liệu tra cứu + giá đọc bằng endpoint ĐỌC của Reservation (Reservation/Index);
// luật ô = CÙNG hàm của «Thêm mới» (reservation.create.util — không viết lại); lệnh dựng bằng `buildCreateCommand`.
// Giữ nguyên: nút lưu KHOÁ tới khi nạp + CheckRooms xong (lessons #27) và khi có phòng không đặt được; MỘT RequestId cho ý định (`RequestIntent` — lessons #22; mã mới chỉ sau OK / ERR-DUP đúng lần);
// dừng sau mỗi await khi hộp đóng / khách sạn đổi / hộp «bỏ thay đổi» mở (lessons #25); khách sạn đổi ⇒ GIỮ hộp, khoá ghi; đóng khi có sửa ⇒ hỏi «bỏ thay đổi»; lỗi máy chủ có `field` lên đúng ô (Rooms[j].* lên đúng dòng phòng), còn lại ở chân hộp; ERR-ROOM ⇒ Lịch nạp lại.

import { ChangeDetectionStrategy, Component, ElementRef, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable, Subject, Subscription, firstValueFrom, forkJoin, of } from 'rxjs';
import { catchError, debounceTime, distinctUntilChanged, filter, map, switchMap, tap } from 'rxjs/operators';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { SimpleTableColumn } from '@ui/simple-table';
import { UNSAVED_CHANGES_DIALOG_ID, confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { GErrorStateComponent } from '@ui/states';
import type { ContextChange } from '@core/services/role-context.service';
import { appSessionStorage } from '@core/storage/ns-storage';
import { placeServerFieldError, serverErrorText } from '@core/utils/server-field-error.util';
import { LoadGate } from '../../../shared/stable-load.util';
import { RequestIntent, isSameDuplicate, pendingKey, readCommandOutcome } from '../../../shared/request-intent.util';
import { ReservationService } from '../../reservation/reservation.service';
import { revealInvalidFields } from '../../reservation/reservation.write-base';
import { ReservationManualPriceData, ReservationManualPriceDialogComponent } from '../../reservation/create/reservation-manual-price-dialog.component';
import type { ReservationFormContextDTO, ReservationPriceNightDTO, ReservationPriceQuoteDTO } from '../../reservation/reservation.command.model';
import { cleaned } from '../../reservation/reservation.form.util';
import { readMoney } from '../../reservation/reservation.edit.util';
import { systemDayText } from '../../reservation/reservation.detail.util';
import { moneyText } from '../../reservation/reservation.list.util';
import { TimeMarks, dateOfStamp, liveBusinessNow, liveServerNow, receiveMarks } from '../../reservation/time-marks.util';
import { ReservationPartnerGroupOption, ReservationPartnerOption, dialogContextReaction, partnerChoices, partnerGroupChoices } from '../../reservation/reservation.ui.util';
import {
  CREATE_COLUMN_WIDTHS, CreateCustomerOption, CreatePriceView, DepositErrorKey, DepositMoneyRead, ManualPriceResult, RENTAL, beforeSystemDate, bookingNameOf, checkOutMinDay,
  checkOutNotAfter, composeStay, createFieldError, createServerTarget, createSummary, customerFill, customerKey, defaultPartnerFill, defaultPaymentId, depositChoice, depositIssue,
  depositRefShown, depositSummary, enterSaves, groupOfPartner, holdUntilIssue, hoursIssue, mustClearHidden, nightsTip, ordererEmailIssue, ordererPhoneIssue, overCapacity,
  partnerAfterGroupChange, partnerGroupEmpty, partnerSourceOf, positiveId, priceView, pushCheckOut, rowEstimate, selectedNightsNet, solePartnerPick, standardTimes, stayLength, stayTooLong,
  stockQuery, timeKey,
} from '../../reservation/reservation.create.util';
import { RoomPlanRoomCheckDTO, RoomPlanRoomDTO, RoomPlanSaveResultDTO } from '../room-plan.model';
import { RoomPlanService } from '../room-plan.service';
import { reservationRoleKey } from '../room-plan.links';
import {
  CreateDraft, buildCreateCommand, createBlockKey, fingerprintOf, mustStop, needsCalendarReload, outcomeKind, roomErrorTarget, splitChecks, stampToDate, stayOf, stayParts, storedStay, toStamp,
} from '../room-plan.util';
import { stayFits } from '../parts/room-plan-hours.util';

/** Một phòng đã chọn trên Lịch. */
export interface RoomPlanPickedRoom { id: number; code: string; roomTypeName: string; }

export interface RoomPlanCreateData {
  rooms: RoomPlanPickedRoom[];
  /** Ngày của ô đầu / ô cuối ('yyyy-MM-dd'); mỗi ô là một đêm. */
  firstDay: string;
  lastDay: string;
  /** Mở từ thang Giờ: đoạn giờ đã quét + loại thuê điền sẵn (R-05-04-5). */
  stay?: { checkIn: string; checkOut: string; rentalType: 0 | 1 };
  systemDate: string;
  modulePrefix: string;
  moduleName: string;
  roleKey: any;
  /** Tạo xong: Lịch nạp lại, báo MỘT câu «Đã tạo đơn [mã]» kèm cảnh báo của máy chủ (nếu có); `open` ⇒ mở hộp đơn của MOD-06. */
  onCreated: (reservationId: number, bookingReference: string, open: boolean, warnings: string[]) => void;
  /** ERR-ROOM / ERR-DUP / phòng không còn đặt được ⇒ Lịch nạp lại ở nền. */
  onRoomConflict: () => void;
}

/** Một dòng của bảng «Chọn phòng» (phòng đã chọn trên Lịch). */
export interface RoomPlanCreateRow {
  id: number;
  code: string;
  roomTypeName: string;
  /** Loại phòng + sức chứa lấy từ CheckRooms (null = chưa kiểm xong). */
  roomTypeId: number | null;
  capacity: number | null;
  form: FormGroup;
  options: any;
  /** Giá tay của RIÊNG phòng này (null = theo bảng giá). */
  manual: { price: number; reason: string } | null;
  /** Giá tham khảo từng đêm của loại phòng (GetPriceQuote). */
  nights: ReservationPriceNightDTO[];
  priceMissing: string | null;
  /** Câu CheckRooms «không đặt được» (nguyên văn máy chủ). */
  error: string | null;
  /** Câu máy chủ về giá tay của phòng này (sau khi bấm lưu). */
  manualError: string | null;
}

/** Ô của form có thể nhận lỗi máy chủ nhưng KHÔNG có trên màn trong trạng thái hiện tại ⇒ câu lên chân hộp. */
const NEVER_SHOWN = ['ordererCustomerId'];

@Component({
  selector: 'app-room-plan-create',
  templateUrl: './room-plan-create.component.html',
  imports: [SharedModule, CtSelectForApiComponent, GErrorStateComponent],
  providers: [RoomPlanService, ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RoomPlanCreateComponent extends BaseDialogModuleComponent<RoomPlanRoomDTO, never, RoomPlanService> implements OnInit, OnDestroy {
  override moduleName = 'RoomPlan';
  override modulePrefix = 'room-plan';

  readonly RENTAL = RENTAL;
  loading = true;
  /** Kiểm phòng (CheckRooms) qua LoadGate: dấu chờ nhỏ ở đầu khối Phòng khi chờ > 250 ms, nội dung cũ GIỮ NGUYÊN tới khi có kết quả mới; nút ghi khoá (blockKey 'checking'). */
  readonly checkGate = new LoadGate(() => this.cdr.markForCheck());
  /** Đang chờ máy chủ kiểm phòng (đọc cổng nạp) — khoá nút ghi. */
  get checking(): boolean { return this.checkGate.pending; }
  /** Bắt đầu / kết thúc chờ kiểm — chuyển cho cổng nạp (trễ hiện 250 ms). */
  set checking(value: boolean) { this.checkGate.set(value); }
  busy = false;
  saving: 'open' | 'close' | null = null;
  context: ReservationFormContextDTO | null = null;
  /** Mốc giờ máy chủ của ngữ cảnh đang dùng (A-233). */
  private marks: TimeMarks | null = null;
  rows: RoomPlanCreateRow[] = [];
  columns: SimpleTableColumn<RoomPlanCreateRow>[] = [];
  /** Câu lỗi kiểm phòng (nguyên văn máy chủ) — khác rỗng ⇒ khoá lưu. */
  checkErrors: string[] = [];
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;
  /** Câu báo mốc 00:00 đã được đổi sang giờ chuẩn (thuê Theo ngày); sửa giờ tay thì tắt. `stdNoteSlot` = giữ chỗ để khối dưới không nhảy. */
  stayNote = '';
  stdNoteSlot: boolean;
  /** Khách sạn đổi khi hộp đang mở ⇒ giữ hộp + dữ liệu, khoá hai nút ghi. */
  hotelChanged = false;
  /** Khách sạn đổi khi lệnh đặt phòng ĐANG GỬI ⇒ đơn (và cọc) có thể đã được tạo ở khách sạn cũ — chân hộp phải nói rõ. */
  private sentThenSwitched = false;
  /** Lệnh đặt phòng đã được phát đi và chưa có phản hồi (khác `busy`: `busy` còn bao cả bước kiểm phòng lại TRƯỚC khi gửi — lúc đó chưa gửi gì). */
  private sending = false;
  /** Nạp ngữ cảnh lỗi (câu máy chủ, '' khi lỗi mạng; null = không lỗi) ⇒ khung lỗi + «Thử lại». */
  contextError: string | null = null;
  /** CheckRooms lỗi (không phải «phòng không đặt được») ⇒ khung lỗi + «Thử lại» ở khối Phòng. */
  checkFailure: string | null = null;
  /** Đang tra giá tham khảo ⇒ khoá ghi (tổng đang hiện còn là giá cũ). */
  pricing = false;
  /** Vừa sửa khung ở, chưa kiểm lại phòng (đang gộp lượt gõ) ⇒ khoá ghi. */
  private stayPending = false;
  private roomsDropped = false;
  private readonly openedDepartment: number;
  minCheckIn: Date | undefined;
  minCheckOut: Date | undefined;
  groupOptions: { id: number; name: string }[] = [];
  groupInitial$: Observable<{ id: number; name: string }[]> = of([]);
  readonly groupQuery: Record<string, string> = { activeOnly: 'true' };
  groupLabel: string | null = null;
  partnerInitial$: Observable<ReservationPartnerOption[]> = of([]);
  partnerQuery: Record<string, string> | null = null;
  partnerLabel: string | null = null;
  customerHits: CreateCustomerOption[] = [];
  linkedCustomerName: string | null = null;

  private partnerGroup: { id: number; name: string | null } | null = null;
  private emptyPartnerGroupId: number | null = null;
  private checkSeq = 0;
  private destroyed = false;
  private readonly subs = new Subscription();
  private readonly stayEdited$ = new Subject<void>();
  private readonly price$ = new Subject<void>();
  private readonly customerSearch$ = new Subject<string | null>();
  /** Ý định gửi lệnh: sinh MỘT lần khi mở hộp (lessons #22). */
  private readonly intent: RequestIntent;
  /** Khoá quyền `Reservation/SetManualPrice` và `Reservation/Create` (đặt cọc) — chưa seed ⇒ khoá giả, fail-closed. */
  private readonly manualPriceRole: string;
  private readonly depositRole: string;
  private readonly reservations: ReservationService;
  /** Phần tử gốc của hộp — `revealInvalidFields` tìm ô lỗi ĐẦU theo DOM trong phần tử này. */
  private readonly host: HTMLElement;

  readonly trackRoom = (_i: number, row: RoomPlanCreateRow): number => row.id;
  readonly toneOf = (row: RoomPlanCreateRow): 'error' | null => (row.error ? 'error' : null);
  readonly hasError = (row: RoomPlanCreateRow): boolean => !!row.error;

  /** Dựng form: tên ô = form «Thêm mới» (nhãn `reservation.form.<ô>`), luật thuộc ô = VALIDATOR của ô (cùng hàm của «Thêm mới» — Validate = CHỈ lõi, UL31). */
  constructor(
    dialogRef: MatDialogRef<RoomPlanCreateComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: RoomPlanCreateData,
    injector: Injector,
  ) {
    super(injector, RoomPlanService, dialogRef);
    this.reservations = injector.get(ReservationService);
    this.intent = new RequestIntent(appSessionStorage, pendingKey('room-plan', this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'create'));
    this.manualPriceRole = reservationRoleKey(this.roleContext)['SetManualPrice'];
    this.depositRole = reservationRoleKey(this.roleContext)['Create'];
    this.host = injector.get(ElementRef).nativeElement as HTMLElement;
    this.openedDepartment = this.roleContext.currentDepartment;
    this.stdNoteSlot = !!data.stay && !!storedStay(data.stay, RENTAL.Day, null, null)?.changed;
    this.form = this.fb.group({
      rentalType: [data.stay?.rentalType ?? RENTAL.Day],
      rentalHour: [data.stay?.rentalType === RENTAL.Hour],   // công tắc «Thuê theo giờ» (D10, 2026-12-24): ô thật của form (lỗi máy chủ / viền đỏ do lõi); giá trị gửi đi vẫn là rentalType 0 / 1
      stayFrom: [null, [Validators.required, (c: AbstractControl) => this.checkInPastError(c.value)]],
      stayTo: [null, (c: AbstractControl) => this.checkOutError(c.value)],
      timeIn: [null, Validators.required],
      timeOut: [null, (c: AbstractControl) => (this.rentalType !== RENTAL.Hour && !c.value ? { required: true } : null)],
      stayHours: [1, (c: AbstractControl) => hoursIssue(this.rentalType, c.value)],
      partnerGroupId: [null, Validators.required],
      partnerId: [null, Validators.required],
      bookingStatusId: [null],
      onlineCode: ['', Validators.maxLength(100)],
      isBreakfast: [false],
      isVisitors: [false],
      bookingName: ['', Validators.maxLength(100)],
      isHold: [false],
      holdUntil: [null, (c: AbstractControl) => holdUntilIssue(this.form?.get('isHold')?.value, toStamp(c.value), liveBusinessNow(this.marks) ?? '')],
      note: ['', Validators.maxLength(2000)],
      ordererCustomerId: [null],
      ordererFullName: ['', [Validators.required, (c: AbstractControl) => (cleaned(c.value) === null ? createFieldError('name', 'required') : null), Validators.maxLength(100)]],
      ordererPhone: ['', (c: AbstractControl) => ordererPhoneIssue(c.value, this.form?.get('ordererEmail')?.value)],
      ordererEmail: ['', (c: AbstractControl) => ordererEmailIssue(c.value, this.form?.get('ordererPhone')?.value)],
      paymentId: [null, [Validators.required, (c: AbstractControl) => (positiveId(c.value) ? null : createFieldError('payment', 'required'))]],
      depositAmount: [null, (c: AbstractControl) => this.depositError(c, 'depositAmount')],
      depositServiceId: [null, (c: AbstractControl) => this.depositError(c, 'depositServiceId')],
      depositPaymentRef: ['', [(c: AbstractControl) => this.depositError(c, 'depositPaymentRef'), Validators.maxLength(50)]],
    });
    this.rows = [...(data.rooms ?? [])].sort((a, b) => a.code.localeCompare(b.code, 'vi', { numeric: true })).map((room) => this.newRow(room));
  }

  /** Dựng nhãn ô, gắn các lượt nghe (khung ở, nhóm đối tác, người đặt, cọc), rồi nạp ngữ cảnh. */
  ngOnInit(): void {
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, 'reservation.form');
    this.controlOptions['rentalHour'].label = 'room-plan.create.rentalHour';   // nhãn riêng của hộp (cùng chữ «Thuê theo giờ» với hộp Thêm mới)
    this.buildColumns();
    const on = (name: string, run: () => void): void => { this.subs.add(this.form.get(name)!.valueChanges.subscribe(() => run())); };
    on('rentalType', () => this.onRentalChanged());
    on('rentalHour', () => this.onRentalHourToggled());
    on('stayFrom', () => this.onStayFromChanged());
    for (const name of ['stayTo', 'timeIn', 'timeOut', 'stayHours']) on(name, () => this.onStayEdited());
    on('partnerGroupId', () => { this.onGroupChanged(); this.price$.next(); });
    on('isVisitors', () => this.clearHidden('bookingName', this.form.get('isVisitors')?.value === true));
    on('isHold', () => this.clearHidden('holdUntil', this.form.get('isHold')?.value === true));
    on('ordererPhone', () => this.revalidate('ordererEmail'));
    on('ordererEmail', () => this.revalidate('ordererPhone'));
    on('depositAmount', () => { this.revalidate('depositServiceId'); this.revalidate('depositPaymentRef'); });
    on('depositServiceId', () => this.onDepositServiceChanged());
    const who = (): void => { const v = this.form.getRawValue(); this.customerSearch$.next(customerKey(v.ordererFullName, v.ordererPhone, v.ordererCustomerId)); };
    for (const name of ['ordererFullName', 'ordererPhone', 'ordererCustomerId']) on(name, who);

    // Nhịp gộp lượt gõ: CHỈ kiểm khi khung còn «chưa kiểm» (`stayPending`). Một lượt kiểm trực tiếp (`save()`, «Thử lại», bỏ phòng…) đã tắt cờ này ⇒ nhịp đến sau KHÔNG chạy thêm lượt thừa
    // (lượt thừa thay lượt của `save()` ⇒ Lưu thoát im lặng; hoặc chạy sau lệnh Create và thấy phòng bị chính đơn đó chiếm ⇒ khoá nút «gửi lại»).
    this.subs.add(this.stayEdited$.pipe(debounceTime(400), filter(() => this.stayPending)).subscribe(() => this.recheck()));
    this.subs.add(this.price$.pipe(tap(() => { this.pricing = true; this.cdr.markForCheck(); }), switchMap(() => this.fetchPrices())).subscribe((quotes) => this.applyPrices(quotes)));
    this.subs.add(this.customerSearch$.pipe(
      debounceTime(350),
      distinctUntilChanged(),
      switchMap((key) => (key ? this.reservations.searchCustomers(key).pipe(map((res) => this.responseAdapter.payload<CreateCustomerOption[]>(res) ?? []), catchError(() => of([]))) : of([]))),
    ).subscribe((hits) => {
      if (this.destroyed) return;
      this.customerHits = this.form.get('ordererCustomerId')?.value ? [] : hits.slice(0, 3);
      this.cdr.markForCheck();
    }));
    this.loadContext();
  }

  /** Đóng hộp ⇒ bỏ mọi lượt đang bay (lessons #25). */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.subs.unsubscribe();
    this.checkGate.dispose();
  }

  /** Ngữ cảnh đổi khi hộp mở (như «Thêm mới»): CHỈ khi khách sạn THẬT đổi ⇒ giữ hộp + giá trị đã nhập, khoá hai nút ghi, báo; danh mục / làm mới tài khoản cùng khách sạn ⇒ bỏ qua. */
  protected override onContextChanged(change: ContextChange): void {
    if (dialogContextReaction(change, this.openedDepartment, this.roleContext.currentDepartment) !== 'lock') return;
    this.hotelChanged = true;
    if (this.sending) this.sentThenSwitched = true;
    this.cdr.markForCheck();
  }

  // ───────────────────────────── Đóng hộp ─────────────────────────────

  /** Người dùng đã sửa gì so với lúc điền sẵn (ô, số người, giá tay, bỏ phòng). */
  get hasChanges(): boolean { return this.form.dirty || this.roomsDropped || this.rows.some((r) => r.form.dirty || !!r.manual); }

  /** × đầu hộp ([canClose]) và nút «Huỷ»: đang lưu ⇒ không đóng; có sửa ⇒ hỏi «Bỏ thay đổi chưa lưu?» của lõi. */
  readonly canCloseDialog = async (): Promise<boolean> => {
    if (this.busy) return false;
    return !this.hasChanges || !!(await firstValueFrom(confirmDiscard(this.dialog, this.translate)));
  };

  /** Nút «Huỷ». */
  async requestClose(): Promise<void> {
    if (await this.canCloseDialog()) this.close();
  }

  /** Enter ở một ô CHỮ một dòng (Họ tên · Điện thoại · Email · Tên đặt phòng · ghi chú ngắn…) ⇒ «Đặt phòng» (như «Thêm mới»); ô đã tự dùng phím này (chọn trong danh sách / lịch) thì thôi. */
  onEnter(event: Event): void {
    const target = event.target as HTMLElement | null;
    const field = target?.closest?.('[data-field]')?.getAttribute('data-field') ?? null;   // chỉ ô CHỮ một dòng của ENTER_SAVE_FIELDS (hộp Thêm mới — dev 2026-12-24, D3); ô số / ngày / tìm giữ nghĩa riêng của Enter
    if (event.defaultPrevented || !enterSaves(target?.tagName, !this.busy && this.blockKey === null, field)) return;
    event.preventDefault();
    void this.save(false);
  }

  // ───────────────────────────── Nạp ─────────────────────────────

  /** Ngữ cảnh form của «Thêm mới» (ngày hệ thống, giờ chuẩn, CF-10, thanh toán, nguồn đặt phòng, đối tác mặc định, dịch vụ cọc) + nhóm đối tác; xong thì điền sẵn và kiểm phòng. */
  loadContext(): void {
    if (this.hotelChanged) return;
    this.loading = true;
    this.contextError = null;
    const dept = this.roleContext.currentDepartment;
    const failed = (message?: string | null): void => {
      this.loading = false;
      this.contextError = message || '';
      this.cdr.markForCheck();
    };
    this.subs.add(forkJoin({ res: this.reservations.formContext(), groups: this.reservations.partnerGroups('', true).pipe(catchError(() => of(null))) }).subscribe({
      next: ({ res, groups }) => {
        if (this.destroyed) return;
        // Khách sạn đổi giữa lúc nạp ⇒ bỏ dữ liệu cũ nhưng TẮT chờ (không khoá cứng khung).
        if (mustStop(false, dept, this.roleContext.currentDepartment, false)) { this.loading = false; this.cdr.markForCheck(); return; }
        const outcome = this.responseAdapter.mutation(res);
        this.context =outcome.ok ? this.responseAdapter.payload<ReservationFormContextDTO>(res) ?? null : null;
        this.marks = receiveMarks(this.context?.timeMarks);
        if (!this.context) { failed(outcome.message); return; }
        this.loading = false;
        const edited = this.form.dirty;
        this.groupOptions = partnerGroupChoices(groups ? this.responseAdapter.payload<ReservationPartnerGroupOption[]>(groups) ?? null : null, 'name') as { id: number; name: string }[];
        this.groupInitial$ = of(this.groupOptions);
        this.minCheckIn = this.systemDate ? stampToDate(`${this.systemDate.slice(0, 10)}T00:00`) : undefined;
        this.applyStay(this.rentalType);
        this.applyDefaultPartner();
        const payment = defaultPaymentId(this.context.payments, this.form.get('paymentId')?.value);
        if (payment !== null) this.form.patchValue({ paymentId: payment }, { emitEvent: false });
        this.form.patchValue({ depositServiceId: depositChoice(this.context.depositServices, this.context.defaultDepositServiceId) }, { emitEvent: false });
        if (!edited) this.form.markAsPristine();   // điền sẵn không phải «thay đổi của người dùng»
        this.recheck();
        this.cdr.markForCheck();
      },
      error: () => failed(),
    }));
  }

  /** Ngày hệ thống của khách sạn (ngữ cảnh; chưa nạp ⇒ ngày của Lịch). */
  get systemDate(): string { return String(this.context?.systemDate || this.data.systemDate || ''); }

  /** Badge «Ngày HT: …» ở đầu hộp — cùng cách hiện với «Thêm mới». */
  get systemDayBadge(): string | null { return systemDayText(this.systemDate || null, (i) => this.translate.instant(`reservation.grid.dow.${i}`)); }

  // ───────────────────────────── Lưu trú ─────────────────────────────

  /** Loại thuê đang chọn (Theo ngày / Theo giờ). */
  get rentalType(): 0 | 1 { return this.form?.get('rentalType')?.value === RENTAL.Hour ? RENTAL.Hour : RENTAL.Day; }   // form? — validator gọi cả lúc dựng form
  /** Đang thuê Theo giờ. */
  get isHour(): boolean { return this.rentalType === RENTAL.Hour; }

  /**
   * Công tắc «Thuê theo giờ» (mặc định TẮT = Theo ngày; dev 2026-12-24 chốt D10 — thay cụm chọn «Theo ngày / Theo giờ»; cùng cách và cùng tên ô `rentalHour` với hộp Thêm mới): bật ⇒ ô `rentalType` = Theo giờ, tắt ⇒ Theo ngày.
   * Giá trị gửi lên vẫn 0 / 1. Tác dụng phụ: đặt `rentalType` (phát `valueChanges` ⇒ `onRentalChanged`).
   */
  private onRentalHourToggled(): void {
    const next = this.form.get('rentalHour')?.value === true ? RENTAL.Hour : RENTAL.Day;
    const control = this.form.get('rentalType');
    if (control && control.value !== next) control.setValue(next);
  }

  /** Mốc nhận / trả 'yyyy-MM-ddTHH:mm' ghép từ các ô (cùng cách «Thêm mới» — `composeStay`). */
  private stay(): { checkIn: string | null; checkOut: string | null } {
    const v = this.form.getRawValue();
    return composeStay(this.rentalType, { from: v.stayFrom, to: v.stayTo, timeIn: v.timeIn, timeOut: v.timeOut, hours: v.stayHours });
  }

  /** Điền khung ở theo vùng chọn (F-05-04 bước 3; thuê giờ — OQ-M05-038). Mở từ thang Giờ ⇒ giữ đoạn đã quét khi hợp loại thuê (R-05-04-15). */
  private applyStay(rentalType: number): void {
    const picked = this.data.stay;
    const [stdIn, stdOut] = [this.context?.checkInTimeStandard, this.context?.checkOutTimeStandard];
    const swiped = picked && stayFits(picked, rentalType) ? storedStay(picked, rentalType, stdIn, stdOut) : null;
    this.stayNote = swiped?.changed ? this.translate.instant('room-plan.create.stdTime') : '';
    const stay = swiped ?? stayOf([this.data.firstDay, this.data.lastDay], { start: 0, end: 1 }, rentalType, this.systemDate, stdIn, stdOut, dateOfStamp(liveServerNow(this.marks)));   // giờ MÁY CHỦ (A-233); ngày hệ thống của HỘP (VW-01), không phải của trang — R-05-04-3
    if (stay) this.form.patchValue(stayParts(stay), { emitEvent: false });
    for (const name of ['stayTo', 'timeOut', 'stayHours']) this.revalidate(name);   // luật ô phụ thuộc kiểu thuê
    this.refreshCheckOutMin();
  }

  /** Đổi loại thuê ⇒ điền lại khung mặc định, bỏ giá tay khi Theo giờ (R-05-04-19), đổi tiêu đề cột giá, kiểm lại phòng. */
  private onRentalChanged(): void {
    this.form.get('rentalHour')?.setValue(this.isHour, { emitEvent: false });   // công tắc luôn khớp kiểu thuê (kể cả khi kiểu thuê được đặt từ chỗ khác ngoài công tắc)
    this.applyStay(this.rentalType);
    if (this.isHour) this.rows = this.rows.map((r) => ({ ...r, manual: null, manualError: null }));
    this.buildColumns();
    this.recheck();
  }

  /** Đổi Ngày nhận (thuê ngày): Ngày trả ≤ Ngày nhận ⇒ tự đẩy = Ngày nhận + 1. */
  private onStayFromChanged(): void {
    if (!this.isHour) {
      const v = this.form.getRawValue();
      const next = pushCheckOut(v.stayFrom, v.stayTo);
      if (next) this.form.get('stayTo')?.setValue(stampToDate(`${next}T00:00`), { emitEvent: false });
    }
    this.revalidate('stayTo');
    this.refreshCheckOutMin();
    this.onStayEdited();
  }

  /** Người dùng sửa khung ở ⇒ ẩn câu đổi giờ chuẩn, kiểm lại phòng + giá (gộp lượt gõ 0,4 giây). */
  private onStayEdited(): void {
    this.stayNote = '';
    this.stayPending = true;
    this.stayEdited$.next();
    this.cdr.markForCheck();
  }

  /** Thuê Theo ngày mà ô giờ là 00:00: máy chủ coi là chưa nhập giờ và lưu giờ chuẩn ⇒ đổi NGAY trên ô khi rời ô (như lúc điền sẵn) kèm câu báo. Đổi giờ = đổi khung ⇒ khoá ghi tới khi kiểm phòng lại (`standardize`). */
  applyStandardTimes(): void {
    this.standardize();
  }

  /**
   * Đổi 00:00 sang giờ chuẩn nếu đang thuê Theo ngày. Trả `true` khi THẬT SỰ đổi ô giờ: khung đã khác khung của lần kiểm phòng gần nhất ⇒ bật `stayPending` (khoá ghi như mọi lần sửa khung)
   * và hẹn kiểm lại; `save()` dùng kết quả này để kiểm NGAY trên khung mới trước khi gửi (R-05-04-5 / R-05-04-23).
   */
  private standardize(): boolean {
    if (this.isHour) return false;
    const standard = standardTimes(this.context?.checkInTimeStandard, this.context?.checkOutTimeStandard);
    let changed = false;
    for (const name of ['timeIn', 'timeOut'] as const) {
      const control = this.form.get(name)!;
      if (timeKey(control.value) !== '00:00' || standard[name] === '00:00') continue;
      control.setValue(standard[name], { emitEvent: false });
      changed = true;
    }
    if (!changed) return false;
    this.stdNoteSlot = true;
    this.stayNote = this.translate.instant('room-plan.create.stdTime');
    this.stayPending = true;
    this.stayEdited$.next();
    this.cdr.markForCheck();
    return true;
  }

  /** Đặt ngày trả sớm nhất mà lịch cho chọn (sau ngày nhận một đêm). */
  private refreshCheckOutMin(): void {
    const min = checkOutMinDay(this.form.get('stayFrom')?.value);
    this.minCheckOut = min ? stampToDate(`${min}T00:00`) : undefined;
  }

  /** Luật ô Ngày nhận: không trước ngày hệ thống. */
  private checkInPastError(value: unknown): ValidationErrors | null {
    return beforeSystemDate(value, this.systemDate) ? { checkInPast: { messageKey: 'reservation.create.err.checkInPast' } } : null;
  }

  /** Luật ô Ngày trả (thuê ngày): bắt buộc, sau ngày nhận, không quá số đêm tối đa. */
  private checkOutError(value: unknown): ValidationErrors | null {
    if (!this.form || this.isHour) return null;
    if (!value) return { required: true };
    const from = this.form.get('stayFrom')?.value;
    if (checkOutNotAfter(this.rentalType, from, value)) return { checkOutOrder: { messageKey: 'reservation.create.err.stayOrder' } };
    return stayTooLong(from, value) ? { stayTooLong: { messageKey: 'reservation.create.err.stayTooLong' } } : null;
  }

  /** Chip cạnh tiêu đề khối: «n đêm» / «Trả lúc HH:mm dd/MM». */
  get lengthText(): string {
    const s = this.stay();
    if (this.isHour) {
      const out = s.checkOut;
      return out ? this.translate.instant('reservation.create.checkOutAt', { t: `${out.slice(11, 16)} ${out.slice(8, 10)}/${out.slice(5, 7)}` }) : '—';
    }
    const len = stayLength(RENTAL.Day, s.checkIn, s.checkOut, null);
    return len ? this.translate.instant('reservation.create.nights', { n: len.n }) : '—';
  }

  // ───────────────────────────── Nguồn khách ─────────────────────────────

  /** Địa chỉ tìm nhóm đối tác của ô tìm (endpoint đọc của Đặt phòng). */
  get groupApiUrl(): string { return this.reservations.partnerGroupSearchUrl; }
  /** Địa chỉ tìm đối tác của ô tìm (endpoint đọc của Đặt phòng). */
  get partnerApiUrl(): string { return this.reservations.partnerSearchUrl; }
  /** Đã chọn nhóm đối tác (có nhóm mới tra được giá và đối tác). */
  get hasGroup(): boolean { return positiveId(this.form.get('partnerGroupId')?.value); }

  /** Mở hộp: đối tác mặc định «Khách lẻ» ⇒ điền sẵn nhóm + đối tác. */
  private applyDefaultPartner(): void {
    const fill = defaultPartnerFill(this.context?.defaultPartner);
    if (!fill) return;
    this.groupLabel = cleaned(this.context?.defaultPartner?.partnerGroupName) ?? this.groupOptions.find((x) => x.id === fill.partnerGroupId)?.name ?? `#${fill.partnerGroupId}`;
    this.form.patchValue({ partnerGroupId: fill.partnerGroupId, partnerId: fill.partnerId }, { emitEvent: false });
    this.partnerGroup = { id: fill.partnerGroupId, name: null };
    this.partnerLabel = fill.name;
    this.setPartnerSource(fill.partnerGroupId);
  }

  /** Nạp danh sách đối tác ban đầu của nhóm (gọi SearchPartners) và đặt tham số tìm cho ô Đối tác. */
  private setPartnerSource(groupId: unknown): void {
    const source = partnerSourceOf<Observable<ReservationPartnerOption[]>>(groupId,
      (id) => this.reservations.partners('', true, id).pipe(
        map((res) => partnerChoices(this.responseAdapter.payload<ReservationPartnerOption[]>(res))),
        tap((list) => { this.emptyPartnerGroupId = list.length === 0 ? id : null; this.pickSolePartner(id, list); this.cdr.markForCheck(); }),
        catchError(() => of([]))),
      () => of([]));
    this.emptyPartnerGroupId = null;
    this.partnerQuery = source.query;
    this.partnerInitial$ = source.initial;
  }

  /** Nhóm có đúng MỘT đối tác ⇒ chọn sẵn (như «Thêm mới»). */
  private pickSolePartner(groupId: number, list: ReservationPartnerOption[]): void {
    const sole = solePartnerPick(list, groupId, this.form.get('partnerGroupId')?.value, this.form.get('partnerId')?.value);
    if (!sole) return;
    this.form.get('partnerId')?.setValue(sole.id);
    this.partnerGroup = { id: groupId, name: cleaned(sole.partnerGroupName) };
    this.partnerLabel = sole.name ?? null;
  }

  /** Đổi nhóm ⇒ nạp đối tác của nhóm mới, bỏ đối tác không còn thuộc nhóm. */
  private onGroupChanged(): void {
    const groupId = this.form.get('partnerGroupId')?.value;
    this.setPartnerSource(groupId);
    const partner = this.form.get('partnerId');
    if (partner?.value !== null && partnerAfterGroupChange(partner?.value, this.partnerGroup?.id, groupId) === null) {
      partner?.setValue(null, { emitEvent: false });
      this.partnerGroup = null;
      this.partnerLabel = null;
    }
    this.cdr.markForCheck();
  }

  /** Người dùng chọn nhóm ở ô tìm ⇒ nhớ tên và ghi vào form. */
  onGroupPicked(value: unknown, items: readonly { id: number; name?: string | null }[]): void {
    const id = value === '' || value === undefined || value === null ? null : Number(value);
    this.groupLabel = items.find((x) => x && x.id === id)?.name ?? (id === null ? null : this.groupLabel);
    this.pick('partnerGroupId', id);
  }

  /** Người dùng chọn đối tác ở ô tìm ⇒ ghi vào form, nhớ nhóm và tên của đối tác. */
  onPartnerPicked(value: unknown, items: ReservationPartnerOption[]): void {
    const id = value === '' || value === undefined || value === null ? null : Number(value);
    this.pick('partnerId', id);
    this.partnerGroup = groupOfPartner(id, items);
    this.partnerLabel = items.find((x) => x && x.id === id)?.name ?? null;
  }

  /** Ghi giá trị chọn từ ô tìm vào form và coi ô là đã sửa / đã chạm. */
  private pick(name: string, value: number | null): void {
    const control = this.form.get(name);
    control?.setValue(value);
    control?.markAsDirty();
    control?.markAsTouched();
  }

  /** Câu lỗi của hai ô tìm (ô tìm của lõi nhận CÂU đã dịch): lỗi máy chủ thắng; trống đã chạm / đã bấm lưu ⇒ câu của «Thêm mới». */
  get groupError(): string | null {
    const control = this.form.get('partnerGroupId');
    return serverErrorText(control) ?? (control?.touched && control.invalid ? this.translate.instant('reservation.create.err.partnerGroup') : null);
  }

  /** Câu lỗi của ô Đối tác (máy chủ thắng; nhóm chưa có đối tác thì nói rõ). */
  get partnerError(): string | null {
    const control = this.form.get('partnerId');
    const empty = partnerGroupEmpty(this.form.get('partnerGroupId')?.value, this.emptyPartnerGroupId);
    return serverErrorText(control) ?? (control?.touched && control.invalid ? this.translate.instant(empty ? 'reservation.create.partnerEmpty' : 'reservation.create.err.partner') : null);
  }

  // ───────────────────────────── Phòng đã chọn ─────────────────────────────

  /** Id các phòng còn trong hộp. */
  get roomIds(): number[] { return this.rows.map((r) => r.id); }

  /** Dựng dòng bảng cho một phòng đã chọn: ô Số người riêng, chưa có loại phòng / giá. */
  private newRow(room: RoomPlanPickedRoom): RoomPlanCreateRow {
    const form = this.fb.group({ guests: [null, [Validators.min(0), Validators.max(100)]] });
    const options = this.appCommon.getAllControlOptions(form, 'reservation');
    options['guests'].label = '';
    options['guests'].min = 0;
    this.subs.add(form.get('guests')!.valueChanges.subscribe(() => { this.rows = [...this.rows]; this.cdr.markForCheck(); }));
    return { id: room.id, code: room.code, roomTypeName: room.roomTypeName, roomTypeId: null, capacity: null, form, options, manual: null, nights: [], priceMissing: null, error: null, manualError: null };
  }

  /** Cột của bảng phòng; tiêu đề cột giá đổi theo loại thuê. */
  private buildColumns(): void {
    this.columns = [
      { key: 'code', label: 'room.code', width: '6.5rem' },
      { key: 'type', label: 'reservation.create.col.roomType', ellipsis: true },
      { key: 'price', label: this.isHour ? 'reservation.create.col.priceHour' : 'reservation.create.col.price', type: 'number', width: CREATE_COLUMN_WIDTHS.price },
      { key: 'guests', label: 'reservation.create.col.guests', type: 'number', align: 'center', width: CREATE_COLUMN_WIDTHS.guests },
      { key: 'remove', label: 'base.remove-item', hideLabel: true, align: 'center', width: '3.5rem' },
    ];
  }

  /** Nút ✕ của dòng (chỉ khi ≥ 2 phòng) ⇒ bỏ phòng, kiểm lại. */
  removeRoom(id: number): void {
    if (this.rows.length < 2) return;
    this.rows = this.rows.filter((r) => r.id !== id);
    this.roomsDropped = true;
    this.recheck();
  }

  /** Kiểm sơ bộ từng phòng (GET CheckRooms — chỉ đọc, KHÔNG giữ chỗ): phòng không đạt ⇒ câu nguyên văn dưới dòng, khoá lưu; Số người trống ⇒ sức chứa của loại (R-05-04-16). */
  recheck(): void {
    void this.runCheck();
  }

  /**
   * Kiểm phòng trên khung ở HIỆN CÓ (thân của `recheck`). Trả `true` khi kết quả CỦA LƯỢT NÀY đã được áp vào hộp (đạt, không đạt hay lỗi — xem `checkErrors` / `checkFailure`);
   * `false` khi lượt không chạy hoặc kết quả bị bỏ (khung chưa đủ, hộp đóng, lượt mới hơn thay, khách sạn đổi). `save()` đợi kết quả này khi vừa đổi giờ chuẩn.
   */
  private runCheck(): Promise<boolean> {
    if (this.sending) return Promise.resolve(false);   // lệnh đã phát: kiểm lúc này sẽ thấy phòng bị CHÍNH đơn đó chiếm (khoá nút «gửi lại» khi mất phản hồi)
    this.stayPending = false;
    const { checkIn, checkOut } = this.stay();
    if (this.hotelChanged || !this.context || !checkIn || !checkOut || checkOut <= checkIn || !this.rows.length) return Promise.resolve(false);
    const seq = ++this.checkSeq;
    const dept = this.roleContext.currentDepartment;
    this.checking = true;
    return new Promise<boolean>((resolve) => {
      this.subs.add(this.service.checkRooms({ roomIds: this.roomIds, checkInTime: checkIn, checkOutTime: checkOut }).subscribe({
        next: (res) => {
          if (this.destroyed || seq !== this.checkSeq) { resolve(false); return; }
          this.checking = false;
          if (mustStop(false, dept, this.roleContext.currentDepartment, false)) { this.cdr.markForCheck(); resolve(false); return; }
          const outcome = this.responseAdapter.mutation(res);
          if (!outcome.ok) {
            this.applyChecks([]);
            this.checkFailure = outcome.message || '';
            this.checkErrors = [outcome.message || this.translate.instant('room-plan.create.checkFailed')];
            this.cdr.markForCheck();
            resolve(true);
            return;
          }
          this.checkFailure = null;
          const list = this.responseAdapter.payload<RoomPlanRoomCheckDTO[]>(res) ?? [];
          this.applyChecks(list);
          this.checkErrors = splitChecks(list).rejected;
          if (needsCalendarReload(list)) this.data.onRoomConflict();   // chỉ ROOM_LIMIT ⇒ Lịch không đổi, không nạp lại
          this.price$.next();
          this.cdr.markForCheck();
          resolve(true);
        },
        error: () => {
          if (seq !== this.checkSeq) { resolve(false); return; }
          this.checking = false;
          this.checkFailure = '';
          this.checkErrors = [this.translate.instant('room-plan.create.checkFailed')];
          this.cdr.markForCheck();
          resolve(true);
        },
      }));
    });
  }

  /** Gắn kết quả CheckRooms vào đúng dòng phòng (loại, sức chứa, câu không đặt được; điền Số người còn trống). */
  private applyChecks(list: readonly RoomPlanRoomCheckDTO[]): void {
    const byId = new Map(list.map((c) => [c.roomId, c]));
    this.rows = this.rows.map((row) => {
      const check = byId.get(row.id);
      if (!check) return { ...row, error: null };
      const guests = row.form.get('guests')!;
      if (guests.value === null && check.guestNumber > 0) guests.setValue(check.guestNumber, { emitEvent: false });
      return {
        ...row, roomTypeId: check.roomTypeId || row.roomTypeId, roomTypeName: check.roomTypeName || row.roomTypeName, capacity: check.guestNumber || row.capacity,
        error: check.bookable ? null : check.message || check.reasonCode || null,
      };
    });
  }

  /** Giá tham khảo từng LOẠI phòng của các phòng đã chọn (GetPriceQuote của «Thêm mới»); chưa có nhóm đối tác ⇒ không tra. Lỗi một báo giá ⇒ loại đó «chưa có giá». */
  private fetchPrices(): Observable<Map<number, ReservationPriceQuoteDTO | null>> {
    const { checkIn, checkOut } = this.stay();
    const quote = stockQuery(this.rentalType, checkIn, checkOut, this.form.get('partnerGroupId')?.value)?.quote;
    const types = [...new Set(this.rows.map((r) => r.roomTypeId).filter(positiveId))];
    if (!quote || !types.length) return of(new Map<number, ReservationPriceQuoteDTO | null>());
    return forkJoin(types.map((id) => this.reservations.priceQuote({ roomTypeId: id, ...quote }).pipe(
      map((res) => [id, this.responseAdapter.payload<ReservationPriceQuoteDTO>(res) ?? null] as const),
      catchError(() => of([id, null] as const)),
    ))).pipe(map((pairs) => new Map<number, ReservationPriceQuoteDTO | null>(pairs)));
  }

  /** Gắn giá tham khảo vừa tra vào từng dòng theo loại phòng của dòng. */
  private applyPrices(quotes: Map<number, ReservationPriceQuoteDTO | null>): void {
    if (this.destroyed) return;
    this.pricing = false;
    this.rows = this.rows.map((row) => {
      const quote = row.roomTypeId ? quotes.get(row.roomTypeId) : undefined;
      const priceMissing = quote === null
        ? this.translate.instant('reservation.create.priceMissing')
        : quote?.missingMessage ?? (quote?.missingCode ? this.translate.instant('reservation.create.priceMissing') : null);
      return { ...row, nights: quote?.nights ?? [], priceMissing };
    });
    this.cdr.markForCheck();
  }

  /** Cách hiện ô Giá của dòng (chưa có nhóm / chưa có giá / một giá / giá từ). */
  price(row: RoomPlanCreateRow): CreatePriceView { return priceView(this.rentalType, row.nights, !!row.priceMissing, this.hasGroup); }
  /** Định dạng số tiền VND. */
  money(value: number | null | undefined): string { return moneyText(value); }
  /** Số tiền của cách hiện giá (null khi không có số). */
  priceFrom(view: CreatePriceView): number | null { return view.kind === 'flat' || view.kind === 'from' ? view.price : null; }
  /** Tooltip giá từng đêm khi các đêm khác giá. */
  nightTip(row: RoomPlanCreateRow): string { return nightsTip(row.nights, (n) => this.money(n), this.translate.instant('reservation.create.priceNone')); }
  /** Số người nhập vượt sức chứa của loại phòng (cảnh báo mềm). */
  overCapacity(row: RoomPlanCreateRow): boolean { return overCapacity(1, row.form.get('guests')?.value, row.capacity ?? 0); }

  /** Quyền `Reservation/SetManualPrice` — không có ⇒ ẨN nút ✎, lệnh không mang giá tay (máy chủ cũng chặn — MANUAL_PRICE_FORBIDDEN). */
  get canManualPrice(): boolean { return this.hasRole(this.manualPriceRole); }

  /** Hộp «Giá tay» của «Thêm mới» cho RIÊNG một phòng (thuê ngày). */
  openManual(row: RoomPlanCreateRow): void {
    if (this.isHour || !this.canManualPrice) return;
    const view = this.price(row);
    const priceText = view.kind === 'flat' ? this.money(view.price) : view.kind === 'from' ? this.translate.instant('reservation.create.priceFrom', { n: this.money(view.price) }) : null;
    const data: ReservationManualPriceData = {
      modulePrefix: 'reservation', roomTypeName: `${row.code} · ${row.roomTypeName}`, priceText, hasManual: !!row.manual,
      manualPrice: row.manual?.price ?? null, manualPriceReason: row.manual?.reason ?? '',
    };
    this.dialog.open<ReservationManualPriceDialogComponent, ReservationManualPriceData, ManualPriceResult>(ReservationManualPriceDialogComponent, { data, autoFocus: false, panelClass: ['dialog-md'] })
      .afterClosed().subscribe((result) => {
        if (this.destroyed || !result) return;
        const manual = result.action === 'apply' ? { price: result.price, reason: result.reason } : null;
        this.rows = this.rows.map((r) => (r.id === row.id ? { ...r, manual, manualError: null } : r));
        this.form.markAsDirty();
        this.cdr.markForCheck();
      });
  }

  // ───────────────────────────── Người đặt ─────────────────────────────

  /** Gắn hồ sơ khách vừa chọn và điền tên / điện thoại / email theo hồ sơ. */
  useCustomer(item: CreateCustomerOption): void {
    const v = this.form.getRawValue();
    const fill = customerFill(item.id, [item], { ordererFullName: v.ordererFullName, ordererPhone: v.ordererPhone, ordererEmail: v.ordererEmail });
    if (!fill) return;
    this.form.get('ordererCustomerId')?.setValue(item.id);
    this.form.patchValue(fill);
    this.form.markAsDirty();
    this.linkedCustomerName = item.fullName ?? null;
    this.customerHits = [];
  }

  /** Bỏ gắn hồ sơ khách (giữ chữ đã nhập — người đặt thành khách mới). */
  unlinkCustomer(): void {
    this.form.get('ordererCustomerId')?.setValue(null);
    this.linkedCustomerName = null;
  }

  // ───────────────────────────── Đặt cọc ─────────────────────────────

  /** Quyền `Reservation/Create` — cọc ghi tiền nên cần ĐÚNG quyền của «Thêm mới» (R-05-04-38); không có ⇒ ẩn khối, lệnh không mang cọc (máy chủ cũng chặn). */
  get canDeposit(): boolean { return this.hasRole(this.depositRole); }
  /** Phương thức cọc đang chọn cần Mã tham chiếu. */
  get refShown(): boolean { return depositRefShown(this.context?.depositServices, this.form?.get('depositServiceId')?.value); }

  /** Đọc ô tiền cọc: trống / chuỗi xấu / số hợp lệ. */
  private depositRead(): DepositMoneyRead {
    const control = this.form?.get('depositAmount');
    return readMoney(control?.value, control?.errors);
  }

  /**
   * Validator của ba ô cọc (cùng luật «Thêm mới» — `depositIssue`): lỗi CHỈ gắn đúng ô. Ô tiền CHỈ đọc GIÁ TRỊ: `control.errors` lúc này là lỗi của lượt trước, trả lại thì ô đỏ mãi.
   * Chữ bị từ chối ⇒ `ct-money` tự gắn lỗi `moneyInput` (lessons #18).
   */
  private depositError(control: AbstractControl, field: 'depositAmount' | 'depositServiceId' | 'depositPaymentRef'): ValidationErrors | null {
    if (!this.form || !this.canDeposit) return null;
    if (field === 'depositAmount') {
      const own = depositIssue(readMoney(control.value, null), this.context?.depositServices, null, null);
      return own === 'depositAmount' ? { depositAmount: { messageKey: 'reservation.create.err.depositAmount' } } : null;
    }
    const v = this.form.getRawValue();
    const key: DepositErrorKey | null = depositIssue(this.depositRead(), this.context?.depositServices, v.depositServiceId, v.depositPaymentRef);
    if (field === 'depositServiceId') {
      if (key === 'depositNoService') return createFieldError('depositNoService', 'required');
      return key === 'depositService' ? createFieldError('depositService', 'required') : null;
    }
    return key === 'depositRef' ? createFieldError('depositRef', 'required') : null;
  }

  /** Đổi phương thức ⇒ dịch vụ mới không đòi mã thì xoá mã cũ (ô ẩn không gửi giá trị cũ). */
  private onDepositServiceChanged(): void {
    if (!this.refShown) {
      const ref = this.form.get('depositPaymentRef');
      ref?.setValue('', { emitEvent: false });
      ref?.markAsUntouched();
    }
    this.revalidate('depositPaymentRef');
    this.cdr.markForCheck();
  }

  // ───────────────────────────── Tóm tắt ─────────────────────────────

  /** Thẻ Tóm tắt: khoảng ở, số phòng, số người, tổng ước tính (null khi thiếu giá). */
  get summary(): { stay: string; rooms: number; guests: number; total: number | null } {
    const s = this.stay();
    const nightCount = stayLength(RENTAL.Day, s.checkIn, s.checkOut, null)?.n ?? 0;
    const sum = createSummary(this.rows.map((r) => ({
      count: 1,
      guests: r.form.get('guests')?.value ?? r.capacity,   // ô trống ⇒ máy chủ lưu sức chứa của loại phòng
      estimate: rowEstimate(this.rentalType, r.nights, nightCount, 1, { open: !!r.manual, price: r.manual?.price }),
    })));
    const day = (stamp: string): string => `${stamp.slice(8, 10)}/${stamp.slice(5, 7)}`;
    let stay = '—';
    if (s.checkIn && s.checkOut) {
      stay = this.isHour
        ? `${day(s.checkIn)} ${s.checkIn.slice(11, 16)} · ${this.translate.instant('reservation.create.hours', { n: Number(this.form.get('stayHours')?.value) })}`
        : `${day(s.checkIn)} → ${day(s.checkOut)} · ${this.translate.instant('reservation.create.nights', { n: nightCount })}`;
    }
    return { stay, rooms: sum.rooms, guests: sum.guests, total: sum.total };
  }

  /** Mọi đêm đang tính đều là giá đã gồm thuế phí. */
  get summaryNet(): boolean { return selectedNightsNet(this.rows.map((r) => ({ count: 1, manualOpen: !!r.manual, nights: r.nights }))); }
  /** Khách sạn chưa gán dịch vụ Tiền phòng theo ngày ⇒ không hiện tổng ước tính (như «Thêm mới»). */
  get totalHidden(): boolean { return !!this.context && !this.context.hasRoomDayBinding; }
  /** Dòng «Đã cọc / Còn lại» của thẻ Tóm tắt (null khi không cọc). */
  get depositView(): { deposit: number; remaining: number | null } | null { return this.canDeposit ? depositSummary(this.summary.total, this.depositRead()) : null; }

  // ───────────────────────────── Lưu ─────────────────────────────

  /**
   * Vướng KHÔNG thuộc ô (khoá `room-plan.create.err.<khoá>`) hoặc null ⇒ nút lưu mở: khách sạn đã đổi · đang nạp · chưa có ngày hệ thống · chưa chọn phòng · vượt CF-10 · đang kiểm ·
   * đang tra giá · còn phòng không đạt (lessons #27). Lỗi ô KHÔNG ở đây (validator của ô — UL31).
   */
  get blockKey(): string | null {
    if (this.hotelChanged) return 'hotelChanged';
    if (this.loading || !this.context) return 'loading';
    const block = createBlockKey(this.roomIds, this.context.maxRoomsPerReservation, this.systemDate);
    if (block) return block;
    if (this.checking || this.stayPending) return 'checking';
    if (this.pricing) return 'pricing';
    if (this.checkErrors.length) return 'roomCheck';
    return null;
  }

  /** Câu ở chân hộp: lỗi không thuộc ô (máy chủ / nạp) hoặc vì sao nút lưu khoá (giữ nguyên trong lúc kiểm lại — không nháy). */
  get footNote(): { tone: 'warn' | 'error'; text: string } | null {
    if (this.hotelChanged) return { tone: 'error', text: this.translate.instant(`room-plan.create.${this.sentThenSwitched ? 'hotelChangedSent' : 'hotelChanged'}`) };
    if (this.topNote) return this.topNote;
    const block = this.context ? createBlockKey(this.roomIds, this.context.maxRoomsPerReservation, this.systemDate) : null;
    if (block) return { tone: 'error', text: this.translate.instant(`room-plan.create.err.${block}`) };
    if (!this.checkErrors.length || this.checkFailure !== null) return null;   // lỗi kiểm phòng đã có khung + «Thử lại» ở khối Phòng
    return { tone: 'error', text: this.rows.some((r) => !!r.error) ? this.translate.instant('room-plan.create.err.roomCheck') : this.checkErrors[0] };
  }

  /** Giá trị ô dạng thuần cho `buildCreateCommand`: thiếu quyền ⇒ không mang giá tay / cọc; Tên đặt phòng trống ⇒ tên người đặt (như «Thêm mới»). */
  private draft(): CreateDraft {
    const v = this.form.getRawValue();
    const stay = this.stay();
    const deposit = this.canDeposit && this.depositRead().kind === 'ok';
    return {
      values: {
        ...v,
        bookingName: bookingNameOf(v.bookingName, v.ordererFullName),
        checkInTime: stay.checkIn,
        checkOutTime: stay.checkOut,
        holdUntil: toStamp(v.holdUntil),
        depositAmount: deposit ? v.depositAmount : null,
        depositServiceId: deposit ? v.depositServiceId : null,
        depositPaymentRef: deposit ? v.depositPaymentRef : null,
      },
      rooms: this.rows.map((r) => ({ roomId: r.id, guests: r.form.get('guests')?.value, manual: this.canManualPrice ? r.manual : null })),
    };
  }

  /**
   * «Đặt phòng» (open = false) hoặc «Đặt phòng và mở đơn» (open = true): gửi K02 theo ý định; thành công ⇒ đóng hộp, Lịch nạp lại; lỗi ⇒ giữ hộp + dữ liệu, câu nguyên văn.
   * Giờ 00:00 đổi sang giờ chuẩn NGAY lúc bấm ⇒ khung đã khác lần kiểm gần nhất: kiểm phòng lại trên khung mới và chỉ gửi khi đạt (`checkFrameBeforeSend`). `busy` đặt đồng bộ TRƯỚC mọi `await` (bấm đúp không gửi hai lần).
   */
  async save(open: boolean): Promise<void> {
    if (this.blockKey !== null || this.busy || !this.hasRole(this.data.roleKey?.CreateReservation)) return;
    const moved = this.standardize();
    const forms = [this.form, ...this.rows.map((r) => r.form)];
    if (forms.some((f) => f.invalid)) { await revealInvalidFields(forms, this.host, this.cdr, this.destroyed); return; }   // lõi hiện MỌI lỗi trên ô + nhảy tới ô lỗi ĐẦU
    this.busy = true;
    this.saving = open ? 'open' : 'close';
    this.topNote = null;
    this.rows = this.rows.map((r) => ({ ...r, manualError: null }));
    const dept = this.roleContext.currentDepartment;
    try {
      if (moved && !(await this.checkFrameBeforeSend(dept))) return;
      const draft = buildCreateCommand(this.draft(), '');
      const attempt = this.intent.next(fingerprintOf(draft));
      this.sending = true;
      const res = await firstValueFrom(this.service.createReservation({ ...draft, requestId: attempt.requestId }));
      this.sending = false;
      const outcome = readCommandOutcome(res);
      if (outcome.settled) this.intent.settle(attempt.requestId);
      else if (outcome.rejected) this.intent.reject(attempt.requestId);
      if (mustStop(this.destroyed, dept, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(outcome.ok, outcome.code, outcome.field);
      const result = this.responseAdapter.payload<RoomPlanSaveResultDTO>(res);
      const matches = (result?.reservationId ?? 0) > 0 && !!result?.bookingReference;
      if (kind === 'ok' || (kind === 'dup' && isSameDuplicate(attempt, false, matches))) {
        this.data.onCreated(result?.reservationId ?? 0, result?.bookingReference ?? '', open, result?.warnings ?? []);
        this.close(true);
        return;
      }
      if (kind === 'dup') {
        // Đơn của lần gửi trước đã có: nêu mã, nạp lại Lịch và kiểm lại phòng (phòng nay đã có đơn ⇒ khoá ghi).
        const ref = result?.bookingReference;
        this.topNote = { tone: 'warn', text: this.translate.instant(ref ? 'room-plan.create.dupWarn' : 'room-plan.create.dupWarnNoRef', { ref }) };
        this.data.onRoomConflict();
        this.recheck();
        return;
      }
      if (kind === 'room') this.data.onRoomConflict();
      // #115 (Validate = CHỈ lõi): lỗi có `field` lên ĐÚNG ô (Rooms[j].* ⇒ dòng của phòng ở mục j của lệnh đã gửi); không gắn được ô ⇒ chân hộp.
      const room = roomErrorTarget(outcome.field, draft.rooms);
      const row = room ? this.rows.find((r) => r.id === room.roomId) : undefined;
      if (room && row) {
        if (room.control === 'guests' && placeServerFieldError(row.form, 'guests', outcome.message)) return;
        if (room.control === 'manualPrice' && !this.isHour) {
          this.rows = this.rows.map((r) => (r.id === row.id ? { ...r, manualError: outcome.message ?? null } : r));
          return;
        }
      }
      const target = createServerTarget(outcome.code, outcome.field, this.rentalType, []);
      if (target?.kind === 'form' && this.hasInput(target.field) && placeServerFieldError(this.form, target.field, outcome.message)) return;
      // Quyền giá tay bị thu giữa chừng (MANUAL_PRICE_FORBIDDEN — không gắn field) ⇒ câu hướng dẫn riêng; DEPOSIT_FORBIDDEN hiện nguyên văn máy chủ.
      const text = kind === 'manualForbidden' ? this.translate.instant('room-plan.create.manualForbidden') : outcome.message || this.translate.instant('room-plan.create.failed');
      this.topNote = { tone: kind === 'busy' ? 'warn' : 'error', text };
    } catch {
      // mất phản hồi / lỗi mạng: giữ giá trị + mã chờ (bấm lại dùng đúng mã — lessons #22)
      if (!this.destroyed) this.topNote = { tone: 'warn', text: this.translate.instant('room-plan.create.lost') };
    } finally {
      this.sending = false;
      this.busy = false;
      this.saving = null;
      if (!this.destroyed) this.cdr.markForCheck();
    }
  }

  /**
   * Giờ vừa đổi sang giờ chuẩn lúc bấm Lưu ⇒ kết quả CheckRooms đang hiện là của khung CŨ (R-05-04-5 / R-05-04-23): kiểm lại trên ĐÚNG khung sẽ lưu rồi mới gửi. Trả `true` = đạt, gửi tiếp được.
   * Không đạt / lỗi kiểm ⇒ không gửi: hộp giữ mở, lỗi nằm ở dòng phòng + khung «Thử lại» của khối Phòng (`runCheck` đã áp). Hộp đóng / khách sạn đổi / hộp «bỏ thay đổi» mở ⇒ không gửi (lessons #25).
   * @param dept khách sạn lúc bấm Lưu.
   */
  private async checkFrameBeforeSend(dept: number): Promise<boolean> {
    const applied = await this.runCheck();
    if (mustStop(this.destroyed, dept, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return false;
    return applied && !this.stayPending && this.checkErrors.length === 0 && this.checkFailure === null;
  }

  /** Ô đang có trên màn (lỗi máy chủ chỉ đặt được lên ô nhìn thấy). */
  private hasInput(name: string): boolean {
    if (NEVER_SHOWN.includes(name)) return false;
    if (name === 'bookingName') return this.form.get('isVisitors')?.value === true;
    if (name === 'holdUntil') return this.form.get('isHold')?.value === true;
    if (name === 'depositAmount' || name === 'depositServiceId') return this.canDeposit;
    if (name === 'depositPaymentRef') return this.canDeposit && this.refShown;
    return true;
  }

  /** Chạy lại luật của một ô (khi giá trị ô khác mà luật phụ thuộc đã đổi). */
  private revalidate(name: string): void {
    this.form.get(name)?.updateValueAndValidity({ emitEvent: false });
  }

  /** Tắt công tắc ⇒ xoá giá trị của ô phụ thuộc (ô ẩn không gửi giá trị cũ). */
  private clearHidden(name: string, shown: boolean): void {
    const control = this.form.get(name);
    if (control && mustClearHidden(shown, control.value)) {
      control.setValue(name === 'holdUntil' ? null : '', { emitEvent: false });
      control.markAsUntouched();
    }
    this.revalidate(name);
    this.cdr.markForCheck();
  }
}
