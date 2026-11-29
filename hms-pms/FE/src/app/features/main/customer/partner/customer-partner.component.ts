// partner/customer-partner.component.ts — M5 «Tạo đối tác từ khách này» (screens.yaml extraScreens CustomerPartnerForm, dialog-lg; F-03-03 R-03-03-55…57) + mở M6 cảnh báo trùng đối tác.
// Bảy ô, hai nhóm: «Phân loại» Nhóm nguồn khách* (KHÔNG điền sẵn), Mã* («KH{id}»); «Thông tin đối tác» Tên* (từ họ tên), Điện thoại (từ khách), MST · Email · Địa chỉ để trống.
// Nạp hồ sơ MỚI NHẤT trước khi điền sẵn; không nạp được hoặc hồ sơ chỉ đọc ⇒ khoá Lưu. Ghi bằng Customer/CreatePartner (luật của module Partner — một nơi giữ luật); KHÔNG đổi hồ sơ khách.
// LƯU hai bước: máy chủ trả `field = ConfirmWarnings` → Partner/FindDuplicates → M6 → «Vẫn tạo mới» gửi lại; «Dùng hồ sơ này» đóng cả hộp, không ghi. Thành công: «Đã tạo đối tác [Name]» + nút «Mở Đối tác» (có quyền Partner/Index).
// CẢNH BÁO MỀM dưới ô MST / Địa chỉ như form đối tác (R-03-02-13; dùng ĐÚNG `softWarningKeys` của module Đối tác, khoá i18n `partner.warn.*`) — không chặn Lưu.
// Dữ liệu khách đi trong thân yêu cầu; không lên URL, console hay storage. ⚠️ ngOnInit KHÔNG `override`.

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { Observable, firstValueFrom, of } from 'rxjs';
import { notBlank } from '@core/utils/field-validators.util';
import { serverErrorText } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { roleKeyOf } from '@ui/base/object-history';
import { CUSTOMER_PARTNER_MAX_LENGTH, CustomerDTO, CustomerPartnerDuplicate, CustomerPartnerGroupOption } from '../customer.model';
import { CustomerService } from '../customer.service';
import { softWarningKeys } from '../../partner/partner.util';
import {
  CustomerPartnerPayload, DuplicateChoice, buildPartnerDuplicateQuery, buildPartnerPayload, createdPartnerOf, duplicateChoiceOf, duplicateRowsOf, emailRuleBroken, groupOptionsOf, isDuplicateWarning,
  isRowLocked, partnerPrefill, positiveIntOrNull, saveWithDuplicateGate,
} from '../customer.util';
import { CustomerPartnerDuplicateComponent } from '../partner-duplicate/customer-partner-duplicate.component';

/** Dữ liệu mở hộp: dòng khách nguồn + khoá quyền Partner/Edit. */
export interface CustomerPartnerDialogData {
  dto: CustomerDTO;
  command?: unknown;
  roleKey: any;
  modulePrefix: string;
  moduleName: string;
  viewedHotelId?: number | null;
  partnerEditRole: string | number;
}

@Component({
  selector: 'app-customer-partner',
  templateUrl: './customer-partner.component.html',
  imports: [SharedModule, CtSelectForApiComponent],
  providers: [CustomerService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class CustomerPartnerComponent
  extends BaseDialogModuleComponent<CustomerDTO, CustomerPartnerPayload, CustomerService>
  implements OnInit {

  override modulePrefix = 'customer.partner';

  /** URL ô chọn Nhóm nguồn khách. */
  groupApiUrl = '';
  /** Danh sách nhóm BAN ĐẦU của ô chọn. */
  groupOptions$: Observable<CustomerPartnerGroupOption[]> = of([]);
  /** TRUE khi máy chủ trả danh sách nhóm đang Sử dụng RỖNG (không phải lỗi tải). */
  noActiveGroup = false;
  /** TRUE khi không nạp được hồ sơ mới nhất hoặc hồ sơ chỉ đọc ⇒ khoá Lưu. */
  blocked = false;
  /** TRUE sau khi đã điền sẵn từ hồ sơ mới nhất. */
  ready = false;

  private readonly destroyRef = inject(DestroyRef);

  /** Dựng hộp: gắn service + dialogRef và khai form (khớp `CreatePartnerFromCustomerCommand`). */
  constructor(
    dialogRef: MatDialogRef<CustomerPartnerComponent>,
    @Inject(MAT_DIALOG_DATA)
    public override data: CustomerPartnerDialogData,
    injector: Injector,
  ) {
    super(injector, CustomerService, dialogRef);
    this.form = this.fb.group({
      partnerGroupId: [null, [Validators.required]],                                                                           // R-03-03-55
      code: [null, [Validators.required, notBlank, Validators.maxLength(CUSTOMER_PARTNER_MAX_LENGTH.code)]],
      name: [null, [Validators.required, notBlank, Validators.maxLength(CUSTOMER_PARTNER_MAX_LENGTH.name)]],
      phone: [null, [Validators.maxLength(CUSTOMER_PARTNER_MAX_LENGTH.phone)]],
      taxCode: [null, [Validators.maxLength(CUSTOMER_PARTNER_MAX_LENGTH.taxCode)]],
      email: [null, [Validators.maxLength(CUSTOMER_PARTNER_MAX_LENGTH.email), (c: AbstractControl) => this.emailShape(c)]],
      address: [null, [Validators.maxLength(CUSTOMER_PARTNER_MAX_LENGTH.address)]],
    });
  }

  /** Dựng nhãn ô, nạp hồ sơ khách mới nhất để điền sẵn, nạp nhóm nguồn khách. */
  ngOnInit() {
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, 'customer.partner');
    this.groupApiUrl = this.service.partnerGroupSearchUrl;
    this.loadCustomer();
    this.loadGroups();
  }

  /** GetById (kèm khách sạn của bản ghi) rồi điền sẵn (R-03-03-55); lỗi / hồ sơ chỉ đọc ⇒ khoá Lưu. */
  loadCustomer(): void {
    const id = positiveIntOrNull(this.data.dto?.id);
    const hotelId = positiveIntOrNull(this.data.dto?.hotelId);
    if (id === null) { this.blocked = true; return; }
    this.isProcess.initData = true;
    this.blocked = false;
    this.service.getById(id, hotelId === null ? undefined : { hotelId }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const mutation = this.responseAdapter.mutation(res);
        const fresh = mutation.ok ? this.responseAdapter.payload<CustomerDTO | null>(res) : null;
        this.blocked = !fresh || isRowLocked(fresh);
        if (fresh && !this.blocked) { this.form.patchValue(partnerPrefill(fresh)); this.ready = true; }
        if (!mutation.ok && mutation.message) this.gSnack.warn({ title: mutation.message });
        this.isProcess.initData = false;
        this.cdr.markForCheck();
      },
      error: () => { this.blocked = true; this.isProcess.initData = false; this.cdr.markForCheck(); },
    });
  }

  /** Nạp nhóm đang Sử dụng (từ khoá trống) cho ô chọn; lỗi / phản hồi lạ ⇒ danh sách rỗng và KHÔNG báo «chưa có nhóm». */
  private loadGroups(): void {
    this.service.searchPartnerGroups('').pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const list = this.responseAdapter.mutation(res).ok ? groupOptionsOf(this.responseAdapter.payload<unknown>(res)) : null;
        this.groupOptions$ = of(list ?? []);
        this.noActiveGroup = list !== null && list.length === 0;
        this.cdr.markForCheck();
      },
      error: () => { this.noActiveGroup = false; this.cdr.markForCheck(); },
    });
  }

  /** Chọn nhóm ⇒ ghi vào ô `partnerGroupId` (mục trống ⇒ null ⇒ «bắt buộc»). */
  onGroupPicked(value: unknown): void {
    const control = this.form.get('partnerGroupId');
    if (!control) return;
    control.setValue(positiveIntOrNull(value));
    control.markAsDirty();
    control.markAsTouched();
    this.cdr.markForCheck();
  }

  /** Câu lỗi dưới ô nhóm (`ct-select-for-api` không phải CVA): lỗi MÁY CHỦ hoặc «bắt buộc» sau khi chạm; '' khi hợp lệ. */
  get groupError(): string {
    const control = this.form.get('partnerGroupId');
    const server = serverErrorText(control);
    if (server) return server;
    return control?.touched && control.errors?.['required'] ? this.translate.instant('validate.required') : '';
  }

  /** Khoá i18n cảnh báo mềm của ô MST / Địa chỉ theo giá trị đang nhập (R-03-02-13); đối tác tạo từ khách không bao giờ là đối tác mặc định (mã KHACH_LE bị từ chối). Chưa điền sẵn xong ⇒ chưa cảnh báo. */
  get softWarnings(): { taxCode: string; address: string } {
    if (!this.ready) return { taxCode: '', address: '' };
    const raw = this.form.getRawValue();
    return softWarningKeys({ taxCode: raw.taxCode, address: raw.address, isDefault: false });
  }

  /** Validator email theo luật của lõi (cùng cách form đối tác). */
  private emailShape(control: AbstractControl): ValidationErrors | null {
    return emailRuleBroken(control.value, null) ? { customerEmail: { messageKey: 'customer.emailInvalid' } } : null;
  }

  /** Lưu CHUẨN của hộp: form hợp lệ và hồ sơ ghi được ⇒ `createPartner`. Trả `null` khi hộp tự báo / không ghi. */
  override saveApi = (): any => {
    if (!this.form?.valid || this.blocked || !this.ready) return this.errorResult(this.translate.instant('validate.format'));
    return this.createPartner();
  };

  /** Ghi qua cổng cảnh báo trùng đối tác (R-03-03-56). Tác dụng phụ: Customer/CreatePartner, Partner/FindDuplicates. */
  private async createPartner(): Promise<unknown> {
    const payload = buildPartnerPayload(this.form.getRawValue(), this.data.dto.id, this.data.viewedHotelId ?? null);
    const outcome = await saveWithDuplicateGate<any, CustomerPartnerDuplicate>({
      send: (confirmWarnings) => {
        const command = { ...payload, confirmWarnings };
        return firstValueFrom(this.service.createPartner(command));
      },
      isWarning: (res) => isDuplicateWarning(this.responseAdapter.mutation(res)),
      findDuplicates: async () => {
        const res = await firstValueFrom(this.service.findPartnerDuplicates(buildPartnerDuplicateQuery(payload)));
        return this.responseAdapter.mutation(res).ok ? duplicateRowsOf<CustomerPartnerDuplicate>(this.responseAdapter.payload<unknown>(res)) : [];
      },
      ask: (rows) => this.askDuplicate(rows),
    });
    if (outcome.kind === 'use-existing') this.close();
    if (outcome.kind !== 'response') return null;
    if (!this.responseAdapter.mutation(outcome.response).ok) return outcome.response;
    this.reportCreated(outcome.response);
    this.close(outcome.response);
    return null;
  }

  /** Toast «Đã tạo đối tác [Name]»; có quyền Partner/Index thì kèm nút «Mở Đối tác» (UI-03-03-10) — chuyển màn, không mang dữ liệu trên URL. */
  private reportCreated(response: unknown): void {
    const partner = createdPartnerOf(this.responseAdapter.payload<unknown>(response));
    const canOpen = this.hasRole(roleKeyOf(this.roleContext, 'Partner', 'Index') ?? '__no-role-Partner-Index__');
    const toast = this.gSnack.success({
      title: this.translate.instant('customer.partner.created', { name: partner?.name ?? this.form.get('name')?.value }),
      action: canOpen ? this.translate.instant('customer.partner.open') : undefined,
      duration: canOpen ? 8000 : undefined,
    });
    const router = this.router;
    const rolePath = this.roleContext.currentRoleCodePath;
    if (canOpen) toast.onAction().subscribe(() => void router.navigate(['/manage', rolePath, 'partner']));
  }

  /** Mở M6 (`dialog-md`, Esc / nền không đóng) và chờ lựa chọn. */
  private async askDuplicate(rows: CustomerPartnerDuplicate[]): Promise<DuplicateChoice<CustomerPartnerDuplicate>> {
    const ref = this.dialog.open(CustomerPartnerDuplicateComponent, { data: { rows }, panelClass: 'dialog-md', disableClose: true, autoFocus: false });
    return duplicateChoiceOf<CustomerPartnerDuplicate>(await firstValueFrom(ref.afterClosed()), false);
  }
}
