// create/reservation-create-form.component.ts — M5 + M6 «Tạo đơn đặt phòng» (F-06-02, dialog-2xl 1200 px — dev 2026-12-04; K01 theo loại phòng + đặt cọc tuỳ chọn cùng giao dịch — R-06-02-36…39).
// Bố cục khối theo bản mẫu dev chốt 2026-12-09 (decisions #120; KHÔNG số thứ tự khối — dev chốt 2026-12-04): CỘT TRÁI Thời gian lưu trú · Đối tác và nguồn đặt · Chọn phòng (3 công tắc của đơn;
// bảng mọi loại phòng: còn trống, giá, ✎ giá tay khi có quyền SetManualPrice, Số phòng / Số người ct-stepper) · Ghi chú; CỘT PHẢI Người đặt · Đặt cọc · Tóm tắt đơn. Ngày hệ thống = badge đầu hộp (dùng chung hộp chi tiết đơn).
// Luật ô = VALIDATOR của control (lessons #33): lỗi đỏ trên ô; lỗi của dòng bảng = câu NGẮN cùng hàng + tooltip câu đủ (không nhảy bố cục — review 2026-12-04 #8); khoá ô qua options.disabled.
// MỘT RequestId cho mỗi ý định (lessons #22). Tồn / giá chỉ tham khảo, máy chủ tính lại dưới khoá. Đổi khung / kiểu thuê / nhóm đối tác ⇒ tải lại tồn + giá (gộp, huỷ lượt cũ, giữ số phòng
// theo RoomTypeId). Lỗi giữ nguyên giá trị; dừng sau await khi hộp đóng / khách sạn đổi / hộp «bỏ thay đổi» mở (lessons #25). Logic ở reservation.create.util.ts (test hành vi).
import { ChangeDetectionStrategy, Component, ElementRef, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { formatMoneyVi } from '@core/utils/money.util';
import { AbstractControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable, Subject, forkJoin, of } from 'rxjs';
import { catchError, debounceTime, distinctUntilChanged, map, switchMap, tap } from 'rxjs/operators';
import { LoadGate, debounceUnlessNow, takeReady } from '../../../shared/stable-load.util';
import { SharedModule } from '@ui/shared.module';
import { OpenShiftButtonComponent } from '../../../shared/open-shift-button.component';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { ReservationManualPriceData, ReservationManualPriceDialogComponent } from './reservation-manual-price-dialog.component';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { SimpleTableColumn } from '@ui/simple-table';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { revealInvalidFields } from '../reservation.write-base';
import { placeServerFieldError, serverErrorText } from '@core/utils/server-field-error.util';
import type { ContextChange } from '@core/services/role-context.service';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { ReservationDTO } from '../reservation.model';
import {
  CreateReservationLinePayload, ReservationAvailabilityDTO, ReservationFormContextDTO, ReservationPriceNightDTO, ReservationPriceQuoteDTO, ReservationSaveResultDTO,
} from '../reservation.command.model';
import { ReservationService } from '../reservation.service';
import { dupAccepted, fingerprintOf, mustStop, outcomeKind } from '../reservation.util';
import { askDiscardInput } from '../reservation.discard';
import { buildCreatePayload, buildLine, cleaned, CreateDraft, firstCreateError, phoneDigitWarning, stampToDate, toStamp } from '../reservation.form.util';
import {
  CREATE_COLUMN_WIDTHS, CreateCustomerOption, CreatePriceView, CreateStockQuery, RENTAL, allowedRental, countOf, createSummary, availableTotal, bookingNameOf, ManualPriceResult, applyManualResult, beforeSystemDate, checkOutMinDay, checkOutNotAfter, dateKey, pushCheckOut, availablePercent, availableTone, clampRowCount, composeStay, countColumnMax, customerFill, customerKey, defaultStayParts, missingPriceBanner, shortRange, enterSaves, errorFocus, defaultPartnerFill, partnerAfterGroupChange, partnerGroupEmpty, partnerSourceOf, missingPriceHint, overCapacity, groupOfPartner, guestsAfterCount,
  nightsTip, planStockRows, priceView, rowEstimate, rowRoomMax, rowCountOverIssue, positiveId, rowsToDraftLines, stayLength, stockQuery,
  DepositErrorKey, DepositMoneyRead, depositChoice, depositIssue, depositRefShown, depositSummary,
  CreateServerTarget, CreateStockShortage, NO_ROOMS_CODE, stockShortageTargets, availableView, createFieldError, createFormLevelError, createServerTarget, guestsColumnDigits, guestsRowMax,
  holdAfterCheckIn, holdUntilIssue, hoursIssue, ordererEmailIssue, ordererPhoneIssue, rowCountIssue, rowGuestsIssue, rowLocks, rowPriceIssue, selectedNightsNet, stayTooLong,
  standardTimes, stayTimeLocks, nightlyStockTip, defaultPaymentId, mustClearHidden, solePartnerPick,
} from '../reservation.create.util';
import { TimeMarks, liveBusinessNow, receiveMarks } from '../time-marks.util';
import { systemDayText } from '../reservation.detail.util';
import { readMoney } from '../reservation.edit.util';
import { newReservationIntent, sendWithIntent } from '../reservation.intent';
import {
  ReservationChoice, ReservationPartnerGroupOption, ReservationPartnerOption, ReservationUnsubscribe, dialogContextReaction, partnerChoices, partnerGroupChoices,
  watchControls, withDisabled,
} from '../reservation.ui.util';

export interface ReservationCreateData {
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onCreated?: (reservationId: number, open: boolean) => void;
  /** Kết quả lượt nạp ngữ cảnh đã gọi TRƯỚC khi mở hộp (`openWhenReady` ở danh sách) — dùng MỘT lần qua `takeReady`; Thử lại gọi API mới. */
  ready?: Observable<ReservationCreateContextLoad> | null;
}

/** Lượt nạp ngữ cảnh của hộp: GetFormContext + nhóm nguồn khách đang Sử dụng (lỗi tra cứu ⇒ null, không chặn hộp). */
export interface ReservationCreateContextLoad { res: unknown; groups: unknown }

/** Một dòng của BẢNG loại phòng: nhóm control riêng (số phòng, người, giá tay, lý do) + tồn / báo giá tham khảo. */
export interface CreateRoomRowVm {
  roomTypeId: number;
  name: string;
  /** Sức chứa chuẩn của loại phòng (GuestNumber). */
  capacity: number;
  /** Tồn của khung đang nhập; null = loại không còn trong danh sách phòng trống (đang chọn nên được giữ). */
  stock: ReservationAvailabilityDTO | null;
  form: FormGroup;
  options: any;
  /** Người dùng đã sửa tay ô Người (không còn tự tính = số phòng × sức chứa). */
  guestsEdited: boolean;
  /** «✎ Giá tay» đang mở (gửi UseManualPrice). */
  manualOpen: boolean;
  nights: ReservationPriceNightDTO[];
  quoteMissing: string | null;
  /** Đăng ký nghe ô số phòng / người — huỷ khi dòng bị bỏ hoặc hộp huỷ. */
  watch: ReservationUnsubscribe | null;
}

/** Kết quả một lượt tải lại tồn + giá (null stocks = tải tồn lỗi ⇒ giữ bảng cũ). */
interface StockLoad { turn: unknown; query: CreateStockQuery; stocks: ReservationAvailabilityDTO[] | null; quotes: Map<number, ReservationPriceQuoteDTO | null> }

@Component({
  selector: 'app-reservation-create-form',
  templateUrl: './reservation-create-form.component.html',
  imports: [SharedModule, OpenShiftButtonComponent, GSkeletonComponent, GErrorStateComponent, GEmptyStateComponent, CtSelectForApiComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationCreateFormComponent extends BaseDialogModuleComponent<ReservationDTO, unknown, ReservationService> implements OnInit, OnDestroy {
  override moduleName = 'Reservation';
  override modulePrefix = 'reservation';

  readonly RENTAL = RENTAL;
  /** Đang nạp ngữ cảnh — chống nháy: khung xương chỉ hiện khi nạp > 250 ms, đã hiện thì giữ ≥ 300 ms (features/shared/stable-load.util.ts). */
  get loading(): boolean { return this.loadGate.pending; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: true = đang nạp ngữ cảnh form. Trả về: không. */
  set loading(value: boolean) { this.loadGate.set(value); }
  readonly loadGate = new LoadGate(() => this.cdr.markForCheck());
  /** Bảng loại phòng đang tải tồn + giá (khung xương của bảng có trễ như trên). */
  readonly stockGate = new LoadGate(() => this.cdr.markForCheck());
  busy = false;
  context: ReservationFormContextDTO | null = null;
  /** Mốc giờ máy chủ của ngữ cảnh đang dùng (A-233). */
  private marks: TimeMarks | null = null;
  topNote: { tone: 'warn' | 'error'; text: string; code?: string | null } | null = null;
  rows: CreateRoomRowVm[] = [];
  /** Cột của bảng chọn phòng (g-simple-table của lõi) — dựng lại khi kiểu thuê / nguồn khách đổi (tiêu đề cột giá ghi tên nguồn khách). */
  roomColumns: SimpleTableColumn<CreateRoomRowVm>[] = [];
  /** Khoá theo dõi dòng của bảng (giữ ô nhập khi tải lại). */
  readonly trackRoom = (_: number, row: CreateRoomRowVm): number => row.roomTypeId;
  private columnsSignature = '';
  /** Ô chọn đối tác của FORM: đường gốc + `partnerQuery` = { partnerGroupId, activeOnly: true } — chỉ đối tác đang Sử dụng (chốt 2 A-146) THUỘC nhóm đã chọn (dev chốt 2026-12-03). */
  /** #110 A1 (B-1b): URL TUYỆT ĐỐI của service — ct-select-for-api gọi thẳng `dataSource`, không tự nối serverAPI. */
  get partnerApiUrl(): string { return this.service.partnerSearchUrl; }
  /** Danh sách BAN ĐẦU của ô Đối tác = ≤ 20 đối tác của nhóm (lượt key rỗng) — Observable MỚI mỗi lần đổi nhóm (`partnerSourceOf`). */
  partnerInitial$: Observable<ReservationPartnerOption[]> = of([]);
  /** Nhóm có danh sách đối tác đang Sử dụng RỖNG (lượt ban đầu về `[]`, không phải lỗi) — câu «Nhóm này chưa có đối tác…» (`partnerGroupEmpty`). */
  private emptyPartnerGroupId: number | null = null;
  /** Tham số tìm của ô Đối tác = nhóm đối tác đang chọn (null ⇒ ô khoá, không tìm). Gán MỚI chỉ khi nhóm đổi (đầu vào của ct-select-for-api so theo tham chiếu). */
  partnerQuery: Record<string, string> | null = null;
  /** Tên đối tác đang chọn khi danh sách của ô chưa có nó (đối tác mặc định điền sẵn lúc mở hộp). */
  partnerLabel: string | null = null;
  /**
   * Ô Nhóm đối tác (bảng giá) = ô TÌM của lõi (ct-select-for-api — review #10: máy chủ trả ≤ 20 nhóm mỗi lượt, ô chọn thường nạp một lần thì nhóm thứ 21+ không chọn được).
   * Danh sách BAN ĐẦU = lượt nạp cùng ngữ cảnh (key rỗng, CHỈ tên — review #13); gõ ⇒ SearchPartnerGroups?key=&activeOnly=true.
   */
  get groupApiUrl(): string { return this.service.partnerGroupSearchUrl; }   // #110 A1: URL TUYỆT ĐỐI (như partnerApiUrl)
  /** Tham số tìm cố định của ô Nhóm đối tác: chỉ nhóm đang Sử dụng (đơn MỚI — A-146 mục 7). */
  readonly groupQuery: Record<string, string> = { activeOnly: 'true' };
  groupOptions: ReservationChoice[] = [];
  /** Danh sách ban đầu của ô Nhóm đối tác (Observable MỚI khi nạp lại ngữ cảnh). */
  groupInitial$: Observable<ReservationChoice[]> = of([]);
  /** Tên nhóm đang chọn khi danh sách của ô chưa có nó (nhóm của đối tác mặc định ngoài lượt đầu). */
  groupLabel: string | null = null;
  // ĐỔI 2026-12-04 theo dev (decisions #107 mục 8): bỏ cờ «nhóm đang chọn là OTA» (#105 S2) — ô «Mã đặt phòng trực tuyến» LUÔN hiện, đổi nhóm KHÔNG xoá mã.
  /** Hồ sơ khách gợi ý theo CHÍNH ô Họ tên / Điện thoại (một ô tìm theo tên HOẶC SĐT — bổ sung 2); không thấy ⇒ chữ đã gõ là người đặt mới. */
  customerHits: CreateCustomerOption[] = [];
  /** Tên hồ sơ khách đang gắn (ordererCustomerId). */
  linkedCustomerName: string | null = null;
  /** Nhóm của đối tác đang chọn — đổi nhóm đối tác mà đối tác không thuộc nhóm mới ⇒ xoá đối tác (`partnerAfterGroupChange`). */
  partnerGroup: { id: number; name: string | null } | null = null;
  /** Người dùng đã thử chọn «Theo giờ» khi khoá ⇒ mới hiện dải giải thích (không chiếm chỗ thường trực — ui-design 2.7). */
  hourTried = false;
  /** Nạp ngữ cảnh lỗi ⇒ `g-error-state` + Thử lại (E10). */
  contextFailed = false;
  /** Nút đã bấm đang gửi (`[loading]` đúng nút): 'close' | 'open' | null. */
  saving: 'close' | 'open' | null = null;
  /** `minDate` của ô Ngày nhận = ngày hệ thống; của ô Ngày trả = Ngày nhận + 1 (thuê ngày). Gán đối tượng MỚI chỉ khi đổi (đầu vào của ô ngày). */
  minCheckIn: Date | null = null;
  minCheckOut: Date | null = null;
  /** Khách sạn đã đổi sau khi mở hộp ⇒ giữ hộp + giá trị, khoá Đặt phòng (chốt 1 A-146). */
  hotelChanged = false;
  /** Lần bấm Đặt phòng gần nhất (hoặc máy chủ báo «Lines») gặp «chưa chọn phòng nào» — lỗi KHÔNG thuộc ô ⇒ hộp lỗi ở Tóm tắt (`needRoomAlert`); lỗi ô do lõi hiện trên ô. */
  needRoomNote = false;
  /** Đang tải tồn + giá; tải tồn lỗi ⇒ báo, giữ bảng cũ. */
  get stockLoading(): boolean { return this.stockGate.pending; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: true = đang nạp tồn / giá của bảng chọn phòng. Trả về: không. */
  set stockLoading(value: boolean) { this.stockGate.set(value); }
  stockFailed = false;
  /** Yêu cầu tải lại tồn + giá: `true` = đi NGAY (lần đầu khi mở hộp, nút Làm mới), `false` = người dùng đổi ô (gộp 250 ms — `debounceUnlessNow`). */
  private readonly reload$ = new Subject<boolean>();
  private readonly customerSearch$ = new Subject<string | null>();
  private readonly host: HTMLElement;
  private readonly subscriptions: ReservationUnsubscribe[] = [];
  private readonly intent: RequestIntent;
  private destroyed = false;
  /** Đơn vị của vai trò LÚC MỞ hộp (máy chủ suy khách sạn từ đơn vị — A-83). */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Dựng form / bộ giữ mã lệnh (RequestIntent theo người dùng + khách sạn + việc `create`) và gắn dịch vụ cho hộp. */
  constructor(
    dialogRef: MatDialogRef<ReservationCreateFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationCreateData,
    injector: Injector,
  ) {
    super(injector, ReservationService, dialogRef);
    this.host = injector.get(ElementRef).nativeElement as HTMLElement;
    this.intent = newReservationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'create');
    this.form = this.fb.group({
      // Câu nghiệp vụ RIÊNG của ô bắt buộc (review #15): validator thứ hai đặt `{ required: { messageKey } }` đè khoá `required` của Validators.required (giữ dấu * của lõi).
      partnerGroupId: [null, Validators.required], partnerId: [null, Validators.required],
      ordererFullName: ['', [Validators.required, (ctl: AbstractControl) => (cleaned(ctl.value) === null ? createFieldError('name', 'required') : null), Validators.maxLength(100)]], ordererCustomerId: [null],
      // Vòng 9 (dev 2026-12-04 «LUÔN ƯU TIÊN validate CHUẨN FORM»): luật R-06-02-18…20 là VALIDATOR của ô — lỗi đỏ DƯỚI ô; «điện thoại HOẶC email» đặt trên CẢ HAI ô.
      ordererPhone: ['', (ctl: AbstractControl) => ordererPhoneIssue(ctl.value, this.form?.get('ordererEmail')?.value)],
      ordererEmail: ['', (ctl: AbstractControl) => ordererEmailIssue(ctl.value, this.form?.get('ordererPhone')?.value)],
      paymentId: [null, [Validators.required, (ctl: AbstractControl) => (positiveId(ctl.value) ? null : createFieldError('payment', 'required'))]], bookingStatusId: [null], rentalType: [RENTAL.Day], rentalHour: [false],
      // Ngày + giờ là MỘT cặp (dev 2026-12-03): khoảng ngày (stayFrom / stayTo — Theo giờ chỉ dùng stayFrom) + giờ nhận / giờ trả; ghép thành checkInTime / checkOutTime khi gửi (composeStay).
      // Kiểm trên CHÍNH ô (lỗi đỏ dưới ô — dev 2026-12-03, R-06-02-6): Ngày nhận ≥ ngày hệ thống; thuê ngày: Ngày trả > Ngày nhận (tối thiểu một đêm).
      stayFrom: [null, [Validators.required, (ctl: AbstractControl) => this.checkInPastError(ctl.value)]], stayTo: [null, (ctl: AbstractControl) => this.checkOutOrderError(ctl.value)],
      timeIn: [null, Validators.required], timeOut: [null, (ctl: AbstractControl) => (this.rentalType !== RENTAL.Hour && !ctl.value ? { required: true } : null)],
      stayHours: [1, (ctl: AbstractControl) => hoursIssue(this.rentalType, ctl.value)],
      isHold: [false], holdUntil: [null, (ctl: AbstractControl) => holdUntilIssue(this.form?.get('isHold')?.value, toStamp(ctl.value), liveBusinessNow(this.marks) ?? '')],   // chỉ hiện khi bật Tạm giữ (dưới công tắc Tạm giữ — #120; trước: cùng hàng công tắc — dòng 27); «bây giờ» theo NGÀY HỆ THỐNG (#102 mục 5)
      // DEV CHỐT 2026-12-04 (decisions #105, S4): form TẠO không còn công tắc «Tự động chuyển qua FOLIO Main» — lệnh gửi autoMoveToMain = false (buildCreatePayload), sửa ở hộp Chi tiết đơn.
      // S3: bookingName chỉ hiện khi bật Khách đoàn — ẩn ⇒ xoá giá trị (syncHiddenFields). onlineCode LUÔN hiện (ĐỔI 2026-12-04 theo dev, #107 mục 8 — thay #105 S2).
      isBreakfast: [false], isVisitors: [false], bookingName: [''], onlineCode: [''], note: [''],
      // Hàng Đặt cọc (R-06-02-36…39, ui-design dòng 30): tiền trống ⇒ không cọc, hai ô kia KHÔNG bắt buộc; lỗi đỏ trên ĐÚNG ô (depositIssue). Mã tham chiếu chỉ hiện khi dịch vụ đòi mã.
      depositAmount: [null, (ctl: AbstractControl) => this.depositError(ctl, 'depositAmount')],
      depositServiceId: [null, (ctl: AbstractControl) => this.depositError(ctl, 'depositServiceId')],
      depositPaymentRef: ['', [(ctl: AbstractControl) => this.depositError(ctl, 'depositPaymentRef'), Validators.maxLength(50)]],
    });
  }

  /** Khởi tạo hộp: nhãn ô, nghe đổi khung / kiểu thuê / đối tác (tải lại tồn + giá — gộp, huỷ lượt cũ), nạp ngữ cảnh (ngày hệ thống, giờ chuẩn, CF-10, CF-16, thanh toán). */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of Object.keys(this.form.controls)) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `reservation.form.${name}`;
    }
    this.syncTimeLocks();   // mở hộp = Theo ngày ⇒ Giờ nhận / Giờ trả KHOÁ, giá trị = giờ chuẩn (decisions #98)

    // Nghe đổi giá trị qua valueChanges (KHÔNG dùng `(ngModelChange)` trên ct-field — không có [ngModel] nên sự kiện đó không bao giờ phát; review R4 2026-12-03).
    const stay = (): void => this.reload$.next(false);
    this.subscriptions.push(watchControls(this.form, { stayFrom: () => this.onStayFromChanged(), stayTo: () => { this.form.get('stayTo')?.updateValueAndValidity({ emitEvent: false }); stay(); }, timeIn: stay, timeOut: stay, stayHours: stay, rentalHour: () => this.onRentalHourToggled(), rentalType: () => this.onRentalChanged(), partnerGroupId: () => { this.onGroupChanged(); stay(); } }));
    this.subscriptions.push(watchControls(this.form, { isHold: () => this.onHoldChanged(), isVisitors: () => this.syncHiddenFields() }));
    // «Điện thoại HOẶC email» (R-06-02-18): gõ một ô ⇒ chạy lại kiểm ô kia (lỗi `contact` trên ô kia tự hết).
    this.subscriptions.push(watchControls(this.form, {
      ordererPhone: () => this.form.get('ordererEmail')?.updateValueAndValidity({ emitEvent: false }),
      ordererEmail: () => this.form.get('ordererPhone')?.updateValueAndValidity({ emitEvent: false }),
    }));
    this.subscriptions.push(watchControls(this.form, { depositAmount: () => this.revalidateDeposit(), depositServiceId: () => this.onDepositServiceChanged() }));
    // Gộp yêu cầu (debounce) + huỷ lượt cũ đang bay (switchMap) — trả lời cũ không ghi đè bảng.
    // Lần đầu (sau ngữ cảnh) đi NGAY: trước đây cũng chờ 250 ms ⇒ bảng trống / «không có loại phòng» chớp ra trước khung xương.
    this.subscriptions.push(this.reload$.pipe(
      debounceUnlessNow(250),
      map(() => this.currentQuery()),
      switchMap((query) => (query ? this.fetchStock(query) : of(null))),
    ).subscribe((load) => this.applyStock(load)));
    // Ô người đặt tìm hồ sơ theo tên HOẶC điện thoại (customerKey); đã gắn hồ sơ ⇒ thôi gợi ý.
    const who = (): void => { const v = this.form.getRawValue(); this.customerSearch$.next(customerKey(v.ordererFullName, v.ordererPhone, v.ordererCustomerId)); };
    this.subscriptions.push(watchControls(this.form, { ordererFullName: who, ordererPhone: who, ordererCustomerId: who }));
    this.subscriptions.push(this.customerSearch$.pipe(
      debounceTime(350),
      distinctUntilChanged(),
      switchMap((key) => (key ? this.service.searchCustomers(key).pipe(map((res) => this.responseAdapter.payload<CreateCustomerOption[]>(res) ?? []), catchError(() => of([]))) : of([]))),
    ).subscribe((hits) => {
      if (this.destroyed) return;
      this.customerHits = this.form.get('ordererCustomerId')?.value ? [] : hits.slice(0, 3);
      this.cdr.markForCheck();
    }));

    this.loadContext();
  }

  /** Đánh dấu hộp đã huỷ để lượt nạp / lệnh đang bay không ghi đè (lessons #25). */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.loadGate.dispose();
    this.stockGate.dispose();
    this.subscriptions.forEach((x) => x.unsubscribe());
    for (const row of this.rows) row.watch?.unsubscribe();
  }

  /** Ngữ cảnh đổi khi hộp mở (chốt 1 A-146): CHỈ tài khoản đổi + khách sạn khác lúc mở ⇒ GIỮ hộp và giá trị đã nhập, khoá Đặt phòng, báo; danh mục / làm mới cùng khách sạn ⇒ bỏ qua. */
  protected override onContextChanged(change: ContextChange): void {
    if (dialogContextReaction(change, this.openedDepartment, this.roleContext.currentDepartment) !== 'lock') return;
    this.hotelChanged = true;
    this.topNote = { tone: 'error', text: this.translate.instant('reservation.hotelChanged') };
    this.cdr.markForCheck();
  }

  /** Lượt nạp ngữ cảnh (ngữ cảnh + nhóm nguồn khách SONG SONG) — danh sách gọi TRƯỚC khi mở hộp (`openWhenReady`), hộp tự gọi khi không có / Thử lại. */
  static source(service: ReservationService): Observable<ReservationCreateContextLoad> {
    return forkJoin({ res: service.formContext() as Observable<unknown>, groups: service.partnerGroups('', true).pipe(catchError(() => of(null))) as Observable<unknown> });
  }

  /** Nạp ngữ cảnh form; chưa có ngày hệ thống ⇒ khoá lưu (NO_SYSTEM_DATE). Có ⇒ khung mặc định theo giờ chuẩn nhận / trả rồi tải bảng loại phòng NGAY (không chờ gộp). */
  loadContext(): void {
    this.loading = true;
    this.contextFailed = false;
    const turn = this.roleContext.currentDepartment;
    // Danh mục nhỏ nạp CÙNG lượt (key rỗng): nhóm đối tác (ô chọn thường) — lỗi tra cứu không chặn hộp. Ô Đối tác tự nạp ≤ 20 đối tác CỦA NHÓM khi có nhóm (`loadInitial` + `queryParams` của lõi).
    takeReady(this.data, () => ReservationCreateFormComponent.source(this.service)).subscribe({
      next: ({ res, groups }) => {
        // #121 (A1): đổi khách sạn lúc ngữ cảnh đang bay ⇒ bỏ kết quả cũ nhưng KHÔNG để hộp kẹt khung xương (chân hộp đã báo «khách sạn đã đổi», nút Đặt phòng khoá; «Thử lại» nạp mới).
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) {
          if (!this.destroyed) { this.loading = false; this.contextFailed = true; this.cdr.markForCheck(); }
          return;
        }
        this.groupOptions = partnerGroupChoices(groups === null ? null : this.responseAdapter.payload<ReservationPartnerGroupOption[]>(groups as never) ?? null, 'name');
        this.groupInitial$ = of(this.groupOptions);
        const outcome = this.responseAdapter.mutation(res as never);
        this.context = outcome.ok ? this.responseAdapter.payload<ReservationFormContextDTO>(res as never) : null;
        this.applyDefaultPartner();
        this.marks = receiveMarks(this.context?.timeMarks);
        // S1 (decisions #105): Thanh toán chọn sẵn «Tiền mặt» (mã TIEN_MAT của danh mục) khi ô còn trống; danh mục không có mã đó ⇒ để trống như cũ.
        const payment = defaultPaymentId(this.context?.payments, this.form.get('paymentId')?.value);
        if (payment !== null) this.form.patchValue({ paymentId: payment }, { emitEvent: false });
        // Phương thức cọc chọn sẵn (R-06-02-37): HSB DEPOSIT còn hợp lệ ⇒ nó; một mục ⇒ mục đó; còn lại trống — người dùng chọn.
        this.form.patchValue({ depositServiceId: depositChoice(this.context?.depositServices, this.context?.defaultDepositServiceId) }, { emitEvent: false });
        if (!this.context) {
          this.contextFailed = true;   // g-error-state + Thử lại (E10), không dải chữ
        } else if (this.context.systemDate) {
          const parts = defaultStayParts(this.context.systemDate, this.context.checkInTimeStandard, this.context.checkOutTimeStandard);
          this.stdTimes = standardTimes(this.context.checkInTimeStandard, this.context.checkOutTimeStandard);
          this.form.patchValue({ stayFrom: stampToDate(parts.from + 'T00:00'), stayTo: stampToDate(parts.to + 'T00:00'), timeIn: parts.timeIn, timeOut: parts.timeOut }, { emitEvent: false });
          this.minCheckIn = stampToDate(parts.from + 'T00:00');   // datepicker không cho chọn trước ngày hệ thống («chưa chốt ngày thì chưa được tiếp ngày»)
          this.refreshCheckOutMin();
          this.form.get('stayFrom')?.updateValueAndValidity({ emitEvent: false });
          this.reload$.next(true);
        }
        // Mở hộp: chưa ô nào «đã chạm / đã sửa» (lỗi chỉ hiện sau khi rời ô đã chạm hoặc bấm Đặt phòng).
        this.resetInteraction();
        // #121 (A1 — rà #120 «hộp nở 694→771 px khi bảng về»): còn đang tải tồn ⇒ GIỮ khung xương cả hộp, `applyStock` nhả (được / lỗi / kết quả bị bỏ) ⇒ thân hộp vẽ MỘT lần kèm bảng.
        if (!this.stockLoading) this.loading = false;
        this.cdr.markForCheck();   // mở hộp KHÔNG tự đặt con trỏ (UL31 — ô focus sẵn, bấm ra ngoài là «đã chạm» ⇒ đỏ khi chưa gõ)
      },
      error: () => { this.loading = false; this.contextFailed = true; this.cdr.markForCheck(); },
    });
  }

  /** Trạng thái tương tác lúc mở hộp: bỏ cờ đã chạm / đã sửa của mọi ô (form + từng dòng bảng), chưa «bấm Lưu». Tác dụng phụ: cờ của FormGroup. */
  private resetInteraction(): void {
    this.form.markAsUntouched();
    this.form.markAsPristine();
    for (const row of this.rows) { row.form.markAsUntouched(); row.form.markAsPristine(); }
    this.needRoomNote = false;
  }

  /**
   * Ô «Giữ phòng đến» CHỈ hiện khi bật Tạm giữ (`holdShown` — #83, dev nhắc lại 2026-12-04, decisions #106 mục 3; thay review #26 «luôn có chỗ, khoá»): tắt ⇒ XOÁ giá trị + lỗi
   * (chỉ gửi khi đang Tạm giữ — `buildCreatePayload`); bật ⇒ kiểm lại ô. Tác dụng phụ: giá trị / cờ của control.
   */
  private onHoldChanged(): void {
    const hold = this.form.get('isHold')?.value === true;
    if (hold) { this.form.get('holdUntil')?.updateValueAndValidity({ emitEvent: false }); this.cdr.markForCheck(); return; }
    const control = this.form.get('holdUntil');
    control?.setValue(null, { emitEvent: false });
    control?.markAsUntouched();
    control?.markAsPristine();
    control?.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Cảnh báo MỀM dưới ô «Giữ phòng đến» (R-06-02-23 «NÊN không sau ngày nhận» — vẫn lưu; review #17): ghi chú nổi (`noteMode="float"`, không đẩy hàng). */
  get holdWarnText(): string | null {
    const v = this.form.getRawValue();
    return holdAfterCheckIn(v.isHold, v.holdUntil, this.stay().checkIn) ? this.translate.instant('reservation.create.holdAfterCheckIn') : null;
  }

  // ───────────────────────────── Hàng Đặt cọc (R-06-02-36…39) ─────────────────────────────

  /** Ô tiền cọc đã đọc (ô giữ chuỗi bị từ chối KHÔNG phải ô trống — lessons #18). */
  private depositRead(): DepositMoneyRead {
    const control = this.form?.get('depositAmount');
    return readMoney(control?.value, control?.errors);
  }

  /** Lỗi đầu tiên của hàng Đặt cọc (hàm thuần `depositIssue`) — dùng cho nút lưu và lỗi trên ô. */
  get depositKey(): DepositErrorKey | null {
    if (!this.form) return null;
    const v = this.form.getRawValue();
    return depositIssue(this.depositRead(), this.context?.depositServices, v.depositServiceId, v.depositPaymentRef);
  }

  /** Ô Mã tham chiếu hiện khi phương thức đang chọn đòi mã (cùng hàng ⇒ không đổi chiều cao). */
  get depositRefShown(): boolean { return depositRefShown(this.context?.depositServices, this.form?.get('depositServiceId')?.value); }

  /** Dòng «Đặt cọc» / «Còn lại» của thẻ Tóm tắt (null khi không cọc). */
  get depositView(): { deposit: number; remaining: number | null } | null { return depositSummary(this.summary.total, this.depositRead()); }

  /**
   * Validator của ba ô Đặt cọc: lỗi CHỈ gắn vào đúng ô của khoá (`depositAmount` ⇒ ô tiền; `depositService` / `depositNoService` ⇒ ô phương thức; `depositRef` ⇒ ô mã).
   * Ô tiền CHỈ đọc GIÁ TRỊ: `control.errors` lúc này là lỗi của lượt trước, trả lại thì ô đỏ mãi. Chữ bị từ chối ⇒ `ct-money` tự gắn lỗi `moneyInput` (lessons #18).
   */
  private depositError(control: AbstractControl, field: 'depositAmount' | 'depositServiceId' | 'depositPaymentRef'): ValidationErrors | null {
    if (!this.form) return null;
    if (field === 'depositAmount') {
      const own = depositIssue(readMoney(control.value, null), this.context?.depositServices, null, null);
      return own === 'depositAmount' ? { depositAmount: { messageKey: 'reservation.create.err.depositAmount' } } : null;
    }
    const key = this.depositKey;
    if (field === 'depositServiceId') {
      // ô chọn của lõi (ct-select-for-storage) chỉ hiện câu của khoá `required` / `server` ⇒ lỗi mang câu riêng đặt ở khoá `required`
      if (key === 'depositNoService') return createFieldError('depositNoService', 'required');
      return key === 'depositService' ? createFieldError('depositService', 'required') : null;
    }
    return key === 'depositRef' ? createFieldError('depositRef', 'required') : null;
  }

  /** Số tiền đổi ⇒ chạy lại kiểm hai ô còn lại (bắt buộc hay không phụ thuộc có tiền). */
  private revalidateDeposit(): void {
    for (const name of ['depositServiceId', 'depositPaymentRef']) this.form.get(name)?.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Đổi phương thức ⇒ dịch vụ mới không đòi mã thì XOÁ mã cũ (ô ẩn không gửi giá trị cũ); chạy lại kiểm mã. */
  private onDepositServiceChanged(): void {
    if (!this.depositRefShown) {
      const ref = this.form.get('depositPaymentRef');
      ref?.setValue('', { emitEvent: false });
      ref?.markAsUntouched();
    }
    this.form.get('depositPaymentRef')?.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Lỗi trên ô Ngày nhận: trước ngày hệ thống của khách sạn (R-06-02-6 — câu máy chủ). Chưa có ngữ cảnh / ô trống ⇒ null. */
  private checkInPastError(value: unknown): ValidationErrors | null {
    return beforeSystemDate(value, this.context?.systemDate) ? { checkInPast: { messageKey: 'reservation.create.err.checkInPast' } } : null;
  }

  /** Lỗi trên ô Ngày trả (thuê ngày): ngày trả ≤ ngày nhận (gõ tay — datepicker đã chặn bằng minDate). */
  private checkOutOrderError(value: unknown): ValidationErrors | null {
    if (!this.form) return null;
    if (this.rentalType !== RENTAL.Hour && !value) return { required: true };   // thuê ngày: Ngày trả bắt buộc (khoá `dates` cũ — nay dưới ô)
    if (checkOutNotAfter(this.rentalType, this.form.get('stayFrom')?.value, value)) return { checkOutOrder: { messageKey: 'reservation.create.err.stayOrder' } };
    // > 366 ngày (ReservationRules.StayTooLong — review #16: trước chỉ máy chủ chặn) ⇒ lỗi trên ô Ngày trả
    return this.rentalType !== RENTAL.Hour && stayTooLong(this.form.get('stayFrom')?.value, value) ? { stayTooLong: { messageKey: 'reservation.create.err.stayTooLong' } } : null;
  }

  /** Đổi Ngày nhận: thuê ngày mà Ngày trả trống / ≤ Ngày nhận ⇒ TỰ đẩy Ngày trả = Ngày nhận + 1 (giữ Giờ trả); cập nhật minDate Ngày trả, kiểm lại hai ô, tải lại tồn + giá. */
  private onStayFromChanged(): void {
    const v = this.form.getRawValue();
    if (this.rentalType === RENTAL.Day) {
      const next = pushCheckOut(v.stayFrom, v.stayTo);
      if (next) this.form.get('stayTo')?.setValue(stampToDate(next + 'T00:00'), { emitEvent: false });
    }
    this.refreshCheckOutMin();
    for (const name of ['stayTo', 'timeOut', 'stayHours']) this.form.get(name)?.updateValueAndValidity({ emitEvent: false });   // luật ô phụ thuộc kiểu thuê
    this.reload$.next(false);
  }

  /** minDate ô Ngày trả = Ngày nhận + 1 (gán Date MỚI chỉ khi ngày đổi). */
  private refreshCheckOutMin(): void {
    const min = checkOutMinDay(this.form.get('stayFrom')?.value);
    if (min !== (this.minCheckOut ? dateKey(this.minCheckOut) : null)) this.minCheckOut = min ? stampToDate(min + 'T00:00') : null;
  }

  // ───────────────────────────── ① Thuê ─────────────────────────────

  /** Kiểu thuê đang chọn (0 ngày / 1 giờ). */
  get rentalType(): 0 | 1 { return this.form?.get('rentalType')?.value === RENTAL.Hour ? RENTAL.Hour : RENTAL.Day; }   // form? — validator của ô gọi cả lúc dựng form

  /** «Theo giờ» bị khoá (khách sạn chưa gán dịch vụ Tiền phòng theo giờ). */
  get hourLocked(): boolean { return !!this.context && !this.context.hasRoomHourBinding; }

  /**
   * Công tắc «Thuê theo giờ» (dev 2026-12-24, D10 — thay nhóm nút «Theo ngày / Theo giờ»; mặc định TẮT = thuê ngày): đổi công tắc ⇒ ghi lại ô `rentalType` 0 / 1 (giá trị form bên dưới
   * KHÔNG đổi: mọi chỗ đọc `rentalType` / gửi máy chủ giữ nguyên) và chạy {@link onRentalChanged}.
   */
  private onRentalHourToggled(): void {
    const hour = this.form.get('rentalHour')?.value === true;
    this.form.get('rentalType')?.setValue(hour ? RENTAL.Hour : RENTAL.Day);
  }

  /** Kiểu thuê đổi: «Thuê theo giờ» đang khoá (chưa gán dịch vụ giờ) ⇒ trả về thuê ngày + công tắc tắt lại (kèm câu giải thích), rồi tải lại tồn + giá. */
  private onRentalChanged(): void {
    const control = this.form.get('rentalType');
    const allowed = allowedRental(control?.value, !!this.context?.hasRoomHourBinding);
    if (control && control.value !== allowed) {
      this.hourTried = true;
      control.setValue(allowed, { emitEvent: false });
    }
    this.form.get('rentalHour')?.setValue(allowed === RENTAL.Hour, { emitEvent: false });
    // Về thuê ngày: Ngày trả ≤ Ngày nhận (giữ từ lúc thuê giờ) ⇒ đẩy = Ngày nhận + 1 (tối thiểu một đêm); giờ nhận / trả ĐIỀN SẴN giờ chuẩn (mặc định cấu hình, chọn tay được — decisions #103).
    if (allowed === RENTAL.Day) {
      const v = this.form.getRawValue();
      const next = pushCheckOut(v.stayFrom, v.stayTo);
      if (next) this.form.get('stayTo')?.setValue(stampToDate(next + 'T00:00'), { emitEvent: false });
      this.form.patchValue({ timeIn: this.stdTimes.timeIn, timeOut: this.stdTimes.timeOut }, { emitEvent: false });
    }
    this.syncTimeLocks();
    this.form.get('stayTo')?.updateValueAndValidity({ emitEvent: false });
    this.reload$.next(false);
  }

  /** Giờ nhận / trả CHUẨN của khách sạn (CF-07 — GetFormContext; thiếu ⇒ 14:00 / 12:00) — giá trị MẶC ĐỊNH của ô giờ khi thuê ngày (decisions #103). */
  private stdTimes = standardTimes(null, null);

  /**
   * ĐỔI 2026-12-04 theo dev (decisions #103 — thay #98): thuê NGÀY ⇒ Giờ nhận + Giờ trả NHẬP ĐƯỢC (mặc định giờ chuẩn — điền khi mở hộp và khi chuyển Theo giờ → Theo ngày; đổi ngày không ghi
   * đè giờ đã chọn); máy chủ dùng giờ gửi. Giữ cơ chế options.disabled (đối tượng mới) cho trường hợp còn khoá. Tác dụng phụ: controlOptions.timeIn / timeOut.
   */
  private syncTimeLocks(): void {
    if (!this.controlOptions) return;
    const locks = stayTimeLocks(this.rentalType);
    if (this.controlOptions.timeIn) this.controlOptions.timeIn = withDisabled(this.controlOptions.timeIn, locks.timeIn);
    if (this.controlOptions.timeOut) this.controlOptions.timeOut = withDisabled(this.controlOptions.timeOut, locks.timeOut);
    this.cdr.markForCheck();
  }

  /** Chú thích ô giờ khi thuê ngày (mặc định giờ chuẩn từ cấu hình, chỉnh khi khách báo nhận sớm / trả muộn — decisions #103); thuê giờ ⇒ không chú thích. */
  get stdTimeHint(): string { return this.rentalType === RENTAL.Day ? this.translate.instant('reservation.create.hint.stdTime') : ''; }

  /** Khung lưu trú gửi lệnh (Theo giờ: giờ trả = nhận + số giờ). */
  private stay(): { checkIn: string | null; checkOut: string | null } {
    const v = this.form.getRawValue();
    return composeStay(this.rentalType, { from: v.stayFrom, to: v.stayTo, timeIn: v.timeIn, timeOut: v.timeOut, hours: v.stayHours });
  }

  /** Giờ trả tự tính khi thuê theo giờ (hiện cạnh ô Số giờ); null khi chưa tính được. */
  get hourCheckOut(): Date | null {
    const out = this.rentalType === RENTAL.Hour ? this.stay().checkOut : null;
    return out ? stampToDate(out) : null;
  }

  /** «n đêm» / «n giờ» của khung đang nhập. */
  get lengthText(): string {
    const s = this.stay();
    const len = stayLength(this.rentalType, s.checkIn, s.checkOut, this.form.get('stayHours')?.value);
    return len ? this.translate.instant(len.unit === 'hour' ? 'reservation.create.hours' : 'reservation.create.nights', { n: len.n }) : '';
  }

  // ───────────────────────────── ② Bảng loại phòng ─────────────────────────────

  /** Nút «Làm mới phòng trống» (tồn đổi liên tục — R-06-02-7). */
  refreshStock(): void { this.reload$.next(true); }

  /** Tham số tải lại theo khung / kiểu thuê / đối tác đang nhập. */
  private currentQuery(): CreateStockQuery | null {
    const s = this.stay();
    return stockQuery(this.rentalType, s.checkIn, s.checkOut, this.form.get('partnerGroupId')?.value);
  }

  /** Tải tồn mọi loại phòng đang Sử dụng rồi báo giá TỪNG loại (cùng đối tác + khung); lỗi một báo giá ⇒ loại đó «thiếu giá», lỗi tồn ⇒ giữ bảng cũ. */
  private fetchStock(query: CreateStockQuery): Observable<StockLoad> {
    const turn = this.roleContext.currentDepartment;
    this.stockLoading = true;
    this.cdr.markForCheck();
    return this.service.availability(query.availability).pipe(
      map((res) => this.responseAdapter.payload<ReservationAvailabilityDTO[]>(res) ?? null),
      catchError(() => of(null)),
      switchMap((stocks) => {
        const ids = stocks ? planStockRows(stocks, this.rowStates()).map((x) => x.roomTypeId) : [];
        if (!stocks || !query.quote || ids.length === 0) return of<StockLoad>({ turn, query, stocks, quotes: new Map() });
        const quote = query.quote;
        return forkJoin(ids.map((id) => this.service.priceQuote({ roomTypeId: id, ...quote }).pipe(
          map((res) => [id, this.responseAdapter.payload<ReservationPriceQuoteDTO>(res) ?? null] as const),
          catchError(() => of([id, null] as const)),
        ))).pipe(map((pairs) => ({ turn, query, stocks, quotes: new Map<number, ReservationPriceQuoteDTO | null>(pairs) })));
      }),
    );
  }

  /** Áp kết quả tải lại: dựng lại thứ tự dòng (giữ dòng cũ cùng RoomTypeId — số phòng / người / giá tay không mất), gắn tồn + báo giá. */
  private applyStock(load: StockLoad | null): void {
    this.stockLoading = false;
    this.loading = false;   // #121 (A1): lượt tồn đầu của hộp đã xong (kể cả bị bỏ) ⇒ vẽ thân hộp; lượt nạp lại sau đó `loading` vốn đã tắt (không làm gì)
    if (!load || mustStop(this.destroyed, load.turn, this.roleContext.currentDepartment, false) || this.hotelChanged) { this.cdr.markForCheck(); return; }
    this.stockFailed = load.stocks === null;
    if (load.stocks) {
      const byId = new Map(this.rows.map((r) => [r.roomTypeId, r]));
      const next = planStockRows(load.stocks, this.rowStates()).map((p) => {
        const row = byId.get(p.roomTypeId) ?? this.newRow(p.roomTypeId, p.stock);
        byId.delete(p.roomTypeId);
        if (p.stock) { row.stock = p.stock; row.name = p.stock.roomTypeName ?? row.name; row.capacity = p.stock.guestNumber; } else { row.stock = null; }
        return row;
      });
      for (const gone of byId.values()) gone.watch?.unsubscribe();
      this.rows = next;
    }

    for (const row of this.rows) {
      const quote = load.query.quote ? load.quotes.get(row.roomTypeId) : undefined;
      row.nights = quote?.nights ?? [];
      row.quoteMissing = quote === null
        ? this.translate.instant('reservation.create.priceMissing')
        : quote?.missingMessage ?? (quote?.missingCode ? this.translate.instant('reservation.create.priceMissing') : null);
      this.revalidateCount(row);   // tồn / giá mới ⇒ «Chỉ còn n» / «Chưa có giá» trên dòng đang chọn hiện NGAY (dev 2026-12-04, review #6)
    }
    this.refreshTable();
  }

  /**
   * Dòng mới (số phòng 0, người 0); nghe số phòng ⇒ người mặc định, nghe người ⇒ đánh dấu sửa tay. Luật ô của dòng = VALIDATOR (vòng 9): Số phòng — số nguyên ≥ 0 · ≤ còn trống THẬT
   * (dev 2026-12-04 «phòng nào không đủ thì KHÔNG THỂ tạo đơn») · có giá khi thuê ngày (review #6); Số người — ≤ 100 MỖI PHÒNG (review #2). Khoá ô qua options.disabled (review #4).
   */
  private newRow(roomTypeId: number, stock: ReservationAvailabilityDTO | null): CreateRoomRowVm {
    const form = this.fb.group({
      count: [0], guests: [0, (ctl: AbstractControl) => rowGuestsIssue(ctl.value, ctl.parent?.get('count')?.value)], manualPrice: [null], manualPriceReason: [''],
    });
    const options = this.appCommon.getAllControlOptions(form, this.modulePrefix);
    for (const name of ['count', 'guests']) if (options[name]) { options[name].label = ''; options[name].min = 0; }   // ct-stepper: sàn 0, ↑/↓ / −/+ bước 1 (trần = [max] theo dòng)
    if (options.manualPrice) options.manualPrice.label = 'reservation.form.line.manualPrice';
    if (options.manualPriceReason) options.manualPriceReason.label = 'reservation.form.line.manualPriceReason';
    const row: CreateRoomRowVm = {
      roomTypeId, name: stock?.roomTypeName ?? '—', capacity: stock?.guestNumber ?? 0, stock, form, options,
      guestsEdited: false, manualOpen: false, nights: [], quoteMissing: null, watch: null,
    };
    row.watch = watchControls(form, {
      count: () => this.onCountChanged(row),
      guests: () => { row.guestsEdited = countOf(form.get('count')?.value) > 0; this.refreshTable(); },
      manualPrice: () => this.refreshTable(),
    });
    form.get('count')?.setValidators([
      (ctl: AbstractControl) => rowCountIssue(ctl.value),
      (ctl: AbstractControl) => rowCountOverIssue(ctl.value, row.stock ? row.stock.available : null),
      (ctl: AbstractControl) => this.rowPriceError(row, ctl.value),
    ]);
    form.get('count')?.updateValueAndValidity({ emitEvent: false });
    this.syncRowLocks(row);
    return row;
  }

  /** Chạy lại luật ô Số phòng (tồn / giá / giá tay / kiểu thuê đổi); sai ⇒ đánh dấu đã chạm để câu ngắn hiện ngay cùng hàng; cập nhật khoá ô của dòng. */
  private revalidateCount(row: CreateRoomRowVm): void {
    const count = row.form.get('count');
    if (!count) return;
    count.updateValueAndValidity({ emitEvent: false });
    if (count.invalid) count.markAsTouched();
    this.syncRowLocks(row);
  }

  /**
   * Khoá ô của dòng theo `rowLocks` (Số phòng: hết phòng mà chưa chọn; Số người: Số phòng = 0 — dev 2026-12-04 ảnh 29) qua `options.disabled` — gán đối tượng options MỚI chỉ khi
   * đổi (`withDisabled`) ⇒ ngOnChanges của ct-stepper lõi khoá / mở control (review #4: `control.disable()` gọi tay bị lõi `enable()` lại). Tác dụng phụ: row.options.
   */
  private syncRowLocks(row: CreateRoomRowVm): void {
    const locks = rowLocks(row.form.get('count')?.value, row.stock ? row.stock.available : null);
    const count = withDisabled(row.options.count, locks.count);
    const guests = withDisabled(row.options.guests, locks.guests);
    if (count !== row.options.count || guests !== row.options.guests) row.options = { ...row.options, count, guests };
  }

  /** Số phòng đổi (gõ hoặc ↑/↓) ⇒ ô Người theo luật mặc định (số phòng × sức chứa, trừ khi đã sửa tay); trần ↑ của mọi dòng tính lại; hàng tổng cập nhật. */
  private onCountChanged(row: CreateRoomRowVm): void {
    // Trần RIÊNG của dòng (CF-10 trừ dòng khác, CF-16) kẹp bằng mã — ô ct-stepper dùng trần CHUNG của cột để mọi dòng cùng bề rộng (dòng 21).
    const clamped = clampRowCount(row.form.get('count')?.value, this.limitMax(row));
    if (clamped !== null) row.form.get('count')?.setValue(clamped, { emitEvent: false });
    const next = guestsAfterCount(row.form.get('count')?.value, row.capacity, row.form.get('guests')?.value, row.guestsEdited);
    row.guestsEdited = next.edited;
    row.form.get('guests')?.setValue(next.guests, { emitEvent: false });   // chạy lại luật ô Người (≤ 100 MỖI PHÒNG theo số phòng mới)
    this.revalidateCount(row);   // «Chưa có giá» chỉ khi dòng có số phòng > 0 · khoá ô Người theo số phòng
    this.refreshTable();
  }

  /**
   * Đồng bộ phần khai báo của g-simple-table: cột (tiêu đề giá theo kiểu thuê). Không hàng tổng (UI-06-02-16: tổng ở thẻ Tóm tắt).
   * Chỉ gán mảng / đối tượng MỚI khi nội dung đổi (đầu vào tín hiệu của bảng; tránh dựng lại ô đang gõ). Tác dụng phụ: markForCheck.
   */
  private refreshTable(): void {
    const priceLabel = this.rentalType === RENTAL.Hour ? 'reservation.create.col.priceHour' : 'reservation.create.col.price';
    const columnsSignature = priceLabel;
    if (columnsSignature !== this.columnsSignature) {
      this.columnsSignature = columnsSignature;
      // Dòng đã chọn tô nền ở MỌI ô; loại hết phòng (chưa chọn) mờ — cùng một hàm cho mọi cột (g-simple-table chưa có [rowTone], đề xuất lõi ở ui-design 5b).
      const tone = (_: unknown, row: CreateRoomRowVm): 'primary' | 'muted' | null => (this.count(row) > 0 ? 'primary' : row.stock && row.stock.available <= 0 ? 'muted' : null);
      // Bản 2 (canvas dev duyệt): Loại phòng · Còn trống «n phòng» · Giá / đêm · Số phòng · Số người. Vòng 8b: Loại phòng MỘT dòng «tên · n người» (ellipsis lõi, không xuống dòng) ⇒ dòng dense.
      // Bề rộng cột (bảng `fixed`): cột số / ô nhập cố định, Loại phòng lấy phần còn lại — không cuộn ngang.
      this.roomColumns = [
        { key: 'name', label: 'reservation.create.col.roomType', ellipsis: true, cellTone: tone },
        { key: 'available', label: 'reservation.create.col.available', type: 'number', width: CREATE_COLUMN_WIDTHS.available, value: (row) => row.stock?.available ?? null, cellTone: tone },
        { key: 'price', label: priceLabel, type: 'number',   // tiêu đề ngắn (không cắt); đầu khối Chọn phòng chỉ còn «Còn trống N phòng» + ⟳ (review #14, #120)
           width: CREATE_COLUMN_WIDTHS.price, cellTone: tone },
        { key: 'count', label: 'reservation.create.col.count', type: 'number', align: 'start', width: CREATE_COLUMN_WIDTHS.count, cellTone: tone },   // stepper sát trái + câu lỗi NGẮN cùng hàng (review #8) ⇒ tiêu đề căn trái cùng trục
        { key: 'guests', label: 'reservation.create.col.guests', type: 'number', align: 'center', width: CREATE_COLUMN_WIDTHS.guests, cellTone: tone },
      ];
    }

    this.cdr.markForCheck();
  }

  /** Người MỖI phòng vượt sức chứa (cảnh báo mềm ở ô Người — R-06-02-26). */
  overCapacity(row: CreateRoomRowVm): boolean { return overCapacity(row.form.get('count')?.value, row.form.get('guests')?.value, row.capacity); }

  /** Badge «Ngày HT: T3 01/12/2026» ở đầu hộp (dev chốt 2026-12-04, review #7 — so với Ngày nhận) — cách hiện DÙNG CHUNG với hộp chi tiết đơn (`systemDayText`). */
  get systemDayBadge(): string | null {
    return systemDayText(this.context?.systemDate ? String(this.context.systemDate) : null, (i) => this.translate.instant(`reservation.grid.dow.${i}`));
  }

  /** Đầu khối «Chọn phòng»: CHỈ «Còn trống N phòng» + ⟳ (review #14 — khoảng ngày / bảng giá đã có ở khối trên và thẻ Tóm tắt). */
  get stockTotal(): number { return availableTotal(this.rows.map((r) => ({ available: r.stock ? r.stock.available : null }))); }

  /** Vùng cảnh báo cuối khối «Đối tác và nguồn đặt» (một box — CHỈ cảnh báo dài cần mô tả): thiếu giá (kèm lý do) · thuê giờ đang khoá. Ô thiếu / sai báo đỏ trên chính ô. Chữ đã dịch. */
  get stayWarnings(): string[] {
    const out: string[] = [];
    const mb = this.missingBanner;
    if (mb) out.push(this.translate.instant('reservation.create.missing.plain', { n: mb.count }));
    if (this.hourTried && this.hourLocked) out.push(this.translate.instant('reservation.create.hourLocked'));
    if (this.partnerEmpty) out.push(this.translate.instant('reservation.create.partnerEmpty'));
    return out;
  }

  /** Cảnh báo MỀM của ô Điện thoại (R-06-02-19: số chữ số ngoài 9–15 sau chuẩn hoá — không chặn lưu) ⇒ `[warning]` của ct-field (dưới ô, không hộp — vòng 9); số đúng ⇒ null. */
  get phoneWarningText(): string | null {
    return this.phoneWarning !== null ? this.translate.instant('reservation.create.phoneWarn', { n: this.phoneWarning }) : null;
  }

  /** Dải thiếu giá MỘT lần ở vùng cảnh báo của đơn (thay chip lặp ở mọi dòng): số loại thiếu giá. */
  get missingBanner(): { count: number } | null {
    return this.hasGroup ? missingPriceBanner(this.rows.map((r) => this.price(r))) : null;
  }

  /** Khung lưu trú ở thẻ Tóm tắt đơn: «dd/MM → dd/MM · n đêm» (thuê giờ: «… · n giờ»); qua năm khác ⇒ cả hai ngày ghi đủ năm (`shortRange`). */
  get summaryStay(): string {
    const s = this.stay();
    const range = shortRange(s.checkIn, s.checkOut, ' → ');
    return [range, this.lengthText].filter((x) => !!x).join(' · ');
  }

  /** Trần CHUNG của cột Số phòng / Số người (cùng số chữ số ⇒ ô ct-stepper mọi dòng cùng bề rộng — dòng 21). */
  get countMax(): number { return countColumnMax(this.context?.maxRoomsPerReservation); }
  /** Số chữ số của trần CHUNG cột Số phòng — ct-stepper `[digits]`: mọi dòng rộng bằng nhau dù trần RIÊNG mỗi dòng khác nhau (dòng 21). */
  get countDigits(): number { return String(this.countMax).length; }
  /** Trần ↑ của ô Số người của dòng = số phòng × 100 (≤ 100 người MỖI PHÒNG — R-06-02-26, review #2). */
  guestsMaxOf(row: CreateRoomRowVm): number { return guestsRowMax(row.form.get('count')?.value); }
  /** Số chữ số CHUNG của ô Số người (mọi dòng cùng bề rộng — dòng 21). */
  get guestsDigits(): number { return guestsColumnDigits(this.context?.maxRoomsPerReservation); }

  /** «Còn trống» không số âm (dev 2026-12-04): «0 / 4 · vượt 3» khi đã đặt vượt (availableView). */
  availableOf(row: CreateRoomRowVm): { shown: number; total: number; over: number; none: boolean } { return availableView(row.stock?.available ?? 0, row.stock?.totalRooms ?? 0); }

  /** Phần đuôi tooltip cột «Còn trống»: « — Trống từng đêm: 01/02: 3 · ▼02/02: 1 (…)» (THÊM 2026-12-04 theo dev, decisions #102 mục 1); một đêm ⇒ ''. */
  nightlyTipOf(row: CreateRoomRowVm): string {
    const nights = row.stock?.nights ?? [];
    if (nights.length < 2) return '';
    return ' — ' + nightlyStockTip(nights, (key, params) => this.translate.instant(key, params));
  }

  /** Thanh % còn trống của dòng (cột «Còn trống» — progress lõi): phần trăm + tông (tồn âm ⇒ 0 %). */
  availableBar(row: CreateRoomRowVm): { percent: number; tone: 'warn' | 'primary' } {
    const percent = availablePercent(row.stock?.available, row.stock?.totalRooms);
    return { percent, tone: availableTone(percent) };
  }

  /** Trạng thái thuần của mọi dòng (đọc nhóm control). */
  private rowStates(): { roomTypeId: number; count: unknown; guests: unknown; manualOpen: boolean; manualPrice: unknown; manualPriceReason: unknown }[] {
    return this.rows.map((r) => {
      const v = r.form.getRawValue();
      return { roomTypeId: r.roomTypeId, count: v.count, guests: v.guests, manualOpen: r.manualOpen, manualPrice: v.manualPrice, manualPriceReason: v.manualPriceReason };
    });
  }

  /** Trần số phòng của dòng cho ct-stepper (nút + khoá ở trần): còn trống THẬT ∧ CF-10 trừ các dòng khác (rowRoomMax — dev 2026-12-04, không cộng CF-16). */
  maxCount(row: CreateRoomRowVm): number {
    return rowRoomMax(row.stock ? row.stock.available : null, this.context?.maxRoomsPerReservation ?? 0, this.othersTotal(row));
  }

  /** Trần CF-10 của dòng (CF-10 trừ các dòng khác) — kẹp bằng mã; vượt còn trống KHÔNG kẹp im lặng mà báo lỗi trên ô (rowCountOverIssue). */
  private limitMax(row: CreateRoomRowVm): number { return Math.max((this.context?.maxRoomsPerReservation ?? 0) - this.othersTotal(row), 0); }

  /** Tổng số phòng các dòng KHÁC. */
  private othersTotal(row: CreateRoomRowVm): number { return this.rows.reduce((sum, r) => sum + (r === row ? 0 : countOf(r.form.get('count')?.value)), 0); }

  /** Số phòng đang chọn của dòng. */
  count(row: CreateRoomRowVm): number { return countOf(row.form.get('count')?.value); }

  /**
   * Mở hộp «Giá tay — ‹loại phòng›» (dialog-md, dev 2026-12-03 dòng 23 — thay khối dưới bảng): Áp dụng ⇒ ghi giá + lý do vào form của dòng và bật giá tay; Bỏ giá tay ⇒ tắt + xoá;
   * Huỷ ⇒ không đổi gì (`applyManualResult`). Chỉ thuê ngày, dòng có số phòng > 0. Tác dụng phụ: mở MatDialog, sửa form của dòng.
   */
  openManual(row: CreateRoomRowVm): void {
    if (this.rentalType !== RENTAL.Day || this.count(row) === 0 || !this.canManualPrice) return;   // ✎ chỉ hiện khi có quyền SetManualPrice (máy chủ cũng chặn — review #1)
    const v = row.form.getRawValue();
    const p = this.price(row);
    const fmt = (n: number) => this.money(n);
    const priceText = p.kind === 'flat' ? fmt(p.price) : p.kind === 'from' ? this.translate.instant('reservation.create.priceFrom', { n: fmt(p.price) }) : null;
    const data: ReservationManualPriceData = {
      modulePrefix: this.modulePrefix, roomTypeName: row.name, priceText, hasManual: row.manualOpen, manualPrice: v.manualPrice, manualPriceReason: v.manualPriceReason,
    };
    this.dialog.open<ReservationManualPriceDialogComponent, ReservationManualPriceData, ManualPriceResult>(ReservationManualPriceDialogComponent, { data, autoFocus: false, panelClass: ['dialog-md'] })
      .afterClosed().subscribe((result) => {
        if (this.destroyed) return;
        const next = applyManualResult({ manualOpen: row.manualOpen, manualPrice: v.manualPrice, manualPriceReason: v.manualPriceReason }, result ?? null);
        row.manualOpen = next.manualOpen;
        row.form.patchValue({ manualPrice: next.manualPrice, manualPriceReason: next.manualPriceReason });   // chạy lại validator ⇒ lỗi máy chủ cũ trên giá tay tự mất
        this.revalidateCount(row);   // có / bỏ giá tay ⇒ «Chưa có giá» của dòng hết / hiện lại
        this.refreshTable();
      });
  }

  /** Giá tay đang áp của dòng (ô giá hiện giá tay + dấu «giá tay»), null khi không dùng giá tay (thuê giờ không có giá tay). */
  manualOf(row: CreateRoomRowVm): { price: number | null; reason: string } | null {
    if (!row.manualOpen || this.rentalType !== RENTAL.Day) return null;
    const v = row.form.getRawValue();
    const n = Number(v.manualPrice);
    return { price: v.manualPrice === null || v.manualPrice === '' || !Number.isFinite(n) ? null : n, reason: String(v.manualPriceReason ?? '') };
  }

  /** Chữ tiền nguyên đồng theo bộ định dạng tiền của LÕI (formatMoneyVi «1.000.000») — CÙNG cách hiện với hộp chi tiết đơn (vòng 7: hết lẫn «1,000,000»); trống ⇒ «—». */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Người dùng giữ quyền nhập giá tay `Reservation/SetManualPrice` (dev chốt 2026-12-04, sso-122): không ⇒ ẨN ✎ (máy chủ cũng chặn — MANUAL_PRICE_FORBIDDEN). */
  get canManualPrice(): boolean { return this.hasRole(this.data.roleKey?.SetManualPrice); }

  /** Người dùng giữ quyền Tạo đơn — không ⇒ nút Đặt phòng khoá kèm chú thích (review #30: trước đây bấm Lưu thoát im lặng). */
  get canCreate(): boolean { return this.hasRole(this.data.roleKey?.Create); }

  /** Lỗi máy chủ trên giá tay của dòng (`Lines[i].ManualPrice*` — review #5): câu đủ ở tooltip ô Giá, con trỏ tới ✎. */
  manualError(row: CreateRoomRowVm): string | null { return serverErrorText(row.form.get('manualPrice')); }

  /** Ô Giá của dòng. */
  price(row: CreateRoomRowVm): CreatePriceView { return priceView(this.rentalType, row.nights, !!row.quoteMissing, this.hasGroup); }

  /** Tooltip giá từng đêm (đêm khác giá) hoặc câu thiếu giá. */
  priceTip(row: CreateRoomRowVm): string {
    if (row.quoteMissing) return row.quoteMissing;
    const fmt = (n: number) => this.money(n);
    return row.nights.length > 1 ? nightsTip(row.nights, fmt, this.translate.instant('reservation.create.priceMissingShort')) : '';
  }

  /** Nút «Chọn nguồn khách» của hộp thông báo (bảng loại phòng ẩn khi chưa có nguồn khách): đặt con trỏ vào ô Nguồn khách. */
  focusGroup(): void { this.focusField('partnerGroupId', 0); }

  /** Đã chọn nguồn khách (khoá sơ đồ giá) ⇒ mới tra giá và mới hiện bảng loại phòng. */
  get hasGroup(): boolean { return positiveId(this.form.get('partnerGroupId')?.value); }

  /** Thẻ Tóm tắt: mọi đêm có giá của dòng đang chọn đều NET (đã gồm thuế phí) — một đêm không NET ⇒ chú thích «chưa gồm thuế phí ở một số đêm» (review #21). */
  get summaryNet(): boolean { return selectedNightsNet(this.rows.map((r) => ({ count: r.form.get('count')?.value, manualOpen: r.manualOpen, nights: r.nights }))); }

  /** Khách sạn chưa gán dịch vụ Tiền phòng theo ngày ⇒ thẻ Tóm tắt KHÔNG hiện tổng ước tính (review #21 — đơn vẫn tạo được, Check-in bị chặn; dải noBinding ở khối Chọn phòng). */
  get totalHidden(): boolean { return !!this.context && !this.context.hasRoomDayBinding; }

  /** Tổng ở chân hộp (số phòng, người, tổng ước tính theo giá đang dùng — NET đã gồm thuế phí, chốt 5 A-146). */
  get summary(): { rooms: number; guests: number; total: number | null } {
    const stay = this.stay();
    const nightCount = stayLength(RENTAL.Day, stay.checkIn, stay.checkOut, null)?.n ?? 0;
    return createSummary(this.rows.map((r) => {
      const rv = r.form.getRawValue();
      return { count: rv.count, guests: rv.guests, estimate: rowEstimate(this.rentalType, r.nights, nightCount, rv.count, { open: r.manualOpen, price: rv.manualPrice }) };
    }));
  }

  /** Tổng số phòng-đơn vượt CF-10 (đúng bằng CF-10 vẫn tạo được) — hiện dải lỗi. */
  get overLimit(): boolean { return !!this.context && this.summary.rooms > this.context.maxRoomsPerReservation; }

  // ───────────────────────────── ③ Người đặt ─────────────────────────────

  /** Chọn đối tác (danh sách CHỈ đối tác thuộc nhóm đã chọn — dev chốt 2026-12-03, thay R-06-02-5): KHÔNG đổi nhóm; nhớ nhóm của đối tác để xử lý khi đổi nhóm. Ô tìm của lõi gọi thẳng (chữ gợi ý «Chọn»). */
  onPartnerPicked(value: unknown, items: ReservationPartnerOption[]): void {
    const control = this.form.get('partnerId');
    control?.setValue(value === '' || value === undefined || value === null ? null : Number(value));
    control?.markAsDirty();
    control?.markAsTouched();
    this.partnerGroup = groupOfPartner(control?.value, items);
    this.partnerLabel = items.find((x) => x && x.id === control?.value)?.name ?? null;
  }

  /**
   * Đổi nhóm đối tác: ô Đối tác tìm theo nhóm mới (`partnerQuery`); đối tác đang chọn KHÔNG thuộc nhóm mới ⇒ xoá (lỗi bắt buộc chỉ hiện khi bấm Lưu / đã chạm — không markAsTouched).
   * Tác dụng phụ: gán partnerQuery / partnerGroup / partnerLabel, markForCheck. Mã đặt phòng trực tuyến KHÔNG bị đụng (ĐỔI 2026-12-04 theo dev, decisions #107 mục 8 — thay #105 S2).
   */
  private onGroupChanged(): void {
    const groupId = this.form.get('partnerGroupId')?.value;
    this.setPartnerSource(groupId);
    const control = this.form.get('partnerId');
    if (control?.value !== null && partnerAfterGroupChange(control?.value, this.partnerGroup?.id, groupId) === null) {
      control?.setValue(null, { emitEvent: false });
      this.partnerGroup = null;
      this.partnerLabel = null;
    }
    this.cdr.markForCheck();
  }

  /** S3 (decisions #105): ô «Tên đặt phòng» chỉ hiện khi bật «Khách đoàn» (lưu vẫn qua `bookingNameOf` — trống ⇒ họ tên người đặt). */
  get bookingNameShown(): boolean { return this.form.get('isVisitors')?.value === true; }

  /** Ô «Giữ phòng đến» chỉ hiện khi bật Tạm giữ (#83 — decisions #106 mục 3). */
  get holdShown(): boolean { return this.form.get('isHold')?.value === true; }

  /**
   * Ô ẨN theo điều kiện (S3 Tên đặt phòng) mà còn giá trị ⇒ xoá (không gửi chữ người dùng không còn thấy) + bỏ lỗi máy chủ cũ trên ô.
   * Gọi khi bật / tắt Khách đoàn. Tác dụng phụ: giá trị / cờ của control, markForCheck. (Mã OTA không còn ẩn — #107 mục 8.)
   */
  private syncHiddenFields(): void {
    for (const [name, shown] of [['bookingName', this.bookingNameShown]] as const) {
      const control = this.form.get(name);
      if (!control || !mustClearHidden(shown, control.value)) continue;
      control.setValue('', { emitEvent: false });
      control.markAsUntouched();
      control.updateValueAndValidity({ emitEvent: false });
    }
    this.cdr.markForCheck();
  }

  /**
   * L1 (decisions #105): nhóm vừa chọn có ĐÚNG MỘT đối tác đang Sử dụng ⇒ chọn sẵn đối tác đó (người dùng vẫn đổi được nếu sau này nhóm có thêm); 0 / ≥ 2 ⇒ để trống như cũ.
   * Danh sách của nhóm cũ / ô đã có đối tác (đối tác mặc định, người dùng chọn) ⇒ bỏ qua (`solePartnerPick`). Tác dụng phụ: partnerId, partnerGroup, partnerLabel.
   */
  private pickSolePartner(groupId: number, list: readonly ReservationPartnerOption[]): void {
    if (this.destroyed) return;
    const sole = solePartnerPick(list, groupId, this.form.get('partnerGroupId')?.value, this.form.get('partnerId')?.value);
    if (!sole) return;
    this.form.get('partnerId')?.setValue(sole.id);
    this.partnerGroup = { id: groupId, name: cleaned(sole.partnerGroupName) };
    this.partnerLabel = sole.name ?? null;
  }

  /** Mở hộp: khách sạn có đối tác mặc định «Khách lẻ» (đang Sử dụng) ⇒ điền sẵn nhóm = nhóm của nó + đối tác = nó ⇒ bảng giá hiện ngay (dev chốt 2026-12-03). Không có ⇒ để trống. */
  private applyDefaultPartner(): void {
    const fill = defaultPartnerFill(this.context?.defaultPartner);
    if (!fill) return;
    // Ô tìm hiện đúng TÊN nhóm dù nhóm ngoài danh sách ban đầu (máy chủ trả tên nhóm của đối tác mặc định — chỉ khi nhóm đang Sử dụng).
    this.groupLabel = cleaned(this.context?.defaultPartner?.partnerGroupName) ?? this.groupOptions.find((x) => x.id === fill.partnerGroupId)?.name ?? '—';
    this.form.patchValue({ partnerGroupId: fill.partnerGroupId, partnerId: fill.partnerId }, { emitEvent: false });
    this.partnerGroup = { id: fill.partnerGroupId, name: null };
    this.partnerLabel = fill.name;
    this.setPartnerSource(fill.partnerGroupId);
  }

  /** Ô Đối tác theo nhóm: tham số tìm + danh sách ban đầu MỚI (lõi bỏ danh sách / lượt tìm cũ khi tham số đổi). Lỗi tra cứu ⇒ danh sách rỗng (gõ vẫn tìm). */
  private setPartnerSource(groupId: unknown): void {
    const source = partnerSourceOf<Observable<ReservationPartnerOption[]>>(groupId,
      (id) => this.service.partners('', true, id).pipe(
        map((res) => partnerChoices(this.responseAdapter.payload<ReservationPartnerOption[]>(res))),
        tap((list) => { this.emptyPartnerGroupId = list.length === 0 ? id : null; this.pickSolePartner(id, list); this.cdr.markForCheck(); }),   // rỗng THẬT (không phải lỗi — lỗi đi catchError, không đánh dấu); đúng 1 đối tác ⇒ chọn sẵn (L1, #105)
        catchError(() => of([]))),
      () => of([]));
    this.emptyPartnerGroupId = null;
    this.partnerQuery = source.query;
    this.partnerInitial$ = source.initial;
  }

  /**
   * Chọn nhóm đối tác ở ô tìm của lõi (không phải ControlValueAccessor ⇒ ghi control bằng mã; valueChanges ⇒ onGroupChanged + tải lại tồn / giá). Nhớ tên để ô hiện đúng khi danh sách đổi.
   */
  onGroupPicked(value: unknown, items: readonly { id: number; name?: string | null }[]): void {
    const control = this.form.get('partnerGroupId');
    const id = value === '' || value === undefined || value === null ? null : Number(value);
    this.groupLabel = items.find((x) => x && x.id === id)?.name ?? (id === null ? null : this.groupLabel);
    control?.setValue(id);
    control?.markAsDirty();
    control?.markAsTouched();
  }

  /** Câu lỗi của ô Nhóm đối tác (ô tìm của lõi nhận CÂU đã dịch): lỗi máy chủ trên ô thắng; trống đã chạm / đã bấm Lưu ⇒ «Chọn nhóm đối tác». */
  get groupError(): string | null {
    const control = this.form.get('partnerGroupId');
    return serverErrorText(control) ?? (control?.touched && control.invalid ? this.translate.instant('reservation.create.err.partnerGroup') : null);
  }

  /** Dùng hồ sơ khách gợi ý ⇒ gắn mã hồ sơ + điền họ tên / điện thoại / email (`customerFill`; trường hồ sơ trống giữ chữ đã gõ; hồ sơ ẩn danh không điền). */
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

  /** Cảnh báo mềm điện thoại ngoài 9–15 chữ số sau chuẩn hoá (không chặn). */
  get phoneWarning(): number | null { return phoneDigitWarning(this.form.get('ordererPhone')?.value); }

  // ───────────────────────────── Kiểm + lưu ─────────────────────────────

  /** Dữ liệu form dạng thuần để kiểm bằng `firstCreateError` (dòng lệnh = gộp bảng `rowsToDraftLines`). */
  private draft(): CreateDraft {
    const v = this.form.getRawValue();
    const s = this.stay();
    return {
      partnerId: v.partnerId, paymentId: v.paymentId, rentalType: v.rentalType, ordererFullName: v.ordererFullName, ordererPhone: v.ordererPhone, ordererEmail: v.ordererEmail,
      checkInTime: s.checkIn, checkOutTime: s.checkOut, isHold: v.isHold === true, holdUntil: toStamp(v.holdUntil), lines: rowsToDraftLines(this.rowStates(), v.rentalType),
    };
  }

  /**
   * Lỗi KHÔNG gắn được vào một ô (vòng 9 — dev 2026-12-04 «LUÔN ƯU TIÊN validate CHUẨN FORM»): chưa có ngày hệ thống (dải đầu hộp) · chưa chọn phòng nào (dòng Tóm tắt tông lỗi)
   * · vượt trần CF-16 / vượt giới hạn đặt quá phòng trống (hộp dưới bảng). Mọi luật khác là VALIDATOR của ô (lỗi đỏ trên chính ô).
   */
  get formError(): 'noSystemDate' | 'lines' | 'limit' | null {
    return createFormLevelError({ systemDate: this.context?.systemDate, totalRooms: this.summary.rooms, maxRooms: this.context?.maxRoomsPerReservation ?? Number.MAX_SAFE_INTEGER });
  }

  /** Hộp dưới bảng chọn phòng (mô tả dài, KHÔNG thuộc một ô): CHỈ vượt trần CF-10 (vượt phòng trống = lỗi trên ô Số phòng — dev 2026-12-04, bỏ đường «đặt vượt CF-16»). */
  get roomsLimitKey(): 'limit' | null { return this.overLimit ? 'limit' : null; }

  /** «Chưa chọn phòng nào» ở lần bấm Lưu gần nhất mà vẫn chưa chọn ⇒ hộp lỗi ở Tóm tắt (lỗi KHÔNG thuộc ô — NOFIELD); chưa bấm ⇒ dòng gợi ý mờ. */
  get needRoomAlert(): boolean { return this.needRoomNote && this.summary.rooms === 0; }

  /** Câu lỗi của ô Đối tác (ô tìm của lõi nhận CÂU đã dịch): lỗi máy chủ trên ô thắng; ô trống đã chạm / đã bấm Lưu ⇒ «Chọn đối tác» (nhóm không có đối tác ⇒ câu riêng). */
  get partnerError(): string | null {
    // Lỗi máy chủ đặt trên ô (PARTNER_NOT_IN_GROUP · đối tác Ngừng / không còn) thắng; chọn lại đối tác ⇒ setValue chạy lại validator ⇒ lỗi máy chủ tự mất.
    const control = this.form.get('partnerId');
    return serverErrorText(control) ?? (control?.touched && control.invalid ? this.translate.instant(this.partnerEmpty ? 'reservation.create.partnerEmpty' : 'reservation.create.err.partner') : null);
  }

  /** Nhóm đang chọn chưa có đối tác đang Sử dụng nào (dev thử 2026-12-03: không để người dùng tưởng lỗi). */
  get partnerEmpty(): boolean { return partnerGroupEmpty(this.form.get('partnerGroupId')?.value, this.emptyPartnerGroupId); }

  /**
   * Lỗi «chưa có giá» trên ô Số phòng của dòng (`rowPriceIssue`): câu đủ theo quyền giá tay — có ⇒ «bấm ✎» (`err.priceMissing`), không ⇒ «cập nhật bảng giá»
   * (`err.priceMissingNoManual`); khoá lỗi giữ `priceMissing`. ct-stepper của lõi tự hiện câu `messageKey` (trong bảng: tooltip) — không chữ lỗi tự vẽ (UL34).
   */
  private rowPriceError(row: CreateRoomRowVm, value: unknown): ValidationErrors | null {
    const issue = rowPriceIssue(value, this.rentalType, this.price(row).kind, row.manualOpen);
    return issue && !this.canManualPrice ? createFieldError('priceMissingNoManual', 'priceMissing') : issue;
  }

  /**
   * Đặt lỗi MÁY CHỦ lên ô của một dòng bằng bộ của LÕI (`placeServerFieldError` — gộp `{ server: câu }` vào lỗi sẵn có + đánh dấu đã chạm ⇒ ct-stepper tự hiện; #115: bỏ setErrors tay
   * và khoá `serverShort` — ô lõi hiện câu máy chủ). Lần chạy validator kế tiếp (đổi số / làm mới tồn / giá tay) xoá lỗi máy chủ. Tác dụng phụ: lỗi + cờ chạm của ô.
   */
  private setRowServerError(row: CreateRoomRowVm, control: 'count' | 'guests' | 'manualPrice', message: string): void {
    placeServerFieldError(row.form, control, message);
  }

  /**
   * Máy chủ báo HET_PHONG: lỗi máy chủ lên ô Số phòng của mỗi dòng thiếu (câu NGẮN cùng hàng, câu đủ ở tooltip), con trỏ tới dòng thiếu ĐẦU, làm mới tồn (dòng còn thiếu giữ
   * «Chỉ còn n» theo tồn mới). Không khớp dòng nào ⇒ false (người gọi rơi về dải chân hộp). Tác dụng phụ: setErrors / markAsTouched, focus DOM, tải lại tồn.
   */
  private applyStockShortages(shortages: readonly CreateStockShortage[] | null | undefined): boolean {
    const targets = stockShortageTargets(shortages, this.rows);
    for (const t of targets) this.setRowServerError(this.rows[t.row], 'count', t.message);
    if (!targets.length) return false;
    this.focusRow(this.rows[targets[0].row].roomTypeId, 'count');
    this.reload$.next(true);
    this.cdr.markForCheck();
    return true;
  }

  /**
   * Lỗi máy chủ có `field` ⇒ ĐÚNG ô (review #5 / #6, `createServerTarget`): ô của form (CheckInTime ⇒ Ngày nhận, CheckOutTime ⇒ Ngày trả / Số giờ…) · ô của dòng
   * (Lines[i].Count ⇒ Số phòng — THIEU_GIA «Chưa có giá»; Adults ⇒ Số người; ManualPrice* ⇒ ô Giá + ✎) · «Lines» ⇒ dòng «Chọn ít nhất 1 phòng» của Tóm tắt. Trả true khi đã gắn
   * được (người gọi không hiện dải chân hộp). Tác dụng phụ: setErrors, cờ chạm, focus DOM.
   */
  private applyServerTarget(target: CreateServerTarget, message: string): boolean {
    if (!target) return false;
    if (target.kind === 'form') {
      if (!placeServerFieldError(this.form, target.field, message)) return false;
      this.focusField(target.field, 0);
      return true;
    }
    if (target.kind === 'lines') {
      if (this.summary.rooms > 0) return false;
      this.needRoomNote = true;
      this.focusField('section:rooms', 0);
      return true;
    }
    const row = this.rows.find((r) => r.roomTypeId === target.roomTypeId);
    if (!row) return false;
    this.setRowServerError(row, target.control, message);
    this.focusRow(row.roomTypeId, target.control);
    this.cdr.markForCheck();
    return true;
  }

  /**
   * Bấm Lưu: chạy lại luật phụ thuộc thời điểm (Giữ phòng đến); còn ô lỗi (form hoặc dòng bảng) ⇒ `revealFieldErrors` — lõi hiện MỌI lỗi trên ô + nhảy tới ô lỗi ĐẦU theo DOM
   * (`focusFirstInvalid`). Không ô nào lỗi mà còn lỗi KHÔNG thuộc ô ⇒ «chưa chọn phòng» (hộp lỗi ở Tóm tắt) / vượt trần (hộp dưới bảng) + cuộn tới. Lưới an toàn: luật máy chủ
   * (`firstCreateError`) còn báo lỗi thuộc ô ⇒ đặt lên ĐÚNG ô rồi nhảy tới. Trả true khi gửi được. Tác dụng phụ: cờ chạm của form / dòng, focus DOM.
   */
  private async validateAll(): Promise<boolean> {
    this.form.get('holdUntil')?.updateValueAndValidity({ emitEvent: false });
    this.needRoomNote = this.summary.rooms === 0;
    if (this.form.invalid || this.rows.some((r) => r.form.invalid)) { await this.revealFieldErrors(); return false; }
    const level = this.formError;
    this.cdr.markForCheck();
    if (level === 'noSystemDate') return false;   // dải lỗi đầu hộp đã nói (không gắn ô)
    if (level === 'lines') { this.focusField('count', 0); return false; }
    // #121 (A4): còn lại CHỈ vượt trần CF-10 ⇒ cuộn tới CHÍNH hộp lỗi (đầu khối Chọn phòng nay là ba công tắc, cuộn tới khối không thấy hộp ở dưới bảng).
    if (level) { this.focusAt('[data-note="limit"]', false, 0); return false; }
    const first = firstCreateError(this.draft(), this.context?.maxRoomsPerReservation ?? Number.MAX_SAFE_INTEGER, liveBusinessNow(this.marks) ?? '');   // «bây giờ» = giờ nghiệp vụ của MÁY CHỦ (A-233); chưa có mốc ⇒ máy chủ quyết
    const target = first ? errorFocus(first, this.rentalType) : null;
    if (first && target?.field && placeServerFieldError(this.form, target.field, this.translate.instant(`reservation.create.err.${first}`))) { await this.revealFieldErrors(); return false; }
    return true;
  }

  /** Hiện MỌI lỗi trên ô (form + từng dòng bảng) rồi nhảy tới ô lỗi ĐẦU theo DOM — `revealInvalidFields` (write-base; `focusFirstInvalid` của lõi). Hộp đã đóng ⇒ bỏ qua. */
  private revealFieldErrors(): Promise<void> {
    return revealInvalidFields([this.form, ...this.rows.map((row) => row.form)], this.host, this.cdr, this.destroyed);
  }

  /**
   * Đặt con trỏ vào ô `data-field` (ô nhập / ô chọn đầu tiên bên trong) và cuộn tới — `section:<mã>` ⇒ chỉ cuộn tới phần. Tác dụng phụ: DOM (focus / scrollIntoView) sau `delay` ms.
   */
  private focusField(field: string, delay: number): void {
    this.focusAt(field.startsWith('section:') ? `[data-section="${field.slice(8)}"]` : `[data-field="${field}"]`, !field.startsWith('section:'), delay);
  }

  /** Con trỏ tới ô của MỘT dòng bảng (`data-row` = RoomTypeId; giá tay ⇒ nút ✎ của dòng) — review #19. Tác dụng phụ: DOM. */
  private focusRow(roomTypeId: number, control: 'count' | 'guests' | 'manualPrice'): void {
    this.focusAt(`[data-row="${roomTypeId}"] [data-field="${control}"]`, true, 0);
  }

  /** Cuộn tới phần tử `selector` và (khi `focus`) đặt con trỏ vào ô nhập / ô chọn / nút đầu tiên bên trong. Tác dụng phụ: DOM sau `delay` ms. */
  private focusAt(selector: string, focus: boolean, delay: number): void {
    setTimeout(() => {
      if (this.destroyed) return;
      const box = this.host.querySelector<HTMLElement>(selector);
      if (!box) return;
      // Ô nhập trước (ct-stepper: ô số nằm GIỮA hai nút − / +), rồi mới tới ô chọn / nút.
      const focusable = box.querySelector<HTMLElement>('input:not([type="hidden"]), textarea') ?? box.querySelector<HTMLElement>('[role="combobox"], [tabindex="0"], button');
      (focusable ?? box).scrollIntoView({ block: 'center', behavior: 'smooth' });
      if (focus) focusable?.focus();
    }, delay);
  }

  /**
   * Enter ở một ô CHỮ một dòng (Họ tên · Điện thoại · Email · ghi chú ngắn… — `ENTER_SAVE_FIELDS`) ⇒ «Đặt phòng» khi form hợp lệ (`enterSaves`); ô số / bước tăng giảm / ngày / tìm,
   * ghi chú nhiều dòng, nút, ô chọn giữ nghĩa riêng của Enter (dev 2026-12-24, D3).
   */
  onEnter(event: Event): void {
    const target = event.target as HTMLElement | null;
    const field = target?.closest?.('[data-field]')?.getAttribute('data-field') ?? null;
    if (!enterSaves(target?.tagName, !this.hotelChanged && !this.busy && !this.loading, field)) return;   // còn lỗi ⇒ save() hiện mọi lỗi trên ô (không im lặng)
    event.preventDefault();
    void this.save(false);
  }

  /** Đã có phần người dùng nhập tay chưa lưu: form chính HOẶC một dòng loại phòng (số phòng / số người / giá tay). Dev 2026-12-24 (S10). */
  hasUnsavedInput(): boolean { return this.form.dirty || this.rows.some((r) => r.form.dirty); }

  /** `[canClose]` của dấu × và nút «Huỷ» (dev 2026-12-24, S10; form-dialog.md UL26): đã nhập ⇒ hỏi «Bỏ thông tin đã nhập?»; chưa nhập ⇒ đóng thẳng. */
  readonly confirmClose = async (): Promise<boolean> => !this.hasUnsavedInput() || await askDiscardInput(this.dialog, this.translate);

  /** Nút «Huỷ» ở chân hộp: cùng luật {@link confirmClose}. */
  async closeAsk(): Promise<void> { if (await this.confirmClose()) this.close(); }

  /** Lưu theo nút đã bấm: «Đặt phòng» (open = false) hoặc «Đặt phòng & mở đơn» (open = true, mở hộp đơn vừa tạo — R-06-02-29). */
  async save(open: boolean): Promise<void> {
    if (!this.canCreate) { this.gSnack.warn({ title: this.translate.instant('reservation.create.noCreateRole') }); return; }   // review #30: báo, không thoát im lặng
    if (this.hotelChanged || this.busy) return;
    if (!(await this.validateAll())) return;   // lỗi đỏ trên ô + con trỏ vào ô lỗi đầu (lõi); nút Lưu KHÔNG khoá vì lỗi (bấm để thấy lỗi)
    this.busy = true;
    this.saving = open ? 'open' : 'close';
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const d = this.draft();
      const lines: CreateReservationLinePayload[] = d.lines.map((l) => buildLine(l));
      const raw = this.form.getRawValue();
      // Tên đặt phòng trống ⇒ theo họ tên người đặt (canvas «mặc định theo người đặt») [AI-PROPOSED].
      const draft = buildCreatePayload({ ...raw, bookingName: bookingNameOf(raw.bookingName, raw.ordererFullName), checkInTime: d.checkInTime, checkOutTime: d.checkOutTime, holdUntil: d.holdUntil }, lines, '');
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.createReservation({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const result = this.responseAdapter.payload<ReservationSaveResultDTO>(sent.res);
      if (kind === 'ok' || (kind === 'dup' && dupAccepted(sent.attempt, (result?.reservationId ?? 0) > 0 && !!result?.bookingReference))) {
        if (result?.warnings?.length) this.gSnack.warn({ title: this.translate.instant('reservation.create.savedWithWarnings'), description: result.warnings.join(' · '), duration: 8000 });
        else this.gSnack.success({ title: this.translate.instant('reservation.create.created', { code: result?.bookingReference ?? '' }) });
        this.data.onCreated?.(result?.reservationId ?? 0, open);
        this.close(true);
        return;
      }
      if (kind === 'dup') {
        // ERR-DUP KHÔNG tự coi là thành công: chỉ khi đúng lần đang làm (mã do chính hộp này gửi, cùng nội dung, bản ghi trả khớp) — còn lại giữ hộp và cảnh báo (isSameDuplicate, lessons #22).
        this.topNote = { tone: 'warn', text: this.translate.instant('reservation.dupWarn') };
        return;
      }
      // HET_PHONG (decisions #95): lỗi máy chủ TRÊN ô Số phòng của MỌI dòng thiếu (stockShortages) + làm mới tồn của bảng — không dải lỗi đầu hộp.
      if (sent.outcome.code === NO_ROOMS_CODE && this.applyStockShortages(result?.stockShortages)) return;
      // Lỗi gắn được vào ô (mã trùng OnlineCode R-06-02-28, trường của form, Lines[i].* của dòng — review #5 / #6) ⇒ câu máy chủ TRÊN ô + con trỏ vào ô.
      if (this.applyServerTarget(createServerTarget(sent.outcome.code, sent.outcome.field, this.rentalType, d.lines), sent.outcome.message)) return;
      const hint = missingPriceHint(sent.outcome.code, this.rentalType) && this.canManualPrice ? ` ${this.translate.instant('reservation.create.manualHint')}` : '';
      this.topNote = { tone: kind === 'busy' || kind === 'state' ? 'warn' : 'error', text: (sent.outcome.message || this.translate.instant('reservation.create.failed')) + hint, code: sent.outcome.code };
    } catch {
      // mất phản hồi: giữ giá trị + mã chờ (bấm lại dùng đúng mã) — báo rõ, không im lặng
      this.topNote = { tone: 'warn', text: this.translate.instant('reservation.lost') };
    } finally {
      this.busy = false;
      this.saving = null;
      this.cdr.markForCheck();
    }
  }
}
