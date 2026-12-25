// export-confirm/declaration-export-confirm.component.ts — M5 «Hộp xác nhận xuất» (screens.yaml DeclarationExportConfirm, confirm `dialog-md`; F-07-02 UI-07-02-3, -5, -6). Quyền Export.
// Thân theo khung confirm: g-note hậu quả (info: «n hồ sơ sẽ chuyển sang Đã xuất… tự xoá sau tối đa N giờ») + g-note warn «Định dạng chạy thử» (bộ chuyển đổi mặc định XML — DEV CHỐT 2)
// + khung đối tượng ct-info (Số hồ sơ · Sẽ tạo k lô · Khoảng ngày đến) ; không ô nhập. Nút «Xác nhận xuất» / «Hủy» khoá khi đang chạy (lệnh ĐỒNG BỘ, không đóng được).
// RequestId THEO Ý ĐỊNH (lessons #22, `features/shared/request-intent.util.ts`): ghi lần chờ TRƯỚC khi gửi, giữ mã khi mất phản hồi (bấm lại dùng đúng mã), khép khi máy chủ đã lưu
// (OK · ERR-DUP · ERR-STATE), trừ lần gửi khi bị từ chối rõ. Dấu nội dung = Id + bộ lọc, từ khoá ở dạng BĂM (DEV CHỐT 4). Xuất nhiều lô dùng MỘT RequestId (decisions #13).
// Dừng sau await khi hộp đã đóng / đổi khách sạn (lessons #25). Thành công ⇒ đóng hộp trả DeclarationExportResultDTO (nơi mở hiện M6).

import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { RequestIntent, pendingKey, readCommandOutcome } from '../../../shared/request-intent.util';
import { DeclarationExportDialogData, DeclarationExportResultDTO, DECLARATION_IN_PROGRESS } from '../declaration.model';
import { DeclarationService } from '../declaration.service';
import { buildExportCommand, exportBatchCount, exportFingerprint, formatDmy, messageText, mustStop } from '../declaration.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

@Component({
  selector: 'app-declaration-export-confirm',
  templateUrl: './declaration-export-confirm.component.html',
  imports: [SharedModule],
  providers: [DeclarationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class DeclarationExportConfirmComponent extends BaseDialogModuleComponent<DeclarationExportDialogData, never, DeclarationService> implements OnDestroy {
  override moduleName = 'Declaration';
  override modulePrefix = 'declaration';

  /** Khung đối tượng. */
  readonly info: CtInfoOption[];
  /** Đang gửi lệnh (khoá cả hai nút, không đóng được). */
  running = false;
  /** Câu lỗi hiện trong hộp (từ chối / mất phản hồi). */
  errorText = '';

  /** Ý định của nút «Xác nhận xuất» (kho phiên trình duyệt theo người dùng + khách sạn + việc). */
  private readonly intent: RequestIntent;
  private closed = false;

  /** Gắn service (+ dialogRef với hộp) vào lớp nền; dựng dữ liệu hiển thị từ dữ liệu mở màn / hộp. */
  constructor(
    dialogRef: MatDialogRef<DeclarationExportConfirmComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: DeclarationExportDialogData; roleKey: any },
    injector: Injector,
  ) {
    super(injector, DeclarationService, dialogRef);
    this.form = this.fb.group({});
    this.intent = new RequestIntent(appSessionStorage, pendingKey('declaration', this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'export'));
    const d = data.dto;
    const range = d.selectAllByFilter && (d.filter.arrivalDateFrom || d.filter.arrivalDateTo)
      ? `${formatDmy(d.filter.arrivalDateFrom) || '…'} – ${formatDmy(d.filter.arrivalDateTo) || '…'}` : '';
    const row = (key: string, value: unknown): CtInfoOption => ({ label: this.translate.instant(`declaration.exportConfirm.${key}`), isTranslate: false, value });
    // Dòng «Khoảng ngày đến» CHỈ hiện khi xuất tất cả theo bộ lọc có khoảng ngày (dev 2026-12-24: không in «—»).
    this.info = [
      row('count', d.count),
      row('batches', this.translate.instant('declaration.exportConfirm.batchesText', { k: exportBatchCount(d.count) })),
      ...(range ? [row('range', range)] : []),
      row('format', this.translate.instant('declaration.exportConfirm.formatDefault')),
    ];
  }

  /** Đóng hộp: đánh dấu để dừng xử lý kết quả về muộn (lessons #25). */
  ngOnDestroy(): void { this.closed = true; }

  /** Câu hậu quả (g-note info). */
  get consequence(): string {
    const hours = this.data.dto.retentionHours;
    return this.translate.instant(hours ? 'declaration.exportConfirm.note' : 'declaration.exportConfirm.noteNoHours', { n: this.data.dto.count, h: hours ?? '' });
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn khi hộp đang mở ⇒ dừng và đóng (lessons #14, #25). Mở khoá màn / đồng bộ lại quyền ở CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind !== 'account' || this.closed || sameHotel(this.openedHotel, this.roleContext.currentDepartment)) return;
    this.closed = true;
    this.close(null);
  }

  /** «Hủy» (không đóng khi đang chạy). */
  cancel(): void {
    if (!this.running) this.close(null);
  }

  /** «Xác nhận xuất» (K45): POST /Export với MỘT RequestId theo ý định. */
  async confirm(): Promise<void> {
    if (this.running || !this.hasRole(this.data.roleKey?.Export)) return;
    const d = this.data.dto;
    const body = buildExportCommand(d.ids, d.selectAllByFilter, d.filter, '');
    const { requestId: _unused, ...content } = body;
    const attempt = this.intent.next(exportFingerprint(content));
    const turn = this.roleContext.currentDepartment;
    this.running = true;
    this.errorText = '';
    try {
      const res = await firstValueFrom(this.service.exportDeclaration({ ...body, requestId: attempt.requestId }));
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment, false)) return;
      const outcome = readCommandOutcome(res);
      if (outcome.code === DECLARATION_IN_PROGRESS) {
        // A-130 mục 1: lần gửi trước CÙNG mã còn đang chạy ở máy chủ ⇒ GIỮ mã (không settle / reject), báo người dùng bấm lại sau — không tạo lô thứ hai.
        this.errorText = messageText(outcome.message) || this.translate.instant('declaration.exportConfirm.inProgress');
        return;
      }
      if (outcome.settled) this.intent.settle(attempt.requestId);
      else if (outcome.rejected) this.intent.reject(attempt.requestId);
      const result = outcome.ok ? this.responseAdapter.payload<DeclarationExportResultDTO>(res) : null;
      if (result) {
        if (outcome.duplicate) this.gSnack.warn({ title: this.translate.instant('declaration.exportConfirm.duplicate') });
        this.closed = true;
        this.close(result);
        return;
      }
      this.errorText = messageText(outcome.message) || this.translate.instant('declaration.exportConfirm.failed');
    } catch {
      if (!this.closed) this.errorText = this.translate.instant('declaration.lostResponse');
    } finally {
      this.running = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }
}
