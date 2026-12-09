// payload/e-invoice-log-payload.component.ts — M4 «Hộp nội dung gửi và nhận» (screens.yaml EInvoiceLogPayloadView; detail-dialog dialog-xl, CHỈ ĐỌC, footer «Đóng» — R-09-06-23…26, UI-09-06-10).
// Nạp GET ViewPayload/{id} (quyền ViewPayload — máy chủ ghi adm.Log, phản hồi no-store). g-note cảnh báo đầu thân; hai khối chữ chỉ đọc (Nội dung gửi / Nội dung nhận), mỗi khối đã cắt 20000 ký tự ở máy chủ
// kèm nhãn «đã cắt»; hành động xem file (7, 8) chỉ MỘT khối «Tóm tắt». KHÔNG nút sao chép / tải / in. Nội dung chỉ giữ trong bộ nhớ của hộp (không lưu trình duyệt).

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { EInvoiceProviderLogListItemDTO, EInvoiceProviderPayloadDTO, PAYLOAD_MAX_CHARS } from '../e-invoice-log.model';
import { EInvoiceLogService } from '../e-invoice-log.service';
import { hotelReallyChanged, isSummaryOnly, mustStop } from '../e-invoice-log.util';

@Component({
  selector: 'app-e-invoice-log-payload',
  templateUrl: './e-invoice-log-payload.component.html',
  imports: [SharedModule, GSkeletonComponent, GErrorStateComponent],
  providers: [EInvoiceLogService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceLogPayloadComponent extends BaseDialogModuleComponent<EInvoiceProviderLogListItemDTO, never, EInvoiceLogService> implements OnInit {
  override moduleName = 'EInvoiceLog';
  override modulePrefix = 'e-invoice-log';

  readonly maxChars = PAYLOAD_MAX_CHARS;
  loadState: 'loading' | 'ready' | 'failed' = 'loading';
  errorText = '';
  payload: EInvoiceProviderPayloadDTO | null = null;

  private closed = false;
  private readonly openedDepartment: number;

  /** Gắn dịch vụ tra cứu và hộp. */
  constructor(dialogRef: MatDialogRef<EInvoiceLogPayloadComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: EInvoiceProviderLogListItemDTO; roleKey: any }, injector: Injector) {
    super(injector, EInvoiceLogService, dialogRef);
    injector.get(DestroyRef).onDestroy(() => { this.closed = true; this.payload = null; });
    this.openedDepartment = this.roleContext.currentDepartment;
  }

  /** Khởi tạo: nạp nội dung. */
  ngOnInit(): void { void this.load(); }

  /** Nạp nội dung (GET ViewPayload) — từ chối (không có payload / khách sạn khác) ⇒ câu máy chủ. */
  async load(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    this.loadState = 'loading';
    this.errorText = '';
    try {
      const res = await firstValueFrom(this.service.viewPayload(this.data.dto.id));
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment)) return;
      if (!res?.status || !res.data) { this.errorText = res?.message ?? ''; this.loadState = 'failed'; return; }
      this.payload = res.data;
      this.loadState = 'ready';
    } catch {
      this.loadState = 'failed';
    } finally {
      this.cdr.markForCheck();
    }
  }

  /** Tiêu đề «Nội dung gửi và nhận · [Hành động] · [Thời điểm]». */
  get titleText(): string {
    return this.translate.instant('e-invoice-log.payloadDialog.title', { action: this.translate.instant(`e-invoice-log.providerActions.${this.data.dto.action}`), at: this.data.dto.createdDate?.replace('T', ' ').slice(0, 19) ?? '' });
  }

  /** Hành động xem file (7, 8): chỉ khối «Tóm tắt» (R-09-06-24). */
  get summaryOnly(): boolean { return isSummaryOnly(this.data.dto.action); }

  /** Khách sạn THẬT SỰ đổi khi hộp đang mở ⇒ đóng (A-145 / A-146). */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (!hotelReallyChanged(change.kind, this.closed, this.openedDepartment, this.roleContext.currentDepartment)) return;
    this.closed = true;
    this.payload = null;
    this.close(null);
  }
}
