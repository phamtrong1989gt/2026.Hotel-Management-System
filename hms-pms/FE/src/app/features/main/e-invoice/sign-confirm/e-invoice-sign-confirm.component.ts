// sign-confirm/e-invoice-sign-confirm.component.ts — M7 «Hộp xác nhận ký / ký và phát hành / phát hành» (screens.yaml EInvoiceSignConfirm; confirm dialog-md, LUÔN hiện — R-09-02-5).
// Nội dung: số nháp / hoá đơn, người mua, tổng, bảng tổng hợp thuế, cảnh báo (lập chậm, MST sai định dạng, cấu hình chế độ Thử — R-09-02-35). Ký và phát hành thêm câu gửi ngay nhà cung cấp (R-09-02-9).
// Thử lại: lần trước chưa rõ kết quả hoặc nhà cung cấp không có tra cứu ⇒ ô tick «Tôi đã kiểm tra trên cổng…» (ManualReconcileConfirmed — R-09-02-21).
// Nạp chi tiết LỖI ⇒ `g-error-state` có «Thử lại» (không còn câu «Thao tác không thành công»; dev 2026-12-24). Vướng Chặn chỉ hiện CÂU (không hiện mã vướng); vướng mức thuế chưa ánh xạ có nút «Mở Ánh xạ mức thuế».
// MỘT RequestId cho mỗi lần mở hộp (lessons #22); nút chính khoá khi đang gửi. Ký và phát hành mà pha hai lỗi ⇒ báo hai dòng (R-09-02-10), hoá đơn giữ Đã ký.

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { RequestIntent } from '../../../shared/request-intent.util';
import { EINVOICE_STATUS, EInvoiceDetailDTO, EInvoiceIssueDTO, EInvoiceSignDialogData } from '../e-invoice.model';
import { EInvoiceService } from '../e-invoice.service';
import { mustStop, warnings, blocking, trackByTax } from '../e-invoice.util';
import { newEInvoiceIntent, sendEInvoiceCommand, sendFailureKey } from '../e-invoice.command';
import { TAX_COLUMNS } from '../e-invoice.draft-form.base';
import { TAX_MAP_ISSUE_CODE } from '../parts/e-invoice-issues.component';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Quyền theo chế độ (DEV CHỐT 7; Ký và phát hành ⇒ Issue — decisions #13). */
const ROLE_OF = { sign: 'Sign', signIssue: 'Issue', issue: 'Issue' } as const;

@Component({
  selector: 'app-e-invoice-sign-confirm',
  templateUrl: './e-invoice-sign-confirm.component.html',
  imports: [SharedModule, GSkeletonComponent, GErrorStateComponent],
  providers: [EInvoiceService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceSignConfirmComponent extends BaseDialogModuleComponent<EInvoiceSignDialogData, never, EInvoiceService> implements OnInit {
  override moduleName = 'EInvoice';
  override modulePrefix = 'e-invoice';

  readonly taxColumns = TAX_COLUMNS;
  readonly trackTax = trackByTax;
  readonly taxMapCode = TAX_MAP_ISSUE_CODE;
  /** Nạp chi tiết: đang nạp · xong · lỗi (lỗi ⇒ `g-error-state` có Thử lại). */
  loadState: 'loading' | 'ready' | 'failed' = 'loading';
  detail: EInvoiceDetailDTO | null = null;
  issues: EInvoiceIssueDTO[] = [];
  manualConfirmed = false;
  running = false;
  errorText = '';

  private readonly intent: RequestIntent;
  private closed = false;

  /** Gắn dịch vụ hoá đơn (và hộp) vào lớp nền; dựng form / ý định gửi của nơi này. */
  constructor(dialogRef: MatDialogRef<EInvoiceSignConfirmComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: EInvoiceSignDialogData; roleKey: any }, injector: Injector) {
    super(injector, EInvoiceService, dialogRef);
    injector.get(DestroyRef).onDestroy(() => { this.closed = true; });
    this.intent = newEInvoiceIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `${data.dto.mode}:${data.dto.row.id}`);
  }

  /** Chế độ của hộp. */
  get mode() { return this.data.dto.mode; }
  /** Hoá đơn đang thao tác. */
  get row() { return this.data.dto.row; }

  /**
   * Nạp chi tiết (tổng hợp thuế) + cảnh báo của bộ kiểm. Kiểm tra (POST /Validate — CreateDraft) CHỈ gọi ở nháp khi có quyền CreateDraft; không có ⇒ bỏ qua (BE Ký tự kiểm lại vướng — decisions #23).
   * Hai lời gọi độc lập (allSettled): Kiểm tra lỗi / 403 không làm hỏng phần chi tiết.
   */
  async ngOnInit(): Promise<void> { await this.load(); }

  /** Nạp (lại) chi tiết + kiểm tra; nút «Thử lại» của `g-error-state` gọi lại hàm này. */
  async load(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    this.loadState = 'loading';
    const canValidate = this.row.status === EINVOICE_STATUS.Draft && this.hasRole(this.data.roleKey?.['CreateDraft']);
    const [detail, check] = await Promise.allSettled([
      firstValueFrom(this.service.detail(this.row.id)),
      canValidate ? firstValueFrom(this.service.validate(this.row.id)) : Promise.resolve(null),
    ]);
    if (mustStop(this.closed, turn, this.roleContext.currentDepartment)) return;
    this.detail = detail.status === 'fulfilled' && detail.value?.status ? (detail.value.data ?? null) : null;
    this.loadState = this.detail ? 'ready' : 'failed';
    this.issues = check.status === 'fulfilled' ? (check.value?.data?.issues ?? []) : [];
    this.cdr.markForCheck();
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn khi hộp đang mở ⇒ dừng và đóng (lessons #14, #25). Mở khoá màn / đồng bộ lại quyền ở CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind === 'account' && !this.closed && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) { this.closed = true; this.close(null); }
  }

  /** Vướng mức Cảnh báo (dựng thử + máy chủ). */
  get warnIssues(): EInvoiceIssueDTO[] { return warnings(this.issues); }
  /** Vướng mức Chặn (dựng thử + máy chủ). */
  get blockIssues(): EInvoiceIssueDTO[] { return blocking(this.issues); }
  /** Dòng tổng hợp thuế để vẽ (loại thuế suất đổi sang chữ). */
  get taxRows(): any[] { return (this.detail?.taxSummaries ?? []).map((x) => ({ ...x, taxRateType: this.translate.instant(`e-invoice.taxRateTypes.${x.taxRateType}`) })); }

  /** Máy chủ trả RECONCILE_REQUIRED (lượt trước quá hạn giữ / chưa ghi số lần) ⇒ hiện ô tick cho lần gửi sau. */
  serverAskedManual = false;

  /** Thử lại cần tick xác nhận tay — khớp BE IssueFlowAsync: đã thử, nhà cung cấp không tra cứu được và lần trước chưa rõ kết quả; hoặc máy chủ đã đòi (R-09-02-21). */
  get needsManual(): boolean {
    if (this.mode !== 'issue') return false;
    return this.serverAskedManual || (this.row.issueAttemptCount > 0 && this.row.issueUnknownResult && !this.data.dto.context?.supportsQuery);
  }

  /** «Mở Ánh xạ mức thuế» (vướng MUC_THUE_CHUA_ANH_XA): mở ở TAB MỚI để không mất hộp đang mở (cùng cách của hộp lập / sửa nháp). */
  openTaxMap(): void {
    const tree = this.router.createUrlTree(['/manage', this.roleContext.currentRoleCodePath, 'einvoice-tax-rate-map']);
    window.open(this.router.serializeUrl(tree), '_blank', 'noopener');
  }

  /** Nút chính dùng được: form / ô tick hợp lệ, không đang gửi, có quyền. */
  get canSubmit(): boolean {
    return !this.running && !!this.detail && this.blockIssues.length === 0 && (!this.needsManual || this.manualConfirmed) && this.hasRole(this.data.roleKey?.[ROLE_OF[this.mode]]);
  }

  /** «Huỷ» / «Đóng» (không đóng khi đang gửi). */
  cancel(): void { if (!this.running) this.close(null); }

  /** Gửi Ký / Ký và phát hành / Phát hành (Thử lại) theo ý định. */
  async submit(): Promise<void> {
    if (!this.canSubmit) return;
    const id = this.row.id;
    const turn = this.roleContext.currentDepartment;
    this.running = true;
    this.errorText = '';
    try {
      const sent = this.mode === 'sign'
        ? await sendEInvoiceCommand(this.responseAdapter, this.intent, 'sign', { id }, (requestId) => this.service.sign({ requestId, id }))
        : this.mode === 'signIssue'
          ? await sendEInvoiceCommand(this.responseAdapter, this.intent, 'signIssue', { id }, (requestId) => this.service.signIssue({ requestId, id }))
          : await sendEInvoiceCommand(this.responseAdapter, this.intent, 'issue', { id, manualReconcileConfirmed: this.manualConfirmed }, (requestId) => this.service.issue({ requestId, id, manualReconcileConfirmed: this.manualConfirmed }));
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment)) return;
      if (sent.lost || sent.forbidden) { this.errorText = this.translate.instant(sendFailureKey(sent)); return; }
      if (sent.outcome?.ok) {
        if (sent.data?.phase2Message) this.gSnack.warn({ title: sent.data.phase2Message });
        else this.gSnack.success({ title: this.translate.instant(sent.outcome.duplicate ? 'e-invoice.duplicate' : `e-invoice.done.${this.mode}`) });
        this.closed = true;
        this.close(true);
        return;
      }
      this.issues = sent.data?.issues?.length ? sent.data.issues : this.issues;
      if (sent.outcome?.code === 'RECONCILE_REQUIRED') this.serverAskedManual = true;
      this.errorText = sent.outcome?.message || this.translate.instant('e-invoice.failed');
    } finally {
      this.running = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }
}
