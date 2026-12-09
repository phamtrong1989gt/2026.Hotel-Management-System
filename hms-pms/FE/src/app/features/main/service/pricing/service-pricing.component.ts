// pricing/service-pricing.component.ts — S3 «Hộp Đổi giá, thuế, phí» (screens.yaml ServicePricingForm, form-dialog mode edit, dialog-md; quyền RIÊNG ChangePricing — R-02-10-16) + hai hộp xác nhận lần lượt: M7 thuế suất chưa có trong danh mục
// (R-02-10-13; CHỈ khi Thuế suất đổi) → M5 «Giá cũ → mới» (ServicePricingConfirm, R-02-10-16). Gen bởi fe-developer (extends BaseDialogModuleComponent). Chỉ dịch vụ Revenue đã có Id (nút dòng ẩn ở dịch vụ Payment).
//   • Bốn ô: Giá niêm yết* (số nguyên đồng) · Thuế suất* · Phí dịch vụ (%)* (≤ 2 chữ số thập phân, miền 0–100; kèm «Chọn từ danh mục» lấy GIÁ TRỊ %) · Giá đã gồm thuế phí. KHÔNG điền sẵn mức mặc định khách sạn (R-02-10-12): ô hiện giá trị ĐANG LƯU của dịch vụ (nạp lại bằng GetById).
//   • Nút «Lưu thay đổi» KHOÁ khi form chưa hợp lệ HOẶC chưa đổi giá trị nào (validator cấp form `unchanged`) — không đổi thì không ghi, không nhật ký (R-02-10-17).
//   • Xác nhận LẦN LƯỢT, từ chối ⇒ DỪNG, không ghi (UI-02-10-6): M7 → M5 → ChangePricing. Lỗi MÁY CHỦ theo trường (PRICE_RANGE · TAX_RATE_INVALID · SERVICE_CHARGE_RANGE · BOUND_KEEP_ISNET) hiện dưới ô qua cơ chế sẵn của lõi (khoá `server`).
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, DestroyRef, inject, ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { countConfirmDialogConfig } from '@ui/dialogs/count-confirm/count-confirm';
import { SERVICE_PRICE_MAX, SERVICE_PRICE_MIN, SERVICE_RATE_MAX, SERVICE_RATE_MIN, ServiceCommand, ServiceDTO } from '../service.model';
import { ServiceService } from '../service.service';
import { buildPricingPayload, formatPricingValue, formatVnNumber, needsTaxConfirm, numOrNull, pricingChanges, rateLevelOptions } from '../service-payload.util';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';

/** Mục ô «Chọn từ danh mục» (id = GIÁ TRỊ %, KHÔNG phải Id bản ghi). */
interface LevelOption { id: number; name: string; }

@Component({
  selector: 'app-service-pricing',
  templateUrl: './service-pricing.component.html',
  imports: [SharedModule],
  providers: [ServiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ServicePricingComponent
  extends BaseDialogModuleComponent<ServiceDTO, ServiceCommand, ServiceService>
  implements OnInit {

  override modulePrefix = 'service';

  private readonly destroyRef = inject(DestroyRef);

  /** Mức thuế / phí đang Sử dụng của khách sạn (id = giá trị %); null = CHƯA nạp được (cảnh báo M7 bỏ qua, ô «Chọn từ danh mục» ẩn). */
  taxLevelOptions: LevelOption[] | null = null;
  chargeLevelOptions: LevelOption[] | null = null;

  /** Cờ chống vòng khi MÁY đặt lại ô «Chọn từ danh mục» về trống. */
  private applyingPick = false;




  /** Đổ dữ liệu vào form MỘT lần sau khi chi tiết về (không đổ dòng lưới trước rồi đổ lại ⇒ ô không nháy). */
  protected override readonly patchDtoOnce = true;

  /** Dựng hộp: gắn service + dialogRef vào base và khai form (miền khớp model.yaml; ô bắt buộc KHÔNG điền sẵn mức mặc định). Validator cấp form `unchanged` khoá nút Lưu khi chưa đổi gì. */
  constructor(
    dialogRef: MatDialogRef<ServicePricingComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: ServiceCommand; dto: ServiceDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, ServiceService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      price: [null, [Validators.required, rangeWithMessage(SERVICE_PRICE_MIN, SERVICE_PRICE_MAX, 'service.priceRange')]],                          // R-02-10-9
      taxRate: [null, [Validators.required, rangeWithMessage(SERVICE_RATE_MIN, SERVICE_RATE_MAX, 'service.taxRateRange')]],                       // R-02-10-10
      serviceCharge: [null, [Validators.required, rangeWithMessage(SERVICE_RATE_MIN, SERVICE_RATE_MAX, 'service.serviceChargeRange')]],            // R-02-10-11
      isNET: [null],                                                                                                                               // R-02-10-14 · nạp từ bản ghi
      taxLevelPick: [null],                                                                                                                        // «Chọn từ danh mục» thuế — KHÔNG gửi lên máy chủ
      serviceChargeLevelPick: [null],                                                                                                              // «Chọn từ danh mục» phí — như trên
    }, { validators: [this.unchangedValidator] });   // FORM-REQ-NA: «chưa đổi gì» chỉ khoá nút Lưu thay đổi, KHÔNG phải luật bắt buộc của một ô (bốn ô tự có Validators.required trên FormControl)
    this.form.get('taxLevelPick')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((v) => this.onLevelPicked('taxRate', 'taxLevelPick', v));
    this.form.get('serviceChargeLevelPick')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((v) => this.onLevelPicked('serviceCharge', 'serviceChargeLevelPick', v));
  }

  /**
   * Khởi tạo form của hộp: nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT, base cập nhật `data.dto`) và đổ giá trị ĐANG LƯU vào form; rồi nạp hai danh mục mức thuế / phí (cho «Chọn từ danh mục» và cảnh báo M7).
   * Lỗi nạp danh mục ⇒ null (M7 bỏ qua) — KHÔNG chặn hộp.
   */
  ngOnInit() {
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      ServiceCommand,
    );
    this.service.searchTaxLevels().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => { this.taxLevelOptions = this.responseAdapter.mutation(res).ok ? rateLevelOptions(this.responseAdapter.payload<unknown>(res)) : null; this.cdr.markForCheck(); },
      error: () => { this.taxLevelOptions = null; },
    });
    this.service.searchChargeLevels().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => { this.chargeLevelOptions = this.responseAdapter.mutation(res).ok ? rateLevelOptions(this.responseAdapter.payload<unknown>(res)) : null; this.cdr.markForCheck(); },
      error: () => { this.chargeLevelOptions = null; },
    });
  }

  /** Id dịch vụ đang đổi giá (từ lệnh hoặc DTO). */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /** Dòng tóm tắt đầu hộp (ct-info): Mã – Tên dịch vụ và Loại dịch vụ của bản ghi đang đổi giá. Trả về: mảng `{ label, value }` (nhãn đã dịch). */
  get summaryFacts(): { label: string; value: string; isTranslate: boolean }[] {
    const dto = this.data?.dto;
    return [
      { label: this.translate.instant('service.pricing.service'), value: dto ? `${dto.code} – ${dto.name}` : '', isTranslate: false },
      { label: this.translate.instant('service.serviceTypeId'), value: dto?.serviceTypeName ?? '', isTranslate: false },
    ];
  }

  /** Hộp «Chọn từ danh mục» thuế hiện khi danh mục có mức nào (rỗng / chưa nạp ⇒ ẩn). */
  get showTaxPick(): boolean { return (this.taxLevelOptions?.length ?? 0) > 0; }

  /** Hộp «Chọn từ danh mục» phí hiện khi danh mục có mức nào. */
  get showChargePick(): boolean { return (this.chargeLevelOptions?.length ?? 0) > 0; }

  /**
   * Validator cấp form: «CHƯA ĐỔI GÌ» ⇒ lỗi `unchanged` (nút Lưu thay đổi khoá). Chỉ so sau khi bản ghi đã nạp (`data.dto` có giá trị lưu). Tham số: `group` form. Trả về: null khi đã đổi ít nhất một ô hoặc chưa nạp xong.
   */
  private unchangedValidator = (group: AbstractControl): ValidationErrors | null => {
    const dto = this.data?.dto;
    if (!dto) return null;
    const raw = group.getRawValue?.() ?? {};
    return pricingChanges(dto, buildPricingPayload(raw, dto.id)).length === 0 ? { unchanged: true } : null;
  };

  /**
   * Người dùng chọn một mức ở «Chọn từ danh mục»: ghi GIÁ TRỊ vào ô số tương ứng (đánh dấu đã sửa) rồi đưa ô chọn về trống để chọn lại được. Chọn trống / lúc máy đặt ⇒ bỏ qua.
   * Tham số: `target` ô số; `pickName` ô chọn; `value` mức vừa chọn (số %).
   */
  private onLevelPicked(target: 'taxRate' | 'serviceCharge', pickName: string, value: unknown): void {
    if (this.applyingPick || value === null || value === undefined) return;
    const n = numOrNull(value);
    this.applyingPick = true;
    try {
      if (n !== null) { this.form.get(target)?.setValue(n); this.form.get(target)?.markAsDirty(); }
      this.form.get(pickName)?.setValue(null, { emitEvent: false });
    } finally {
      this.applyingPick = false;
    }
    this.cdr.markForCheck();
  }

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `savePricing`. Trả về Promise phong bì để footer toast + đóng (lỗi miền / BOUND_KEEP_ISNET mang `field` ⇒ footer đặt lỗi lên đúng ô, không toast, giữ hộp),
   * hoặc `null` khi người dùng Từ chối một hộp xác nhận — footer không toast, không đóng.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.savePricing();
  };

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (A-140 C7 / A-142, lessons #25 — khuôn floor-edit) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh Đổi giá nào nữa (bản ghi và mọi số đếm thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('service.hotelChanged'));
  }

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): làm mới tài khoản cùng đơn vị ⇒ bỏ qua; đơn vị khác lúc mở ⇒ bật `hotelChanged`. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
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
   * Ghi giá, thuế, phí: dựng thân bằng `buildPricingPayload`; không trường nào đổi ⇒ trả phong bì lỗi (không ghi). Hiện LẦN LƯỢT: M7 (CHỈ khi Thuế suất đổi VÀ chưa có trong danh mục — `needsTaxConfirm`) → M5 «cũ → mới» từng trường
   * + «Giá, thuế, phí mới chỉ áp dụng cho giao dịch phát sinh sau khi lưu» (R-02-10-16); Từ chối ở bất kỳ hộp nào ⇒ trả null (không ghi, giữ hộp). Xác nhận hết ⇒ PUT /ChangePricing. Tác dụng phụ: mở hộp xác nhận; gọi ChangePricing.
   */
  private async savePricing(): Promise<any> {
    const dto = this.data?.dto;
    if (!dto) return this.errorResult(this.translate.instant('base.msg-not-data'));
    const payload = buildPricingPayload(this.form.getRawValue(), this.recordId);
    const changes = pricingChanges(dto, payload);
    if (changes.length === 0) return this.errorResult(this.translate.instant('service.pricing.nothingChanged'));
    if (changes.some((c) => c.field === 'taxRate') && needsTaxConfirm(payload.taxRate, this.taxLevelOptions)) {
      const ok = await this.confirmBox('service.confirm.taxRate', { rate: formatVnNumber(payload.taxRate) }, 'warn', undefined);
      if (!ok) return null;   // Từ chối M7 ⇒ không ghi (R-02-10-13)
    }
    const lines = changes.map((c) => this.translate.instant('service.pricing.changeLine', {
      field: this.translate.instant(`service.${c.field}`),
      from: formatPricingValue(c.field, c.from, this.translate.instant('base.yes'), this.translate.instant('base.no')),
      to: formatPricingValue(c.field, c.to, this.translate.instant('base.yes'), this.translate.instant('base.no')),
    }));
    const ok = await this.confirmBox('service.confirm.pricing', { name: dto.name }, 'primary', lines);
    if (!ok) return null;   // Từ chối M5 ⇒ không ghi (R-02-10-16)
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc hỏi M7 / M5 ⇒ không gửi (lessons #25)
    const res = await firstValueFrom(this.service.changePricing(withEditStamp(payload, dto)));   // A-142: Đổi giá (tiền) mang mốc khoá lạc quan
    return isStaleReply(this.responseAdapter.mutation(res)) ? this.reloadAfterStale(res) : res;
  }

  /**
   * Mở MỘT hộp xác nhận và chờ kết quả: chữ lấy từ khoá i18n `<prefix>.title | message | ok | cancel`; `lines` (nếu có) nối sau `message` mỗi dòng một hàng. Từ chối / đóng ⇒ false.
   * Tham số: `prefix` tiền tố khoá; `params` tham số nội suy; `variant` kiểu hộp; `lines` các dòng «cũ → mới». Trả về: true khi người dùng Xác nhận.
   */
  private async confirmBox(prefix: string, params: Record<string, unknown>, variant: 'warn' | 'primary', lines: string[] | undefined): Promise<boolean> {
    const t = (suffix: string) => this.translate.instant(`${prefix}.${suffix}`, params);
    const message = lines?.length ? `${t('message')}\n${lines.join('\n')}\n${t('footer')}` : t('message');
    const result = await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, {
      ...countConfirmDialogConfig(),
      data: { title: t('title'), message, variant, okLabel: t('ok'), cancelLabel: t('cancel') },
    }).afterClosed());
    return result === true;
  }
}
