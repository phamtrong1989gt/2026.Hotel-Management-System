// consent/customer-consent.component.ts — F-03-04 M1 «Đồng ý nhận thông báo» (screens.yaml extraScreens CustomerConsentForm, dialog-md; UI-03-04-1…7). Mở từ dòng khách hoặc chồng lên hộp khách.
// Hai hàng công tắc (Email, SMS) + «Cập nhật bởi … lúc …» + nguồn khi đang bật + ghi chú phạm vi của việc tắt. Footer chỉ Đóng · Lưu (khoá khi chưa đổi công tắc nào / đang xử lý); không xác nhận.
// Nạp lại dòng mới nhất (GetConsents) khi mở. Khách đã ẩn danh hoá / đã gộp: chỉ cảnh báo, không có hàng kênh (R-03-04-8). Chỉ gửi kênh ĐÃ ĐỔI (không đè kênh khác bằng giá trị cũ).
// Lỗi (đang cập nhật, khách đổi trạng thái): toast cảnh báo, GIỮ hộp, nạp lại và đưa công tắc về giá trị mới nạp.

import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { formatDate } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { FormBuilder } from '@angular/forms';
import { TranslateService } from '@ngx-translate/core';
import { RESPONSE_ADAPTER } from '@core/base/response-adapter';
import { AppCommonService } from '@core/services/app.common.service';
import { RoleContextService } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { CheckRolesDirective } from '@core/services/app.check-role';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { CUSTOMER_CONSENT_CHANNEL, CustomerConsent, CustomerConsentSheet, CustomerDTO } from '../customer.model';
import { CustomerService } from '../customer.service';
import { changedConsents, consentMetaKey, consentSheetOf, positiveIntOrNull } from '../customer.util';

/** Dữ liệu mở hộp: bản ghi khách (dòng lưới / hồ sơ của hộp đang mở) + khoá quyền của màn. */
export interface CustomerConsentDialogData {
  dto: CustomerDTO;
  roleKey: any;
  viewedHotelId?: number | null;
}

@Component({
  selector: 'app-customer-consent',
  templateUrl: './customer-consent.component.html',
  imports: [SharedModule],
  providers: [CustomerService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class CustomerConsentComponent implements OnInit {
  readonly data = inject<CustomerConsentDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<CustomerConsentComponent>>(MatDialogRef);
  private readonly service = inject(CustomerService);
  private readonly responseAdapter = inject(RESPONSE_ADAPTER);
  private readonly roleContext = inject(RoleContextService);
  private readonly gSnack = inject(GSnackbarService);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);

  private readonly appCommon = inject(AppCommonService);

  /** Hai công tắc của hộp (screens.yaml emailAllowed · smsAllowed). */
  readonly form = inject(FormBuilder).group({ emailAllowed: [false], smsAllowed: [false] });
  controlOptions: any = this.appCommon.getAllControlOptions(this.form, 'customer.consent');

  /** Dữ liệu hộp đã nạp; null = đang nạp hoặc lỗi. */
  sheet: CustomerConsentSheet | null = null;
  loading = true;
  saving = false;

  /** Nạp dòng đồng ý mới nhất khi mở hộp. */
  ngOnInit() {
    this.load();
  }

  /** GET GetConsents và đổ công tắc theo giá trị MỚI NHẤT; lỗi / dữ liệu lạ ⇒ `sheet` null (không cho lưu). */
  load(): void {
    const id = positiveIntOrNull(this.data.dto?.id);
    if (id === null) { this.loading = false; return; }
    this.loading = true;
    this.service.getConsents(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const mutation = this.responseAdapter.mutation(res);
        this.sheet = mutation.ok ? consentSheetOf(this.responseAdapter.payload<unknown>(res)) : null;
        if (!mutation.ok && mutation.message) this.gSnack.warn({ title: mutation.message });
        this.fillSwitches();
        this.loading = false;
        this.cdr.markForCheck();
      },
      error: () => { this.sheet = null; this.loading = false; this.cdr.markForCheck(); },
    });
  }

  /** Đưa công tắc về giá trị đang lưu; người không có quyền Sửa chỉ xem. */
  private fillSwitches(): void {
    this.form.reset({ emailAllowed: this.emailRow?.isAllowed === true, smsAllowed: this.smsRow?.isAllowed === true });
    if (this.canEdit) this.form.enable({ emitEvent: false });
    else this.form.disable({ emitEvent: false });
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, 'customer.consent');   // ct-field đọc trạng thái khoá từ ảnh chụp
  }

  /** Có quyền lưu công tắc (Customer/Edit). */
  get canEdit(): boolean {
    return CheckRolesDirective.allowed(this.data.roleKey?.Edit, this.roleContext.allowActions);
  }

  /** Dòng kênh Email đã nạp. */
  get emailRow(): CustomerConsent | null {
    return this.rowOf(CUSTOMER_CONSENT_CHANNEL.email);
  }

  /** Dòng kênh SMS đã nạp. */
  get smsRow(): CustomerConsent | null {
    return this.rowOf(CUSTOMER_CONSENT_CHANNEL.sms);
  }

  /** Dòng của một kênh trong dữ liệu đã nạp; không có ⇒ null. */
  private rowOf(channel: number): CustomerConsent | null {
    return this.sheet?.channels.find((x) => x.channel === channel) ?? null;
  }

  /** Câu phụ dưới công tắc: người đổi và thời điểm (UI-03-04-3). */
  meta(row: CustomerConsent): string {
    const time = row.changedDate ? formatDate(row.changedDate, 'dd/MM/yyyy HH:mm', 'en-US') : '';
    return this.translate.instant(consentMetaKey(row), { name: row.changedUserName ?? '', time });
  }

  /** Các kênh người dùng đã đổi so với lúc nạp. */
  get changes(): Array<{ channel: number; isAllowed: boolean }> {
    if (!this.sheet || this.sheet.isReadOnly) return [];
    const value = this.form.getRawValue();
    return changedConsents(this.sheet.channels, { [CUSTOMER_CONSENT_CHANNEL.email]: value.emailAllowed, [CUSTOMER_CONSENT_CHANNEL.sms]: value.smsAllowed });
  }

  /** Lưu các kênh đã đổi (PUT SaveConsents): thành công ⇒ toast + đóng; bị từ chối / lỗi ⇒ giữ hộp và nạp lại. */
  save(): void {
    const channels = this.changes;
    if (!this.sheet || this.saving || !this.canEdit || channels.length === 0) return;
    this.saving = true;
    this.service.saveConsents({ customerId: this.sheet.customerId, hotelId: this.data.viewedHotelId ?? null, channels }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        this.saving = false;
        const mutation = this.responseAdapter.mutation(res);
        if (mutation.ok) {
          this.gSnack.success({ title: this.translate.instant('customer.consent.saved') });
          this.dialogRef.close(res);
          return;
        }
        this.gSnack.warn({ title: mutation.message ?? '' });
        this.load();
      },
      error: () => { this.saving = false; this.load(); },
    });
  }

  /** Nút Đóng / × của đầu hộp. */
  readonly close = (): void => this.dialogRef.close();
}
