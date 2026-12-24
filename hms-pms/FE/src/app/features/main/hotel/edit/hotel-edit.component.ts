// edit/hotel-edit.component.ts — M2 «Hộp thêm khách sạn» (screens.yaml HotelCreateForm, form-dialog create-only) + M3 «Hộp khách sạn» (screens.yaml HotelDialog) + ba hộp xác nhận
// bespoke M4 / M5 / M6 (extraScreens HotelWarningConfirm / HotelDeactivateConfirm / HotelChannelSyncConfirm, STUB). Gen bởi fe-developer (extends BaseDialogModuleComponent).
// MỘT component cho cả hai chế độ: không có `data.dto` ⇒ M2 THÊM (K77); có ⇒ M3 SỬA. M3 KHÔNG còn thanh tab (dev 2026-11-22, UI-02-01-17: tab 2–7 của SRS là màn riêng nên không còn tab nào ⇒ bỏ tab): hai hộp là MỘT thân, chỉ khác tiêu đề + nút.
//
// Khung cả hai: hộp thường `dialog-xl` (dev 2026-11-22: KHÔNG còn toàn màn hình — đảo E1 «form ≥ 25 ô ⇒ fullscreen»; máy canh UL14 có thể báo WARN, xem báo cáo), thân cuộn trong hộp, nút ở FOOTER chuẩn `g-dialog-footer` (hộp KHÔNG toàn màn hình ⇒ có footer — dev 2026-11-22): M2 = «Thêm khách sạn» (lưu xong đóng hộp rồi danh sách mở NGAY M3),
// M3 = «Lưu & đóng» ở footer (luồng lưu chuẩn của lõi — lưu xong ĐÓNG hộp) · đầu hộp có Lịch sử (nút CHUẨN khung) + Tải lại. Dải tóm tắt dưới đầu hộp (UI-02-01-11; KHÔNG có «Kết nối kênh bán» — thẻ riêng lo). Đóng bằng × / «Đóng» ở footer hỏi «Bỏ thay đổi chưa lưu?» khi form đã sửa (`canClose` / `footerClose`).
// Thân = MỘT `g-section-accordion` ở mọi bề ngang (ui-design.md UI-02-01-14, -15): tám phần là thẻ có dòng tóm tắt + dấu «chưa đủ» / «lỗi» (`sections`), hộp Thêm mở sẵn Thông tin · Liên hệ · Giờ chuẩn, hộp Sửa mở sẵn MỌI thẻ có ô
// (+ «Thiết lập tiếp theo» khi vừa tạo). GHI CHÚ DƯỚI Ô nói tác động tới hệ thống, đủ câu, hiện ngay trong luồng (dev 2026-11-22, đảo UI-02-01-19). Hộp `dialog-xl`, lưới 2 cột (một hàng hai ô). Nhảy-tới-lỗi của luồng lưu mở thẻ chứa ô trước (`beforeFocusInvalid`). Mười ba tham số vận hành ĐÚNG THỨ TỰ SRS (UI-02-01-5). Hộp Thêm bỏ ô Trạng thái và khoá hai thẻ Kết nối kênh bán +
// Thuế và phí (UI-02-01-16). Công tắc «Kết nối kênh bán» NGOÀI form Lưu (FormGroup RIÊNG `channelForm`, R-02-01-40): gạt ⇒ M6. Thẻ «Thiết lập tiếp theo» (hộp Sửa): nút điều hướng tới màn riêng (UI-02-01-18; vai trò, không phải khách sạn trong hộp — A-83).
//
// Hành vi BE cần biết (api.yaml): Sửa là PUT thay TOÀN PHẦN ⇒ luôn gửi đủ mọi trường (kể cả công tắc / số có mặc định, `status`, `minutesBlock`, `reservationRetentionYears`); `ChannelSync*` KHÔNG nằm trong lệnh Thêm / Sửa.
//   • Cảnh báo mềm (M4): BE trả Status = false, Field = ConfirmWarnings, Message = mỗi dòng một cảnh báo ⇒ hộp «Vẫn lưu / Quay lại sửa» ⇒ gửi lại với ConfirmWarnings = true (R-02-01-53).
//   • Ngừng sử dụng (M5, luồng B24 «đếm trước rồi xác nhận» — helper lõi `createCountConfirm().inDialog`): kênh bán đang bật ⇒ báo lỗi dưới công tắc Trạng thái + đặt về Bật, KHÔNG gọi API (R-02-01-38); ngược lại đếm tham chiếu
//     (CountReferences, fail-closed); tổng > 0 ⇒ hộp «Ngừng sử dụng / Huỷ», xác nhận ⇒ Edit với ConfirmDeactivate = true (R-02-01-37).
//   • Lỗi trùng Code / Name: BE gắn `field` ⇒ luồng lưu (`g-dialog-footer` / `placeServerFieldError`) đặt khoá `server` lên ĐÚNG control; MỌI ô của hộp do LÕI tự hiện lỗi (ô chữ / số / giờ / ngày / công tắc / ô chọn; ô «Đơn vị / Mã»
//     qua `ct-select-for-api [fieldControl]` — lõi 2026-12-05). Hộp KHÔNG tự tính / tự vẽ chữ lỗi (UL34). Riêng câu CHẶN ngừng sử dụng (R-02-01-38) là thông báo nghiệp vụ ⇒ `g-note` dưới công tắc.
//   • G10: GetDefaultRateOptions trả 400 HOTEL_NOT_ASSIGNED cho vai trò thuộc đơn vị CHƯA gán khách sạn ⇒ hai ô mức mặc định vô hiệu kèm câu báo ngắn, KHÔNG toast đỏ, KHÔNG sang trang lỗi (RAW_ERROR ở service).
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy, DestroyRef, inject, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MatDialogState, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, catchError, firstValueFrom, map, of, tap } from 'rxjs';
import { format as formatDate } from 'date-fns';
import { notBlank, patternWithMessage } from '@core/utils/field-validators.util';
import { sessionErrorCode } from '@core/services/token-refresh.service';
import { ApiResponseData, ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { GErrorStateComponent } from '@ui/states';
import { GSectionAccordionComponent, sectionIdOfElement } from '@ui/form-sections';
import type { GSectionDef } from '@ui/form-sections';
import { roleKeyOf } from '@ui/base/object-history';
import type { InvalidFieldInfo } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { GImagePickerComponent } from '@ui/pickers/g-image-picker/g-image-picker.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { countConfirmDialogConfig } from '@ui/dialogs/count-confirm/count-confirm';
import { ConfirmationDialogComponent, type ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { BatchConfirmDialogComponent, type BatchConfirmData, type BatchConfirmResult } from '@ui/dialogs/batch-confirm/batch-confirm.component';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import {
  HOTEL_BACKDATE_SILENT_DAYS, HOTEL_DEFAULTS, HOTEL_ERR_NOT_ASSIGNED, HOTEL_FIELD_CONFIRM_DEACTIVATE,
  HOTEL_FIELD_CONFIRM_WARNINGS, HOTEL_NEW_DEFAULT_SERVICE_CHARGE, HOTEL_NEW_DEFAULT_TAX_RATE, HOTEL_SECTION_IDS, HOTEL_TIME_PATTERN,
  HotelCommand, HotelDTO, HotelDepartmentOptionDTO, HotelFormValue, HotelRateOptionDTO, HotelRateSelectItem, HotelReferenceCountDTO,
} from '../hotel.model';
import { buildCreatePayload, buildEditPayload, isSupportedLogoImage, numOrNull, parseDeactivateMessage, todayInVietnam, trimmed } from '../hotel-payload.util';
import { HotelService } from '../hotel.service';
import { editStamp, isStaleReply } from '../../../shared/catalog-edit-stamp.util';
import { channelToggleLocked, runChannelToggle } from '../hotel-channel-sync.util';

/** Một nút của thẻ «Thiết lập tiếp theo» (UI-02-01-18): tới MỘT màn riêng của module khác đã có route trong `main.routes.ts`. */
export interface HotelNextLink {
  /** `path` của route (kebab của controller — `main.routes.ts`); điều hướng `/manage/{vai trò}/{path}`. */
  path: string;
  /** Id RoleController của màn đích (`adm.RoleController`) — để tra quyền `Index` của người dùng. */
  module: string;
  /** Khoá i18n của nhãn nút. */
  labelKey: string;
  /** Tên `mat-icon` của nút. */
  icon: string;
}

/** Các màn riêng ĐÃ có route (module #8 Zone · #10 RoomType · #13 ServiceType; `main.routes.ts`) — màn Tầng / Phòng / Dịch vụ… chưa có ⇒ chưa có nút (thêm MỘT dòng khi module đó dựng xong). */
const HOTEL_NEXT_LINKS: readonly HotelNextLink[] = [
  { path: 'zone', module: 'Zone', labelKey: 'hotel.next.zone', icon: 'map' },
  { path: 'room-type', module: 'RoomType', labelKey: 'hotel.next.roomType', icon: 'bed' },
  { path: 'service-type', module: 'ServiceType', labelKey: 'hotel.next.serviceType', icon: 'room_service' },
];

/** Ô số có ĐƠN VỊ làm hậu tố (`ControlOptions.suffixText`, UI-02-01-19) → khoá i18n của đơn vị. Ô đã có đơn vị trong nhãn (giây / giờ / phút ở nhãn CF-12, 30, 31, 48) KHÔNG lặp ở đây. */
const HOTEL_UNIT_FIELDS: Readonly<Record<string, string>> = {
  minutesBlock: 'hotel.unit.minute',
  maxRoomsPerReservation: 'hotel.unit.room',
  guestImportFileRetentionHours: 'hotel.unit.hour',
  overbookingLimit: 'hotel.unit.room',
  cleaningBufferMinutes: 'hotel.unit.minute',
  dataScanMaxDays: 'hotel.unit.day',
};

@Component({
  selector: 'app-hotel-edit',
  templateUrl: './hotel-edit.component.html',
  imports: [SharedModule, GErrorStateComponent, CtSelectForApiComponent, GImagePickerComponent],
  providers: [HotelService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class HotelEditComponent
  extends BaseDialogModuleComponent<HotelDTO, HotelCommand, HotelService>
  implements OnInit {

  override modulePrefix = 'hotel';

  /**
   * Hộp Sửa có API chi tiết (GetById) ⇒ đổ dto MỘT lần, im lặng, SAU khi chi tiết về; trong lúc chờ thân hộp VÔ HÌNH nhưng giữ chỗ (lớp `g-dialog-dto-pending` của lõi) — người dùng không thấy ô trống / ô đổi giá trị, và hộp KHÔNG dựng lại
   * form theo kết quả API (`ux/kinds/form-dialog.md` T2 + T4; máy canh `ui-snap --probe-form` bước d, đỏ 2026-12-06: hộp mở 0 ô rồi 27 ô, cao 526 → 691px). Việc phụ thuộc dto chạy ở `onDetailLoaded` (lastCallback, ngay sau lần đổ cuối).
   */
  protected override readonly patchDtoOnce = true;

  /** Hộp đang ở chế độ THÊM (M2, không có bản ghi lúc mở) hay SỬA (M3). Chốt MỘT lần ở constructor — `data.dto` đổi sau khi lưu không làm giao diện nhấp nháy giữa hai chế độ. */
  readonly isCreate: boolean;

  /** Trạng thái nạp bản ghi của M3: `loading` (thân hộp vô hình giữ chỗ do `patchDtoOnce` — KHÔNG thay form bằng skeleton, T4) · `ready` · `error` (g-error-state + «Thử lại»). M2 luôn `ready`. */
  loadState: 'loading' | 'ready' | 'error' = 'ready';

  /** Trạng thái hai ô mức thuế phí mặc định: `idle` (M2 — mức cố định) · `loading` · `ready` · `notAssigned` (G10: đơn vị của vai trò CHƯA gán khách sạn) · `error`. */
  rateState: 'idle' | 'loading' | 'ready' | 'notAssigned' | 'error' = 'idle';

  /** Mục của ô «Phí dịch vụ mặc định» / «Thuế mặc định» (giá trị = PHẦN TRĂM, tên «5%»). */
  serviceChargeItems: HotelRateSelectItem[] = [];
  taxRateItems: HotelRateSelectItem[] = [];

  /** Công tắc «Kết nối kênh bán» NGOÀI form Lưu (R-02-01-40): FormGroup RIÊNG — Lưu không ghi hai cột ChannelSync*; gạt ⇒ M6 ⇒ action ChannelSync. */
  readonly channelForm: FormGroup;
  channelOptions: { [key: string]: ControlOptions } = {};

  /** Câu lỗi hiện dưới công tắc Trạng thái khi chặn Ngừng sử dụng vì kênh bán còn bật (R-02-01-38) — KHÔNG đặt vào `control.errors` để không khoá nút Lưu của các thay đổi khác. */
  statusBlockedMsg = '';

  /** Tiêu đề đầu hộp: «Thêm khách sạn» (M2) / «Khách sạn {Tên}» (M3). Dựng lại ở `refreshDerived()`. */
  headerTitle = '';

  /** Khách sạn đã Ngừng sử dụng (theo bản đã lưu) ⇒ hiện `g-note` «Khách sạn đã ngừng sử dụng …» ở đầu thân hộp (F-02-01 M3). */
  deactivated = false;

  /** Các mục dải tóm tắt (M3): CHỈ Mã (KHÔNG «Trạng thái», «Kết nối kênh bán», «Sửa lần cuối» — dev 2026-11-22) — mỗi mục một `ct-info layout="inline"` (E4). Dựng lại ở `refreshDerived()`. */
  stripItems: CtInfoOption[] = [];

  /** URL gốc cho ô «Đơn vị / Mã» tự gọi tìm (Sửa kèm `?hotelId=` để đơn vị của chính khách sạn vẫn liệt kê) và danh sách ban đầu (đầu danh sách theo Code, tối đa 20) trước khi gõ. */
  departmentApiUrl = '';
  departmentInitial$: Observable<HotelDepartmentOptionDTO[]> = of([]);

  /** Giới hạn của ô «Ngày hệ thống bắt đầu» cho bộ chọn ngày: không sớm hơn 2000-01-01, không muộn hơn hôm nay + 1 (R-02-01-27/28 — máy chủ vẫn là nơi kiểm cuối). */
  readonly minStartDate = new Date(2000, 0, 1);
  readonly maxStartDate: Date;

  /** Mã của tám phần (thẻ accordion) theo tên — khớp khoá `gSection` của từng mẫu thân trong `.html` (= `HOTEL_SECTION_IDS`). */
  readonly sec = {
    info: HOTEL_SECTION_IDS[0], contact: HOTEL_SECTION_IDS[1], company: HOTEL_SECTION_IDS[2], hours: HOTEL_SECTION_IDS[3],
    params: HOTEL_SECTION_IDS[4], channel: HOTEL_SECTION_IDS[5], rates: HOTEL_SECTION_IDS[6], next: HOTEL_SECTION_IDS[7],
  } as const;

  /** Tên các ô của MỖI phần — để tính «chưa đủ» (ô bắt buộc còn trống), «lỗi» (ô lỗi đã chạm / lỗi máy chủ) và tìm phần chứa ô theo đường dẫn khi nhảy tới ô lỗi. Phần «kênh bán» (form riêng) và «tiếp theo» không có ô của form chính. */
  private readonly sectionFields: Readonly<Record<string, readonly string[]>> = {
    [HOTEL_SECTION_IDS[0]]: ['code', 'name', 'taxCode', 'status'],
    [HOTEL_SECTION_IDS[1]]: ['phone', 'email', 'fax', 'address'],
    [HOTEL_SECTION_IDS[2]]: ['companyName', 'companyReportTitle1', 'companyReportTitle2', 'logoImage'],
    [HOTEL_SECTION_IDS[3]]: ['settingCheckInTime', 'settingCheckOutTime', 'minutesBlock', 'initialBusinessDate'],
    [HOTEL_SECTION_IDS[4]]: [
      'maxRoomsPerReservation', 'batchChunkSize', 'gateCheckTimeoutSeconds', 'guestImportFileRetentionHours', 'overbookingLimit', 'cleaningBufferMinutes', 'resetHousekeepingOnDayClose',
      'compensationRequiresComplaint', 'reopenDayWithinHours', 'gateRunTimeoutSeconds', 'dataScanMaxDays', 'checkInUndoWithinMinutes', 'bookingTerms',
    ],
    [HOTEL_SECTION_IDS[6]]: ['defaultServiceCharge', 'defaultTaxRate'],
  };

  /** Các thẻ đang MỞ (host quản qua `[(openIds)]` của `g-section-accordion`): hộp Thêm mở sẵn Thông tin · Liên hệ · Giờ chuẩn (đặt ở `ngOnInit`); hộp Sửa mở sẵn MỌI thẻ có ô (cũng đặt ở `ngOnInit`, `initialOpenIds`). */
  openIds: string[] = [];

  /** Accordion của thân (view query): dùng `revealSection(id)` để MỞ thẻ chứa ô lỗi trước khi nhảy tới ô (`beforeFocusInvalid`). `undefined` khi thân chưa dựng (đang nạp / lỗi nạp). */
  private readonly accordion = viewChild(GSectionAccordionComponent);

  /** Ô chọn ảnh logo của lõi (view query; `undefined` khi thẻ «Công ty và báo cáo» đang đóng) — chỉ để đặt câu báo của CHÍNH ô chọn ảnh khi ảnh bị loại (`rejectUnsupportedLogo`). */
  private readonly logoPicker = viewChild(GImagePickerComponent);

  /** Control `logoImage` cho ô chọn ảnh (`g-image-picker` đòi `FormControl`). */
  get logoImageControl(): FormControl {
    return this.form.get('logoImage') as FormControl;
  }

  /** Hộp Sửa này mở NGAY SAU lúc Thêm (danh sách truyền cờ): thẻ «Thiết lập tiếp theo» mở sẵn (UI-02-01-18). */
  readonly justCreated: boolean;

  /** Các nút của thẻ «Thiết lập tiếp theo» mà người dùng ĐƯỢC mở (có quyền `Index` của màn đích). Dựng ở `ngOnInit` và khi danh mục quyền đổi (`onContextChanged`). Rỗng ⇒ ẩn cả thẻ. */
  nextLinks: HotelNextLink[] = [];

  /** Giá trị mặc định của các ô tham số (placeholder «Mặc định N», chỉ báo «k khác mặc định»). */
  readonly defaults = HOTEL_DEFAULTS;

  /** Mức thuế phí do máy chủ đặt cho khách sạn MỚI (dải tóm tắt hộp Thêm, dòng tóm tắt hai thẻ khoá). */
  readonly newCharge = HOTEL_NEW_DEFAULT_SERVICE_CHARGE;
  readonly newTax = HOTEL_NEW_DEFAULT_TAX_RATE;

  /** Bản `sections` đã dựng + chữ ký của nó: `g-section-accordion` (OnPush) chỉ nhận MẢNG MỚI khi tóm tắt / cờ / tiêu đề thật sự đổi (xem getter `sections`). */
  private sectionsCache: GSectionDef[] = [];
  private sectionsSig = '';

  private readonly destroyRef = inject(DestroyRef);

  /** Bộ «đếm trước rồi xác nhận» của lõi (B24): M5 `inDialog` (lỗi mạng ném lại cho luồng lưu; không đếm được ⇒ không ghi, fail-closed). Dựng ở khởi tạo trường (trong ngữ cảnh inject). */
  private readonly refConfirm = createCountConfirm();

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; giá trị đầu theo model.yaml default); M2 khoá Trạng thái + hai mức mặc định + công tắc kênh bán (R-02-01-30, 31, 40). */
  constructor(
    dialogRef: MatDialogRef<HotelEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: HotelCommand | null; dto: HotelDTO | null; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[]; justCreated?: boolean },
    injector: Injector,
  ) {
    super(injector, HotelService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.isCreate = !data?.dto;
    this.justCreated = !this.isCreate && data?.justCreated === true;
    const tomorrow = todayInVietnam();
    tomorrow.setDate(tomorrow.getDate() + 1);
    this.maxStartDate = tomorrow;

    // Khoảng giá trị do MÁY CHỦ kiểm (R-02-01-12…23, model.yaml range); FE chỉ nhắc nhẹ bằng validator min / max để ô báo sớm.
    // Ô SỐ NGUYÊN (BE `int?`: Newtonsoft từ chối 1.5 bằng 400 ModelState ⇒ toast chung): thêm validator mang câu «Giá trị phải là số nguyên» để báo ngay dưới ô. `decimalRange` cho ô thập phân (DefaultServiceCharge `decimal?`).
    const intRange = (min: number, max: number) => [Validators.min(min), Validators.max(max), patternWithMessage(/^-?\d+$/, 'hotel.integerOnly')];
    const decimalRange = (min: number, max: number) => [Validators.min(min), Validators.max(max)];
    this.form = this.fb.group({
      id: [0],
      // ── Thông tin khách sạn ──
      code: [null, [Validators.required, notBlank, Validators.maxLength(50)]],                                  // R-02-01-1…5 · Code = mã đơn vị ở SSO (ô chọn có tìm) · ≤ 50
      name: [null, [Validators.required, notBlank, Validators.maxLength(200)]],                                 // R-02-01-2 · ≤ 200 · điền sẵn từ đơn vị, sửa được
      taxCode: [null, [Validators.required, notBlank, Validators.maxLength(50)]],                               // R-02-01-7 · KHÔNG kind taxCode: cảnh báo MỀM do máy chủ trả (M4), kind của ô là lỗi cứng
      phone: [null, [Validators.maxLength(20)]],                                                                // R-02-01-8 · cảnh báo mềm do máy chủ
      email: [null, [Validators.maxLength(100)]],
      fax: [null, [Validators.maxLength(100)]],
      address: [null, [Validators.maxLength(1000)]],
      status: [true],                                                                                           // R-02-01-35, 36 · Thêm: bật + khoá (máy chủ đặt true)
      // ── Công ty và báo cáo ──
      companyName: [null, [Validators.maxLength(200)]],
      companyReportTitle1: [null, [Validators.maxLength(200)]],
      companyReportTitle2: [null, [Validators.maxLength(200)]],
      // R-02-01-9 (decisions #29): `logo` = đường dẫn CŨ, KHÔNG còn ô nhập nhưng Sửa là PUT toàn phần ⇒ nạp từ bản ghi rồi gửi lại nguyên (không làm mất giá trị đang lưu); `logoImage` = ảnh nhúng do ô chọn ảnh của lõi ghi (trống = không logo / xoá logo).
      logo: [null, [Validators.maxLength(200)]],
      logoImage: [null],
      // ── Giờ chuẩn và ngày hệ thống ──
      settingCheckInTime: [null, [Validators.required, notBlank, patternWithMessage(HOTEL_TIME_PATTERN, 'hotel.timeFormat')]],   // R-02-01-10 · HH:mm · KHÔNG mặc định
      settingCheckOutTime: [null, [Validators.required, notBlank, patternWithMessage(HOTEL_TIME_PATTERN, 'hotel.timeFormat')]],
      minutesBlock: [HOTEL_DEFAULTS.minutesBlock, [Validators.required, ...intRange(0, 60)]],                     // R-02-01-12 · 0–60
      initialBusinessDate: [todayInVietnam(), [Validators.required]],                                           // R-02-01-27, 28 · CHỈ khi Thêm (Sửa: khoá, ẩn)
      // ── Tham số vận hành — mười ba ô ĐÚNG THỨ TỰ SRS (UI-02-01-5, R-02-01-13…22) ──
      maxRoomsPerReservation: [HOTEL_DEFAULTS.maxRoomsPerReservation, intRange(1, 500)],
      batchChunkSize: [HOTEL_DEFAULTS.batchChunkSize, intRange(10, 100)],
      gateCheckTimeoutSeconds: [HOTEL_DEFAULTS.gateCheckTimeoutSeconds, intRange(5, 120)],
      guestImportFileRetentionHours: [HOTEL_DEFAULTS.guestImportFileRetentionHours, intRange(1, 72)],
      overbookingLimit: [null, intRange(0, 9999)],                                                                 // trống = KHÔNG giới hạn (R-02-01-15)
      cleaningBufferMinutes: [HOTEL_DEFAULTS.cleaningBufferMinutes, intRange(0, 240)],
      resetHousekeepingOnDayClose: [HOTEL_DEFAULTS.resetHousekeepingOnDayClose],                                // R-02-01-16 · mặc định BẬT
      compensationRequiresComplaint: [HOTEL_DEFAULTS.compensationRequiresComplaint],                            // R-02-01-17
      reopenDayWithinHours: [HOTEL_DEFAULTS.reopenDayWithinHours, intRange(0, 8760)],                              // R-02-01-18 · 0 = không cho Mở lại ngày; xoá trắng = không giới hạn
      gateRunTimeoutSeconds: [HOTEL_DEFAULTS.gateRunTimeoutSeconds, intRange(5, 295)],                             // R-02-01-19 · máy chủ kiểm chéo ≥ GateCheckTimeoutSeconds
      dataScanMaxDays: [HOTEL_DEFAULTS.dataScanMaxDays, intRange(1, 366)],                                         // R-02-01-20
      checkInUndoWithinMinutes: [HOTEL_DEFAULTS.checkInUndoWithinMinutes, intRange(1, 1440)],                      // R-02-01-21
      bookingTerms: [null, [Validators.maxLength(2000)]],                                                       // R-02-01-22 · ≤ 2000, đếm ký tự
      // Không có ô nhập (OQ-M02-035: chờ pháp chế) nhưng Sửa là PUT thay TOÀN PHẦN ⇒ mang giá trị đang có về cho đủ lệnh (R-02-01-23).
      reservationRetentionYears: [null],
      // ── Thuế và phí dịch vụ mặc định ──
      defaultServiceCharge: [null, decimalRange(0, 100)],                                                              // R-02-01-45 · Thêm: khoá 5% (máy chủ đặt)
      defaultTaxRate: [null],                                                                                   // R-02-01-45, 46 · Thêm: khoá 10% (máy chủ đặt)
    });
    this.channelForm = this.fb.group({ channelSyncEnabled: [false] });
    this.rejectUnsupportedLogo();

    if (this.isCreate) {
      // K77: máy chủ đặt Status true + 5% + 10% + kênh bán Tắt (R-02-01-30, 31, 40) — các control GIỮ trong form (khoá, mang giá trị) nhưng KHÔNG dựng ô nhập: dải tóm tắt + hai thẻ khoá nêu giá trị (UI-02-01-16); KHÔNG nằm trong CreateHotelCommand.
      this.form.get('status')?.disable({ emitEvent: false });
      this.form.get('defaultServiceCharge')?.setValue(HOTEL_NEW_DEFAULT_SERVICE_CHARGE);
      this.form.get('defaultServiceCharge')?.disable({ emitEvent: false });
      this.form.get('defaultTaxRate')?.setValue(HOTEL_NEW_DEFAULT_TAX_RATE);
      this.form.get('defaultTaxRate')?.disable({ emitEvent: false });
      this.channelForm.get('channelSyncEnabled')?.disable({ emitEvent: false });
      this.serviceChargeItems = [{ value: HOTEL_NEW_DEFAULT_SERVICE_CHARGE, name: `${HOTEL_NEW_DEFAULT_SERVICE_CHARGE}%` }];
      this.taxRateItems = [{ value: HOTEL_NEW_DEFAULT_TAX_RATE, name: `${HOTEL_NEW_DEFAULT_TAX_RATE}%` }];
    } else {
      this.form.get('initialBusinessDate')?.disable({ emitEvent: false });   // R-02-01-27: ngày hệ thống bắt đầu CHỈ khi Thêm (Sửa không có trường này)
    }
    this.form.get('status')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => { this.statusBlockedMsg = ''; });
    // R-02-01-19: lỗi máy chủ «GateRunTimeoutSeconds ≥ GateCheckTimeoutSeconds» gắn vào MỘT ô nhưng do ô KIA gây ra — khoá `server` chỉ tự mất khi chính ô đó đổi giá trị, nên sửa ô kia phải chạy lại bộ kiểm của ô này,
    // nếu không form kẹt invalid và Lưu chỉ nhảy tới ô cũ mà không gửi.
    const gateCheck = this.form.get('gateCheckTimeoutSeconds');
    const gateRun = this.form.get('gateRunTimeoutSeconds');
    gateCheck?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => gateRun?.updateValueAndValidity({ emitEvent: false }));
    gateRun?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => gateCheck?.updateValueAndValidity({ emitEvent: false }));
  }

  /**
   * Khởi tạo hộp: nhờ base dựng `controlOptions` (nhãn `hotel.<ô>`) và nạp form — M3 gọi GetById (qua `detailApi` đã ghi đè để theo dõi trạng thái nạp) rồi đổ vào form; M2 để trống.
   * Sau đó dựng ô công tắc kênh bán (form riêng), URL tìm đơn vị, đơn vị hậu tố của ô số, nút «Thiết lập tiếp theo» (theo quyền) và nối công tắc ⇒ M6; hộp Thêm đặt các thẻ mở sẵn.
   * Tác dụng phụ: gọi GetById (M3) + SearchDepartments (danh sách ban đầu của ô «Đơn vị / Mã»); nghe đổi ngôn ngữ để dịch lại hậu tố đơn vị.
   */
  ngOnInit() {
    this.initFormWithDto(
      () => { },
      () => { this.onDetailLoaded(); },
      HotelCommand,
    );
    this.syncChannelLock(false);   // thiếu quyền ChannelSync / khách sạn Ngừng sử dụng mà kênh đang Tắt ⇒ công tắc chỉ hiển thị — khoá TRƯỚC khi dựng channelOptions (ảnh chụp `disabled`)
    this.channelOptions = this.appCommon.getAllControlOptions(this.channelForm, this.modulePrefix);
    this.channelForm.get('channelSyncEnabled')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((next) => { void this.onChannelToggle(next === true); });

    const hotelId = this.isCreate ? null : this.recordId;
    this.departmentApiUrl = this.service.departmentSearchUrl(hotelId);
    this.departmentInitial$ = this.service.searchDepartments('', hotelId).pipe(
      map((rs) => this.responseAdapter.payload<HotelDepartmentOptionDTO[] | null>(rs) ?? []),
      catchError(() => of([] as HotelDepartmentOptionDTO[])),
    );
    this.applyUnits();
    this.translate.onLangChange.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => { this.applyUnits(); this.refreshDerived(); this.cdr.markForCheck(); });
    this.nextLinks = this.buildNextLinks();
    if (this.isCreate) this.openIds = [this.sec.info, this.sec.contact, this.sec.hours];   // UI-02-01-14: hộp Thêm mở sẵn ba phần có ô bắt buộc / hay nhập
    this.refreshDerived();   // tiêu đề đầu hộp có ngay (M3: từ dòng lưới, thay bằng bản GetById khi nạp xong)
    // Hộp Sửa: các thẻ mở sẵn CHỐT NGAY LÚC MỞ (T4 — chiều cao hộp không đổi theo kết quả API; mở thẻ SAU khi nạp = hoạt ảnh giãn thẻ trước mắt người dùng). Tập thẻ suy từ dòng lưới (`deactivated`, `nextLinks`), `onDetailLoaded` chỉ đổi khi bản chi tiết làm đổi tập.
    if (!this.isCreate) this.openIds = this.initialOpenIds();
  }

  /**
   * Ô chọn ảnh của lõi còn nhận GIF / WEBP / SVG / ICO, mà máy chủ chỉ nhận PNG / JPEG (R-02-01-9) — và ô chọn ảnh KHÔNG hiện khoá lỗi `server`, nên lỗi máy chủ theo trường sẽ vô hình.
   * Vì vậy ảnh loại khác bị TRẢ VỀ ảnh trước đó ngay khi ghi vào ô, kèm câu báo ở CHÍNH ô chọn ảnh (`error` của ô, cùng chỗ với câu «quá lớn»). Máy chủ vẫn kiểm cuối. Tác dụng phụ: đặt lại giá trị ô `logoImage` (không phát sự kiện).
   */
  private rejectUnsupportedLogo(): void {
    const control = this.form.get('logoImage');
    let accepted: string | null = null;   // ảnh hợp lệ gần nhất đang nằm trong ô
    control?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((value) => {
      if (isSupportedLogoImage(value)) { accepted = typeof value === 'string' && value !== '' ? value : null; return; }
      control.setValue(accepted, { emitEvent: false });
      const picker = this.logoPicker();
      if (picker) picker.error = 'hotel.logoImageType';
      this.cdr.markForCheck();
    });
  }

  /** Id khách sạn đang sửa (từ lệnh hoặc DTO); 0 khi đang Thêm mới. */
  get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /**
   * Ghi đè lệnh nạp chi tiết của base để THEO DÕI trạng thái nạp M3 (đang nạp / lỗi — KHÔNG còn skeleton: thân hộp ẩn tới khi có dto nhờ `patchDtoOnce`): bật `loading`, gọi GetById (nạp lại bản MỚI NHẤT, F-02-01 luồng Sửa bước 1; không còn ⇒ «Dữ liệu không tồn tại»),
   * `ready` khi phong bì thành công, `error` khi phong bì lỗi hoặc lỗi HTTP (interceptor đã báo). Trả về: Observable phong bì để base đổ vào form.
   */
  override detailApi(): Observable<any> {
    this.loadState = 'loading';
    return this.service.getById(this.recordId).pipe(tap({
      next: (rs) => { this.loadState = this.responseAdapter.mutation(rs).ok ? 'ready' : 'error'; this.cdr.markForCheck(); },
      error: () => { this.loadState = 'error'; this.cdr.markForCheck(); },
    }));
  }

  /** Việc sau khi bản ghi M3 nạp xong (hàm cuối của `initFormWithDto`): nạp thành công ⇒ đồng bộ giao diện theo DTO, chọn các thẻ MỞ SẴN (mọi thẻ có ô; «Thiết lập tiếp theo» chỉ khi vừa tạo) rồi nạp hai danh sách mức mặc định; nạp lỗi ⇒ không làm gì (đang hiện g-error-state). */
  private onDetailLoaded(): void {
    if (this.loadState !== 'ready') return;
    this.applyDto();
    const ids = this.initialOpenIds();
    if (ids.join('|') !== this.openIds.join('|')) this.openIds = ids;   // đã mở sẵn từ `ngOnInit` (T4) — chỉ gán lại khi tập thẻ đổi, không thì không đụng accordion
    this.loadRateOptions();
  }

  /**
   * «Tải lại» (M3): nạp lại bản ghi MỚI NHẤT bằng GetById rồi đổ lại form + dải tóm tắt + công tắc kênh bán (bỏ mọi sửa chưa lưu). `initial` true = «Thử lại» của màn lỗi nạp (không còn skeleton — hộp đã hiện từ lần mở đầu; lỗi ⇒ quay về g-error-state);
   * false = nạp lại khi đang xem form (lỗi ⇒ giữ nguyên form, interceptor đã toast). Tác dụng phụ: GetById + GetDefaultRateOptions.
   */
  reload(initial = false): void {
    if (this.isCreate || !this.recordId) return;
    if (initial) this.loadState = 'loading';
    this.service.getById(this.recordId).subscribe({
      next: (rs) => {
        const m = this.responseAdapter.mutation(rs);
        if (!m.ok) { if (initial) this.loadState = 'error'; this.gSnack.warn({ title: m.message || this.translate.instant('base.msg-not-data') }); this.cdr.markForCheck(); return; }
        this.data.dto = this.responseAdapter.payload<HotelDTO>(rs) ?? this.data.dto;
        this.loadState = 'ready';
        this.applyDto();
        if (initial) this.openIds = this.initialOpenIds();   // «Thử lại» sau lỗi nạp = nạp lần đầu ⇒ chọn thẻ mở sẵn; «Tải lại» khi đang xem giữ nguyên các thẻ người dùng đã mở
        this.loadRateOptions();
        this.cdr.markForCheck();
      },
      error: () => { if (initial) this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Nút «Tải lại» ở đầu hộp: có sửa chưa lưu ⇒ hỏi «Bỏ thay đổi chưa lưu?» trước; đồng ý (hoặc form sạch) ⇒ `reload()`. */
  async reloadWithGuard(): Promise<void> {
    if (await this.confirmClose()) this.reload();
  }

  /**
   * Đồng bộ MỌI thứ phụ thuộc bản ghi đã lưu sau khi nạp / tải lại / lưu thành công: đổ form từ `data.dto` (base `setFormFromDto` — cũng đặt `data.command.id`), đặt form về sạch, đặt công tắc kênh bán
   * (không phát sự kiện) và dựng lại tiêu đề + dải tóm tắt. Tác dụng phụ: thay giá trị mọi ô.
   */
  private applyDto(): void {
    this.setFormFromDto();
    this.form.markAsPristine();
    this.form.markAsUntouched();
    this.statusBlockedMsg = '';
    this.channelForm.get('channelSyncEnabled')?.setValue(this.data?.dto?.channelSyncEnabled === true, { emitEvent: false });
    this.syncChannelLock();   // Trạng thái / kênh của bản vừa nạp / vừa lưu có thể đổi ⇒ khoá / mở công tắc lại (A-145)
    this.refreshDerived();
    this.cdr.markForCheck();
  }

  /**
   * Dựng lại phần hiển thị suy ra từ bản ghi đã lưu: tiêu đề đầu hộp («Khách sạn {Tên}», ngừng sử dụng ⇒ nối «(ngừng sử dụng)» — cách vòng khi `g-dialog-header` chưa có chỗ cho pill), cờ «đã ngừng sử dụng» và các mục
   * dải tóm tắt (chỉ Mã). Không gọi mạng.
   */
  private refreshDerived(): void {
    const dto = this.data?.dto;
    this.deactivated = !this.isCreate && dto?.status === false;
    this.headerTitle = this.isCreate
      ? this.translate.instant('hotel.modal-create')
      : this.translate.instant(this.deactivated ? 'hotel.titleEditInactive' : 'hotel.titleEdit', { name: dto?.name ?? '' });
    if (!dto || this.isCreate) { this.stripItems = []; return; }
    // `isTranslate: true` BẮT BUỘC khai tường minh: mẫu `ct-info` chỉ dịch nhãn khi cờ này truthy (dù chú thích kiểu ghi «mặc định true») — thiếu thì dải hiện khoá thô «hotel.code» (dev chụp màn 2026-11-22)
    this.stripItems = [
      { label: 'hotel.code', isTranslate: true, value: dto.code, valueClass: 'g-text--strong' },
    ];
  }

  /**
   * Các phần (thẻ) của `g-section-accordion` (`GSectionDef`): tiêu đề + icon, dòng TÓM TẮT hiện ở thẻ đóng, cờ `incomplete` (còn ô bắt buộc trống) / `invalid` (có ô lỗi ĐÃ chạm hoặc lỗi máy chủ — form còn nguyên thì không tô lỗi)
   * và `disabled` (hộp Thêm: hai thẻ Kết nối kênh bán + Thuế và phí do hệ thống đặt). Phần «Thiết lập tiếp theo» chỉ có ở hộp Sửa khi khách sạn đang Sử dụng và còn ít nhất một nút được phép.
   * `g-section-accordion` là OnPush và coi MẢNG MỚI là «danh sách đổi» ⇒ getter giữ MỘT mảng và chỉ trả mảng mới khi chữ ký nội dung đổi (gõ chữ mà tóm tắt / cờ không đổi thì không dựng lại).
   */
  get sections(): GSectionDef[] {
    const next = this.buildSections();
    const sig = JSON.stringify(next);
    if (sig !== this.sectionsSig) { this.sectionsSig = sig; this.sectionsCache = next; }
    return this.sectionsCache;
  }

  /**
   * Dựng danh sách phần từ trạng thái HIỆN TẠI của form / bản ghi (xem `sections`): tóm tắt lấy giá trị chính của từng phần (UI-02-01-14), tham số vận hành nói «Mặc định cả 13 tham số» hoặc «k khác mặc định», thẻ khoá của hộp Thêm
   * nói giá trị hệ thống đặt (UI-02-01-16). Không gọi mạng, không đổi trạng thái.
   */
  private buildSections(): GSectionDef[] {
    const t = (k: string, p?: object): string => this.translate.instant(k, p);
    const raw = this.form.getRawValue() as Record<string, unknown>;
    const text = (name: string): string => trimmed(raw[name]).replace(/\s+/g, ' ');
    const join = (...parts: string[]): string => parts.filter((p) => p !== '').join(' · ');
    const flags = (id: string): Pick<GSectionDef, 'incomplete' | 'invalid'> => {
      const names = this.sectionFields[id] ?? [];
      return { incomplete: names.some((n) => this.isFieldMissing(n)), invalid: names.some((n) => this.isFieldFlagged(n)) };
    };
    const dto = this.data?.dto;
    const changedAt = dto?.channelSyncChangedAt ? formatDate(new Date(dto.channelSyncChangedAt), 'dd/MM/yyyy HH:mm') : '';
    const channelState = t(dto?.channelSyncEnabled === true ? 'hotel.channelOn' : 'hotel.channelOff');
    const charge = numOrNull(raw['defaultServiceCharge']);
    const tax = numOrNull(raw['defaultTaxRate']);
    const grace = numOrNull(raw['minutesBlock']);
    const differing = this.paramsDifferingFromDefault(raw);
    const sections: GSectionDef[] = [
      { id: this.sec.info, title: t('hotel.sectionInfo'), icon: 'domain', summary: join(text('code'), text('name')), ...flags(this.sec.info) },
      { id: this.sec.contact, title: t('hotel.sectionContact'), icon: 'contact_phone', summary: join(text('phone'), text('email'), text('address')), ...flags(this.sec.contact) },
      { id: this.sec.company, title: t('hotel.sectionCompany'), icon: 'badge', summary: join(text('companyName'), text('companyReportTitle1'), text('companyReportTitle2')), ...flags(this.sec.company) },
      {
        id: this.sec.hours, title: t(this.isCreate ? 'hotel.sectionHours' : 'hotel.sectionHoursEdit'), icon: 'schedule',
        summary: join(
          text('settingCheckInTime') ? t('hotel.summary.checkIn', { time: text('settingCheckInTime') }) : '',
          text('settingCheckOutTime') ? t('hotel.summary.checkOut', { time: text('settingCheckOutTime') }) : '',
          grace !== null ? t('hotel.summary.grace', { n: grace }) : '',
        ),
        ...flags(this.sec.hours),
      },
      {
        id: this.sec.params, title: t('hotel.sectionParams'), icon: 'tune',
        summary: differing === 0 ? t('hotel.summary.defaultsAll') : t('hotel.summary.defaultsDiff', { n: differing }),
        ...flags(this.sec.params),
      },
      {
        id: this.sec.channel, title: t('hotel.sectionChannel'), icon: 'hub', disabled: this.isCreate,
        summary: this.isCreate ? t('hotel.summary.channelCreate') : channelState + (changedAt ? ` (${t('hotel.stripChannelAt', { at: changedAt })})` : ''),
      },
      {
        id: this.sec.rates, title: t('hotel.sectionRates'), icon: 'percent', disabled: this.isCreate,
        summary: this.isCreate
          ? t('hotel.summary.ratesCreate', { charge: this.newCharge, tax: this.newTax })
          : join(charge !== null ? t('hotel.summary.charge', { n: charge }) : '', tax !== null ? t('hotel.summary.tax', { n: tax }) : ''),
        ...flags(this.sec.rates),
      },
    ];
    if (!this.isCreate && !this.deactivated && this.nextLinks.length) {
      sections.push({ id: this.sec.next, title: t('hotel.sectionNext'), icon: 'checklist', summary: this.nextLinks.map((l) => t(l.labelKey)).join(' · ') });
    }
    return sections;
  }

  /** Ô BẮT BUỘC (khai `Validators.required`) đang bật mà còn trống? — dấu «chưa đủ» của thẻ và bộ đếm «Còn thiếu N». Tham số: `name` tên ô của form chính. Ô khoá (hộp Thêm: Trạng thái, mức thuế phí; hộp Sửa: ngày hệ thống) không tính. */
  private isFieldMissing(name: string): boolean {
    const c = this.form.get(name);
    if (!c || c.disabled || !c.hasValidator(Validators.required)) return false;
    const v = c.value;
    return v === null || v === undefined || (typeof v === 'string' && v.trim() === '');
  }

  /** Ô đang LỖI và đã tới mức hiện lỗi? — đã chạm HOẶC mang lỗi máy chủ (khoá `server`); form còn nguyên (chưa chạm) thì chưa tô lỗi để hộp Thêm không «đỏ hết» lúc mở. Tham số: `name` tên ô của form chính. */
  private isFieldFlagged(name: string): boolean {
    const c = this.form.get(name);
    return !!c && c.invalid && (c.touched || !!c.errors?.['server']);
  }

  /** Số trường bắt buộc còn trống trên toàn form (chỉ báo «Còn thiếu N trường bắt buộc» ở dải tóm tắt, UI-02-01-22). */
  get missingCount(): number {
    let n = 0;
    for (const names of Object.values(this.sectionFields)) for (const name of names) if (this.isFieldMissing(name)) n++;
    return n;
  }

  /**
   * Số tham số vận hành đang KHÁC mặc định (dòng tóm tắt thẻ «Tham số vận hành»): ô số có mặc định (R-02-01-13) — trống = dùng mặc định nên không tính; «Giới hạn đặt vượt tồn» mặc định trống; «Mở lại ngày» mặc định 0
   * (trống = không giới hạn ≠ 0 nên tính); hai công tắc theo mặc định Bật / Tắt (R-02-01-16, 17); «Điều khoản» mặc định trống. Tham số: `raw` giá trị thô của form.
   */
  private paramsDifferingFromDefault(raw: Record<string, unknown>): number {
    const d = HOTEL_DEFAULTS;
    const numbers: ReadonlyArray<readonly [string, number]> = [
      ['maxRoomsPerReservation', d.maxRoomsPerReservation], ['batchChunkSize', d.batchChunkSize], ['gateCheckTimeoutSeconds', d.gateCheckTimeoutSeconds],
      ['guestImportFileRetentionHours', d.guestImportFileRetentionHours], ['cleaningBufferMinutes', d.cleaningBufferMinutes],
      ['gateRunTimeoutSeconds', d.gateRunTimeoutSeconds], ['dataScanMaxDays', d.dataScanMaxDays], ['checkInUndoWithinMinutes', d.checkInUndoWithinMinutes],
    ];
    let n = 0;
    for (const [name, def] of numbers) { const v = numOrNull(raw[name]); if (v !== null && v !== def) n++; }
    if (numOrNull(raw['overbookingLimit']) !== null) n++;
    if (numOrNull(raw['reopenDayWithinHours']) !== d.reopenDayWithinHours) n++;
    const flag = (name: string, def: boolean): boolean => (typeof raw[name] === 'boolean' ? (raw[name] as boolean) : def);
    if (flag('resetHousekeepingOnDayClose', d.resetHousekeepingOnDayClose) !== d.resetHousekeepingOnDayClose) n++;
    if (flag('compensationRequiresComplaint', d.compensationRequiresComplaint) !== d.compensationRequiresComplaint) n++;
    if (trimmed(raw['bookingTerms']) !== '') n++;
    return n;
  }

  /**
   * Các thẻ MỞ SẴN khi hộp Sửa nạp xong (dev 2026-11-22, đảo một phần UI-02-01-14): MỌI phần chứa ô cấu hình đều mở — ghi chú TÁC ĐỘNG tới hệ thống của từng cấu hình là điều quan trọng nhất của form nên KHÔNG đóng thẻ nào có ô;
   * riêng «Thiết lập tiếp theo» (chỉ liên kết) mở khi vừa Thêm xong (`justCreated`, UI-02-01-18). Trả về: mảng mã phần.
   */
  private initialOpenIds(): string[] {
    const sections = this.sections;
    const ids = sections.filter((s) => s.id !== this.sec.next && !s.disabled).map((s) => s.id);
    if (this.justCreated && sections.some((s) => s.id === this.sec.next)) ids.push(this.sec.next);
    return ids;
  }

  /**
   * Móc của luồng lưu của `g-dialog-footer` (`DialogSaveFlow`, việc lõi C5, `[jumpToInvalid]` — tìm bằng `dialogRef.componentInstance`): bấm Lưu khi form lỗi ⇒ MỞ thẻ chứa ô lỗi đầu tiên TRƯỚC khi cuộn + focus (ô trong thẻ đóng vẫn nằm trong DOM nhưng ẩn nên không nhận tiêu điểm).
   * Tìm thẻ theo phần tử ô lỗi (`data-g-section` của thẻ), không có phần tử thì theo tên ô trong đường dẫn lỗi. Ưu tiên `revealSection` của accordion (mở + cuộn); chưa có accordion thì tự thêm mã vào `openIds`. Tham số: `info` ô lỗi tìm được.
   */
  beforeFocusInvalid(info: InvalidFieldInfo): void {
    const id = sectionIdOfElement(info.element, HOTEL_SECTION_IDS) ?? this.sectionOfField(info.path);
    if (!id) return;
    if (this.accordion()?.revealSection(id)) return;
    if (!this.openIds.includes(id)) this.openIds = [...this.openIds, id];
    this.cdr.detectChanges();
  }

  /** Mã phần chứa ô theo ĐƯỜNG DẪN lỗi của form («code», «lines.0.x» ⇒ lấy đoạn đầu); null khi không thuộc phần nào. Tham số: `path` đường dẫn (null / '' = lỗi ở nhóm gốc). */
  private sectionOfField(path: string | null): string | null {
    const name = (path ?? '').split('.')[0];
    if (!name) return null;
    return Object.keys(this.sectionFields).find((id) => this.sectionFields[id].includes(name)) ?? null;
  }

  /**
   * Số giây trong câu chú thích THỨ HAI dưới ô «Thời hạn cả lần chạy kiểm tra (giây)» (BR-M02-158: «chờ tối đa [giá trị ô cộng 5] giây», tính theo giá trị ĐANG NHẬP; ô trống tính 60 — mặc định hiệu lực của CF-31, nên mặc định 65).
   */
  get gateRunWaitSeconds(): number {
    return (numOrNull(this.form.get('gateRunTimeoutSeconds')?.value) ?? HOTEL_DEFAULTS.gateRunTimeoutSeconds) + 5;
  }

  /** Mã khách sạn đã lưu (nêu trong câu dẫn của thẻ «Thiết lập tiếp theo»: «chọn vai trò thuộc đơn vị «{mã}»»). */
  get nextCode(): string { return this.data?.dto?.code ?? ''; }

  /**
   * Dựng lại ô số có HẬU TỐ đơn vị (phòng · giờ · phút · ngày — UI-02-01-19): `ct-field` không có Input `suffixText`, nên đặt vào `ControlOptions` bằng bản MỚI (đổi tham chiếu để ô đọc lại; `ct-numberbox` không tự dịch).
   * Gọi ở `ngOnInit` và khi đổi ngôn ngữ. Tác dụng phụ: thay các mục `controlOptions` của ô số.
   */
  private applyUnits(): void {
    for (const [name, key] of Object.entries(HOTEL_UNIT_FIELDS)) {
      const o = this.controlOptions?.[name] as ControlOptions | undefined;
      if (o) this.controlOptions[name] = new ControlOptions({ ...o, suffixText: this.translate.instant(key) });
    }
  }

  /**
   * Các nút «Thiết lập tiếp theo» người dùng được mở (UI-02-01-18): CHỈ khi có quyền `Index` của màn đích — tra `hashRole` ở danh mục quyền (`roleKeyOf`) rồi `hasRole`; màn chưa đăng ký quyền / không có `Index` ⇒ KHÔNG hiện
   * (khoá giả `__no-role-Index__`, cùng quy ước fail-closed của `hotel.component.ts`). Hộp Thêm không có thẻ này. Trả về: danh sách nút theo thứ tự khai.
   */
  private buildNextLinks(): HotelNextLink[] {
    if (this.isCreate) return [];
    return HOTEL_NEXT_LINKS.filter((l) => this.hasRole(roleKeyOf(this.roleContext, l.module, 'Index') ?? '__no-role-Index__'));
  }

  /** Danh mục quyền đổi tại chỗ (đồng bộ quyền / vai trò) ⇒ dựng lại nút «Thiết lập tiếp theo» theo quyền mới. */
  protected override onContextChanged(): void {
    this.nextLinks = this.buildNextLinks();
  }

  /**
   * Bấm một nút «Thiết lập tiếp theo»: hỏi «Bỏ thay đổi chưa lưu?» nếu form đã sửa (dùng `confirmClose` — chỉ xét form đã sửa), đồng ý ⇒ ĐÓNG hộp (hộp mở `closeOnNavigation: false` nên không tự đóng khi đổi trang) rồi điều hướng
   * tới màn riêng theo vai trò đang dùng (`/manage/{vai trò}/{path}`). KHÔNG gọi API. Tham số: `link` nút đã bấm.
   */
  async openNext(link: HotelNextLink): Promise<void> {
    if (!(await this.confirmClose())) return;
    this.close();
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, link.path]);
  }

  /** Các nút đầu hộp (`g-dialog-header [actions]`): M2 = không có (chỉ ×); M3 = «Lịch sử» (CHUẨN khung) · «Tải lại» (icon). Nút Lưu / Đóng nằm ở `g-dialog-footer` (hộp không toàn màn hình). */
  get headerActions(): DialogHeaderAction[] {
    if (this.isCreate) return [];
    const t = (k: string) => this.translate.instant(k);
    return [
      ...this.dialogHeaderActions,
      { icon: 'refresh', label: '', tooltip: t('hotel.reload'), show: this.loadState !== 'loading', click: () => { void this.reloadWithGuard(); } },
    ];
  }

  /**
   * `[closeAction]` của `g-dialog-footer`: nút «Đóng» gọi KHÔNG tham số ⇒ hỏi «Bỏ thay đổi chưa lưu?» khi form đã sửa (`closeWithGuard`); lưu thành công gọi CÓ kết quả (phong bì máy chủ) ⇒ đóng thẳng và trả kết quả cho danh sách
   * (M2: danh sách mở NGAY M3). Tham số: `result` kết quả lưu (vắng khi bấm «Đóng»).
   */
  footerClose = (result?: unknown): void => {
    if (result != null) { this.close(result); return; }
    void this.closeWithGuard();
  };

  /**
   * Hỏi «Bỏ thay đổi chưa lưu?» trước khi bỏ form (đóng hộp / Tải lại). Trả về: true = được phép tiếp tục (form chưa sửa hoặc người dùng đồng ý bỏ); false = giữ nguyên.
   * Dùng làm `[canClose]` của `g-dialog-header` (nút × của header KHÔNG đóng thẳng khi có `canClose`) và cho nút «Đóng» của footer qua `footerClose`. Tác dụng phụ: có thể mở hộp xác nhận.
   */
  confirmClose = async (): Promise<boolean> => {
    if (!this.form.dirty) return true;
    const t = (k: string) => this.translate.instant(k);
    const ref = this.dialog.open(ConfirmationDialogComponent, {
      data: { title: t('hotel.confirm.discard.title'), message: t('hotel.confirm.discard.message'), variant: 'warn', okLabel: t('hotel.confirm.discard.ok'), cancelLabel: t('hotel.confirm.discard.cancel') } satisfies ConfirmationDialogData,
      ...countConfirmDialogConfig(),
    });
    return (await firstValueFrom(ref.afterClosed(), { defaultValue: false })) === true;
  };

  /** Nút «Đóng» của M2: hỏi bỏ thay đổi nếu có rồi đóng hộp (không kết quả ⇒ danh sách không mở M3). */
  async closeWithGuard(): Promise<void> {
    if (await this.confirmClose()) this.close();
  }

  // ── Ô «ĐƠN VỊ / MÃ» (select-api) ──────────────────────────────────────────────────────────────────────────────────────────

  /**
   * Người dùng chọn / xoá một đơn vị ở ô «Đơn vị / Mã»: ghi mã vào ô `code` (rỗng ⇒ null) rồi, khi có mã, tra tên đơn vị để ĐIỀN SẴN ô Tên (sửa được). Điền sẵn CHỈ khi ô Tên trống, hoặc đang Thêm mà người dùng
   * chưa tự gõ Tên — KHÔNG đè Tên đã có của khách sạn khi Sửa [AI-PROPOSED]. Tác dụng phụ: gọi SearchDepartments (lỗi tra cứu bỏ qua — chỉ mất tiện ích điền sẵn). Tham số: `value` mã đơn vị đã chọn.
   */
  onDepartmentPicked(value: unknown): void {
    const code = typeof value === 'string' ? value.trim() : '';
    const ctrl = this.form.get('code');
    if (!ctrl) return;
    ctrl.setValue(code || null);
    ctrl.markAsDirty();
    ctrl.markAsTouched();
    this.cdr.markForCheck();
    if (!code) return;
    this.service.searchDepartments(code, this.isCreate ? null : this.recordId).subscribe({
      next: (rs) => {
        const list = this.responseAdapter.payload<HotelDepartmentOptionDTO[] | null>(rs) ?? [];
        const hit = list.find((x) => (x.code ?? '').toLowerCase() === code.toLowerCase());
        this.fillNameFromDepartment(hit?.name);
      },
      error: () => { /* tiện ích điền sẵn Tên: lỗi đã được interceptor báo, người dùng tự gõ Tên */ },
    });
  }

  /** Điền Tên khách sạn bằng tên đơn vị (xem điều kiện ở `onDepartmentPicked`). Tham số: `name` tên đơn vị tra được (vắng ⇒ không làm gì). */
  private fillNameFromDepartment(name: string | undefined): void {
    const nameCtrl = this.form.get('name');
    if (!nameCtrl || !name) return;
    const current = trimmed(nameCtrl.value);
    if (current && (!this.isCreate || nameCtrl.dirty)) return;
    nameCtrl.setValue(name);
    this.cdr.markForCheck();
  }

  /** Mã đơn vị đang chọn trong ô «Đơn vị / Mã» (đã cắt khoảng trắng); rỗng khi chưa chọn. */
  get selectedCode(): string {
    return trimmed(this.form.get('code')?.value);
  }

  /**
   * Hộp Sửa mà mã đang chọn KHÁC mã đã lưu? ⇒ câu cảnh báo dưới ô «Đơn vị / Mã»: đổi mã là nối khách sạn sang đơn vị khác, vai trò gắn theo đơn vị đổi theo (UI-02-01-23; R-02-01-5; decisions #6). M4 vẫn hỏi khi Lưu.
   * Chỉ khác HOA / THƯỜNG không tính là đổi mã (decisions #11, R-02-01-4).
   */
  get codeChanged(): boolean {
    const saved = trimmed(this.data?.dto?.code);
    return !this.isCreate && saved !== '' && this.selectedCode !== '' && this.selectedCode.toLowerCase() !== saved.toLowerCase();
  }

  // ── HAI Ô MỨC THUẾ PHÍ MẶC ĐỊNH (G10) ─────────────────────────────────────────────────────────────────────────────────────

  /**
   * Nạp hai danh sách mức mặc định theo khách sạn ĐANG MỞ (GetDefaultRateOptions). Thành công ⇒ bật hai ô; lỗi 400 `HOTEL_NOT_ASSIGNED` (G10: đơn vị của vai trò chưa gán khách sạn) ⇒ vô hiệu hai ô + câu báo ngắn (KHÔNG toast đỏ,
   * KHÔNG trang lỗi); lỗi khác ⇒ vô hiệu hai ô + câu «Không nạp được mức mặc định» (mức đang lưu vẫn hiện và vẫn gửi nguyên khi Lưu). M2 không gọi (mức cố định 5% / 10%).
   */
  private loadRateOptions(): void {
    if (this.isCreate) return;
    this.rateState = 'loading';
    this.setRateControlsEnabled(false);
    // Trong lúc nạp, ô (đã vô hiệu) vẫn hiện MỨC ĐANG LƯU — nếu không danh sách rỗng ⇒ mat-select hiện «Chọn» dù ô đã có giá trị.
    this.serviceChargeItems = this.toRateItems([], this.form.get('defaultServiceCharge')?.value);
    this.taxRateItems = this.toRateItems([], this.form.get('defaultTaxRate')?.value);
    this.service.getDefaultRateOptions(this.recordId).subscribe({
      next: (rs) => {
        if (!this.responseAdapter.mutation(rs).ok) { this.markRatesUnavailable('error'); return; }
        const data = this.responseAdapter.payload<{ serviceCharges?: HotelRateOptionDTO[]; taxRates?: HotelRateOptionDTO[] } | null>(rs);
        this.serviceChargeItems = this.toRateItems(data?.serviceCharges, this.form.get('defaultServiceCharge')?.value);
        this.taxRateItems = this.toRateItems(data?.taxRates, this.form.get('defaultTaxRate')?.value);
        this.rateState = 'ready';
        this.setRateControlsEnabled(true);
        this.cdr.markForCheck();
      },
      error: (err: HttpErrorResponse) => this.markRatesUnavailable(sessionErrorCode(err) === HOTEL_ERR_NOT_ASSIGNED ? 'notAssigned' : 'error'),
    });
  }

  /** Đặt hai ô mức mặc định về «không dùng được»: giữ mức đang lưu làm mục duy nhất để ô vẫn hiện đúng, vô hiệu ô, ghi trạng thái để hiện câu báo. Tham số: `state` `notAssigned` | `error`. */
  private markRatesUnavailable(state: 'notAssigned' | 'error'): void {
    this.rateState = state;
    this.serviceChargeItems = this.toRateItems([], this.form.get('defaultServiceCharge')?.value);
    this.taxRateItems = this.toRateItems([], this.form.get('defaultTaxRate')?.value);
    this.setRateControlsEnabled(false);
    this.cdr.markForCheck();
  }

  /** Bật / vô hiệu hai ô mức mặc định (ô vô hiệu vẫn nằm trong `getRawValue` nên Sửa luôn gửi nguyên mức đang lưu). Tham số: `enabled`. */
  private setRateControlsEnabled(enabled: boolean): void {
    for (const name of ['defaultServiceCharge', 'defaultTaxRate']) {
      const c = this.form.get(name);
      if (!c) continue;
      if (enabled) c.enable({ emitEvent: false }); else c.disable({ emitEvent: false });
    }
  }

  /** Đổi danh sách mức của BE thành mục chọn (giá trị = phần trăm, tên «5%»), giữ MỨC ĐANG LƯU làm một mục nếu không còn trong danh sách (để ô không trống; máy chủ sẽ kiểm khi Lưu). Tham số: `list` danh sách BE; `current` mức đang lưu. */
  private toRateItems(list: HotelRateOptionDTO[] | undefined, current: unknown): HotelRateSelectItem[] {
    const items: HotelRateSelectItem[] = (list ?? []).map((x) => ({ value: Number(x.percentage), name: `${String(Number(x.percentage)).replace('.', ',')}%` }));
    const cur = numOrNull(current);
    if (cur !== null && !items.some((x) => x.value === cur)) items.push({ value: cur, name: `${String(cur).replace('.', ',')}%` });
    return items;
  }

  /**
   * Khoá i18n của ghi chú dưới ô mức mặc định theo trạng thái nạp: Thêm (mức cố định máy chủ đặt) · đang nạp · G10 đơn vị chưa gán khách sạn · lỗi nạp · bình thường (câu tác động riêng cho phí dịch vụ / thuế — R-02-01-45…47).
   * Tham số: `kind` ô nào (`charge` Phí dịch vụ mặc định · `tax` Thuế mặc định).
   */
  rateNoteKey(kind: 'charge' | 'tax'): string {
    if (this.isCreate) return 'hotel.note.rateCreate';
    switch (this.rateState) {
      case 'loading': return 'hotel.note.rateLoading';
      case 'notAssigned': return 'hotel.note.rateNotAssigned';
      case 'error': return 'hotel.note.rateError';
      default: return kind === 'charge' ? 'hotel.note.rateCharge' : 'hotel.note.rateTax';
    }
  }

  // ── LƯU (CreateHotel / Edit) + M4 + M5 ──────────────────────────────────────────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `submit`. Tham số `isEdit` do luồng lưu cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để luồng toast + đóng / giữ (lỗi theo trường ⇒ đặt dưới đúng ô),
   * hoặc `null` khi người dùng Từ chối M4 / M5 hoặc bị chặn trước khi gọi API — luồng không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    this.saving = true;
    return this.submit(isEdit).finally(() => { this.saving = false; });
  };

  /** Đang chạy `submit` (Lưu / Lưu & đóng, gồm cả M4 / M5): công tắc kênh bán KHÔNG mở M6 trong lúc này (review nhanh A-143 — tránh «bỏ thay đổi» rồi thay đổi đó vẫn được lưu). */
  private saving = false;

  /**
   * Ghi khách sạn. THÊM ⇒ CreateHotel (K77, một giao dịch). SỬA ⇒ nếu Trạng thái bật → tắt thì qua cửa M5 trước (kênh bán còn bật ⇒ chặn; ngược lại CountReferences, còn tham chiếu ⇒ hỏi); rồi Edit đầy đủ mọi trường.
   * Máy chủ trả «cần xác nhận» (Status = false, Field = ConfirmWarnings / ConfirmDeactivate) ⇒ hỏi M4 / M5 rồi gửi LẠI với cờ tương ứng (tối đa mỗi cờ MỘT lần). Trả về: phong bì cuối cùng (thành công / lỗi theo trường / lỗi chung)
   * hoặc `null` khi người dùng từ chối. Tác dụng phụ: gọi CountReferences (ngừng sử dụng), CreateHotel / Edit; có thể mở M4 / M5.
   */
  private async submit(isEdit: boolean): Promise<ApiResponseData<HotelDTO> | { status: boolean; message: string } | null> {
    const raw: HotelFormValue = this.form.getRawValue();
    let confirmDeactivate = false;
    let confirmWarnings = false;

    if (isEdit && this.data?.dto?.status === true && raw.status === false) {
      if (this.data.dto.channelSyncEnabled === true) {
        // R-02-01-38: kênh bán đang bật ⇒ KHÔNG ngừng sử dụng được: báo dưới công tắc Trạng thái, đặt công tắc về Bật, không gọi API.
        this.form.get('status')?.setValue(true);
        this.statusBlockedMsg = this.translate.instant('hotel.deactivateBlockedChannel');
        this.cdr.markForCheck();
        return null;
      }
      const id = this.recordId;
      const gate = await this.refConfirm.inDialog({
        countApi: () => this.service.countReferences(id).pipe(map((rs) => this.sortedByCount(rs))),
        i18nPrefix: 'hotel.confirm.deactivate',
        lineParams: (row) => ({ table: this.referenceTableLabel(row.tableName ?? ''), n: row.count }),
      });
      if (gate.outcome === 'failed') return this.errorResult(gate.message);   // không đếm được ⇒ KHÔNG ghi (fail-closed), luồng toast câu của BE
      if (gate.outcome === 'cancelled') return null;                          // Huỷ M5 ⇒ không ghi, giữ hộp (R-02-01-37)
      confirmDeactivate = gate.total > 0;
    }

    let last: ApiResponseData<HotelDTO> | null = null;
    for (let attempt = 0; attempt < 3; attempt++) {
      last = await firstValueFrom(isEdit
        ? this.service.editHotel(buildEditPayload(raw, this.recordId, confirmWarnings, confirmDeactivate, editStamp(this.data?.dto)))   // mốc của bản ghi lúc mở / lần nạp gần nhất (A-142)
        : this.service.createHotel(buildCreatePayload(raw, confirmWarnings)));
      const m = this.responseAdapter.mutation(last);
      if (isEdit && isStaleReply(m)) return this.reloadAfterStale(m.message);   // ERR-STATE: người khác đã sửa / đổi kênh bán sau lúc mở hộp ⇒ KHÔNG gửi lại, nạp bản mới nhất
      if (m.ok && isEdit) this.syncAfterKeptOpen();
      if (m.ok || !m.field) return last;
      if (m.field === HOTEL_FIELD_CONFIRM_WARNINGS && !confirmWarnings) {
        if (!(await this.askWarnings(m.message))) return null;                // «Quay lại sửa» ⇒ giữ hộp, không toast
        confirmWarnings = true;
      } else if (m.field === HOTEL_FIELD_CONFIRM_DEACTIVATE && !confirmDeactivate) {
        if (!(await this.askDeactivateFromServer(m.message))) return null;    // máy chủ đếm lại thấy còn tham chiếu (số đổi giữa chừng) ⇒ hỏi theo danh sách của máy chủ
        confirmDeactivate = true;
      } else {
        return last;                                                          // lỗi theo trường (trùng Code / Name …) ⇒ luồng lưu đặt dưới đúng ô
      }
    }
    return last;
  }

  /**
   * ERR-STATE của khoá lạc quan (A-142, mẫu `floor-edit.component.ts → reloadAfterStale`): khách sạn đã bị người khác Sửa / đổi kết nối kênh bán sau lúc mở hộp ⇒ toast câu của máy chủ («… hãy tải lại rồi làm lại»),
   * NẠP LẠI bản ghi mới nhất (`reload()` — mốc mới vào `data.dto`, form đổ lại, bỏ sửa chưa lưu) và trả null (luồng lưu không toast «đã lưu», không đóng, không đặt lỗi dưới ô). Tham số: `message` câu của máy chủ. Tác dụng phụ: GET GetById.
   */
  private reloadAfterStale(message: string | undefined): null {
    this.gSnack.warn({ title: message ?? '' });
    this.reload();
    return null;
  }

  /**
   * «Lưu» ở chế độ Sửa GIỮ hộp mở (chân hộp đủ nút theo lõi, luật UL22): sau khi luồng lưu đổi `data.dto` sang bản vừa lưu (việc của nó, SAU khi `saveApi` trả về) ⇒ đồng bộ lại form sạch, tiêu đề, dải tóm tắt và công tắc
   * kênh bán bằng `applyDto()` (không gọi mạng) — không thì «Bỏ thay đổi chưa lưu?» hỏi nhầm khi đóng và tiêu đề còn tên cũ. «Lưu & đóng» ⇒ hộp đang đóng ⇒ bỏ qua; bản ghi trả về không có Id ⇒ bỏ qua (giữ form đang hiện).
   */
  private syncAfterKeptOpen(): void {
    setTimeout(() => {
      if (this.dialogRef?.getState() !== MatDialogState.OPEN || !this.data?.dto?.id) return;
      this.applyDto();
    });
  }

  /**
   * Móc của lõi sau «Lưu và thêm mới» (chỉ Thêm): form về giá trị lúc mở ⇒ bỏ câu chặn cũ dưới công tắc Trạng thái (ngoài form nên `form.reset` không dọn). Các ô khác (Đơn vị / Mã, Tên, giờ, tham số) đã về đúng giá trị lúc mở.
   */
  afterResetForNext(): void {
    this.statusBlockedMsg = '';
    this.cdr.markForCheck();
  }

  /**
   * M4 «Cảnh báo trước khi lưu» (confirm, `dialog-md`, «Vẫn lưu» / «Quay lại sửa»): gộp MỌI cảnh báo mềm của lần lưu, mỗi cảnh báo một dòng (BE xuống dòng trong `message`). Trả về: true khi bấm «Vẫn lưu»; false khi «Quay lại sửa».
   * Tham số: `message` danh sách cảnh báo do máy chủ trả (R-02-01-53, UI-02-01-9).
   */
  private async askWarnings(message: string | undefined): Promise<boolean> {
    const lines = this.splitLines(message);
    const t = (k: string) => this.translate.instant(k);
    const text = [t('hotel.confirm.warnings.lead'), ...lines.map((l) => `• ${l}`)].join('\n');
    return this.askConfirm({ title: t('hotel.confirm.warnings.title'), message: text, variant: 'warn', okLabel: t('hotel.confirm.warnings.ok'), cancelLabel: t('hotel.confirm.warnings.cancel') });
  }

  /**
   * M5 theo danh sách của MÁY CHỦ: dùng khi Edit bị từ chối vì còn tham chiếu mà bước đếm trước (CountReferences) không thấy — số đổi giữa hai lần gọi. Tách `message` (dòng đầu là câu dẫn của máy chủ, các dòng sau «Bảng — n»)
   * bằng `parseDeactivateMessage`: dòng đầu BỎ (câu hậu quả của hộp đã thay nó), mỗi dòng bảng in theo khoá `hotel.confirm.deactivate.line` với nhãn bảng qua `referenceTableLabel`, dòng tổng theo `summary`.
   * Không tách được dòng nào (máy chủ đổi khuôn câu) ⇒ hiện nguyên các dòng của máy chủ sau câu hậu quả. Trả về: true khi bấm «Ngừng sử dụng». Tham số: `message` danh sách do máy chủ trả.
   */
  private async askDeactivateFromServer(message: string | undefined): Promise<boolean> {
    const t = (k: string, p?: object) => this.translate.instant(k, p);
    const parsed = parseDeactivateMessage(message);
    const text = parsed.rows.length
      ? [t('hotel.confirm.deactivate.summary', { n: parsed.total }), ...[...parsed.rows].sort((a, b) => b.n - a.n).map((r) => t('hotel.confirm.deactivate.line', { table: this.referenceTableLabel(r.table), n: r.n }))].join('\n')
      : [t('hotel.confirm.deactivate.consequence'), ...parsed.rawLines.map((l) => `• ${l}`)].join('\n');
    return this.askConfirm({ title: t('hotel.confirm.deactivate.title'), message: text, variant: 'warn', okLabel: t('hotel.confirm.deactivate.ok'), cancelLabel: t('hotel.confirm.deactivate.cancel') });
  }

  /** Mở hộp xác nhận chuẩn (`ConfirmationDialogComponent`, cấu hình giống helper lõi: chặn Esc / bấm nền, không tự focus nút). Tham số: `data` nội dung hộp. Trả về: true CHỈ khi bấm nút xác nhận. */
  private async askConfirm(data: ConfirmationDialogData): Promise<boolean> {
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, ...countConfirmDialogConfig() });
    return (await firstValueFrom(ref.afterClosed(), { defaultValue: false })) === true;
  }

  /** Tách `message` nhiều dòng của máy chủ thành các dòng không rỗng (đã cắt khoảng trắng). Tham số: `message` chuỗi (có thể rỗng). Trả về: mảng dòng. */
  private splitLines(message: string | undefined): string[] {
    return (message ?? '').split(/\r?\n/).map((s) => s.trim()).filter((s) => s !== '');
  }

  /**
   * Sắp các dòng đếm tham chiếu của M5 theo SỐ BẢN GHI GIẢM DẦN (UI-02-01-24: bảng nhiều nhất đứng đầu) trước khi hộp dựng danh sách. Chỉ đổi thứ tự `data` (mảng mới); phong bì lỗi / `data` không phải mảng
   * trả NGUYÊN (lõi vẫn fail-closed như cũ). Tham số: `rs` phong bì CountReferences.
   */
  private sortedByCount(rs: ApiResponseData<HotelReferenceCountDTO[]>): ApiResponseData<HotelReferenceCountDTO[]> {
    return Array.isArray(rs?.data) ? { ...rs, data: [...rs.data].sort((a, b) => (b?.count ?? 0) - (a?.count ?? 0)) } : rs;
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `hotel.refTable.<tableName>` (đủ 75 bảng DC-12, chữ AI soạn — UI-02-01-24, dev duyệt); bảng mới chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `hotel.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }

  // ── M6: CÔNG TẮC KẾT NỐI KÊNH BÁN (ngoài form Lưu) ──────────────────────────────────────────────────────────────────────

  /**
   * Người dùng gạt công tắc «Kết nối kênh bán»: TRẢ công tắc về giá trị cũ NGAY (công tắc chỉ đổi SAU khi máy chủ xác nhận — «đóng hộp thì công tắc về giá trị cũ», R-02-01-41); form có sửa chưa lưu ⇒ hỏi
   * «Bỏ thay đổi chưa lưu?» trước (`confirmClose`) vì ChannelSync thành công sẽ ĐỔ LẠI form theo bản mới (A-143, decisions #22); đồng ý / form sạch ⇒ mở M6 hỏi lý do.
   * Tham số: `desired` giá trị người dùng muốn (true = Bật). Hộp Thêm không tới đây (công tắc khoá).
   */
  private async onChannelToggle(desired: boolean): Promise<void> {
    const ctrl = this.channelForm.get('channelSyncEnabled');
    if (!ctrl) return;
    const current = this.data?.dto?.channelSyncEnabled === true;
    ctrl.setValue(current, { emitEvent: false });
    this.cdr.markForCheck();
    // Luật quyết định ở hàm THUẦN `runChannelToggle` (hotel-channel-sync.util.ts, test hành vi node): đang Lưu ⇒ bỏ qua; BẬT khi khách sạn Ngừng sử dụng ⇒ báo chặn (A-145);
    // form bẩn ⇒ «Bỏ thay đổi chưa lưu?» (Quay lại ⇒ giữ form, không mở M6; đồng ý ⇒ đổ lại form NGAY — Hủy ở M6 cũng không còn sửa dở); rồi mở M6.
    await runChannelToggle(
      { desired, saving: this.saving, dirty: this.form.dirty, hotelActive: this.data?.dto?.status !== false },
      {
        confirmDiscard: () => this.confirmClose(),
        discard: () => this.applyDto(),
        warnInactive: () => this.gSnack.warn({ title: this.translate.instant('hotel.channelOnInactive') }),
        open: (next) => this.openChannelSyncConfirm(next),
      },
    );
  }

  /**
   * Khoá / mở công tắc kênh bán theo `channelToggleLocked` (hàm thuần): hộp Thêm · thiếu quyền `ChannelSync` (RD-75 — `hasRole`) · khách sạn ĐANG LƯU là Ngừng sử dụng mà kênh đang Tắt (chiều Bật bị cấm — PRD 5.6, A-145).
   * Chỉ đổi khi trạng thái khoá thật sự đổi; `rebuildOptions` ⇒ dựng lại `channelOptions` (ảnh chụp `disabled` của ô). Tác dụng phụ: disable / enable ô công tắc (không phát valueChanges).
   */
  private syncChannelLock(rebuildOptions = true): void {
    const ctrl = this.channelForm?.get('channelSyncEnabled');
    if (!ctrl) return;
    const locked = channelToggleLocked({
      isCreate: this.isCreate,
      canChannelSync: this.hasRole(this.data?.roleKey?.ChannelSync),
      hotelActive: this.data?.dto?.status !== false,
      channelOn: this.data?.dto?.channelSyncEnabled === true,
    });
    if (locked === ctrl.disabled) return;
    if (locked) ctrl.disable({ emitEvent: false });
    else ctrl.enable({ emitEvent: false });
    if (rebuildOptions) this.channelOptions = this.appCommon.getAllControlOptions(this.channelForm, this.modulePrefix);
  }

  /** Khách sạn ĐANG LƯU là Ngừng sử dụng (hộp Sửa) ⇒ hiện câu «chỉ được tắt kết nối kênh bán» dưới công tắc (A-145). */
  get channelInactive(): boolean {
    return !this.isCreate && this.data?.dto?.status === false;
  }

  /**
   * M6 «Lý do kết nối kênh bán» (`confirmWithNote` của khung — hộp `BatchConfirmDialogComponent` mở trực tiếp vì `BaseDialogModuleComponent` không có `confirmWithNote`, cùng cấu hình `dialog-md`): câu hậu quả đứng đầu theo hướng bật / tắt (R-02-01-41),
   * `facts` «Khách sạn» + «Giá trị: hiện tại → mới», lý do BẮT BUỘC ≤ 500 ký tự (nhãn «Ghi chú (bắt buộc)» và nút phụ «Hủy» do khung viết cứng — UI-02-01-10). API ChannelSync chạy NGAY TRONG hộp, mang mốc `editStamp(dto)` của bản hộp đang hiện
   * (A-143): ERR-STATE (`isStaleReply`) ⇒ ĐÓNG M6 (hộp tự toast câu máy chủ) rồi `reload()` bản mới nhất, không ghi; thành công ⇒ `applyChannelResult`.
   * Tham số: `desired` giá trị mới (true = Bật).
   */
  private openChannelSyncConfirm(desired: boolean): void {
    const dto = this.data?.dto;
    if (!dto) return;
    const t = (k: string, p?: object) => this.translate.instant(k, p);
    const current = dto.channelSyncEnabled === true;
    const data: BatchConfirmData = {
      title: t(desired ? 'hotel.confirm.channel.titleOn' : 'hotel.confirm.channel.titleOff'),
      message: t(desired ? 'hotel.confirm.channel.messageOn' : 'hotel.confirm.channel.messageOff'),
      facts: [
        { label: 'hotel.confirm.channel.factHotel', value: `${dto.code} – ${dto.name}` },
        { label: 'hotel.confirm.channel.factChange', value: t('hotel.confirm.channel.change', { from: t(current ? 'hotel.channelOn' : 'hotel.channelOff'), to: t(desired ? 'hotel.channelOn' : 'hotel.channelOff') }) },
      ],
      showNote: true,
      noteRequired: true,
      confirmLabel: t('hotel.confirm.channel.ok'),
      confirmColor: 'primary',
      action: (note?: string) => this.service.channelSync({ id: dto.id, channelSyncEnabled: desired, channelSyncReason: note ?? '', expectedUpdatedDate: editStamp(dto) }).pipe(tap((rs) => {
        if (!isStaleReply(this.responseAdapter.mutation(rs))) return;
        ref.close();     // mốc lệch: người khác đã Sửa / đổi kênh bán sau lúc mở hộp ⇒ đóng M6 (hộp M6 tự toast câu máy chủ) rồi nạp lại bản mới nhất
        this.reload();
      })),
    };
    const ref: MatDialogRef<BatchConfirmDialogComponent, BatchConfirmResult> = this.dialog.open(BatchConfirmDialogComponent, { data, panelClass: 'dialog-md', autoFocus: false, disableClose: true });
    ref.afterClosed().subscribe((res: BatchConfirmResult | undefined) => {
      if (res?.confirmed && res.result) this.applyChannelResult(res.result);
    });
  }

  /**
   * Áp kết quả ChannelSync thành công (A-143, decisions #22): thay `data.dto` bằng bản ghi máy chủ vừa trả (mốc MỚI) và ĐỔ LẠI form theo bản đó (`applyDto` — form sạch, công tắc, tiêu đề, dải tóm tắt) ⇒ form và mốc
   * dùng cho lần Lưu sau luôn cùng một bản, không bao giờ «giá trị cũ + mốc mới» (vượt khoá lạc quan). Sửa chưa lưu đã được người dùng đồng ý bỏ ở `onChannelToggle`. Bản trả về không có Id ⇒ giữ nguyên (không đổ form).
   * Tham số: `result` phong bì ChannelSync (có `data` là HotelDTO).
   */
  private applyChannelResult(result: unknown): void {
    const dto = this.responseAdapter.payload<HotelDTO | null>(result);
    if (!dto?.id) return;
    this.data.dto = dto;
    this.applyDto();
  }

  /** Số ngày lùi tối đa không bị cảnh báo mềm (chỉ để chú thích dưới ô «Ngày hệ thống bắt đầu»). */
  readonly backdateDays = HOTEL_BACKDATE_SILENT_DAYS;
}
