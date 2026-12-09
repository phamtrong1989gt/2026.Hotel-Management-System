// edit/service-edit.component.ts — S2 «Hộp thêm / sửa dịch vụ» (screens.yaml ServiceForm, form-dialog dual, dialog-lg cho CẢ HAI bản chất — `dialog.size` chỉ MỘT giá trị) + các hộp xác nhận bespoke (extraScreens ServiceDeleteConfirm /
// ServiceDeactivateConfirm, STUB; cảnh báo mềm M7 / M8). Gen bởi fe-developer (extends BaseDialogModuleComponent). Ưu tiên DỄ NHẬP (dev 2026-12-09): nút chọn tròn thay ô chọn hai giá trị, ô hay nhập đứng đầu, ô ít dùng gom xuống «Tuỳ chọn khác»,
// «Lưu và thêm mới» GIỮ Loại + Đơn vị, hộp Sửa đổ dữ liệu MỘT lần (`patchDtoOnce`). KHÔNG CSS riêng.
// Bố cục theo `Nature` của loại đã chọn (R-02-10-7; recipe fe-patterns §B25): nhóm «Giá, thuế, phí» + «Cách ghi giao dịch» CHỈ khi Doanh thu; nhóm «Thanh toán» CHỈ khi Thanh toán. Ô ẩn = `@if` (KHÔNG `[hidden]`), validator bắt buộc GỠ khi ẩn (`syncRules`).
//   • LOẠI DỊCH VỤ (R-02-10-5/6): hộp THÊM = ô chọn TÌM THEO API (`ct-select-for-api`, SearchServiceTypes `activeOnly=true`; dùng THẲNG để có `[errorText]`, fe-patterns §B27 mục 2) — danh sách ban đầu `typeOptions$` (≤ 50 mục kèm Nature / PaymentKind) nuôi bố cục;
//     hộp SỬA = ô CHỈ ĐỌC (`serviceTypeName` disabled) + ghi chú «không đổi được sau khi tạo» (lệnh Sửa KHÔNG mang loại).
//   • GIÁ · THUẾ SUẤT · PHÍ · IsNET (R-02-10-9…12, 15): hộp THÊM nhập TỰ DO (Giá số nguyên đồng `ct-money maxDecimals=0`; Thuế suất / Phí `ct-money maxDecimals=2` hậu tố «%», miền 0–100); KHÔNG có ô chọn mức từ danh mục (dev 2026-12-09) —
//     điền sẵn mức mặc định khách sạn (GetCreateDefaults, chỉ khi ô trống / do máy điền) và IsNET bật sẵn. Hộp SỬA: bốn ô CHỈ ĐỌC (disabled NGAY khi dựng form — `getAllControlOptions` chụp cờ lúc dựng, §1f) + ghi chú «dùng nút Đổi giá, thuế, phí ở dòng».
//   • GIAO DỊCH DISCOUNT (R-02-10-22/32): bật ⇒ Cách ghi bill về Mặc định + ô khoá, Giá về 0 + khoá (khi Thêm), hiện hai ngày hiệu lực; tắt ⇒ hai ngày về trống. Kho xuất CHỈ khi «Theo từng sản phẩm» (R-02-10-30; mục «Mặc định: Kho chính» = giá trị trống).
//   • ĐƠN VỊ TÍNH theo khách sạn (R-02-10-8, A-97): danh sách nạp qua SearchUnits (không categoryData), chỉ đơn vị đang Sử dụng + đơn vị đang gắn; đổi vai trò / «Tải lại tất cả» ⇒ nạp lại (hộp Thêm bỏ đơn vị không còn trong danh sách mới); không tải được ⇒ ghi chú dưới ô.
//   • «VÀO TIỀN MẶT CỦA CA» (R-02-10-24/25): bool BẮT BUỘC chọn, KHÔNG điền sẵn — `ct-field radio` Có / Không, giá trị bool THẬT, ô khai `[null, required]` (recipe §B25 mục 6; false KHÔNG bị `required` coi là trống); ẩn ở loại Ghi công nợ. Mã tham chiếu hiện theo `paymentRefVisible`, tick sẵn.
//   • HỘP XÁC NHẬN LẦN LƯỢT (UI-02-10-6; từ chối ⇒ DỪNG, KHÔNG ghi): M7 thuế suất chưa có trong danh mục (CHỈ khi Thêm; thuế suất ở hộp Sửa chỉ đọc) → M8 Đặt cọc / Hoàn tiền không tiền mặt → M6 ngừng sử dụng khi còn tham chiếu (recipe B24, `refConfirm.inDialog`
//     với `blockedBy: activeCountOf` — còn dòng đang gán cấu hình ⇒ không mở hộp, VẪN gọi Edit để MÁY CHỦ chặn BOUND_TO_CONFIG; không đếm được ⇒ KHÔNG ghi, fail-closed). Máy chủ KHÔNG đòi cờ xác nhận — các bước này chỉ ở giao diện.
//   • XOÁ (R-02-10-36/37): nút «Xóa» CHUẨN của `g-dialog-footer` + móc lõi `[beforeDelete]="checkDelete"`: `refConfirm.deleteGate` đếm CountReferences > 0 (gồm dòng gán cấu hình) ⇒ toast «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG hộp xác nhận; = 0 ⇒ hộp «Xóa dịch vụ [Mã]?».
//   • Lỗi MÁY CHỦ theo trường (trùng Mã / Tên, miền Giá / Thuế / Phí, DISCOUNT_CONFLICT, BILL_TYPE_LOCKED, IsCash bị khoá…): BE gắn `field` ⇒ `g-dialog-footer` đặt `{ server }` lên ô; ô chữ / số / chọn / công tắc TỰ hiện dưới ô (ui/forms 1.20.0) — KHÔNG `<mat-error>` / `<p>` tay;
//     riêng `ct-select-for-api` (Loại dịch vụ · Kho xuất) nhận lỗi qua `[errorText]` (`serviceTypeError` · `warehouseError`). 403 `HOTEL_ACCESS_DENIED` do `errorInterceptor` xử lý (§B26).
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, DestroyRef, inject, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { Observable, catchError, firstValueFrom, map, of, shareReplay } from 'rxjs';
import { notBlank, rangeWithMessage } from '@core/utils/field-validators.util';
import { SelectableOptionsMemo } from '@core/utils/selectable-options-memo.util';
import { serverErrorText } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { activeCountOf, countConfirmDialogConfig } from '@ui/dialogs/count-confirm/count-confirm';
import { createCountConfirm } from '@ui/dialogs/count-confirm/count-confirm.factory';
import { DeleteGateResult } from '@ui/dialogs/dialog-footer/dialog-footer.component';
import type { ContextChange } from '@core/services/role-context.service';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';
import { UnitOption, createUnitOptionsLoader, reloadsUnitOptions, unitInOptions, unitOptionsOf } from '../../../shared/unit-options.util';
import {
  SERVICE_BILL_TYPE, SERVICE_CODE_MAX_LENGTH, SERVICE_NAME_MAX_LENGTH, SERVICE_PRICE_MAX, SERVICE_PRICE_MIN, SERVICE_RATE_MAX, SERVICE_RATE_MIN,
  ServiceCommand, ServiceCreateDefaultsDTO, ServiceDTO, ServiceTypeOptionDTO, ServiceWarehouseOptionDTO,
} from '../service.model';
import { ServiceService } from '../service.service';
import {
  TypeDependentState, formatVnNumber, applyCashChange, applyDiscountChange, applyTypeChange, boolOrNull, buildCreatePayload, buildEditPayload, cashRequired, dateOnlyToDate, isDeactivating,
  isPayment, isRevenue, natureOf, needsCashConfirm, needsTaxConfirm, numOrNull, paymentKindOf, paymentRefVisible, rateLevelOptions, rejectedRateFields, validRangeOk, warehouseAfterBillType,
} from '../service-payload.util';

/** Mục tĩnh của các nhóm nút hai lựa chọn (id bool THẬT — recipe §B25 mục 6) và của nhóm Cách ghi bill (id số). */
interface BoolOption { id: boolean; name: string; }
interface NumOption { id: number; name: string; }

@Component({
  selector: 'app-service-edit',
  templateUrl: './service-edit.component.html',
  imports: [SharedModule, CtSelectForApiComponent],
  providers: [ServiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ServiceEditComponent
  extends BaseDialogModuleComponent<ServiceDTO, ServiceCommand, ServiceService>
  implements OnInit {

  override modulePrefix = 'service';

  private readonly destroyRef = inject(DestroyRef);

  /** Bộ «đếm trước rồi xác nhận» dùng chung của lõi (recipe fe-patterns §B24): dựng ở khởi tạo trường (trong ngữ cảnh inject) để lấy MatDialog · RESPONSE_ADAPTER · GSnackbarService · TranslateService. */
  private readonly refConfirm = createCountConfirm();

  /** Bộ nhớ lọc danh mục Đơn vị tính (bỏ mục Ngừng, GIỮ mục đang gán): MỘT bộ cho MỘT ô (R-02-10-8). */
  private readonly unitMemo = new SelectableOptionsMemo<UnitOption>();

  /** Đơn vị tính của khách sạn của vai trò (danh mục theo khách sạn — A-97), nạp qua SearchUnits. */
  private units: UnitOption[] = [];

  /** Không tải được danh sách đơn vị tính ⇒ ghi chú dưới ô (giá trị đang gắn giữ nguyên). */
  unitLoadFailed = false;

  /** Nạp `units`, chỉ nhận kết quả của lượt mới nhất; hộp Thêm bỏ đơn vị đang chọn khi nó không thuộc danh sách vừa nạp (đã đổi khách sạn). */
  private readonly unitLoader = createUnitOptionsLoader(
    (done) => this.service.searchUnits().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => done(this.responseAdapter.mutation(res).ok ? unitOptionsOf(this.responseAdapter.payload<unknown>(res)) : null),
      error: () => done(null),
    }),
    (options, state) => {
      this.units = options;
      this.unitLoadFailed = state === 'failed';
      const control = this.form?.get('unitId');
      if (state === 'ready' && this.isCreate && control?.value != null && !unitInOptions(options, control.value)) control.setValue(null);
      this.cdr.markForCheck();
    },
  );

  /** Mục tĩnh của ba nhóm nút: «Vào tiền mặt của ca» và «Giá đã gồm thuế phí» (id là bool THẬT), «Cách ghi bill» (id số). Chữ trên nút tự nói nghĩa nên không cần nhãn. */
  readonly yesNoOptions: BoolOption[];
  readonly billTypeOptions: NumOption[];

  /** Hộp Sửa đổ dữ liệu vào form MỘT lần sau khi chi tiết về (không đổ dòng lưới trước rồi đổ lại ⇒ ô không nháy). */
  protected override readonly patchDtoOnce = true;

  /** Loại và Đơn vị của lượt vừa lưu — «Lưu và thêm mới» chọn lại để nhập liên tiếp nhiều dịch vụ cùng loại. */
  private keptForNext: { typeId: number | null; unitId: number | null } = { typeId: null, unitId: null };

  /** Địa chỉ gốc để ô chọn Loại dịch vụ (hộp THÊM) và Kho xuất tự gọi tìm. */
  readonly serviceTypeApiUrl: string;
  readonly warehouseApiUrl: string;

  /** Danh sách loại ĐANG Sử dụng ban đầu của ô chọn Loại (hộp THÊM; tối đa 50) — nạp MỘT lần, chia sẻ giữa ô chọn và bộ nhớ Nature theo Id. */
  typeOptions$: Observable<ServiceTypeOptionDTO[]> = of([]);

  /** Danh sách kho đang Sử dụng ban đầu của ô Kho xuất. */
  warehouseOptions$: Observable<ServiceWarehouseOptionDTO[]> = of([]);

  /** Bản chất (0 Revenue · 1 Payment · null chưa biết) và loại thanh toán (0…3) của loại đang chọn: hộp Sửa lấy từ DTO, hộp Thêm lấy từ mục loại vừa chọn. Quyết định ô nào HIỆN. */
  nature: number | null = null;
  paymentKind: number | null = null;

  /** Mức thuế đang Sử dụng của khách sạn (`id` = giá trị %) cho cảnh báo M7; null = CHƯA nạp được (bỏ qua cảnh báo). Chỉ nạp ở hộp Thêm. */
  taxLevelOptions: NumOption[] | null = null;

  /** Mức mặc định của khách sạn (GetCreateDefaults) — null khi chưa nạp / lỗi. */
  private createDefaults: ServiceCreateDefaultsDTO | null = null;

  /** Nhớ Nature / PaymentKind theo Id loại đã thấy (từ danh sách ban đầu) để hộp dựng bố cục ngay khi chọn. */
  private readonly typeCache = new Map<number, ServiceTypeOptionDTO>();

  /** Giá trị đang hiện ở Thuế suất / Phí / mã tham chiếu do MÁY điền (không phải người dùng gõ) — chỉ giá trị máy điền mới bị thay / xoá khi đổi loại (`applyTypeChange`). */
  private taxAutoFilled = false;
  private chargeAutoFilled = false;
  private refAutoFilled = false;

  /** Cờ chống vòng (recipe §B25 mục 3): true trong lúc MÁY đặt giá trị cho ô phụ thuộc (không coi là người dùng chọn). */
  private applyingDependents = false;

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; Trạng thái bật sẵn, bool bắt buộc chọn KHÔNG điền sẵn), nối các luồng theo dõi giá trị. */
  constructor(
    dialogRef: MatDialogRef<ServiceEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: ServiceCommand; dto: ServiceDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, ServiceService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.serviceTypeApiUrl = this.service.activeServiceTypeSearchUrl;
    this.warehouseApiUrl = this.service.warehouseSearchUrl;
    this.yesNoOptions = [
      { id: true, name: this.translate.instant('base.yes') },
      { id: false, name: this.translate.instant('base.no') },
    ];
    this.billTypeOptions = [
      { id: SERVICE_BILL_TYPE.Default, name: this.translate.instant('service.billTypeOption.0') },
      { id: SERVICE_BILL_TYPE.BillItems, name: this.translate.instant('service.billTypeOption.1') },
    ];
    const editing = !!data?.dto;   // hộp SỬA: Loại · Mã (dev 2026-12-09: mã không đổi sau khi tạo) · Giá · Thuế · Phí · IsNET CHỈ ĐỌC (disabled NGAY khi dựng form — `getAllControlOptions` chụp cờ `disabled` lúc dựng, fe-codegen-guide §1f)
    this.form = this.fb.group({
      id: [0],
      serviceTypeId: [{ value: null, disabled: editing }, [Validators.required]],                                                                   // R-02-10-5 · bắt buộc khi Thêm; loại CÙNG khách sạn + đang Sử dụng do máy chủ kiểm lại
      serviceTypeName: [{ value: null, disabled: true }],                                                                                           // ô Loại chỉ đọc khi Sửa (lệnh Sửa không mang loại)
      code: [{ value: null, disabled: editing }, [Validators.required, notBlank, Validators.maxLength(SERVICE_CODE_MAX_LENGTH)]],                  // R-02-10-2 · Code ≤ 50, KHÔNG luật tập ký tự; chỉ nhập khi Thêm
      name: [null, [Validators.required, notBlank, Validators.maxLength(SERVICE_NAME_MAX_LENGTH)]],                                                 // R-02-10-2 · Name ≤ 200
      unitId: [null],                                                                                                                               // R-02-10-8 · bắt buộc CÓ ĐIỀU KIỆN (Doanh thu) — xem syncRules
      status: [true],                                                                                                                               // R-02-10-35 · mặc định bật (Sử dụng)
      price: [{ value: null, disabled: editing }, [rangeWithMessage(SERVICE_PRICE_MIN, SERVICE_PRICE_MAX, 'service.priceRange')]],                  // R-02-10-9 · số nguyên đồng 0…9.999.999.999.999
      taxRate: [{ value: null, disabled: editing }, [rangeWithMessage(SERVICE_RATE_MIN, SERVICE_RATE_MAX, 'service.taxRateRange')]],               // R-02-10-10 · 0–100, ≤ 2 chữ số thập phân (ô tiền maxDecimals 2)
      serviceCharge: [{ value: null, disabled: editing }, [rangeWithMessage(SERVICE_RATE_MIN, SERVICE_RATE_MAX, 'service.serviceChargeRange')]],   // R-02-10-11
      isNET: [{ value: null, disabled: editing }],                                                                                                  // R-02-10-14 · điền sẵn bật khi Thêm Doanh thu
      billType: [SERVICE_BILL_TYPE.Default],                                                                                                        // R-02-10-19 · Mặc định
      isAllowEditPrice: [false],                                                                                                                    // R-02-10-21
      isDiscountTrans: [false],                                                                                                                     // R-02-10-22
      warehouseId: [null],                                                                                                                          // R-02-10-30 · trống = Kho chính; chỉ khi «Theo từng sản phẩm»
      validFrom: [null],                                                                                                                            // R-02-10-32 · chỉ khi Giao dịch Discount
      validTo: [null, [this.validToValidator]],                                                                                                     // R-02-10-32 · không trước `validFrom`
      isCash: [null],                                                                                                                               // R-02-10-24 · bool BẮT BUỘC chọn (CÓ ĐIỀU KIỆN), KHÔNG điền sẵn (false KHÔNG bị required coi là trống)
      requirePaymentRef: [null],                                                                                                                    // R-02-10-28 · hiện theo `paymentRefVisible`, tick sẵn
    });
    this.wireValueChanges();
  }

  /**
   * Khởi tạo form của hộp: nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT, base cập nhật `data.dto` rồi gọi hook `afterSetFormFromDto`) và đổ vào form; không có dto (Thêm mới) ⇒ giữ giá trị đầu
   * rồi nạp danh sách loại ban đầu · kho · mặc định khách sạn · mức thuế / phí (`initCreateMode`). Hộp Sửa KHÔNG gọi GetCreateDefaults / SearchTaxLevels / SearchChargeLevels.
   */
  ngOnInit() {
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      ServiceCommand,
    );
    // `patchDtoOnce` chưa đổ form khi còn chờ chi tiết, nhưng dòng lưới đã đủ dữ kiện chọn KHỐI HIỆN ⇒ dựng bố cục ngay lúc mở (thân hộp đang ẩn), hộp không nở thêm khi chi tiết về.
    if (this.dtoPending) this.shapeFromRow();
    this.unitLoader.load();
    this.warehouseOptions$ = this.service.searchWarehouses('').pipe(
      map((res) => this.listOf<ServiceWarehouseOptionDTO>(res)),
      catchError(() => of([] as ServiceWarehouseOptionDTO[])),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    if (this.isCreate) this.initCreateMode();
  }

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (A-140 C7 / A-142, lessons #25 — khuôn floor-edit) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh ghi / xoá nào nữa (bản ghi và mọi số đếm thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('service.hotelChanged'));
  }

  /** Xoá CHUẨN (gọi Delete của dịch vụ HTTP) nhưng chặn khi khách sạn đã đổi trong lúc hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  /**
   * Ngữ cảnh đổi khi hộp đang mở: đơn vị khác lúc mở ⇒ bật `hotelChanged` (chặn Lưu / Xoá); `account` hoặc «Tải lại tất cả» ⇒ nạp lại đơn vị tính
   * (không nằm trong categoryData nên lớp nền không tự thay); máy chủ kiểm lại khi lưu.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
    if (!reloadsUnitOptions(change)) return;
    this.unitLoader.reset();
    this.unitLoader.load();
  }

  /** Hộp đang THÊM MỚI (không có bản ghi): hiện ô chọn Loại, điền sẵn Thuế / Phí / IsNET theo loại. Hộp Sửa: Loại · Giá · Thuế · Phí chỉ đọc. */
  get isCreate(): boolean {
    return !this.data?.dto;
  }

  /** Id dịch vụ đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  // ── BỐ CỤC THEO BẢN CHẤT (recipe §B25 mục 1) ────────────────────────────────

  /** Loại đang chọn là Doanh thu? Quyết định HIỆN nhóm «Giá, thuế, phí» + «Cách ghi giao dịch» + ô Đơn vị (R-02-10-7). */
  get isRevenue(): boolean { return isRevenue(this.nature); }

  /** Loại đang chọn là Thanh toán? Quyết định HIỆN nhóm «Thanh toán». */
  get isPayment(): boolean { return isPayment(this.nature); }

  /** Ô «Vào tiền mặt của ca» hiện (loại Thanh toán 0 · 1 · 2; ẩn ở Ghi công nợ — R-02-10-25). */
  get showCash(): boolean { return cashRequired(this.nature, this.paymentKind); }

  /** Ô «Bắt buộc mã tham chiếu thanh toán» hiện (Thanh toán không tiền mặt, hoặc Ghi công nợ ngay từ đầu — R-02-10-28/29). */
  get showPaymentRef(): boolean { return paymentRefVisible(this.nature, this.paymentKind, this.form.get('isCash')?.value); }

  /** Ô «Kho xuất khi bán» hiện chỉ khi Doanh thu VÀ Cách ghi bill = «Theo từng sản phẩm» (R-02-10-30). */
  get showWarehouse(): boolean { return this.isRevenue && numOrNull(this.form.get('billType')?.value) === SERVICE_BILL_TYPE.BillItems; }

  /** Hai ô ngày hiệu lực hiện chỉ khi Doanh thu VÀ bật Giao dịch Discount (R-02-10-32). */
  get showValidity(): boolean { return this.isRevenue && this.form.get('isDiscountTrans')?.value === true; }

  /** Đã có loại để dựng bố cục chưa (hộp Sửa luôn có; hộp Thêm cần chọn loại trước) — chưa có ⇒ hiện lời nhắc «Chọn loại dịch vụ để nhập tiếp». */
  get hasType(): boolean { return this.nature !== null; }

  /** Danh sách Đơn vị tính cho ô chọn: chỉ đơn vị đang Sử dụng + đơn vị đang gán cho dịch vụ khi Sửa (R-02-10-8; `SelectableOptionsMemo` trả CÙNG mảng khi đầu vào không đổi). */
  get unitOptions(): UnitOption[] {
    return this.unitMemo.get(this.units, numOrNull(this.form?.get('unitId')?.value) ?? this.data?.dto?.unitId ?? null);
  }

  // ── NỐI LUỒNG THEO DÕI GIÁ TRỊ (recipe §B25 mục 3: chỉ phản ứng khi NGƯỜI DÙNG đổi) ──────────────────────────

  /**
   * Nối các `valueChanges` của form (ở hàm dựng): Thuế / Phí gõ tay ⇒ bỏ cờ máy điền; Giao dịch Discount · Cách ghi bill · Vào tiền mặt ⇒ luật phụ thuộc;
   * Ngày từ đổi ⇒ kiểm lại Ngày đến. Mọi phản ứng BỎ QUA khi `applyingDependents` (chính máy đang đặt giá trị) hoặc khi ô CHƯA `dirty` (nạp dữ liệu từ DTO bằng patchValue không phải người dùng đổi).
   */
  private wireValueChanges(): void {
    const sub = <T>(name: string, fn: (v: T) => void) => this.form.get(name)?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((v) => fn(v as T));
    sub('taxRate', () => { if (!this.applyingDependents) this.taxAutoFilled = false; });
    sub('serviceCharge', () => { if (!this.applyingDependents) this.chargeAutoFilled = false; });
    sub('requirePaymentRef', () => { if (!this.applyingDependents) this.refAutoFilled = false; });
    sub<boolean>('isDiscountTrans', (v) => this.onDiscountChanged(v === true));
    sub<number | null>('billType', (v) => this.onBillTypeChanged(v));
    sub<boolean | null>('isCash', (v) => this.onCashChanged(v));
    sub('validFrom', () => this.form.get('validTo')?.updateValueAndValidity({ emitEvent: false }));
  }

  /**
   * Bắt buộc `validTo` không trước `validFrom` (R-02-10-32; máy chủ kiểm lại): lỗi mang `messageKey` ⇒ ô ngày TỰ hiện câu dưới ô. Chạy lại khi `validFrom` đổi (`wireValueChanges`).
   * Tham số: `control` ô Ngày đến. Trả về: null khi hợp lệ hoặc thiếu một ngày; ngược lại lỗi `validRange`.
   */
  private validToValidator = (control: AbstractControl): ValidationErrors | null => {
    const from = control.parent?.get('validFrom')?.value;
    return validRangeOk(from, control.value) ? null : { validRange: { messageKey: 'service.validToBeforeFrom', params: {} } };
  };

  /**
   * Người dùng bật / tắt Giao dịch Discount (R-02-10-22): áp `applyDiscountChange` lên Cách ghi bill · Giá · hai ngày rồi khoá / mở ô Cách ghi bill (và ô Giá khi THÊM). Bỏ qua khi máy đang đặt giá trị hoặc ô chưa `dirty`
   * (nạp từ DTO — bản ghi đã lưu giữ nguyên). Tác dụng phụ: sửa Cách ghi bill / Giá / ngày hiệu lực; đổi trạng thái khoá.
   */
  private onDiscountChanged(on: boolean): void {
    if (this.applyingDependents || !this.form.get('isDiscountTrans')?.dirty) return;
    const next = applyDiscountChange<Date | string>(on, {
      billType: numOrNull(this.form.get('billType')?.value), price: numOrNull(this.form.get('price')?.value),
      validFrom: this.form.get('validFrom')?.value ?? null, validTo: this.form.get('validTo')?.value ?? null,
    }, this.isCreate);
    this.setValuesQuietly({ billType: next.billType, price: next.price, validFrom: next.validFrom, validTo: next.validTo });
    this.setValuesQuietly({ warehouseId: warehouseAfterBillType(next.billType, this.form.get('warehouseId')?.value) });
    this.syncLocks();
    this.cdr.markForCheck();
  }

  /** Người dùng đổi Cách ghi bill: về «Mặc định» ⇒ Kho xuất về trống (R-02-10-30; `warehouseAfterBillType`). Bỏ qua khi máy đang đặt giá trị hoặc ô chưa `dirty` (nạp từ DTO). Tham số: `value` Cách ghi bill mới. */
  private onBillTypeChanged(value: number | null): void {
    if (this.applyingDependents || !this.form.get('billType')?.dirty) return;
    this.setValuesQuietly({ warehouseId: warehouseAfterBillType(value, this.form.get('warehouseId')?.value) });
    this.cdr.markForCheck();
  }

  /**
   * Người dùng đổi «Vào tiền mặt của ca»: áp `applyCashChange` lên ô mã tham chiếu (hiện + tick sẵn khi đủ điều kiện; ẩn ⇒ về trống) — R-02-10-28. Bỏ qua khi máy đang đặt giá trị hoặc ô chưa `dirty` (nạp từ DTO).
   * Tham số: `isCash` giá trị mới. Tác dụng phụ: sửa `requirePaymentRef`, cờ `refAutoFilled`.
   */
  private onCashChanged(isCash: boolean | null): void {
    if (this.applyingDependents || !this.form.get('isCash')?.dirty) return;
    const next = applyCashChange(this.nature, this.paymentKind, isCash, { requirePaymentRef: boolOrNull(this.form.get('requirePaymentRef')?.value), refAutoFilled: this.refAutoFilled });
    this.setValuesQuietly({ requirePaymentRef: next.requirePaymentRef });
    this.refAutoFilled = next.refAutoFilled;
    this.cdr.markForCheck();
  }

  /**
   * Đặt giá trị cho nhiều ô khi MÁY điền (không phải người dùng): bọc trong `applyingDependents` + `emitEvent: false` để KHÔNG kích luật phụ thuộc và KHÔNG đánh dấu `dirty`. Tham số: `values` map tên ô → giá trị.
   */
  private setValuesQuietly(values: Record<string, unknown>): void {
    this.applyingDependents = true;
    try {
      for (const [name, v] of Object.entries(values)) this.form.get(name)?.setValue(v, { emitEvent: false });
    } finally {
      this.applyingDependents = false;
    }
  }

  // ── LOẠI DỊCH VỤ + NẠP DANH SÁCH (chỉ hộp Thêm) ─────────────────────────────

  /**
   * Chuẩn bị riêng cho hộp THÊM: nạp danh sách loại ĐANG Sử dụng ban đầu (SearchServiceTypes `activeOnly`, MỘT lần, chia sẻ) và nhớ Nature / PaymentKind theo Id; nạp mặc định khách sạn (GetCreateDefaults — điền sẵn Thuế / Phí khi đã chọn Doanh thu)
   * và danh mục mức thuế (cho cảnh báo M7). Lỗi mạng / HTTP đã được interceptor chung báo ⇒ nuốt tại đây (KHÔNG chặn mở hộp); danh mục lỗi ⇒ null (M7 bỏ qua).
   */
  private initCreateMode(): void {
    this.typeOptions$ = this.service.searchServiceTypes('', true).pipe(
      map((res) => this.listOf<ServiceTypeOptionDTO>(res)),
      catchError(() => of([] as ServiceTypeOptionDTO[])),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    this.typeOptions$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((list) => list.forEach((t) => this.typeCache.set(t.id, t)));
    this.isProcess.initData = true;   // chân hộp phủ «Loading» + khoá Lưu cho tới khi mức mặc định về
    this.service.getCreateDefaults().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        this.createDefaults = this.responseAdapter.mutation(res).ok ? (this.responseAdapter.payload<ServiceCreateDefaultsDTO | null>(res) ?? null) : null;
        this.isProcess.initData = false;
        if (this.nature !== null) this.applyTypeDependents();
        this.cdr.markForCheck();
      },
      error: () => { this.createDefaults = null; this.isProcess.initData = false; this.cdr.markForCheck(); },
    });
    this.service.searchTaxLevels().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        this.taxLevelOptions = this.responseAdapter.mutation(res).ok ? rateLevelOptions(this.responseAdapter.payload<unknown>(res)) : null;
        this.cdr.markForCheck();
      },
      error: () => { this.taxLevelOptions = null; },
    });
  }

  /**
   * Móc của lõi sau «Lưu và thêm mới» (chỉ Thêm): form về giá trị lúc mở nhưng trạng thái NGOÀI form còn của lượt trước (Bản chất / loại thanh toán đã nhớ, ba cờ «máy điền», luật bắt buộc, khoá ô) ⇒ đặt về «chưa chọn Loại»
   * (`useType(null)`), rồi CHỌN LẠI Loại và Đơn vị vừa dùng (`keptForNext`) để nhập tiếp dịch vụ cùng loại: Thuế / Phí điền lại mức mặc định, các ô còn lại trống. Giá trị chọn lại không đánh dấu `dirty` ⇒ đóng hộp ngay không bị hỏi bỏ thay đổi.
   */
  afterResetForNext(): void {
    if (!this.isCreate) return;
    this.taxAutoFilled = false;
    this.chargeAutoFilled = false;
    this.refAutoFilled = false;
    this.useType(null);
    const { typeId, unitId } = this.keptForNext;
    if (typeId !== null) {
      this.setValuesQuietly({ serviceTypeId: typeId });
      this.useType(typeId);
      if (this.isRevenue && unitId !== null && unitInOptions(this.units, unitId)) this.setValuesQuietly({ unitId });
    }
    this.cdr.markForCheck();
  }

  /** Lấy mảng `data` của một phong bì ĐỌC thành công; phong bì lỗi / dữ liệu lạ ⇒ mảng rỗng. Tham số: `res` phong bì. Trả về: mảng kiểu `T`. */
  private listOf<T>(res: unknown): T[] {
    const payload = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<unknown>(res) : null;
    return Array.isArray(payload) ? (payload as T[]) : [];
  }

  /**
   * Người dùng chọn / xoá một Loại dịch vụ ở ô chọn (hộp THÊM): ghi Id vào ô `serviceTypeId` (xoá ⇒ null) + đánh dấu đã sửa / đã chạm (để hiện «bắt buộc» và lỗi máy chủ); tra Nature / PaymentKind của loại trong bộ nhớ
   * (`typeCache`) rồi áp luật phụ thuộc (`applyTypeDependents`). Loại chưa có trong bộ nhớ (hộp tìm trả mục ngoài danh sách đầu) ⇒ tải lại danh sách loại MỘT lần để tra; vẫn không thấy ⇒ Bản chất chưa biết (các nhóm ẩn, máy chủ vẫn kiểm).
   * Tham số: `value` giá trị ô chọn phát ra (Id số, '' khi xoá).
   */
  onTypePicked(value: unknown): void {
    const ctrl = this.form.get('serviceTypeId');
    if (!ctrl) return;
    const id = numOrNull(value);
    ctrl.setValue(id !== null && id > 0 ? id : null);
    ctrl.markAsDirty();
    ctrl.markAsTouched();
    this.useType(id !== null && id > 0 ? id : null);
    if (id !== null && id > 0 && !this.typeCache.has(id)) {
      this.service.searchServiceTypes('', true).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: (res) => {
          this.listOf<ServiceTypeOptionDTO>(res).forEach((t) => this.typeCache.set(t.id, t));
          if (numOrNull(this.form.get('serviceTypeId')?.value) === id) { this.useType(id); this.cdr.markForCheck(); }
        },
        error: () => { /* interceptor đã báo; Bản chất giữ chưa biết */ },
      });
    }
    this.cdr.markForCheck();
  }

  /** Đặt Bản chất / loại thanh toán theo loại có Id `id` (null / chưa có trong bộ nhớ ⇒ chưa biết) rồi áp luật phụ thuộc. Tham số: `id` Id loại hoặc null. */
  private useType(id: number | null): void {
    const t = id === null ? undefined : this.typeCache.get(id);
    this.nature = natureOf(t?.nature);
    this.paymentKind = paymentKindOf(t?.paymentKind);
    this.applyTypeDependents();
  }

  /**
   * Áp `applyTypeChange` lên các ô phụ thuộc theo loại hiện tại (Thuế / Phí điền sẵn mặc định khách sạn chỉ khi ô trống hoặc do máy điền, IsNET bật sẵn, «Vào tiền mặt» về chưa chọn, mã tham chiếu theo loại) rồi đặt lại luật
   * bắt buộc + khoá (`syncRules` / `syncLocks`). Tác dụng phụ: ghi Thuế · Phí · IsNET · Vào tiền mặt · mã tham chiếu của form; cập nhật cờ máy điền.
   */
  private applyTypeDependents(): void {
    const prev: TypeDependentState = {
      taxRate: numOrNull(this.form.get('taxRate')?.value), serviceCharge: numOrNull(this.form.get('serviceCharge')?.value),
      isNET: boolOrNull(this.form.get('isNET')?.value), isCash: boolOrNull(this.form.get('isCash')?.value), requirePaymentRef: boolOrNull(this.form.get('requirePaymentRef')?.value),
      taxAutoFilled: this.taxAutoFilled, chargeAutoFilled: this.chargeAutoFilled, refAutoFilled: this.refAutoFilled,
    };
    const next = applyTypeChange(this.nature, this.paymentKind, prev, this.createDefaults);
    const values: Record<string, unknown> = { taxRate: next.taxRate, serviceCharge: next.serviceCharge, isNET: next.isNET, isCash: next.isCash, requirePaymentRef: next.requirePaymentRef };
    // Ô đang giữ chuỗi bị từ chối không phải ô trống: không ghi mức mặc định đè lên chữ người dùng gõ.
    const kept = rejectedRateFields(this.nature, { taxRate: this.form.get('taxRate')?.errors, serviceCharge: this.form.get('serviceCharge')?.errors });
    for (const name of kept) delete values[name];
    this.setValuesQuietly(values);
    this.taxAutoFilled = next.taxAutoFilled && !kept.includes('taxRate');
    this.chargeAutoFilled = next.chargeAutoFilled && !kept.includes('serviceCharge');
    this.refAutoFilled = next.refAutoFilled;
    this.syncRules();
    this.syncLocks();
  }

  /** Đặt trước các ô quyết định khối nào hiện (Cách ghi bill · Discount, rồi Bản chất… qua `afterSetFormFromDto`) theo DÒNG LƯỚI; chi tiết về sẽ đổ đè toàn bộ. */
  private shapeFromRow(): void {
    const row = this.data.dto;
    this.setValuesQuietly({ billType: row.billType, isDiscountTrans: row.isDiscountTrans });
    this.afterSetFormFromDto();
  }

  // ── LUẬT BẮT BUỘC / KHOÁ THEO BẢN CHẤT ──────────────────────────────────────

  /**
   * Hook của lớp nền (gọi SAU mỗi lần đổ dữ liệu vào form: lúc mở bằng dòng lưới rồi lúc GetById về): hộp SỬA lấy Bản chất / loại thanh toán từ DTO, đổi ngày hiệu lực chuỗi `yyyy-MM-dd` thành `Date` cho ô ngày,
   * đặt «Vào tiền mặt» / mã tham chiếu CHỈ khi ô hiện (loại khác ⇒ null — không để giá trị false của DTO làm ô «bắt buộc chọn» trông như đã chọn), rồi đặt lại luật bắt buộc + khoá theo giá trị ĐÃ LƯU.
   */
  afterSetFormFromDto(): void {
    const dto = this.data?.dto;
    if (!dto) return;
    this.nature = natureOf(dto.nature);
    this.paymentKind = paymentKindOf(dto.paymentKind);
    this.setValuesQuietly({
      validFrom: dateOnlyToDate(dto.validFrom),
      validTo: dateOnlyToDate(dto.validTo),
      isCash: cashRequired(this.nature, this.paymentKind) ? boolOrNull(dto.isCash) : null,
      requirePaymentRef: paymentRefVisible(this.nature, this.paymentKind, dto.isCash) ? boolOrNull(dto.requirePaymentRef) : null,
    });
    this.syncRules();
    this.syncLocks();
  }

  /**
   * Đặt luật BẮT BUỘC CÓ ĐIỀU KIỆN theo Bản chất (recipe §B25 mục 4): Đơn vị · Cách ghi bill (Doanh thu); Giá · Thuế · Phí (Doanh thu, hộp Thêm — hộp Sửa chỉ đọc); «Vào tiền mặt» (Thanh toán 0 · 1 · 2). Ô ẩn mà còn `required`
   * làm form invalid vô hình ⇒ luôn GỠ khi ẩn. Chỉ đổi validator khi trạng thái thật sự đổi; dấu * của ô đọc `controlOptions` lúc dựng nên dựng lại bằng `updateControlOptionsValueByName`.
   */
  private syncRules(): void {
    this.setRequired('unitId', this.isRevenue);
    this.setRequired('billType', this.isRevenue);
    this.setRequired('price', this.isRevenue && this.isCreate);
    this.setRequired('taxRate', this.isRevenue && this.isCreate);
    this.setRequired('serviceCharge', this.isRevenue && this.isCreate);
    this.setRequired('isCash', this.showCash);
  }

  /** Thêm / gỡ `Validators.required` của MỘT ô cho khớp `required` (không làm gì nếu đã đúng) rồi kiểm lại ô và dựng lại `controlOptions` của ô (dấu *). Tham số: `name` tên ô; `required` có bắt buộc không. */
  private setRequired(name: string, required: boolean): void {
    const control = this.form.get(name);
    if (!control || required === control.hasValidator(Validators.required)) return;
    if (required) control.addValidators(Validators.required);
    else control.removeValidators(Validators.required);
    control.updateValueAndValidity({ emitEvent: false });
    this.updateControlOptionsValueByName(name);
  }

  /**
   * Khoá ô theo cờ Giao dịch Discount (R-02-10-22): bật ⇒ Cách ghi bill khoá (giá trị 0); khi THÊM Giá cũng khoá (về 0). Hộp SỬA: Giá chỉ đọc sẵn (KHÔNG mở khoá). Dựng lại `controlOptions` của ô đổi trạng thái khoá
   * (`ct-field` mở khoá lại theo ảnh chụp cũ nếu không dựng lại — recipe §B25 bẫy 3).
   */
  private syncLocks(): void {
    const discount = this.isRevenue && this.form.get('isDiscountTrans')?.value === true;
    this.setDisabled('billType', discount);
    if (this.isCreate) this.setDisabled('price', discount);
  }

  /** Khoá / mở MỘT ô cho khớp `disabled` (không làm gì nếu đã đúng) và dựng lại `controlOptions` của ô. Tham số: `name` tên ô; `disabled` cần khoá không. */
  private setDisabled(name: string, disabled: boolean): void {
    const control = this.form.get(name);
    if (!control || control.disabled === disabled) return;
    if (disabled) control.disable({ emitEvent: false });
    else control.enable({ emitEvent: false });
    this.updateControlOptionsValueByName(name);
  }

  // ── LỖI DƯỚI Ô CHỌN THEO API ────────────────────────────────────────────────

  /**
   * Câu lỗi hiện dưới ô chọn Loại dịch vụ (`ct-select-for-api` KHÔNG phải CVA ⇒ phải truyền `[errorText]`): lỗi MÁY CHỦ đã đặt lên ô `serviceTypeId` (khoá `server`: «Loại dịch vụ không tồn tại», PARENT_INACTIVE) hoặc «bắt buộc» sau
   * khi chạm ô; '' khi hợp lệ. Lỗi máy chủ tự mất khi người dùng chọn lại loại (`onTypePicked` đặt lại giá trị).
   */
  get serviceTypeError(): string {
    const ctrl = this.form.get('serviceTypeId');
    const server = serverErrorText(ctrl);
    if (server) return server;
    return ctrl?.touched && ctrl.errors?.['required'] ? this.translate.instant('validate.required') : '';
  }

  /** Câu lỗi MÁY CHỦ hiện dưới ô Kho xuất (kho khác khách sạn / đã ngừng — khoá `server` của `warehouseId`); '' khi không có. */
  get warehouseError(): string {
    return serverErrorText(this.form.get('warehouseId')) ?? '';
  }

  /** Người dùng chọn / xoá Kho xuất ở ô chọn: ghi Id vào ô `warehouseId` ('' = «Mặc định: Kho chính» ⇒ null) + đánh dấu đã sửa. Tham số: `value` giá trị ô chọn phát ra. */
  onWarehousePicked(value: unknown): void {
    const ctrl = this.form.get('warehouseId');
    if (!ctrl) return;
    const id = numOrNull(value);
    ctrl.setValue(id !== null && id > 0 ? id : null);
    ctrl.markAsDirty();
    ctrl.markAsTouched();
    this.cdr.markForCheck();
  }

  /**
   * Móc của luồng lưu của `g-dialog-footer` (`[jumpToInvalid]`): bấm Lưu khi form còn ô lỗi ⇒ lõi `markAllAsTouched()`, gọi móc này, CHỜ MỘT KHUNG HÌNH rồi mới tìm ô `.ng-invalid` đầu tiên. Ô chọn Loại dịch vụ (`ct-select-for-api`)
   * chỉ mang lớp `ng-invalid` khi nhận `[errorText]` ở lần vẽ kế ⇒ móc ép vẽ lại hộp NGAY để lần tìm sau khung hình thấy ô này. Tác dụng phụ: `detectChanges()` của hộp.
   */
  beforeFocusInvalid(): void {
    this.cdr.detectChanges();
  }

  // ── LƯU (Create / Edit) + M7 · M8 · M6 ──────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ và đã có loại ⇒ `saveService`. Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có). Trả về Promise phong bì để footer toast + đóng
   * (lỗi trùng Mã / Tên, miền, khoá thuộc tính… mang `field` ⇒ footer đặt lỗi lên đúng ô, không toast, giữ hộp), hoặc `null` khi người dùng Từ chối một hộp xác nhận — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    this.keptForNext = { typeId: numOrNull(this.form.get('serviceTypeId')?.value), unitId: numOrNull(this.form.get('unitId')?.value) };
    return this.saveService(isEdit);
  };

  /**
   * Ghi dịch vụ. Thân dựng bằng hàm thuần (`buildCreatePayload` / `buildEditPayload` — Sửa KHÔNG loại · giá · thuế · phí · IsNET). Các hộp xác nhận hiện LẦN LƯỢT, từ chối ⇒ DỪNG (trả null, không ghi, giữ hộp):
   * M7 thuế suất chưa có trong danh mục (CHỈ khi Thêm Doanh thu) → M8 Đặt cọc / Hoàn tiền không tiền mặt (Thêm, hoặc Sửa đổi từ Có sang Không) → M6 Ngừng sử dụng khi còn tham chiếu (`refConfirm.inDialog`; còn dòng đang gán cấu hình ⇒ không hỏi,
   * vẫn gọi Edit để máy chủ chặn thật BOUND_TO_CONFIG; không đếm được ⇒ trả phong bì lỗi, KHÔNG ghi). Trả NGUYÊN phong bì cho footer. Tham số: `isEdit`. Tác dụng phụ: gọi CountReferences (khi ngừng sử dụng), Create / Edit; có thể mở hộp xác nhận.
   */
  private async saveService(isEdit: boolean): Promise<any> {
    const raw = this.form.getRawValue();
    if (!this.hasType) return this.errorResult(this.translate.instant('service.pickTypeFirst'));
    if (!isEdit && isRevenue(this.nature) && needsTaxConfirm(raw.taxRate, this.taxLevelOptions)) {
      const ok = await this.confirmBox('service.confirm.taxRate', { rate: formatVnNumber(raw.taxRate) }, 'warn');
      if (!ok) return null;   // Từ chối M7 ⇒ không ghi (R-02-10-13)
    }
    const previousCash = isEdit ? boolOrNull(this.data?.dto?.isCash) : null;
    if (needsCashConfirm(this.nature, this.paymentKind, raw.isCash, previousCash)) {
      const ok = await this.confirmBox('service.confirm.cash', {}, 'warn');
      if (!ok) return null;   // Từ chối M8 ⇒ không ghi (R-02-10-27)
    }
    if (isEdit) {
      const payload = buildEditPayload(raw, this.recordId, this.nature, this.paymentKind);
      if (isDeactivating(this.data?.dto?.status, payload.status)) {
        const gate = await this.refConfirm.inDialog({
          countApi: () => this.service.countReferences(this.recordId),
          i18nPrefix: 'service.confirm.deactivate',
          titleParams: { name: this.data?.dto?.name ?? payload.name },
          blockedBy: activeCountOf,
          lineParams: (row) => ({ table: this.referenceTableLabel(row.tableName ?? ''), n: row.count }),
        });
        if (gate.outcome === 'failed') return this.errorResult(gate.message);   // không đếm được ⇒ KHÔNG ghi (fail-closed), footer toast câu của BE
        if (gate.outcome === 'cancelled' && !gate.blocked) return null;         // Từ chối M6 ⇒ không ghi, giữ hộp (R-02-10-35)
        // `gate.blocked` > 0 ⇒ còn dòng đang gán cấu hình: xác nhận cũng vô ích nên không hỏi — nhưng vẫn gọi Edit để MÁY CHỦ trả câu BOUND_TO_CONFIG; số đếm chỉ là gợi ý giao diện.
      }
      if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc hỏi M7 / M8 / M6 ⇒ không gửi (lessons #25)
      const res = await firstValueFrom(this.service.edit(withEditStamp(payload, this.data?.dto) as unknown as ServiceCommand));   // A-142: lệnh Sửa mang mốc khoá lạc quan
      return isStaleReply(this.responseAdapter.mutation(res)) ? this.reloadAfterStale(res) : res;
    }
    if (this.hotelChanged) return this.hotelChangedResult();
    return firstValueFrom(this.service.create(buildCreatePayload(raw, this.nature, this.paymentKind) as unknown as ServiceCommand));
  }

  /**
   * ERR-STATE của khoá lạc quan (A-140 C2 / A-142): bản ghi đã bị người khác đổi / đổi giá / ghi hàng loạt / xoá sau lúc mở hộp ⇒ toast câu của máy chủ («… hãy tải lại rồi làm lại»), NẠP LẠI bản ghi mới nhất
   * (GetById — mốc mới vào `data.dto`, form đổ lại) và trả null (footer không toast «đã lưu», không đóng). Tham số: `res` phong bì của lệnh ghi. Tác dụng phụ: GET GetById.
   */
  private async reloadAfterStale(res: unknown): Promise<null> {
    this.gSnack.warn({ title: this.responseAdapter.mutation(res).message ?? '' });
    await this.reloadDetailAfterCreate();   // «nạp lại chi tiết đúng như hộp Sửa» của lõi (detailApi + lastCallback)
    this.cdr.markForCheck();
    return null;
  }

  /**
   * Mở MỘT hộp xác nhận (cảnh báo mềm) và chờ kết quả: chữ lấy từ khoá i18n `<prefix>.title | message | ok | cancel`; Từ chối / đóng ⇒ false. Dùng cấu hình hộp chuẩn của lõi (`disableClose`, `dialog-md`).
   * Tham số: `prefix` tiền tố khoá; `params` tham số nội suy; `variant` kiểu hộp. Trả về: true khi người dùng Xác nhận.
   */
  private async confirmBox(prefix: string, params: Record<string, unknown>, variant: 'warn' | 'primary'): Promise<boolean> {
    const t = (suffix: string) => this.translate.instant(`${prefix}.${suffix}`, params);
    const result = await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, {
      ...countConfirmDialogConfig(),
      data: { title: t('title'), message: t('message'), variant, okLabel: t('ok'), cancelLabel: t('cancel') },
    }).afterClosed());
    return result === true;
  }

  // ── XOÁ ─────────────────────────────────────────────────────────────────────

  /**
   * Móc KIỂM TRƯỚC của `g-dialog-footer` (`[beforeDelete]`): `refConfirm.deleteGate` đếm tham chiếu TRƯỚC khi hỏi xác nhận xoá (R-02-10-37). Còn tham chiếu (giao dịch · phiếu thu đối tác · gán cấu hình) ⇒ `{ ok: false, message }` — footer toast
   * «Không thể xóa vì đã có N bản ghi khác sử dụng», KHÔNG mở hộp xác nhận, KHÔNG xoá; không còn ⇒ `{ ok: true }` ⇒ hộp xác nhận chuẩn rồi `deleteApi` chuẩn. Không đếm được ⇒ chặn kèm câu của BE (fail-closed). Chưa có Id (Thêm mới) ⇒ chặn.
   */
  checkDelete = async (): Promise<DeleteGateResult> => {
    const id = this.recordId;
    if (!id) return { ok: false };
    if (this.hotelChanged) return { ok: false, message: this.hotelChangedResult().message };
    return this.refConfirm.deleteGate({ countApi: () => this.service.countReferences(id), blockedKey: 'service.deleteBlocked' });
  };

  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer: nêu Mã dịch vụ đang sửa + lời nhắc «chưa có giao dịch hay cấu hình nào; xoá xong mã và tên dùng lại được». */
  get deleteConfirmMessage(): string {
    return this.translate.instant('service.confirm.delete.message', { code: this.data?.dto?.code ?? this.form.get('code')?.value ?? '' });
  }

  /** Nhãn hiển thị của một bảng tham chiếu: tra khoá `service.refTable.<tableName>` (Transaction → «Giao dịch» …); chưa có khoá thì hiện nguyên tên bảng BE trả. Tham số: `tableName`. */
  private referenceTableLabel(tableName: string): string {
    const key = `service.refTable.${tableName}`;
    const label = this.translate.instant(key);
    return label && label !== key ? label : tableName;
  }
}
