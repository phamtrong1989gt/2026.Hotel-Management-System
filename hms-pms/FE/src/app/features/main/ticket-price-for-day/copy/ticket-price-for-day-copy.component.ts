// copy/ticket-price-for-day-copy.component.ts — M2 «Hộp sao chép giá» (screens.yaml TicketPriceForDayCopyForm, form-dialog `dialog-xl`; F-04-01 R-04-01-29…39): ba nhóm Nguồn · Đích · Điều chỉnh + bảng xem trước phân trang máy chủ.
// Xem trước KHÔNG ghi; đổi một tham số ⇒ xoá bảng, khoá «Áp dụng sao chép»; áp dụng gửi lại đúng tham số + PreviewDigest, hộp xác nhận M5. Thiết kế UI/UX HOÃN (DEV CHỐT 5) — bản cơ bản theo control sẵn có.

import { ChangeDetectionStrategy, Component, ElementRef, Inject, Injector, OnDestroy, OnInit, inject } from '@angular/core';
import { Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { PageEvent } from '@angular/material/paginator';
import { firstValueFrom, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import {
  CopyDayPriceCommand, DAY_PRICE_ADJUST, DAY_PRICE_DIRECTION, DAY_PRICE_OVERWRITE, DAY_PRICE_PREVIEW_PAGE_SIZE, DAY_PRICE_PREVIEW_PAGE_SIZES,
  DayPriceCopyCellDTO, DayPriceCopyPreviewDTO, DayPriceOptionsDTO, DayPriceRoomTypeOptionDTO, DayPriceWriteResultDTO,
} from '../ticket-price-for-day.model';
import { TicketPriceForDayService } from '../ticket-price-for-day.service';
import { displayDate, groupChoices, isRoomTypeRejection, keepOfferedRoomTypes, monthRange, priceText } from '../ticket-price-for-day.util';
import {
  DayPriceCopyFormValue, buildCopyCommand, clearCopyFieldErrors, copyBlockReason, copyError, copyErrorCount, copyFieldError, copyFingerprint, copySkipCount, copyStatusView, placeCopyFieldError,
} from '../ticket-price-for-day-copy.util';

@Component({
  selector: 'app-ticket-price-for-day-copy',
  templateUrl: './ticket-price-for-day-copy.component.html',
  imports: [SharedModule],
  providers: [TicketPriceForDayService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class TicketPriceForDayCopyComponent extends BaseDialogModuleComponent<DayPriceCopyPreviewDTO, CopyDayPriceCommand, TicketPriceForDayService> implements OnInit, OnDestroy {
  /** Phần tử gốc của hộp — vùng `focusFirstInvalid` tìm ô lỗi đầu khi bấm «Xem trước» còn ô sai. */
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  override moduleName = 'TicketPriceForDay';
  override modulePrefix = 'ticket-price-for-day';

  readonly pageSizes = DAY_PRICE_PREVIEW_PAGE_SIZES;
  readonly keepMode = DAY_PRICE_ADJUST.keep;
  readonly percentMode = DAY_PRICE_ADJUST.percent;

  roomChoices: DayPriceRoomTypeOptionDTO[] = [];
  groupSelect: { id: number; name: string }[] = [];
  adjustModes: { id: number; name: string }[] = [];
  directions: { id: number; name: string }[] = [];
  overwriteModes: { id: number; name: string }[] = [];

  preview: DayPriceCopyPreviewDTO | null = null;
  /** Lệnh đã dùng để dựng bảng đang hiện — đổi trang và Áp dụng gửi lại đúng lệnh này. */
  private previewCommand: CopyDayPriceCommand | null = null;
  private previewFingerprint = '';
  pageSize = DAY_PRICE_PREVIEW_PAGE_SIZE;
  isLoadingPreview = false;
  isApplying = false;

  readonly columns: SimpleTableColumn<DayPriceCopyCellDTO>[] = [
    { key: 'no', label: 'ticket-price-for-day.col.no', type: 'number', width: '4rem' },
    { key: 'roomTypeCode', label: 'ticket-price-for-day.col.roomType', value: (row) => `${row.roomTypeCode} — ${row.roomTypeName}` },
    { key: 'day', label: 'ticket-price-for-day.col.date', value: (row) => displayDate(row.sourceDate) },
    { key: 'sourcePrice', label: 'ticket-price-for-day.col.sourcePrice', align: 'end', value: (row) => priceText(row.sourcePrice) },
    { key: 'targetPrice', label: 'ticket-price-for-day.col.targetPrice', align: 'end', value: (row) => priceText(row.targetPrice) },
    { key: 'newPrice', label: 'ticket-price-for-day.col.newPrice', align: 'end', value: (row) => priceText(row.newPrice) },
    { key: 'status', label: 'ticket-price-for-day.col.status' },
  ];

  /** Khoá theo dõi dòng của bảng xem trước (mặc định của bảng là số thứ tự): số thứ tự ô sao chép (`no`, duy nhất trong một lần xem trước). */
  readonly trackCell = (_index: number, row: DayPriceCopyCellDTO): number => row.no;

  /** Dấu × ở đầu hộp: đang Áp dụng sao chép thì KHÔNG đóng được (g-dialog-header [canClose]). */
  readonly canClose = () => !this.isApplying;

  private options: DayPriceOptionsDTO | null = null;
  private previewSubscription?: Subscription;
  private optionsSubscription?: Subscription;
  private readonly subscriptions = new Subscription();

  /** Dựng form ba nhóm tham số với giá trị mặc định (không điều chỉnh · cộng · bỏ qua ô đích đã có giá) và ô điều khiển. */
  constructor(
    dialogRef: MatDialogRef<TicketPriceForDayCopyComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: null; modulePrefix: string; roleKey: any; moduleName?: string },
    injector: Injector,
  ) {
    super(injector, TicketPriceForDayService, dialogRef);
    const month = monthRange();
    this.form = this.fb.group({
      sourcePartnerGroupId: [null, [Validators.required]],
      sourceFromDate: [month.fromDate, [Validators.required]],
      sourceToDate: [month.toDate, [Validators.required]],
      targetPartnerGroupId: [null, [Validators.required]],
      roomTypeIds: [[], [Validators.required]],
      adjustMode: [DAY_PRICE_ADJUST.keep],
      adjustDirection: [DAY_PRICE_DIRECTION.add],
      adjustValue: [null],
      overwriteMode: [DAY_PRICE_OVERWRITE.skip],
    });
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, this.modulePrefix);
  }

  /** Dựng nhãn lựa chọn, theo dõi đổi ngôn ngữ / đổi tham số, nạp loại phòng và nhóm đang Sử dụng. */
  ngOnInit() {
    this.render();
    this.subscriptions.add(this.translate.onLangChange.subscribe(() => this.render()));
    this.subscriptions.add(this.form.valueChanges.subscribe(() => this.onParametersChanged()));
    this.loadOptions();
  }

  /** Huỷ lượt xem trước, lượt nạp ô chọn đang chạy và mọi đăng ký. */
  ngOnDestroy() {
    this.previewSubscription?.unsubscribe();
    this.optionsSubscription?.unsubscribe();
    this.subscriptions.unsubscribe();
  }

  /** Nạp loại phòng và nhóm đang Sử dụng. @param then việc làm sau khi ô chọn đã nạp lại thành công. */
  private loadOptions(then?: () => void) {
    this.optionsSubscription?.unsubscribe();   // lượt cũ về sau không được ghi đè lượt mới
    this.optionsSubscription = this.service.options().subscribe({
      next: (res) => {
        const result = this.responseAdapter.mutation(res);
        if (!result.ok) { this.gSnack.warn({ title: result.message ?? '' }); return; }
        this.options = this.responseAdapter.payload<DayPriceOptionsDTO>(res) ?? null;
        this.render();
        then?.();
        this.cdr.markForCheck();
      },
    });
  }

  /** Dựng lại danh sách của các ô chọn theo ngôn ngữ hiện tại (mảng mới để control vẽ lại). */
  private render() {
    const text = (key: string) => this.translate.instant(`ticket-price-for-day.${key}`);
    this.roomChoices = this.options?.roomTypes ?? [];
    this.groupSelect = groupChoices(this.options?.partnerGroups ?? [], text('noPriceSuffix'));
    this.adjustModes = [
      { id: DAY_PRICE_ADJUST.keep, name: text('adjust.keep') },
      { id: DAY_PRICE_ADJUST.percent, name: text('adjust.percent') },
      { id: DAY_PRICE_ADJUST.amount, name: text('adjust.amount') },
    ];
    this.directions = [{ id: DAY_PRICE_DIRECTION.add, name: text('direction.add') }, { id: DAY_PRICE_DIRECTION.subtract, name: text('direction.subtract') }];
    this.overwriteModes = [{ id: DAY_PRICE_OVERWRITE.skip, name: text('overwrite.skip') }, { id: DAY_PRICE_OVERWRITE.overwrite, name: text('overwrite.overwrite') }];
  }

  /** Giá trị hiện tại của form sao chép. */
  private get value(): DayPriceCopyFormValue {
    return this.form.getRawValue() as DayPriceCopyFormValue;
  }

  /** Có chọn điều chỉnh (hiện ô Hướng và Giá trị). */
  get hasAdjust(): boolean {
    return this.form.get('adjustMode')?.value !== this.keepMode;
  }

  /** Lý do đang khoá Áp dụng sao chép của bảng đang hiện. */
  get blockReason() {
    return this.preview ? copyBlockReason(this.preview) : null;
  }

  // ── ĐỔI KHÁCH SẠN KHI HỘP ĐANG MỞ (A-142 — Dev chốt theo đề xuất reviewer 2026-12-03; khuôn floor-edit, lessons #25) ──────────

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ không Xem trước / Áp dụng nữa (loại phòng, nhóm, bảng xem trước thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại. */
  hotelChanged = false;

  /** Ngữ cảnh đổi khi hộp đang mở (lõi gọi): đơn vị khác lúc mở ⇒ bật `hotelChanged`, bỏ bảng xem trước (khoá «Áp dụng sao chép»). Tham số: `change` sự kiện ngữ cảnh. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account' || sameHotel(this.openedDepartment, this.roleContext.currentDepartment)) return;
    this.hotelChanged = true;
    this.clearPreview();
    this.cdr.markForCheck();
  }

  /** Báo «khách sạn đã đổi» khi người dùng còn bấm Xem trước / Áp dụng. Trả về: true khi đã chặn. */
  private blockedByHotelChange(): boolean {
    if (!this.hotelChanged) return false;
    this.gSnack.warn({ title: this.translate.instant('ticket-price-for-day.hotelChanged') });
    return true;
  }

  /** Được bấm Áp dụng sao chép: có bảng, không bị khoá, không đang chạy, có quyền Sửa (R-04-01-36), khách sạn chưa đổi (A-142). */
  get canApply(): boolean {
    return !this.hotelChanged && !!this.preview && !this.blockReason && !this.isApplying && !this.isLoadingPreview && this.hasRole(this.data.roleKey?.Edit);
  }

  /** Tổng số ô bỏ qua của bảng đang hiện. */
  get skipCount(): number { return this.preview ? copySkipCount(this.preview) : 0; }

  /** Tổng số ô lỗi của bảng đang hiện. */
  get errorCount(): number { return this.preview ? copyErrorCount(this.preview) : 0; }

  /** Pill trạng thái (khoá chữ + lớp màu) của một dòng xem trước. */
  statusView(row: DayPriceCopyCellDTO) { return copyStatusView(row.status); }

  /** Đổi một tham số sau Xem trước ⇒ xoá bảng, khoá Áp dụng sao chép (R-04-01-36). */
  private onParametersChanged() {
    this.clearFieldErrors();   // câu lỗi phụ thuộc nhiều ô (92 ngày, trùng nguồn / đích) không được ở lại sau khi sửa ô khác
    if (this.previewCommand && copyFingerprint(this.value) !== this.previewFingerprint) this.clearPreview();
  }

  /** Bỏ câu lỗi nghiệp vụ / máy chủ đã đặt tay trên các ô (validator của ô chạy lại). */
  private clearFieldErrors() {
    clearCopyFieldErrors(Object.values(this.form.controls));
  }

  /** Bỏ bảng xem trước và lượt tải đang chạy — Áp dụng sao chép khoá lại. */
  private clearPreview() {
    this.previewSubscription?.unsubscribe();
    this.isLoadingPreview = false;
    this.preview = null;
    this.previewCommand = null;
    this.previewFingerprint = '';
  }

  /** «Xem trước»: kiểm điều kiện ở giao diện (thiếu ⇒ báo dưới đúng ô, KHÔNG gọi máy chủ) rồi gọi trang 1. */
  loadPreview() {
    if (this.isLoadingPreview || this.isApplying) return;
    if (this.blockedByHotelChange()) return;
    this.clearFieldErrors();
    const error = copyError(this.value);
    if (error) {
      this.form.markAllAsTouched();
      this.showError(error.field, this.translate.instant(error.key));
      this.cdr.detectChanges();
      void focusFirstInvalid(this.host.nativeElement);   // con trỏ tới ô lỗi ĐẦU theo DOM (luật «Validate chuẩn form» (4); ui-snap probe bước c)
      return;
    }
    const command = buildCopyCommand(this.value);
    this.clearPreview();
    this.previewCommand = command;
    this.previewFingerprint = copyFingerprint(this.value);
    this.fetchPage(command, 1, null);
  }

  /** Đổi trang / cỡ trang của bảng xem trước bằng đúng lệnh đã dựng bảng. */
  changePage(event: PageEvent) {
    if (!this.previewCommand || !this.preview) return;
    this.pageSize = event.pageSize;
    this.fetchPage(this.previewCommand, event.pageIndex + 1, this.preview.previewDigest);
  }

  /** @param expectedDigest mã băm của bảng đang xem; trang mới mang mã KHÁC nghĩa là giá đã đổi ⇒ bỏ bảng, yêu cầu xem trước lại. */
  private fetchPage(command: CopyDayPriceCommand, pageIndex: number, expectedDigest: string | null) {
    this.previewSubscription?.unsubscribe();
    this.isLoadingPreview = true;
    this.previewSubscription = this.service.copyPreview({ ...command, pageIndex, pageSize: this.pageSize }).subscribe({
      next: (res) => {
        this.isLoadingPreview = false;
        const result = this.responseAdapter.mutation(res);
        const data = this.responseAdapter.payload<DayPriceCopyPreviewDTO>(res) ?? null;
        if (!result.ok || !data) {
          this.clearPreview();
          this.showRefusal(result.field, result.message ?? '');
        } else if (expectedDigest && data.previewDigest !== expectedDigest) {
          this.clearPreview();
          this.gSnack.warn({ title: this.translate.instant('ticket-price-for-day.err.previewStale') });
        } else {
          this.preview = data;
        }
        this.cdr.markForCheck();
      },
      error: () => { this.clearPreview(); this.cdr.markForCheck(); },
    });
  }

  /**
   * Máy chủ từ chối Xem trước / Áp dụng sao chép. Loại phòng đã ngừng (R-04-01-51) ⇒ bỏ bảng xem trước, nạp lại ô chọn, bỏ loại đã ngừng khỏi ô Loại phòng,
   * giữ câu báo dưới ô đó (hộp không đóng); lỗi khác ⇒ chỉ đặt câu báo.
   */
  private showRefusal(field: string | undefined, message: string) {
    if (!isRoomTypeRejection(field)) { this.showError(field, message); return; }
    this.clearPreview();
    this.showError(field, message);
    this.loadOptions(() => {
      const control = this.form.get('roomTypeIds')!;
      const kept = keepOfferedRoomTypes(control.value, this.roomChoices);
      if (kept.length === (control.value ?? []).length) return;
      control.setValue(kept);   // đổi tham số xoá câu lỗi đặt tay (onParametersChanged) ⇒ đặt lại ngay sau
      this.showError(field, message);
    });
  }

  /** Lỗi đặt dưới đúng ô theo dạng control đó vẽ được; ô không vẽ được lỗi (nhóm nút, không rõ trường) ⇒ thông báo nhanh. */
  private showError(field: string | null | undefined, message: string) {
    const placed = copyFieldError(field, message, this.form.get('adjustMode')?.value);
    const control = placed ? this.form.get(placed.field) : null;
    if (!placed || !control) { this.gSnack.warn({ title: message }); return; }
    placeCopyFieldError(control, placed.errors);
  }

  /** Tên một nhóm đối tác trong ô chọn đã nạp ('' khi không còn). */
  private groupName(id: number): string {
    return this.options?.partnerGroups.find((g) => g.id === id)?.name ?? '';
  }

  /** «Áp dụng sao chép»: hộp M5 (số ô tạo mới, cập nhật) → máy chủ tính lại và so PreviewDigest (R-04-01-37). Lỗi ⇒ giữ hộp. */
  async applyCopy() {
    if (!this.canApply || !this.preview || !this.previewCommand) return;
    const preview = this.preview;
    const command = this.previewCommand;
    const data: ConfirmationDialogData = {
      title: this.translate.instant('ticket-price-for-day.confirm.copy.title'),
      // Nêu chiều chép và khoảng ngày trước câu hậu quả (cùng kiểu hộp Xoá giá).
      message: [
        this.translate.instant('ticket-price-for-day.confirm.copy.scope', {
          source: this.groupName(command.sourcePartnerGroupId), target: this.groupName(command.targetPartnerGroupId),
          from: displayDate(command.sourceFromDate), to: displayDate(command.sourceToDate),
        }),
        this.translate.instant('ticket-price-for-day.confirm.copy.message', { created: preview.createCount, updated: preview.updateCount }),
      ].join('\n'),
      variant: 'primary',
      okLabel: this.translate.instant('ticket-price-for-day.copy.apply'),
      cancelLabel: this.translate.instant('ticket-price-for-day.cancel'),
    };
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    const ok = !!(await firstValueFrom(ref.afterClosed()));
    if (!ok || this.preview !== preview) return;   // Từ chối: giữ hộp và bảng xem trước
    if (this.blockedByHotelChange()) return;      // khách sạn đổi trong lúc hộp M5 mở ⇒ không gửi (lessons #25)

    this.isApplying = true;
    this.subscriptions.add(this.service.copyApply({ ...command, previewDigest: preview.previewDigest }).subscribe({
      next: (res) => {
        this.isApplying = false;
        const result = this.responseAdapter.mutation(res);
        if (!result.ok) {
          this.showRefusal(result.field, result.message ?? '');
        } else {
          const written = this.responseAdapter.payload<DayPriceWriteResultDTO>(res);
          this.gSnack.success({ title: this.translate.instant('ticket-price-for-day.copy.done', { created: written?.createdCount ?? 0, updated: written?.updatedCount ?? 0, skipped: written?.skippedCount ?? 0 }) });
          this.close({ targetPartnerGroupId: command.targetPartnerGroupId });
        }
        this.cdr.markForCheck();
      },
      error: () => { this.isApplying = false; this.cdr.markForCheck(); },
    }));
  }
}
