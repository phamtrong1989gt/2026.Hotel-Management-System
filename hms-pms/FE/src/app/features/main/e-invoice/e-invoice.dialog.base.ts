// e-invoice.dialog.base.ts — LỚP NỀN chung của ba hộp lập / sửa nháp (M4 lập · M5 sửa · M10 sửa nháp điều chỉnh): dịch vụ hoá đơn, ý định gửi lệnh (lessons #22), dừng sau await (lessons #25), đóng khi ĐỔI khách sạn,
// khung «đang gửi» + câu lỗi không thuộc ô nào (`g-note` đầu thân — NOFIELD-OK), Kiểm tra (R-09-01-40), Xem trước PDF (R-09-01-46…50), Xoá nháp (K38, sau hộp xác nhận) và nút Lịch sử ở đầu hộp.
// Chỉ gom việc vốn đã có ở màn cũ (hộp sửa nháp: Kiểm tra; màn danh sách: Xem trước · Xoá nháp) — không thêm quy tắc nghiệp vụ.

import { DestroyRef, Directive, Injector } from '@angular/core';
import { MatDialogRef } from '@angular/material/dialog';
import { Observable, firstValueFrom } from 'rxjs';
import type { ApiResponseData } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import { RequestIntent } from '../../shared/request-intent.util';
import { sameHotel } from '../../shared/catalog-edit-stamp.util';
import { LoadGate } from '../../shared/stable-load.util';
import { EInvoiceIssueDTO, EInvoiceWriteResultDTO } from './e-invoice.model';
import { EInvoiceService } from './e-invoice.service';
import { blocking, mustStop, warnings } from './e-invoice.util';
import { newEInvoiceIntent, sendEInvoiceCommand, sendFailureKey } from './e-invoice.command';

/** Phong bì thành công đưa cho luồng lưu của lõi (`createDialogSaveFlow` / `g-dialog-footer`): lõi hiện toast `message` rồi gọi `close(envelope)`. */
export interface EInvoiceSaveEnvelope { status: true; message: string; data: EInvoiceWriteResultDTO; }

@Directive()
export abstract class EInvoiceDialogBase<TData> extends BaseDialogModuleComponent<TData, never, EInvoiceService> {
  override moduleName = 'EInvoice';
  override modulePrefix = 'e-invoice';

  /** Đang gửi một lệnh ghi (khoá thân hộp, `aria-busy`). */
  busy = false;
  /** Câu lỗi KHÔNG thuộc ô nào (mất phản hồi, không đủ quyền, máy chủ từ chối cả lệnh) — hiện ở đầu thân hộp. */
  errorText = '';
  /** Vướng (Chặn / Cảnh báo) máy chủ trả sau Kiểm tra / Lưu. */
  serverIssues: EInvoiceIssueDTO[] = [];

  /** Cờ «đang nạp» có trễ (stable-load.util): khung xương chỉ hiện khi chờ quá ~250 ms; nội dung cũ giữ nguyên khi nạp lại (không nháy). */
  readonly loadGate = new LoadGate(() => this.cdr.markForCheck());
  /** Chưa vẽ nội dung thật (đang nạp lần đầu hoặc đang giữ khung xương cho đủ thời gian tối thiểu). */
  get loading(): boolean { return this.loadGate.pending; }

  protected destroyed = false;
  protected readonly intent: RequestIntent;
  /** Hộp «bỏ thay đổi?» / «xác nhận» đang mở (bấm hai lần không mở hai hộp). */
  private asking = false;

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Gắn dịch vụ hoá đơn (và hộp) vào lớp nền; dựng ý định gửi của nơi này (`scope` ví dụ `create`, `edit:12`, `adjustment:12`). */
  protected constructor(injector: Injector, dialogRef: MatDialogRef<any>, scope: string) {
    super(injector, EInvoiceService, dialogRef);
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; this.loadGate.dispose(); });
    this.intent = newEInvoiceIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, scope);
  }

  /** Đổi khách sạn khi hộp đang mở ⇒ dừng và đóng (lessons #14, #25). Mở khoá màn / đồng bộ lại quyền ở CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind === 'account' && !this.destroyed && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) { this.destroyed = true; this.close(null); }
  }

  /** Vướng mức Chặn (máy chủ trả sau Kiểm tra / Lưu; hộp có dựng thử cộng thêm vướng của dựng thử). */
  get blockIssues(): EInvoiceIssueDTO[] { return blocking(this.serverIssues); }
  /** Vướng mức Cảnh báo. */
  get warnIssues(): EInvoiceIssueDTO[] { return warnings(this.serverIssues); }

  /**
   * Gửi MỘT lệnh ghi theo ý định (lessons #22) cho luồng lưu của lõi: thành công ⇒ phong bì `{ status, message, data }` (lõi hiện toast + đóng hộp); không thành ⇒ `null` (lõi không báo gì thêm)
   * và câu lỗi / vướng nằm ở đầu thân hộp (`errorText` · `serverIssues` — lỗi KHÔNG thuộc ô nào). `busy` khoá thân hộp suốt lúc gửi.
   * @param kind tên lệnh (dấu nội dung của ý định) · @param okKey khoá i18n câu thành công · @param okParams tham số câu thành công
   */
  protected async sendWrite(
    kind: string, content: Record<string, unknown>, call: (requestId: string) => Observable<ApiResponseData<EInvoiceWriteResultDTO>>, okKey: string, okParams?: (data: EInvoiceWriteResultDTO) => object,
  ): Promise<EInvoiceSaveEnvelope | null> {
    if (this.busy) return null;
    const turn = this.roleContext.currentDepartment;
    this.busy = true;
    this.errorText = '';
    this.serverIssues = [];
    try {
      const sent = await sendEInvoiceCommand(this.responseAdapter, this.intent, kind, content, call);
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return null;
      if (sent.lost || sent.forbidden) { this.errorText = this.translate.instant(sendFailureKey(sent)); return null; }
      if (sent.outcome?.ok && sent.data) {
        return { status: true, message: this.translate.instant(sent.outcome.duplicate ? 'e-invoice.duplicate' : okKey, okParams?.(sent.data)), data: sent.data };
      }
      this.serverIssues = sent.data?.issues ?? [];
      this.errorText = sent.outcome?.message || this.translate.instant('e-invoice.failed');
      return null;
    } finally {
      this.busy = false;
      if (!this.destroyed) this.cdr.markForCheck();
    }
  }

  /** Luồng lưu của lõi gọi khi ĐÃ lưu xong: đóng hộp và trả kết quả của lệnh (màn danh sách nạp lại / mở hộp kế). */
  protected readonly closeWithResult = (result?: EInvoiceSaveEnvelope | null): void => {
    this.destroyed = true;
    this.close(result?.data ?? true);
  };

  /** Nút × / «Đóng» của hộp (không kèm kết quả). Mũi tên (không dùng `close.bind(this)`) để giá trị cột vào template ổn định giữa các lần kiểm. */
  readonly closeFn = (): void => this.close();

  /** `closeAction` của `g-dialog-footer`: lõi gọi với phong bì khi ĐÃ lưu xong (đóng trả kết quả lệnh), gọi không đối số khi bấm «Đóng». */
  readonly footerClose = (result?: EInvoiceSaveEnvelope | null): void => {
    if (result?.data) this.closeWithResult(result); else this.close();
  };

  /** «Mở Ánh xạ mức thuế» (vướng MUC_THUE_CHUA_ANH_XA): mở ở TAB MỚI để không mất phần đang nhập của hộp. */
  openTaxMap(): void {
    const tree = this.router.createUrlTree(['/manage', this.roleContext.currentRoleCodePath, 'einvoice-tax-rate-map']);
    window.open(this.router.serializeUrl(tree), '_blank', 'noopener');
  }

  /** Hộp xác nhận ngắn của lõi (đổi nguồn · bỏ bill · bỏ thay đổi · xoá nháp); bấm hai lần không mở hai hộp. Trả true khi người dùng đồng ý. */
  protected async askConfirm(data: ConfirmationDialogData): Promise<boolean> {
    if (this.asking) return false;
    this.asking = true;
    try {
      const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-sm', 'dialog-confirmation'] });
      return !!(await firstValueFrom(ref.afterClosed()));
    } finally {
      this.asking = false;
    }
  }

  /** Kiểm tra nháp (R-09-01-40; POST /Validate có ghi — xoá cờ «Cần kiểm lại» ⇒ mỗi lần bấm một mã mới). Vướng hiện ở đầu thân hộp; không vướng Chặn ⇒ toast. Trả `recheckCleared` để hộp cập nhật cờ. */
  async validateDraft(id: number): Promise<boolean> {
    const turn = this.roleContext.currentDepartment;
    let cleared = false;
    try {
      const res = await firstValueFrom(this.service.validate(id));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return false;
      this.serverIssues = res?.data?.issues ?? [];
      cleared = !!res?.data?.recheckCleared;
      if (res?.status && !blocking(this.serverIssues).length) this.gSnack.success({ title: this.translate.instant(warnings(this.serverIssues).length ? 'e-invoice.validateWarnOnly' : 'e-invoice.validateOk') });
    } catch {
      this.gSnack.error({ title: this.translate.instant('e-invoice.failed') });
    }
    this.cdr.markForCheck();
    return cleared;
  }

  /** Xem trước (R-09-01-46…50): PDF mở ở tab mới (chỉ trong bộ nhớ, không lưu); từ chối ⇒ câu máy chủ. */
  async previewDraftPdf(id: number): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    try {
      const resp = await firstValueFrom(this.service.previewDraft(id));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      const type = resp.headers.get('content-type') ?? '';
      if (resp.body && type.includes('pdf')) {
        const url = URL.createObjectURL(resp.body);
        window.open(url, '_blank', 'noopener');
        setTimeout(() => URL.revokeObjectURL(url), 60_000);
        return;
      }
      const text = resp.body ? await resp.body.text() : '';
      let message = '';
      try { message = JSON.parse(text)?.message ?? ''; } catch { message = ''; }
      this.gSnack.error({ title: message || this.translate.instant('e-invoice.previewFailed') });
    } catch {
      this.gSnack.error({ title: this.translate.instant('e-invoice.previewFailed') });
    }
  }

  /** Xoá nháp đang mở (K38): hộp xác nhận «Xoá hoá đơn nháp số [mã]?» → lệnh theo ý định → thành công ⇒ đóng hộp trả kết quả (màn danh sách nạp lại). */
  async deleteThisDraft(id: number, displayNumber: string): Promise<void> {
    if (this.busy) return;
    const ok = await this.askConfirm({
      title: this.translate.instant('e-invoice.deleteDraft'), message: this.translate.instant('e-invoice.deleteConfirm', { no: displayNumber }), icon: 'delete_forever', variant: 'danger',
      okLabel: this.translate.instant('e-invoice.deleteDraft'), cancelLabel: this.translate.instant('e-invoice.cancel'),
    });
    if (!ok || this.destroyed) return;
    const turn = this.roleContext.currentDepartment;
    const intent = newEInvoiceIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `delete:${id}`);
    this.busy = true;
    try {
      const sent = await sendEInvoiceCommand(this.responseAdapter, intent, 'delete', { ids: [id] }, (requestId) => this.service.deleteDraft({ requestId, ids: [id] }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      if (sent.lost || sent.forbidden) { this.gSnack.error({ title: this.translate.instant(sendFailureKey(sent)) }); return; }
      if (sent.outcome?.ok) {
        this.gSnack.success({ title: this.translate.instant(sent.outcome.duplicate ? 'e-invoice.duplicate' : 'e-invoice.deleted') });
        this.destroyed = true;
        this.close(sent.data ?? true);
        return;
      }
      this.gSnack.error({ title: sent.outcome?.message || this.translate.instant('e-invoice.failed') });
    } finally {
      this.busy = false;
      if (!this.destroyed) this.cdr.markForCheck();
    }
  }

  /** Nút «Lịch sử» (nhật ký thao tác của lõi, lọc theo hoá đơn đang mở) — vào menu ⋮ ở đầu hộp. */
  protected get historyMenuActions(): DialogHeaderAction[] {
    return this.dialogHeaderActions.map((a) => ({ ...a, label: this.translate.instant('e-invoice.history'), out: false, readSafe: true, show: this.hasRole(a.role) }));
  }
}
