// anonymize/customer-anonymize.component.ts — M7 «Hộp ẩn danh hoá khách» (screens.yaml extraScreens CustomerAnonymizeForm, dialog-lg danger; F-03-05 M2, UI-03-05-1…5). Mở từ menu ⋮ của dòng khách (M1).
// HAI trạng thái trong MỘT hộp: «Nhập lý do» (cảnh báo không hoàn tác → đối tượng → Lý do* → «Kiểm tra điều kiện» / «Tiếp tục») › «Xác nhận» (kết quả GATE-11: Chặn ⇒ khoá; Cảnh báo + dòng khiếu nại
// chưa đóng R-03-05-9 + cờ cắt từng module → ô tick «Tôi hiểu…» → «Xác nhận ẩn danh hoá»). Khách sạn = khách sạn CỦA VAI TRÒ (decisions #36 — không ô chọn khách sạn); khác ⇒ máy chủ 403.
// Nạp lại hồ sơ (GetById) khi mở: chưa nạp xong / lỗi / hồ sơ chỉ đọc ⇒ khoá mọi nút ghi (lessons #27). RequestId theo ý định (lessons #22). Đổi vai trò khi hộp đang mở ⇒ dừng + đóng (lessons #25).
// ERR-STATE: giữ hộp, toast «Dữ liệu đã thay đổi…», về trạng thái 1 và chạy lại kiểm tra. Thành công: toast «Đã ẩn danh hoá khách [Mã]», đóng, M1 nạp lại.

import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import type { SimpleTableColumn } from '@ui/simple-table';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { CUSTOMER_CATEGORY, CUSTOMER_GATE_COLUMNS, CUSTOMER_GATE_LEVEL, CUSTOMER_REASON_MAX, CustomerCommand, CustomerDTO, CustomerGateIssue, CustomerGateResult } from '../customer.model';
import { CustomerOpsService } from '../customer-ops.service';
import { categoryNameOf, isRowLocked, positiveIntOrNull } from '../customer.util';
import {
  AnonymizeStep, anonymizeFingerprint, buildAnonymizePayload, canConfirmAnonymize, gateResultOf, hasBlockingIssue, hasOpenComplaint, issuesAt, issuesOf, opsOutcomeKind, reasonValidator, truncatedOf, closesOnHotelChange, gateSourceKey, trackGateIssue,
} from '../customer-ops.util';
import { newCustomerIntent, sendCustomerIntent } from '../customer-ops.intent';
import { RequestIntent } from '../../../shared/request-intent.util';

/** Bảng vướng rỗng dùng chung (tham chiếu ổn định cho g-simple-table OnPush). */
const NO_ISSUES: CustomerGateIssue[] = [];

/** Dữ liệu mở hộp: dòng khách của M1 + khách sạn của vai trò (đối chiếu ở máy chủ). */
export interface CustomerAnonymizeDialogData {
  dto: CustomerDTO;
  roleKey: any;
  currentHotelId: number | null;
}

@Component({
  selector: 'app-customer-anonymize',
  templateUrl: './customer-anonymize.component.html',
  imports: [SharedModule],
  providers: [CustomerOpsService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class CustomerAnonymizeComponent extends BaseDialogModuleComponent<CustomerDTO, CustomerCommand, CustomerOpsService> implements OnInit, OnDestroy {
  override modulePrefix = 'customer.anonymize';

  readonly reasonMax = CUSTOMER_REASON_MAX;
  readonly level = CUSTOMER_GATE_LEVEL;
  readonly gateColumns: readonly SimpleTableColumn<CustomerGateIssue>[] = CUSTOMER_GATE_COLUMNS;
  /** Khoá theo dõi dòng bảng vướng (S4) + tên đọc được của bên báo vướng (S1a). */
  readonly trackIssue = trackGateIssue;
  readonly sourceKey = gateSourceKey;

  /** Khung đối tượng (Mã khách · Họ tên · Loại + số giấy tờ nguyên văn) — dựng MỘT lần khi nạp xong (mảng ổn định cho ct-info). */
  info: CtInfoOption[] = [];

  /** Trạng thái hộp (UI-03-05-1). */
  step: AnonymizeStep = 'reason';

  /** Hồ sơ nạp lại khi mở (nguồn của khung đối tượng); null = đang nạp / lỗi. */
  customer: CustomerDTO | null = null;
  loadState: 'loading' | 'ready' | 'failed' = 'loading';

  /** Kết quả «Kiểm tra điều kiện» gần nhất; null = chưa kiểm (hoặc đã đổi gì đó phải kiểm lại). */
  gate: CustomerGateResult | null = null;
  checking = false;
  saving = false;

  /** Ý định của nút «Xác nhận ẩn danh hoá» — tạo khi biết khách (scope theo Id khách). */
  private intent: RequestIntent | null = null;

  /** Hộp đã đóng / đổi vai trò ⇒ bỏ mọi phản hồi về muộn (lessons #25). */
  private closed = false;
  /** Đơn vị (⇒ khách sạn) lúc mở hộp — làm mới tài khoản cùng khách sạn không đóng hộp (A-145). */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Dựng hộp: form hai ô (Lý do* 1–500 · «Tôi hiểu» mở khoá nút xác nhận — UI-03-05-4). */
  constructor(
    dialogRef: MatDialogRef<CustomerAnonymizeComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: CustomerAnonymizeDialogData,
    injector: Injector,
  ) {
    super(injector, CustomerOpsService, dialogRef);
    this.form = this.fb.group({ reason: ['', [reasonValidator('customer.anonymize.reasonRequired')]], acknowledged: [false] });
  }

  /** Mở hộp: nhãn ô + nạp lại hồ sơ. */
  ngOnInit(): void {
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, this.modulePrefix);
    void this.load();
  }

  /** Đóng hộp: dừng xử lý phản hồi về muộn. */
  ngOnDestroy(): void {
    this.closed = true;
  }

  /** Nạp hồ sơ MỚI NHẤT (GET GetById) — khoá nút ghi tới khi xong (lessons #27). Lỗi ⇒ «Thử lại». */
  async load(): Promise<void> {
    const id = positiveIntOrNull(this.data?.dto?.id);
    this.loadState = 'loading';
    this.customer = null;
    if (id === null) { this.loadState = 'failed'; return; }
    try {
      const res = await firstValueFrom(this.service.getById(id));
      if (this.closed) return;
      const mutation = this.responseAdapter.mutation(res);
      const dto = mutation.ok ? this.responseAdapter.payload<CustomerDTO>(res) : null;
      this.customer = dto && dto.id === id ? dto : null;
      this.loadState = this.customer ? 'ready' : 'failed';
      this.info = this.customer ? this.buildInfo(this.customer) : [];
      if (this.customer) this.intent ??= newCustomerIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `anonymize:${id}`);
      if (!mutation.ok && mutation.message) this.gSnack.warn({ title: mutation.message });
    } catch {
      if (!this.closed) this.loadState = 'failed';
    } finally {
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** Hồ sơ đã ẩn danh hoá / đã gộp / chỉ đọc ⇒ không thao tác được (CUSTOMER_LOCKED). */
  get locked(): boolean {
    return this.customer !== null && isRowLocked(this.customer);
  }

  /** Ghi được: đã nạp, không khoá, biết khách sạn của vai trò. */
  get writable(): boolean {
    return this.loadState === 'ready' && !this.locked && this.data?.currentHotelId != null;
  }

  /** Khung đối tượng của hồ sơ: họ tên + loại giấy tờ tra danh mục, số nguyên văn (D90). KHÔNG hiện Id khách (dev 2026-12-24 chốt review UX: id nội bộ không lên chữ chính). */
  private buildInfo(c: CustomerDTO): CtInfoOption[] {
    const idType = c.identificationCard ? categoryNameOf(this.categoryData?.[CUSTOMER_CATEGORY.identificationType], c.identificationType) : '';
    return [
      { label: 'customer.fullName', value: c.fullName },
      { label: 'customer.identificationCard', value: [idType, c.identificationCard ?? ''].filter((s) => s !== '').join(' ') },
    ];
  }

  /** Dòng bảng vướng (mảng ổn định khi chưa kiểm). */
  get gateRows(): CustomerGateIssue[] { return this.gate?.issues ?? NO_ISSUES; }

  /** Vướng mức Chặn của lần kiểm gần nhất. */
  get blocks(): CustomerGateIssue[] { return issuesAt(this.gate?.issues ?? [], CUSTOMER_GATE_LEVEL.block); }

  /** Vướng mức Cảnh báo (số N của ô «Tôi hiểu… và đã đọc N cảnh báo»). */
  get warnings(): CustomerGateIssue[] { return issuesAt(this.gate?.issues ?? [], CUSTOMER_GATE_LEVEL.warn); }

  /** Có vướng chặn (fail-closed: cờ máy chủ hoặc một dòng mức Chặn). */
  get hasBlocking(): boolean { return hasBlockingIssue(this.gate); }

  /** Có khiếu nại chưa đóng ⇒ dòng «Mô tả… sẽ bị ẩn danh» (R-03-05-9). */
  get openComplaint(): boolean { return hasOpenComplaint(this.gate?.issues ?? []); }

  /** «Tiếp tục» dùng được: ghi được, lý do hợp lệ, không đang xử lý (UI-03-05-2). */
  get canContinue(): boolean {
    return this.writable && this.form.get('reason')!.valid && !this.checking && !this.saving;
  }

  /** «Xác nhận ẩn danh hoá» dùng được. */
  get canConfirm(): boolean {
    return this.writable && canConfirmAnonymize({ gate: this.gate, reason: this.form.get('reason')!.value, acknowledged: this.form.get('acknowledged')!.value === true, busy: this.checking || this.saving });
  }

  /** «Kiểm tra điều kiện» (nút phụ — chạy GATE-11, KHÔNG đổi dữ liệu, kết quả hiện ngay trong hộp). */
  async check(): Promise<boolean> {
    if (!this.writable || this.checking || !this.customer) return false;
    this.checking = true;
    try {
      const res = await firstValueFrom(this.service.checkAnonymize(buildAnonymizePayload(this.customer.id, this.data.currentHotelId ?? null, null, null)));
      if (this.closed) return false;
      const mutation = this.responseAdapter.mutation(res);
      this.gate = mutation.ok ? gateResultOf(this.responseAdapter.payload<unknown>(res)) : null;
      if (!mutation.ok) this.gSnack.warn({ title: mutation.message || this.translate.instant('customer.ops.failed') });
      return this.gate !== null;
    } catch {
      if (!this.closed) { this.gate = null; this.gSnack.error({ title: this.translate.instant('customer.ops.failed') }); }
      return false;
    } finally {
      this.checking = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** «Tiếp tục»: luôn chạy GATE-11 trước rồi sang «Xác nhận» (giữ lý do). */
  async next(): Promise<void> {
    this.form.get('reason')!.markAsTouched();
    if (!this.canContinue) return;
    this.form.get('acknowledged')!.setValue(false);
    if (await this.check()) this.step = 'confirm';
    if (!this.closed) this.cdr.markForCheck();
  }

  /** «Quay lại»: về trạng thái 1, giữ lý do; kết quả kiểm phải chạy lại. */
  back(): void {
    if (this.saving) return;
    this.step = 'reason';
    this.form.get('acknowledged')!.setValue(false);
  }

  /**
   * «Xác nhận ẩn danh hoá» (K71): POST /Anonymize với RequestId của ý định. OK / kết quả cũ ⇒ toast + đóng (M1 nạp lại). GATE_BLOCKED ⇒ hiện vướng, giữ hộp.
   * ERR-STATE ⇒ toast, về trạng thái 1, chạy lại kiểm tra. Lỗi ô Lý do ⇒ lỗi dưới ô. Mất phản hồi ⇒ giữ mã, bấm lại gửi CÙNG mã.
   */
  async confirm(): Promise<void> {
    if (!this.canConfirm || !this.customer || !this.intent) return;
    const id = this.customer.id;
    const reason = this.form.get('reason')!.value;
    this.saving = true;
    try {
      const sent = await sendCustomerIntent(this.intent, anonymizeFingerprint(id), (requestId) =>
        this.service.anonymize(buildAnonymizePayload(id, this.data.currentHotelId ?? null, reason, requestId)));
      if (this.closed) return;
      const payload = this.responseAdapter.payload<unknown>(sent.res);
      switch (opsOutcomeKind(sent.outcome)) {
        case 'ok':
        case 'duplicate':
          this.gSnack.success({ title: this.translate.instant(sent.outcome.duplicate ? 'customer.anonymize.doneBefore' : 'customer.anonymize.done') });
          this.closed = true;
          this.close({ reload: true });
          return;
        case 'blocked':
          this.gate = { operation: 1, issues: issuesOf(payload), hasBlocking: true, truncatedSources: truncatedOf(payload) };
          this.gSnack.warn({ title: sent.outcome.message || this.translate.instant('customer.anonymize.blocked') });
          return;
        case 'stale':
          this.gSnack.warn({ title: sent.outcome.message || this.translate.instant('customer.ops.stale') });
          this.step = 'reason';
          this.gate = null;
          await this.check();
          return;
        case 'fieldError':
          this.placeFieldError(sent.outcome.field, sent.outcome.message);
          return;
        default:
          this.gSnack.warn({ title: sent.outcome.message || this.translate.instant('customer.ops.failed') });
      }
    } catch {
      if (!this.closed) this.gSnack.error({ title: this.translate.instant('customer.ops.lost') });
    } finally {
      this.saving = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** Lỗi gắn ô của máy chủ: ô Lý do ⇒ về trạng thái 1, lỗi dưới ô; ô khác ⇒ toast. */
  private placeFieldError(field: string, message: string): void {
    if (field.toLowerCase() === 'reason') {
      this.step = 'reason';
      const control = this.form.get('reason')!;
      control.setErrors({ ...(control.errors ?? {}), server: message });
      control.markAsTouched();
      return;
    }
    this.gSnack.warn({ title: message || this.translate.instant('customer.ops.failed') });
  }

  /** Đóng (khoá khi đang ghi). */
  closeDialog(): void {
    if (this.saving) return;
    this.closed = true;
    this.close(null);
  }

  /** Đổi tài khoản / vai trò (có thể sang khách sạn khác) khi hộp đang mở ⇒ dừng xử lý phản hồi về muộn và đóng hộp (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (!closesOnHotelChange(change.kind, this.closed, this.openedDepartment, this.roleContext.currentDepartment)) return;   // chỉ khi khách sạn THẬT SỰ đổi (A-145)
    this.closed = true;
    this.close(null);
  }
}
