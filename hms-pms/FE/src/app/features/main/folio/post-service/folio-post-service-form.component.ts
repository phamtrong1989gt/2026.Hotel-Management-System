// post-service/folio-post-service-form.component.ts — M5 «Hộp Thêm giao dịch dịch vụ» (form-dialog create-only, dialog-xl; F-08-02 K13, kể cả bán theo sản phẩm). UI/UX HOÃN (ui-debt.md UI-08-02-1): control có sẵn,
// KHÔNG SCSS riêng. Hỏi «Bạn có muốn tạo không?» trước khi ghi; LƯU & ĐÓNG · LƯU & THÊM MỚI. KHÔNG tính thuế phí ở FE (MỘT hàm FolioMath.Compute ở máy chủ — DEV CHỐT 5): kết quả hiện sau khi ghi.
// `requestId` theo ý định (lessons #22); `expectedDate` = ngày hệ thống của ngữ cảnh (R-08-02-19).
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_TEXT_MAX, FolioServiceOptionDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import {
  buildPostServicePayload, discountLock, isPositiveWithin, isProductService, isWholeMoney, numOrNull, priceReasonRequired, productsIssue, readMoney, roomIdOf, scaleOf,
} from '../folio.util';

export interface FolioPostServiceData extends FolioWriteData {}

/** Một dòng của bảng sản phẩm (dịch vụ BillType 1): số lượng mặc định 0, giá mặc định giá sản phẩm. */
export interface ProductRowVm { productId: number; name: string; defaultPrice: number; quantity: number | null; price: number | null }

@Component({
  selector: 'app-folio-post-service-form',
  templateUrl: './folio-post-service-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioPostServiceFormComponent extends FolioWriteBase implements OnInit {
  selectedService: FolioServiceOptionDTO | null = null;
  productRows: ProductRowVm[] = [];
  serviceOptions: { id: number; name: string }[] = [];
  useRoomOptions: { id: number; name: string }[] = [];
  folioOptions: { id: number; name: string }[] = [];
  private readonly destroyRef = inject(DestroyRef);

  /** Dựng form (mười ô) và bộ giữ mã RequestIntent của lệnh Thêm dịch vụ (một ý định mỗi đơn). */
  constructor(
    dialogRef: MatDialogRef<FolioPostServiceFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioPostServiceData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `service:${data.reservationId}`);
    this.form = this.fb.group({
      serviceId: [null, [(c: AbstractControl) => (c.value === null || c.value === '' ? { required: true } : null)]],
      useReservationRoomId: [null, [(c: AbstractControl) => this.useRoomRule(c)]],
      folioReservationRoomId: [null],
      page: [null, [Validators.required, (c: AbstractControl) => this.pageRule(c)]],
      quantity: [1, [(c: AbstractControl) => this.quantityRule(c)]],
      price: [null, [(c: AbstractControl) => this.priceRule(c)]],
      priceReason: [null, [(c: AbstractControl) => (priceReasonRequired(this.selectedService, numOrNull(this.form?.get('price')?.value)) && !String(c.value ?? '').trim() ? { required: true } : null), Validators.maxLength(FOLIO_TEXT_MAX)]],
      discountRate: [null, [(c: AbstractControl) => this.rateRule(c)]],
      discountPrice: [null, [(c: AbstractControl) => this.discountPriceRule(c)]],
      note: [null, [Validators.maxLength(FOLIO_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn, đăng ký các ô phụ thuộc nhau và nạp ngữ cảnh «service». */
  ngOnInit(): void {
    this.initFormWithDto();
    this.form.get('serviceId')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((id) => this.onServiceChanged(numOrNull(id)));
    this.form.get('price')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.get('priceReason')!.updateValueAndValidity({ emitEvent: false }));
    for (const name of ['discountRate', 'discountPrice']) {
      this.form.get(name)!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.syncDiscountLock());
    }
    this.load();
  }

  /** Tiêu đề hộp. */
  get titleText(): string { return this.translate.instant('folio.post.service.title'); }

  /** Dịch vụ theo sản phẩm: ẩn số lượng / giá, hiện bảng sản phẩm. */
  get productMode(): boolean { return isProductService(this.selectedService); }

  /** Ô «Lý do sửa giá» chỉ hiện khi giá khác niêm yết. */
  get showPriceReason(): boolean { return priceReasonRequired(this.selectedService, numOrNull(this.form?.get('price')?.value)); }

  /** Khi tổng số lượng của bảng sản phẩm chưa hợp lệ. */
  get productsError(): string | null {
    if (!this.productMode) return null;
    const issue = productsIssue(this.productRows, this.context?.maxQuantity ?? 0);
    return issue === null ? null : `folio.err.products.${issue}`;
  }

  /** Nạp ngữ cảnh (kind = service), dựng ba danh sách chọn, điền sẵn Folio / trang theo thẻ đang xem. */
  load(): void {
    this.loadContext('service', null, (ctx) => {
      this.serviceOptions = ctx.services.map((s) => ({
        id: s.id,
        name: `${s.serviceTypeName} › ${s.name} (${this.translate.instant(s.isNET ? 'folio.post.service.net' : 'folio.post.service.notNet')})`,
      }));
      this.folioOptions = ctx.rooms.map((r) => ({ id: r.folioKey, name: r.folioKey === 0 ? 'MAIN' : `${r.code} · ${r.roomCode ?? 'KXĐ'}` }));
      this.rebuildUseRooms();
      if (this.form.get('page')!.value === null) {
        this.form.patchValue({ page: this.data.page && this.data.page !== 100 ? this.data.page : 1, folioReservationRoomId: this.data.folioKey ?? 0 }, { emitEvent: false });
      }
      this.form.get('page')!.updateValueAndValidity({ emitEvent: false });
      this.cdr.markForCheck();
    });
  }

  /** Chọn dịch vụ: giá niêm yết điền sẵn, khoá ô giá khi không cho sửa, dựng bảng sản phẩm, đổi tập phòng chọn được. */
  private onServiceChanged(id: number | null): void {
    this.selectedService = this.context?.services.find((s) => s.id === id) ?? null;
    const price = this.form.get('price')!;
    if (this.selectedService) {
      price.setValue(this.selectedService.price, { emitEvent: false });
      if (this.selectedService.isAllowEditPrice && !this.productMode) price.enable({ emitEvent: false }); else price.disable({ emitEvent: false });
    } else {
      price.setValue(null, { emitEvent: false });
    }
    this.productRows = (this.selectedService?.products ?? []).map((p) => ({ productId: p.productId, name: p.name, defaultPrice: p.price, quantity: 0, price: p.price }));
    this.rebuildUseRooms();
    for (const name of ['useReservationRoomId', 'quantity', 'price', 'priceReason']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Phòng phát sinh: chỉ phòng-đơn (không MAIN); dịch vụ không bắt buộc phòng thì có thêm «Cấp cả đơn» (id 0). */
  private rebuildUseRooms(): void {
    const rooms = (this.context?.rooms ?? []).filter((r) => r.folioKey !== 0).map((r) => ({ id: r.folioKey, name: `${r.code} · ${r.roomCode ?? 'KXĐ'}` }));
    this.useRoomOptions = this.selectedService && !this.selectedService.requireRoom ? [{ id: 0, name: this.translate.instant('folio.post.service.wholeOrder') }, ...rooms] : rooms;
  }

  /** Chiết khấu % và tiền loại trừ nhau: một ô khác 0 thì ô kia khoá. */
  private syncDiscountLock(): void {
    const lock = discountLock(numOrNull(this.form.get('discountRate')!.value), numOrNull(this.form.get('discountPrice')!.value));
    const rate = this.form.get('discountRate')!;
    const price = this.form.get('discountPrice')!;
    if (lock.rateLocked) rate.disable({ emitEvent: false }); else rate.enable({ emitEvent: false });
    if (lock.priceLocked) price.disable({ emitEvent: false }); else price.enable({ emitEvent: false });
  }

  /** Kiểm ô phòng phát sinh: bắt buộc khi dịch vụ đòi phòng. */
  private useRoomRule(control: AbstractControl): { [key: string]: unknown } | null {
    const needs = !!this.selectedService?.requireRoom;
    return needs && roomIdOf(control.value) === null ? { required: true } : null;
  }

  /** Kiểm ô trang trong khoảng 1 đến CF-08. */
  private pageRule(control: AbstractControl): { [key: string]: unknown } | null {
    const max = this.context?.maxPage ?? 99;
    return rangeWithMessage(1, max, 'folio.err.page')(control);
  }

  /** Kiểm ô số lượng theo luật máy chủ (dương, tối đa 3 chữ số lẻ, trong giới hạn); giữ lỗi `moneyInput` của ô tiền (lessons #18). */
  private quantityRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (this.productMode) return null;
    const read = readMoney(control.value, control.errors);
    if (read.kind === 'bad') return control.errors;   // ô giữ chuỗi bị từ chối: để nguyên lỗi `moneyInput` (lessons #18)
    if (read.kind === 'blank') return { required: true };
    return isPositiveWithin(read.value, 3, this.context?.maxQuantity ?? 9999.999) ? null : { quantity: { messageKey: 'folio.err.quantity' } };
  }

  /** Kiểm ô giá: số nguyên đồng không âm; bỏ qua khi ô khoá. */
  private priceRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (this.productMode || control.disabled) return null;
    const read = readMoney(control.value, control.errors);
    if (read.kind === 'bad') return control.errors;
    if (read.kind === 'blank') return { required: true };
    return isWholeMoney(read.value) ? null : { wholeMoney: { messageKey: 'folio.err.wholeMoney' } };
  }

  /** Kiểm ô chiết khấu %: từ 0 đến 100, tối đa 3 chữ số lẻ. */
  private rateRule(control: AbstractControl): { [key: string]: unknown } | null {
    const read = readMoney(control.value, control.errors);
    if (read.kind === 'bad') return control.errors;
    if (read.kind === 'blank') return null;
    return read.value >= 0 && read.value <= 100 && scaleOf(read.value) <= 3 ? null : { rate: { messageKey: 'folio.err.rate' } };
  }

  /** Kiểm ô chiết khấu tiền: số nguyên đồng không âm. */
  private discountPriceRule(control: AbstractControl): { [key: string]: unknown } | null {
    const read = readMoney(control.value, control.errors);
    if (read.kind === 'bad') return control.errors;
    if (read.kind === 'blank') return null;
    return isWholeMoney(read.value) ? null : { wholeMoney: { messageKey: 'folio.err.wholeMoney' } };
  }

  /** Cập nhật số lượng / giá của một dòng sản phẩm (ô nhập thuần của bảng). */
  setRow(row: ProductRowVm, key: 'quantity' | 'price', value: unknown): void {
    const n = typeof value === 'number' ? value : value === '' || value === null || value === undefined ? null : Number(value);
    row[key] = n === null || Number.isNaN(n) ? null : n;
    this.cdr.markForCheck();
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if (!this.canSend || !this.form.valid || this.productsError) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Hỏi «Bạn có muốn tạo không?» rồi gửi lệnh Thêm dịch vụ theo ý định. */
  private async save(): Promise<any> {
    const ok = await this.askConfirm({
      title: this.translate.instant('folio.post.service.confirmTitle'), message: this.translate.instant('folio.post.service.confirmMessage'),
      icon: 'help_outline', variant: 'primary', okLabel: this.translate.instant('folio.post.create'), cancelLabel: this.translate.instant('folio.back'),
    });
    if (!ok || this.destroyed) return null;
    const draft = buildPostServicePayload(this.form.getRawValue(), this.reservationId, this.selectedService, this.productRows, this.expectedDate, '');
    return this.submit(draft, (requestId) => this.service.postService({ ...draft, requestId }), { kind: 'service', paymentKind: null });
  }

  /** «Lưu & thêm mới» đưa form về giá trị lúc mở: điền lại trang / Folio và bỏ dịch vụ đã chọn. */
  afterResetForNext = (): void => {
    this.selectedService = null;
    this.productRows = [];
    this.lastResult = null;
    this.form.patchValue({ quantity: 1, page: this.data.page && this.data.page !== 100 ? this.data.page : 1, folioReservationRoomId: this.data.folioKey ?? 0 }, { emitEvent: false });
    this.form.get('price')!.enable({ emitEvent: false });
    this.cdr.markForCheck();
  };
}
