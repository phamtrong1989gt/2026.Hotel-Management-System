// edit/hotel-service-binding-edit.component.ts — G2 «Hộp Gán / Đổi dịch vụ» (screens.yaml HotelServiceBindingForm, form-dialog dual, dialog-md, DÙNG CHUNG cho Gán và Đổi — api SaveBinding). Gen bởi fe-developer (extends BaseDialogModuleComponent).
// Hai ô: Khách sạn (CHỌN SẴN theo ô lọc của màn và KHOÁ — dev 2026-11-22: «chọn hotel ở list, ấn thêm mới thì chọn sẵn hotel ấy và select disable đi») · Dịch vụ* (ô chọn TÌM THEO API, SearchEligibleServices — chỉ dịch vụ thoả R-02-12-10 cho mã này;
// khi Đổi nạp sẵn dịch vụ đang gán). Dưới ô là khối CHỈ ĐỌC Giá · Thuế suất · Phí dịch vụ · Giá đã gồm thuế phí của dịch vụ đang chọn (R-02-12-13, UI-02-12-2) + ghi chú «muốn đổi, dùng nút Đổi giá, thuế, phí ở màn Dịch vụ».
//   • KHÁCH SẠN: `hotelId` chỉ là LỰA CHỌN gửi lên (A-88) — máy chủ kiểm thuộc tập được phép, khác ⇒ 403 `HOTEL_ACCESS_DENIED` do `errorInterceptor` xử lý (§B26). Ô là `ct-field type="select"` DISABLED NGAY khi dựng form (`getAllControlOptions` chụp cờ lúc dựng, §1f)
//     với MỘT mục (khách sạn đang chọn) — «select disabled» đúng chữ dev; khoá `readonlyWhenEdit` của spec áp cho CẢ Gán và Đổi.
//   • DỊCH VỤ: `ct-select-for-api` DÙNG THẲNG (`ct-field type="select-api"` không nối `[errorText]` — fe-patterns §B27 mục 2): lỗi «bắt buộc» + lỗi MÁY CHỦ (REQUIRED · SERVICE_NOT_ELIGIBLE · SERVICE_BILL_ITEMS · SERVICE_DISCOUNT · SERVICE_ISNET_REQUIRED · SERVICE_ALREADY_BOUND — gắn khoá `serviceId`)
//     hiện dưới ô qua `serviceError`, GIỮ hộp; danh sách ban đầu `eligible$` (≤ 50 mục theo Mã, nạp MỘT lần) nuôi cả khối xem trước. Danh sách rỗng ⇒ g-note «Chưa có dịch vụ phù hợp» kèm điều kiện.
//   • KHÔNG `GetById` (dòng không có `id`): `detailApi()` trả rỗng — dòng của lưới đã đủ dữ liệu. Không nút Xóa (Bỏ gán là nút dòng + hộp xác nhận ở màn danh sách).
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { EMPTY, Observable, catchError, firstValueFrom, map, of, shareReplay } from 'rxjs';
import { serverErrorText } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { EligibleServiceOptionDTO, HotelServiceBindingCommand, HotelServiceBindingDTO } from '../hotel-service-binding.model';
import { HotelServiceBindingService } from '../hotel-service-binding.service';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { ServicePreview, buildSavePayload, noEligibleKey, dialogShouldLock, eligibleOptionsOf, expectedServiceIdOf, formatPercent, hotelIdOrNull, isStaleBindingReply, numOrNull, previewOf } from '../hotel-service-binding.util';

@Component({
  selector: 'app-hotel-service-binding-edit',
  templateUrl: './hotel-service-binding-edit.component.html',
  imports: [SharedModule, CtSelectForApiComponent],
  providers: [HotelServiceBindingService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class HotelServiceBindingEditComponent
  extends BaseDialogModuleComponent<HotelServiceBindingDTO, HotelServiceBindingCommand, HotelServiceBindingService>
  implements OnInit {

  override modulePrefix = 'hotel-service-binding';

  /** Mã cấu hình đang Gán / Đổi (từ dòng của lưới). */
  readonly bindingCode: string;

  /** Khoá câu «Chưa có dịch vụ phù hợp» theo mã của dòng (DEPOSIT có luật dịch vụ riêng — R-02-12-20). */
  get noEligibleKey(): string { return noEligibleKey(this.bindingCode); }

  /** Địa chỉ gốc để ô Dịch vụ tự gọi tìm: dịch vụ ĐỦ ĐIỀU KIỆN cho mã này của khách sạn đang chọn. */
  readonly serviceApiUrl: string;

  /** Mục duy nhất của ô Khách sạn khoá (khách sạn đang chọn ở ô lọc của màn). */
  readonly hotelChoices: { id: number; name: string }[];

  /** Danh sách dịch vụ đủ điều kiện ban đầu (≤ 50, MỘT lần, chia sẻ) — nuôi ô chọn và khối xem trước. Lỗi nạp ⇒ rỗng (interceptor đã báo). */
  eligible$: Observable<EligibleServiceOptionDTO[]> = of([]);

  /** Bản sao danh sách đủ điều kiện đã nạp, để tra Giá · Thuế · Phí khi chọn (`previewOf`). */
  eligible: EligibleServiceOptionDTO[] = [];

  /** Đã nạp xong danh sách ban đầu (phân biệt «đang nạp» với «danh sách rỗng» để chỉ hiện g-note rỗng khi nạp xong). */
  eligibleLoaded = false;

  /** Dựng hộp: gắn service + dialogRef vào base và khai form (ô Khách sạn DISABLED ngay khi dựng; Dịch vụ bắt buộc, KHÔNG điền sẵn khi Gán). `data.hotelId` / `data.hotelName` do màn danh sách truyền (khách sạn đang chọn ở ô lọc). */
  constructor(
    dialogRef: MatDialogRef<HotelServiceBindingEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: HotelServiceBindingCommand; dto: HotelServiceBindingDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[]; hotelId?: number | null; hotelName?: string },
    injector: Injector,
  ) {
    super(injector, HotelServiceBindingService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.bindingCode = data?.dto?.bindingCode ?? '';
    const hotelId = hotelIdOrNull(data?.hotelId);
    this.serviceApiUrl = this.service.eligibleServiceSearchUrl(this.bindingCode, hotelId);
    this.hotelChoices = hotelId === null ? [] : [{ id: hotelId, name: data?.hotelName || String(hotelId) }];
    this.form = this.fb.group({
      hotelId: [{ value: hotelId, disabled: true }],                // A-88 · CHỌN SẴN theo ô lọc và KHOÁ (disabled NGAY khi dựng form — §1f)
      serviceId: [null, [Validators.required]],                     // R-02-12-2…8 · dịch vụ đủ điều kiện (cùng khách sạn, Revenue + RequireRoom, Status true…) do máy chủ kiểm lại
    });
  }

  /**
   * Khởi tạo form của hộp: nhờ base dựng `controlOptions` (dòng của lưới đủ dữ liệu nên `detailApi` trả rỗng — KHÔNG gọi GetById) rồi nạp sẵn dịch vụ ĐANG GÁN khi Đổi, và nạp danh sách dịch vụ đủ điều kiện ban đầu (SearchEligibleServices
   * theo mã + khách sạn, MỘT lần, chia sẻ). Lỗi mạng / HTTP đã được interceptor chung báo ⇒ nuốt tại đây (KHÔNG chặn mở hộp).
   */
  ngOnInit() {
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      HotelServiceBindingCommand,
    );
    this.form.get('serviceId')?.setValue(numOrNull(this.data?.dto?.serviceId) ?? null);   // Đổi: nạp sẵn dịch vụ đang gán; Gán: null (KHÔNG điền sẵn)
    this.eligible$ = this.service.searchEligibleServices(this.bindingCode, hotelIdOrNull(this.data?.hotelId), '').pipe(
      map((res) => (this.responseAdapter.mutation(res).ok ? eligibleOptionsOf(this.responseAdapter.payload<unknown>(res)) : [])),
      catchError(() => of([] as EligibleServiceOptionDTO[])),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    this.eligible$.subscribe((list) => { this.eligible = list; this.eligibleLoaded = true; this.cdr.markForCheck(); });
  }

  /** Không có bản ghi theo `id` để nạp lại (bảng khoá `(HotelId, BindingCode)`): trả rỗng để `initFormWithDto` không gọi `getById` (sẽ ra 404). Trả về: Observable rỗng. */
  override detailApi(): Observable<any> {
    return EMPTY;
  }

  /** Hộp đang ĐỔI dịch vụ đã gán (khác GÁN dòng chưa gán): quyết định tiêu đề và nhãn nút Lưu. */
  get isChange(): boolean {
    return !!this.data?.dto?.isAssigned;
  }

  /** Tiêu đề hộp đã dịch: «Gán dịch vụ cho [mã] — [ý nghĩa]» hoặc «Đổi dịch vụ của [mã] — [ý nghĩa]». */
  get titleText(): string {
    const meaning = this.translate.instant(`hotel-service-binding.code.${this.bindingCode}.meaning`);
    return this.translate.instant(this.isChange ? 'hotel-service-binding.dialog.titleChange' : 'hotel-service-binding.dialog.titleAssign', { code: this.bindingCode, meaning });
  }

  /** Bản xem trước Giá · Thuế · Phí · Giá đã gồm thuế phí của dịch vụ đang chọn (R-02-12-13); null khi chưa chọn / không tra được ⇒ khối ẩn. */
  get preview(): ServicePreview | null {
    return previewOf(this.form.get('serviceId')?.value, this.eligible, this.isChange ? this.data.dto : null);
  }

  /** Khoá của bản xem trước đã dựng thành `previewFactsCache` (để trả CÙNG mảng khi giá trị không đổi — `ct-info` đọc `[options]` mỗi vòng kiểm tra thay đổi, mảng mới mỗi lần sẽ dựng lại khối). */
  private previewFactsKey = '';
  private previewFactsCache: { label: string; value: unknown; type?: string }[] = [];

  /**
   * Bốn dòng CHỈ ĐỌC của khối xem trước (ct-info): Giá niêm yết · Thuế suất · Phí dịch vụ · Giá đã gồm thuế phí — nhãn là khoá i18n (ct-info tự dịch), «Có / Không» đã dịch. Trả về CÙNG một mảng khi giá trị
   * không đổi; chưa có bản xem trước ⇒ mảng rỗng.
   */
  get previewFacts(): { label: string; value: unknown; type?: string }[] {
    const p = this.preview;
    if (!p) {
      if (this.previewFactsCache.length) { this.previewFactsKey = ''; this.previewFactsCache = []; }
      return this.previewFactsCache;
    }
    const key = `${p.price}|${p.taxRate}|${p.serviceCharge}|${p.isNET}`;
    if (key !== this.previewFactsKey) {
      this.previewFactsKey = key;
      this.previewFactsCache = [
        { label: 'hotel-service-binding.preview.price', value: p.price, type: 'price' },
        { label: 'hotel-service-binding.preview.taxRate', value: formatPercent(p.taxRate) },
        { label: 'hotel-service-binding.preview.serviceCharge', value: formatPercent(p.serviceCharge) },
        { label: 'hotel-service-binding.preview.isNET', value: this.translate.instant(p.isNET ? 'base.yes' : 'base.no') },
      ];
    }
    return this.previewFactsCache;
  }

  /** Nhãn hiển thị của dịch vụ ĐANG GÁN khi Đổi (cho ô chọn hiện đúng tên trước khi danh sách nạp xong): «Mã - Tên»; Gán ⇒ rỗng. */
  get currentLabel(): string {
    const dto = this.data?.dto;
    return dto?.isAssigned ? `${dto.serviceCode} - ${dto.serviceName}` : '';
  }

  /** Danh sách ban đầu rỗng SAU KHI nạp xong ⇒ hiện g-note «Chưa có dịch vụ phù hợp cho cấu hình này» kèm điều kiện (R-02-12-10). */
  get showEmptyHint(): boolean {
    return this.eligibleLoaded && this.eligible.length === 0;
  }

  /**
   * Câu lỗi hiện dưới ô chọn Dịch vụ (`ct-select-for-api` KHÔNG phải CVA ⇒ phải truyền `[errorText]`): lỗi MÁY CHỦ đã đặt lên ô `serviceId` (khoá `server`: SERVICE_NOT_ELIGIBLE · SERVICE_ALREADY_BOUND…) hoặc «bắt buộc» sau khi chạm ô;
   * '' khi hợp lệ. Lỗi máy chủ tự mất khi người dùng chọn lại dịch vụ (`onServicePicked` đặt lại giá trị).
   */
  get serviceError(): string {
    const ctrl = this.form.get('serviceId');
    const server = serverErrorText(ctrl);
    if (server) return server;
    return ctrl?.touched && ctrl.errors?.['required'] ? this.translate.instant('validate.required') : '';
  }

  /** Người dùng chọn / xoá một dịch vụ ở ô chọn: ghi Id vào ô `serviceId` (xoá ⇒ null) + đánh dấu đã sửa / đã chạm (để hiện «bắt buộc» và lỗi máy chủ). Tham số: `value` giá trị ô chọn phát ra (Id số, '' khi xoá). */
  onServicePicked(value: unknown): void {
    const ctrl = this.form.get('serviceId');
    if (!ctrl) return;
    const id = numOrNull(value);
    ctrl.setValue(id !== null && id > 0 ? id : null);
    ctrl.markAsDirty();
    ctrl.markAsTouched();
    this.cdr.markForCheck();
  }

  /**
   * Móc của luồng lưu của `g-dialog-footer` (`[jumpToInvalid]`): bấm Lưu khi form còn ô lỗi ⇒ lõi `markAllAsTouched()`, gọi móc này, CHỜ MỘT KHUNG HÌNH rồi mới tìm ô `.ng-invalid` đầu tiên. Ô chọn Dịch vụ (`ct-select-for-api`) chỉ mang lớp
   * `ng-invalid` khi nhận `[errorText]` ở lần vẽ kế ⇒ móc ép vẽ lại hộp NGAY. Tác dụng phụ: `detectChanges()` của hộp.
   */
  beforeFocusInvalid(): void {
    this.cdr.detectChanges();
  }

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ POST /SaveBinding (Gán và Đổi dùng MỘT lệnh). Thân dựng bằng `buildSavePayload` (`hotelId` là LỰA CHỌN, `bindingCode` của dòng, `serviceId` đã chọn). Trả về Promise phong bì
   * để footer toast + đóng (lỗi mang `field` ⇒ footer đặt lỗi lên đúng ô, không toast, giữ hộp). Tác dụng phụ: gọi SaveBinding (quyền Edit); chọn lại chính dịch vụ đang gán ⇒ máy chủ không đổi gì, không nhật ký.
   */
  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (khuôn floor-edit — lessons #25) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /**
   * Khách sạn đã đổi sau khi mở hộp ⇒ hộp KHOÁ (A-145): ô chọn Dịch vụ `[disabled]` + `[searchBlocked]` (ngừng gọi SearchEligibleServices với khách sạn cũ, bỏ đáp ứng còn bay — tránh 403 ⇒ /error + sự kiện bảo mật giả),
   * footer `[readonly]` (chỉ còn Đóng), g-note `hotel-service-binding.hotelChanged`; KHÔNG gửi SaveBinding. Người dùng đóng hộp rồi mở lại từ danh sách.
   */
  hotelChanged = false;

  /**
   * Ngữ cảnh đổi khi hộp đang mở (lõi gọi): CHỈ khi khách sạn THẬT SỰ đổi (`dialogShouldLock` — sự kiện `account`, đơn vị khác lúc mở) ⇒ khoá hộp MỘT lần + báo; làm mới tài khoản cùng đơn vị / sự kiện khác ⇒ bỏ qua.
   * Tham số: `change` sự kiện ngữ cảnh. Tác dụng phụ: bật `hotelChanged`, toast cảnh báo, vẽ lại hộp.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (!dialogShouldLock(change.kind, this.hotelChanged, this.openedDepartment, this.roleContext.currentDepartment)) return;
    this.hotelChanged = true;
    this.gSnack.warn({ title: this.translate.instant('hotel-service-binding.hotelChanged') });
    this.cdr.markForCheck();
  }

  /**
   * Lưu (Gán / Đổi): form hợp lệ ⇒ SaveBinding kèm `expectedServiceId` = dịch vụ ĐANG THẤY ở dòng lúc mở hộp (null = «Chưa gán» — A-142, decisions #5). Khách sạn đã đổi ⇒ chặn, KHÔNG gửi.
   * Máy chủ báo ERR-STATE (người khác vừa Gán / Đổi / Bỏ gán) ⇒ toast câu của máy chủ, ĐÓNG hộp (màn nạp lại bảng sáu dòng), trả null (không đặt lỗi dưới ô). Tác dụng phụ: POST SaveBinding.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged || !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) return this.errorResult(this.translate.instant('hotel-service-binding.hotelChanged'));   // lessons #25
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    const raw = this.form.getRawValue();
    return firstValueFrom(this.service.saveBinding(buildSavePayload(raw.hotelId, this.bindingCode, raw.serviceId, expectedServiceIdOf(this.data?.dto))))
      .then((res) => {
        const m = this.responseAdapter.mutation(res);
        if (!isStaleBindingReply(m)) return res;
        this.gSnack.warn({ title: m.message ?? '' });
        this.close();
        return null;
      });
  };
}
