// pricing/product-pricing.component.ts — M3 «Đổi giá, giá nhập và cờ kho» (screens.yaml ProductPricingForm, dialog-md, quyền riêng EditPricing — R-02-11-28) + hộp xác nhận đổi giá (ProductPricingConfirm) và hộp nhắc tồn đầu kỳ (ProductOpeningStockNotice).
// Gen bởi fe-developer (extends BaseDialogModuleComponent). Ba ô Giá bán · Giá nhập · Theo dõi tồn kho đều BẮT BUỘC, điền sẵn giá trị ĐANG LƯU (nạp lại bằng GetById).
// «Lưu thay đổi» KHOÁ khi form chưa hợp lệ hoặc chưa đổi gì (validator cấp form `unchanged`). Lưu ⇒ hộp xác nhận «cũ → mới» + «Giá và cờ kho mới chỉ áp dụng…» (R-02-11-17): Huỷ ⇒ không ghi.
// Phản hồi có `needsOpeningStock` (cờ kho Không → Có) ⇒ hộp nhắc một nút «Đã hiểu», không chặn, không ghi dữ liệu kho (R-02-11-18).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { countConfirmDialogConfig } from '@ui/dialogs/count-confirm/count-confirm';
import { ProductCommand, ProductDTO } from '../product.model';
import { ProductService } from '../product.service';
import { buildPricingPayload, formatPricingValue, needsOpeningStockNotice, priceValidator, pricingChanges } from '../product-payload.util';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';

/** Mục tĩnh của ô chọn Có / Không (id bool THẬT — recipe §B25 mục 6). */
interface BoolOption { id: boolean; name: string; }

@Component({
  selector: 'app-product-pricing',
  templateUrl: './product-pricing.component.html',
  imports: [SharedModule],
  providers: [ProductService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ProductPricingComponent
  extends BaseDialogModuleComponent<ProductDTO, ProductCommand, ProductService>
  implements OnInit {

  override modulePrefix = 'product';

  /** Danh sách tĩnh của ô «Theo dõi tồn kho». */
  readonly yesNoOptions: BoolOption[];

  /** Dựng hộp: gắn service + dialogRef vào base và khai form (ba ô bắt buộc; validator cấp form `unchanged` khoá nút Lưu khi chưa đổi gì). */
  constructor(
    dialogRef: MatDialogRef<ProductPricingComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: ProductCommand; dto: ProductDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, ProductService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.yesNoOptions = [
      { id: true, name: this.translate.instant('base.yes') },
      { id: false, name: this.translate.instant('base.no') },
    ];
    this.form = this.fb.group({
      id: [0],
      price: [null, [Validators.required, priceValidator]],          // R-02-11-7
      importPrice: [null, [Validators.required, priceValidator]],    // R-02-11-7
      useWarehouse: [null, [Validators.required]],                   // R-02-11-9 / 16 · điền sẵn giá trị đang lưu
    }, { validators: [this.unchangedValidator] });   // FORM-REQ-NA: «chưa đổi gì» chỉ khoá nút Lưu thay đổi, KHÔNG phải luật bắt buộc của một ô (ba ô tự có Validators.required)
  }

  /** Khởi tạo form: base nạp bản MỚI NHẤT bằng GetById rồi đổ giá trị đang lưu vào form (giá trị mới nạp ⇒ «chưa đổi gì»). */
  ngOnInit() {
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      ProductCommand,
    );
  }

  /** Id sản phẩm đang đổi giá (từ lệnh hoặc DTO). */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  /** Dòng đầu hộp (ct-info): Mã – Tên sản phẩm. */
  get summaryFacts(): { label: string; value: string; isTranslate: boolean }[] {
    const dto = this.data?.dto;
    return [{ label: this.translate.instant('product.pricing.product'), value: dto ? `${dto.code} – ${dto.name}` : '', isTranslate: false }];
  }

  /** Validator cấp form: chưa đổi giá trị nào so với bản ghi đang lưu ⇒ lỗi `unchanged` (nút Lưu thay đổi khoá — R-02-11-17). */
  private unchangedValidator = (group: AbstractControl): ValidationErrors | null => {
    const dto = this.data?.dto;
    if (!dto) return null;
    const raw = group.getRawValue?.() ?? {};
    return pricingChanges(dto, buildPricingPayload(raw, dto.id)).length === 0 ? { unchanged: true } : null;
  };

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (A-140 C7 / A-142, lessons #25 — khuôn floor-edit) ──────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh Đổi giá (bản ghi của khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): làm mới tài khoản cùng đơn vị ⇒ bỏ qua; đơn vị khác lúc mở ⇒ bật `hotelChanged`. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant('product.hotelChanged'));
  }

  /** Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ `savePricing`; trả `null` khi người dùng Huỷ hộp xác nhận (footer không toast, không đóng). */
  override saveApi = (_isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.savePricing();
  };

  /**
   * Ghi giá, giá nhập, cờ kho: không trường nào đổi ⇒ không ghi; hỏi xác nhận «cũ → mới» (R-02-11-17) — Huỷ ⇒ không ghi; xác nhận ⇒ PUT /EditPricing; phản hồi báo cờ kho Không → Có ⇒
   * mở hộp nhắc tồn đầu kỳ (không chờ — hộp tự đứng trên màn sau khi hộp đổi giá đóng). Trả NGUYÊN phong bì cho footer.
   */
  private async savePricing(): Promise<any> {
    const dto = this.data?.dto;
    if (!dto) return this.errorResult(this.translate.instant('base.msg-not-data'));
    const payload = buildPricingPayload(this.form.getRawValue(), this.recordId);
    const changes = pricingChanges(dto, payload);
    if (changes.length === 0) return this.errorResult(this.translate.instant('product.pricing.nothingChanged'));
    const yes = this.translate.instant('base.yes');
    const no = this.translate.instant('base.no');
    const lines = changes.map((c) => this.translate.instant('product.pricing.changeLine', {
      field: this.translate.instant(`product.${c.field}`),
      from: formatPricingValue(c.field, c.from, yes, no),
      to: formatPricingValue(c.field, c.to, yes, no),
    }));
    if (!(await this.confirmPricing(dto.name, lines))) return null;
    if (this.hotelChanged) return this.hotelChangedResult();   // khách sạn đổi trong lúc hộp xác nhận mở ⇒ không gửi (lessons #25)
    const res = await firstValueFrom(this.service.editPricing(withEditStamp(payload, this.data?.dto)));   // A-142: Đổi giá (tiền) mang mốc khoá lạc quan
    if (isStaleReply(this.responseAdapter.mutation(res))) return this.reloadAfterStale(res);
    if (this.responseAdapter.mutation(res).ok && needsOpeningStockNotice(this.responseAdapter.payload<unknown>(res))) this.openOpeningStockNotice();
    return res;
  }

  /**
   * ERR-STATE của khoá lạc quan (A-142): giá / cờ kho đã bị người khác đổi (hoặc sản phẩm bị sửa / bật-tắt) sau lúc mở hộp ⇒ toast câu của máy chủ, NẠP LẠI bản ghi mới nhất (GetById — mốc + giá mới vào form)
   * và trả null (không toast «đã lưu», không đóng) — người dùng xem giá mới rồi quyết định lại. Tham số: `res` phong bì của EditPricing. Tác dụng phụ: GET GetById.
   */
  private async reloadAfterStale(res: unknown): Promise<null> {
    this.gSnack.warn({ title: this.responseAdapter.mutation(res).message ?? '' });
    await this.reloadDetailAfterCreate();   // «nạp lại chi tiết đúng như hộp Sửa» của lõi (detailApi + lastCallback)
    this.cdr.markForCheck();
    return null;
  }

  /** Hộp xác nhận đổi giá: câu nhắc «chỉ áp dụng cho giao dịch phát sinh sau khi lưu» + từng dòng «cũ → mới». Trả về: true khi bấm Xác nhận. */
  private async confirmPricing(name: string, lines: string[]): Promise<boolean> {
    const t = (suffix: string) => this.translate.instant(`product.confirm.pricing.${suffix}`, { name });
    const result = await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, {
      ...countConfirmDialogConfig(),
      data: { title: t('title'), message: `${t('message')}\n${lines.join('\n')}\n${t('footer')}`, variant: 'primary', okLabel: t('ok'), cancelLabel: t('cancel') },
    }).afterClosed());
    return result === true;
  }

  /** Hộp nhắc nhập tồn đầu kỳ (R-02-11-18, UI-02-11-4): một nút «Đã hiểu», không chặn, không ghi dữ liệu kho. */
  private openOpeningStockNotice(): void {
    const t = (suffix: string) => this.translate.instant(`product.confirm.openingStock.${suffix}`);
    this.dialog.open(ConfirmationDialogComponent, {
      ...countConfirmDialogConfig(),
      panelClass: ['dialog-sm', 'dialog-confirmation'],
      data: { title: t('title'), message: t('message'), variant: 'warn', okLabel: t('ok'), hideCancel: true },
    });
  }
}
