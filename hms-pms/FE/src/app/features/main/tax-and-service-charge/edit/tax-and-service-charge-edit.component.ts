// edit/tax-and-service-charge-edit.component.ts — T2 «Hộp thêm / sửa mức thuế phí» (screens.yaml TaxAndServiceChargeForm, form-dialog dual, dialog-md) + xác nhận xoá T3 (extraScreens TaxAndServiceChargeDeleteConfirm, STUB = hộp xác nhận chuẩn của footer).
// Gen bởi fe-developer (extends BaseDialogModuleComponent). Ba ô: Loại* (ô chọn Thuế / Phí dịch vụ) · Mức (%)* (ĐỔI KIỂU theo Loại) · Trạng thái (công tắc, bật sẵn) — MỘT khối không tiêu đề (3 < 5 ô ⇒ gate C30 không buộc chia nhóm; T2 đơn giản ⇒ KHÔNG nợ UI/UX, KHÔNG CSS riêng).
//   • Ô MỨC PHỤ THUỘC LOẠI (fe-patterns B25; SLS không có khoá ô phụ thuộc — dựng tay, luật ở HÀM THUẦN `tax-and-service-charge.util.ts` có test node): Loại = Thuế ⇒ ô CHỌN 0% · 5% · 8% · 10% (R-02-13-3, D92); Loại = Phí dịch vụ ⇒ ô SỐ 0–100, tối đa 2 chữ số thập phân
//     (R-02-13-4; cùng `ct-field type="money" currency="%"` như ô thuế / phí của Dịch vụ #15); chưa chọn Loại ⇒ ô Mức KHOÁ. Người dùng ĐỔI Loại ⇒ ô Mức làm trống (UI-02-13; `applyTypeChange`) — chỉ khi ô Loại `dirty` (nạp dữ liệu không kích luật) và ngoài cờ chống vòng.
//   • MỨC MẶC ĐỊNH CỦA KHÁCH SẠN (R-02-13-10): DTO mang `isHotelDefault` (máy chủ tính) ⇒ ba ô KHOÁ THẬT (`disable()` TRƯỚC `initFormWithDto` — ảnh chụp `disabled` lúc dựng controlOptions, fe-codegen-guide §1f), dải `g-note` nêu lý do theo Loại, nút Xoá ẨN
//     (`[roleDelete]` rỗng), nút Lưu ẩn (`[readonly]` — không còn gì sửa được). Ô khoá vẫn nằm trong `getRawValue()`. Máy chủ vẫn là nơi chặn thật (DEFAULT_LEVEL_LOCKED).
//   • LƯU: thân dựng bằng hàm thuần `buildCreatePayload` / `buildEditPayload` — ĐỦ trường (`type`, `percentage`, `status`; Sửa thêm `id`), KHÔNG `hotelId`, `status` bool thật (lessons #13; test payload). Lỗi máy chủ theo trường (Percentage: TAX_RATE_INVALID / PERCENT_RANGE / DUPLICATE_LEVEL;
//     Type: TYPE_INVALID) hiện DƯỚI ĐÚNG Ô: BE gắn `field`, `g-dialog-footer` đặt khoá `server` lên ô và `ct-field` (chọn / số / công tắc) tự hiện — KHÔNG `<mat-error>` tay.
//   • KHOÁ LẠC QUAN (A-140 C2): Sửa gửi thêm `expectedUpdatedDate` (mốc của `data.dto` lúc GỬI — `withEditStamp` dùng chung); ERR-STATE ⇒ nạp lại bản mới nhất. «Lưu» giữ hộp: footer lõi thay `data.dto` bằng bản vừa lưu ⇒ lần sau gửi mốc mới.
//   • XOÁ (T3): nút «Xóa» CHUẨN của `g-dialog-footer` + hộp xác nhận chuẩn (`[confirmMessage]`: nêu «Thuế 8%» và «Dịch vụ đã dùng mức này giữ nguyên số phần trăm đã lưu» — R-02-13-8) → `deleteApi` (chặn khi khách sạn đã đổi). KHÔNG đếm tham chiếu (số tham chiếu luôn 0) — KHÔNG `[beforeDelete]`.
//   • ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (A-140 C7 / A-145, lessons #25 — khuôn BookingStatus / Floor): đơn vị khác lúc mở (`!sameHotel`) ⇒ `hotelChanged` — Lưu / Xoá không gửi, báo `tax-and-service-charge.hotelChanged`;
//     kiểm lại SAU MỖI await (phản hồi Edit về sau khi đã đổi khách sạn ⇒ KHÔNG nạp lại GetById của khách sạn cũ — sẽ 403 trên khách sạn mới).
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { TaxAndServiceChargeCommand, TaxAndServiceChargeDTO } from '../tax-and-service-charge.model';
import { TaxAndServiceChargeService } from '../tax-and-service-charge.service';
import {
  TaxRateOption, applyTypeChange, buildCreatePayload, buildEditPayload, defaultLockedNoteKey, isHotelDefaultRow, levelName,
  percentageDomain, percentageError, PercentageDomain, taxRateOptions,
} from '../tax-and-service-charge.util';
import type { ContextChange } from '@core/services/role-context.service';
import { isStaleReply, sameHotel, withEditStamp } from '../../../shared/catalog-edit-stamp.util';

/** Ba ô bị khoá khi mở một mức là mặc định của khách sạn (R-02-13-10). */
const LOCKED_WHEN_DEFAULT = ['type', 'percentage', 'status'] as const;

@Component({
  selector: 'app-tax-and-service-charge-edit',
  templateUrl: './tax-and-service-charge-edit.component.html',
  imports: [SharedModule],
  providers: [TaxAndServiceChargeService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class TaxAndServiceChargeEditComponent
  extends BaseDialogModuleComponent<TaxAndServiceChargeDTO, TaxAndServiceChargeCommand, TaxAndServiceChargeService>
  implements OnInit {

  override modulePrefix = 'tax-and-service-charge';

  private readonly destroyRef = inject(DestroyRef);

  /** Cờ chống vòng: chính màn đang đặt giá trị ô Mức (do đổi Loại) nên `valueChanges` của ô Loại không được kích luật lần nữa. */
  private applyingDependents = false;

  /** Danh sách ô chọn mức thuế (0% · 5% · 8% · 10%) — dựng MỘT lần (hàm thuần `taxRateOptions`). */
  readonly taxRateOptions: TaxRateOption[] = taxRateOptions();

  /** Dựng hộp Thêm / Sửa: gắn service + dialogRef vào base và khai form (ô + validator khớp model.yaml / command BE; Trạng thái bật sẵn — R-02-13-9; Loại KHÔNG điền sẵn). */
  constructor(
    dialogRef: MatDialogRef<TaxAndServiceChargeEditComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: { command: TaxAndServiceChargeCommand; dto: TaxAndServiceChargeDTO; roleKey: any; modulePrefix: string; moduleName: string; tableColumnSettingKey: string; historyObjectNames?: string[] },
    injector: Injector,
  ) {
    super(injector, TaxAndServiceChargeService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.form = this.fb.group({
      id: [0],
      type: [null, [Validators.required]],                                                // R-02-13-2 · BR-M02-085 · bắt buộc, KHÔNG mặc định (miền 0..1 do máy chủ kiểm — TYPE_INVALID)
      percentage: [null, [Validators.required, this.percentageRule]],                     // R-02-13-3/4/11 · miền THEO Loại — hàm thuần `percentageError` (giống BE)
      status: [true],                                                                     // R-02-13-9 · mặc định bật (Sử dụng) — CHỈ khi Thêm; Sửa nạp giá trị đã lưu
    });
    this.form.get('type')?.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((v) => this.onTypeChanged(v));
  }

  /**
   * Khởi tạo form của hộp: khi bản ghi mở là MỨC MẶC ĐỊNH của khách sạn, khoá ba ô NGAY (trước khi dựng `controlOptions` — ảnh chụp `disabled` lúc dựng, §1f); rồi nhờ base nạp form — có dto ⇒ gọi GetById (nạp lại bản MỚI NHẤT, F-02-13 luồng Sửa bước 1;
   * base cập nhật `data.dto`) và đổ vào form; không có dto ⇒ giữ giá trị đầu (Thêm mới: Loại trống, bật sẵn). Xong đặt trạng thái khoá ô Mức theo Loại.
   */
  ngOnInit() {
    if (this.isHotelDefault) this.lockDefaultFields();
    this.initFormWithDto(
      (form, data) => { },
      (form, rs, data) => { },
      TaxAndServiceChargeCommand,
    );
    this.syncPercentageAvailability();
  }

  /** Hook của lớp nền (gọi SAU mỗi lần đổ dữ liệu vào form: lúc mở bằng dòng lưới rồi lúc GetById về): khoá thêm nếu bản MỚI NHẤT là mức mặc định (chỉ KHOÁ, không mở khoá — an toàn) và đặt trạng thái ô Mức theo Loại vừa nạp. */
  afterSetFormFromDto(): void {
    if (this.isHotelDefault) this.lockDefaultFields();
    this.syncPercentageAvailability();
  }

  /**
   * Móc của lõi sau «Lưu và thêm mới» (chỉ Thêm): form về giá trị lúc mở (Loại trống) nhưng ô Mức còn ở trạng thái khoá / mở của Loại vừa dùng (reset không phát lại thay đổi Loại vì ô chưa dirty)
   * ⇒ đặt lại khoá ô Mức theo Loại (trống ⇒ khoá). Tác dụng phụ: disable / enable ô Mức.
   */
  afterResetForNext(): void {
    this.syncPercentageAvailability();
    this.cdr.markForCheck();
  }

  /** Id mức đang sửa (từ lệnh hoặc DTO); 0 / undefined khi đang Thêm mới. */
  private get recordId(): number {
    return this.data?.command?.id ?? this.data?.dto?.id ?? 0;
  }

  // ── Ô MỨC PHỤ THUỘC LOẠI ────────────────────────────────────────────────────

  /** Validator của ô Mức: miền THEO Loại hiện tại của form (hàm thuần `percentageError`); ô trống / Loại chưa chọn ⇒ không lỗi (lỗi «bắt buộc» do `Validators.required`). Lỗi mang `messageKey` ⇒ ô tự hiện câu dưới ô. */
  private readonly percentageRule = (control: AbstractControl): ValidationErrors | null => {
    const code = percentageError(control.parent?.get('type')?.value, control.value);
    return code === null ? null : { percentageMessage: { messageKey: `${this.modulePrefix}.error.${code}` } };
  };

  /** Miền của ô Mức theo Loại đang chọn: `tax` ⇒ ô chọn 4 giá trị; `service` ⇒ ô số; `none` ⇒ chưa chọn Loại (ô Mức khoá). Quyết định nhánh `@switch` của mẫu. */
  get domain(): PercentageDomain {
    return percentageDomain(this.form?.get('type')?.value);
  }

  /**
   * Người dùng ĐỔI ô Loại: ô Mức làm trống (UI-02-13, `applyTypeChange`) rồi đặt lại trạng thái khoá của ô Mức. Bỏ qua khi ô Loại chưa `dirty` (nạp dữ liệu bằng patchValue không kích luật — bản ghi đã lưu giữ nguyên)
   * hoặc khi chính màn đang đặt giá trị. Tham số: `_value` Loại mới (không dùng — đọc lại từ form). Tác dụng phụ: ghi ô Mức của form.
   */
  private onTypeChanged(_value: unknown): void {
    if (this.applyingDependents || !this.form.get('type')?.dirty) return;
    const next = applyTypeChange({ percentage: this.form.get('percentage')?.value });
    this.applyingDependents = true;
    try {
      this.form.get('percentage')?.setValue(next.percentage);
      this.form.get('percentage')?.markAsUntouched();
    } finally {
      this.applyingDependents = false;
    }
    this.syncPercentageAvailability();
    this.cdr.markForCheck();
  }

  /**
   * Khoá / mở ô Mức theo Loại: chưa chọn Loại ⇒ khoá (không có miền để nhập); đã chọn ⇒ mở. KHÔNG đụng khi hộp đang khoá vì mức mặc định. Chỉ đổi khi trạng thái thật sự đổi, rồi dựng lại `controlOptions.percentage`
   * (ảnh chụp `disabled` — fe-patterns B25 bẫy 3). Tác dụng phụ: `disable()` / `enable()` ô Mức không phát `valueChanges`.
   */
  private syncPercentageAvailability(): void {
    const control = this.form?.get('percentage');
    if (!control || this.isHotelDefault) return;
    const mustLock = this.domain === 'none';
    if (mustLock === control.disabled) return;
    if (mustLock) control.disable({ emitEvent: false });
    else control.enable({ emitEvent: false });
    this.updateControlOptionsValueByName('percentage');
  }

  // ── MỨC MẶC ĐỊNH CỦA KHÁCH SẠN (R-02-13-10) ────────────────────────────────

  /** Bản ghi đang mở là MỨC MẶC ĐỊNH của khách sạn (DTO mang `isHotelDefault === true` — hàm thuần `isHotelDefaultRow`): quyết định khoá ba ô, dải `g-note`, ẩn nút Xoá + Lưu. Thêm mới ⇒ false. */
  get isHotelDefault(): boolean {
    return isHotelDefaultRow(this.data?.dto);
  }

  /** Khoá thật ba ô Loại · Mức · Trạng thái (`disable({ emitEvent: false })` + dựng lại `controlOptions`). Ô khoá vẫn nằm trong `getRawValue()`. Gọi lại nhiều lần an toàn (ô đã khoá thì bỏ qua). */
  private lockDefaultFields(): void {
    for (const name of LOCKED_WHEN_DEFAULT) {
      const control = this.form?.get(name);
      if (control && control.enabled) {
        control.disable({ emitEvent: false });
        this.updateControlOptionsValueByName(name);
      }
    }
  }

  /** Khoá i18n của dải `g-note` khoá mức mặc định, theo Loại + Trạng thái của bản ghi (R-02-13-10: «mức thuế mặc định» / «mức phí dịch vụ mặc định»; mức vốn ĐÃ Ngừng sử dụng có câu riêng — chỉ đổi chữ, hành vi khoá giữ nguyên, decisions #24). */
  get defaultLockedKey(): string {
    return `${this.modulePrefix}.${defaultLockedNoteKey(this.data?.dto?.type, this.data?.dto?.status)}`;
  }

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (A-140 C7 / A-145, lessons #25) ───────────────────────────────────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi lệnh ghi / xoá nào nữa (bản ghi thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại từ danh sách. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): CHỈ khi khách sạn THẬT SỰ đổi (`!sameHotel`) mới bật `hotelChanged`; làm mới tài khoản cùng đơn vị ⇒ bỏ qua. Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) this.hotelChanged = true;
  }

  /** Phong bì lỗi «khách sạn đã đổi» cho footer (toast, giữ hộp, không ghi). */
  private hotelChangedResult(): { status: boolean; message: string } {
    return this.errorResult(this.translate.instant(`${this.modulePrefix}.hotelChanged`));
  }

  /** Xoá CHUẨN (`service.delete`) nhưng chặn khi khách sạn đã đổi trong lúc hộp / hộp xác nhận xoá đang mở — báo câu, nhả nút, không gửi. Tham số: `done` báo footer kết quả. */
  override deleteApi = (done: (res: any) => void): void => {
    if (this.hotelChanged) { this.gSnack.warn({ title: this.hotelChangedResult().message }); done(null); return; }
    this.service.delete(this.recordId).subscribe({ next: done, error: () => done(null) });
  };

  // ── LƯU (Create / Edit) ─────────────────────────────────────────────────────

  /**
   * Lưu CHUẨN của hộp (ghi đè saveApi của base): form hợp lệ ⇒ gửi thân dựng bằng hàm thuần (`buildCreatePayload` / `buildEditPayload` — ĐỦ trường, bool thật, KHÔNG hotelId). Tham số `isEdit` do `g-dialog-footer` cấp (true khi hộp đang Sửa bản ghi đã có).
   * Trả về Promise phong bì để footer toast + đóng (lỗi theo trường mang `field` ⇒ footer đặt lỗi lên đúng ô, không toast, giữ hộp). Tác dụng phụ: POST /Create hoặc PUT /Edit.
   */
  override saveApi = (isEdit: boolean): any => {
    if (this.hotelChanged) return this.hotelChangedResult();
    if (!this.form?.valid) return this.errorResult(this.translate.instant('validate.format'));
    const raw = this.form.getRawValue();
    if (isEdit) return this.submitEdit(raw);
    return firstValueFrom(this.service.create(buildCreatePayload(raw) as unknown as TaxAndServiceChargeCommand));
  };

  /**
   * Sửa với khoá lạc quan (A-140 C2 — mức thuế phí ảnh hưởng TIỀN): thân `buildEditPayload` + `expectedUpdatedDate` đọc từ bản ghi HIỆN TẠI của hộp (`data.dto` — sau «Lưu» giữ hộp, footer lõi đã thay bằng
   * bản vừa lưu ⇒ mốc MỚI). ERR-STATE (người khác đã đổi Loại / Mức / Trạng thái) ⇒ nạp lại bản mới nhất (footer toast câu của máy chủ). Trả về: phong bì cho footer. Tác dụng phụ: PUT Edit; có thể GET GetById.
   */
  private async submitEdit(raw: unknown): Promise<any> {
    const res = await firstValueFrom(this.service.edit(withEditStamp(buildEditPayload(raw, this.recordId), this.data?.dto) as unknown as TaxAndServiceChargeCommand));
    if (this.hotelChanged) return res;   // khách sạn đổi trong lúc chờ phản hồi ⇒ KHÔNG nạp lại GetById của bản ghi khách sạn cũ (403 trên khách sạn mới); trả nguyên phong bì cho footer
    if (isStaleReply(this.responseAdapter.mutation(res))) this.initFormWithDto((form, data) => { }, (form, rs, data) => { }, TaxAndServiceChargeCommand);
    return res;
  }

  // ── XOÁ (T3) ────────────────────────────────────────────────────────────────

  /** Câu hỏi của hộp xác nhận xoá chuẩn của footer (T3): nêu mức đang sửa («Thuế 8%») + hậu quả «Dịch vụ đã dùng mức này giữ nguyên số phần trăm đã lưu» (R-02-13-8). */
  get deleteConfirmMessage(): string {
    const name = levelName(this.data?.dto ?? this.form.getRawValue(), {
      tax: this.translate.instant(`${this.modulePrefix}.typeTax`),
      serviceCharge: this.translate.instant(`${this.modulePrefix}.typeServiceCharge`),
    });
    return this.translate.instant(`${this.modulePrefix}.confirm.delete.message`, { name });
  }
}
