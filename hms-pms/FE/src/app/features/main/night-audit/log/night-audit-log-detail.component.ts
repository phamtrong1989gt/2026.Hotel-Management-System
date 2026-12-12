// log/night-audit-log-detail.component.ts — F-11-04 M2 «Hộp xem một dòng nhật ký» (screens.yaml NightAuditLogDetail, detail-dialog `dialog-xl`, CHỈ ĐỌC, chân hộp chỉ «Đóng»; KHÔNG Sửa / Lịch sử — UI-11-04-5).
// Hộp NẠP LẠI theo Id (GetById, quyền Detail — R-11-04-11): không còn ⇒ g-empty-state «Dữ liệu không tồn tại»; lỗi ⇒ g-error-state + «Thử lại».
// Nhóm: Thông tin chung (luôn; «Ngày trước khi sửa» chỉ dòng Sửa ngày hệ thống) · Kết quả kiểm + Niêm phong + Tóm tắt kiểm (chỉ dòng Đóng ngày có dữ liệu kiểm; Close cũ ⇒ g-note «Chưa có dữ liệu kiểm»).
// Tiền niêm phong đúng dấu lưu, không tô đỏ (UI-11-04-8) + chú thích «Thanh toán và tiền mặt lưu số âm». Tóm tắt kiểm: phần không đọc được hiện nguyên văn (R-11-04-15).

import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { NightAuditNamePipe } from '../night-audit-name.pipe';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { SimpleTableColumn } from '@ui/simple-table/simple-table.state';
import { formatMoneyVi } from '@core/utils/money.util';
import { NIGHT_AUDIT_ACTION, NightAuditLogDetailDTO, NightAuditSummaryLineDTO } from '../night-audit.model';
import { NightAuditService } from '../night-audit.service';
import { dayText, logActionView, summaryUsersText, timeText } from '../night-audit.util';

/** Dữ liệu mở hộp: Id dòng nhật ký. */
export interface NightAuditLogDetailData {
  dto: null;
  id: number;
  modulePrefix: string;
  moduleName?: string;
  roleKey: any;
}

@Component({
  selector: 'app-night-audit-log-detail',
  templateUrl: './night-audit-log-detail.component.html',
  imports: [SharedModule, NightAuditNamePipe, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [NightAuditService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NightAuditLogDetailComponent extends BaseDialogModuleComponent<NightAuditLogDetailDTO, never, NightAuditService> implements OnInit, OnDestroy {
  override moduleName = 'NightAudit';
  override modulePrefix = 'night-audit';

  /** Thân hộp: đang nạp · có dữ liệu · không còn dòng · lỗi. */
  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  errorMessage = '';
  /** Dòng đang xem. */
  row: NightAuditLogDetailDTO | null = null;

  readonly summaryColumns: SimpleTableColumn<NightAuditSummaryLineDTO>[] = [
    { key: 'stt', type: 'stt', label: 'base.order', width: '4rem' },
    { key: 'checkCode', label: 'night-audit.check.condition', width: '230px' },
    { key: 'level', label: 'night-audit.issue.level', width: '150px' },
    { key: 'issueCount', label: 'night-audit.check.issueCount', type: 'number', width: '100px' },
    { key: 'byUser', label: 'night-audit.log.byUser' },
    { key: 'reason', label: 'night-audit.log.reason' },
  ];

  private sub?: Subscription;

  /** Dựng hộp chỉ đọc (form rỗng). */
  constructor(
    dialogRef: MatDialogRef<NightAuditLogDetailComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: NightAuditLogDetailData,
    injector: Injector,
  ) {
    super(injector, NightAuditService, dialogRef);
    this.form = this.fb.group({});
  }

  /** Mở hộp ⇒ nạp lại dòng theo Id. */
  ngOnInit(): void {
    this.reload();
  }

  /** Huỷ lượt đọc đang bay khi đóng hộp. */
  ngOnDestroy(): void {
    this.sub?.unsubscribe();
  }

  /** Tiêu đề «[Loại] · [Ngày]». */
  get titleText(): string {
    const r = this.row;
    if (!r) return this.translate.instant('night-audit.log.detailTitle');
    return `${this.translate.instant(logActionView(r.action).key)} · ${dayText(r.date)}`;
  }

  /** Dòng Đóng ngày có dữ liệu kiểm ⇒ hiện ba nhóm Kết quả kiểm · Niêm phong · Tóm tắt kiểm. */
  get showChecks(): boolean {
    return !!this.row && this.row.action === NIGHT_AUDIT_ACTION.Close && this.row.hasCheckData;
  }

  /** Dòng Đóng ngày CŨ (chưa có dữ liệu kiểm) ⇒ g-note «Chưa có dữ liệu kiểm». */
  get oldClose(): boolean {
    return !!this.row && this.row.action === NIGHT_AUDIT_ACTION.Close && !this.row.hasCheckData;
  }

  /** Nhóm Thông tin chung. */
  get generalInfo(): CtInfoOption[] {
    const r = this.row;
    if (!r) return [];
    const action = logActionView(r.action);
    const rows: CtInfoOption[] = [
      { label: this.translate.instant('night-audit.date'), isTranslate: false, value: dayText(r.date), valueClass: 'g-text--strong' },
      { label: this.translate.instant('night-audit.action'), isTranslate: false, value: this.translate.instant(action.key) },
      { label: this.translate.instant('night-audit.userName'), isTranslate: false, value: r.userName },
      { label: this.translate.instant('night-audit.createdDate'), isTranslate: false, value: timeText(r.createdDate) },
    ];
    if (r.action === NIGHT_AUDIT_ACTION.SetDate) rows.push({ label: this.translate.instant('night-audit.previousDate'), isTranslate: false, value: dayText(r.previousDate) });
    rows.push({ label: this.translate.instant('night-audit.note'), isTranslate: false, value: r.note });
    return rows;
  }

  /** Nhóm Kết quả kiểm. */
  get checkInfo(): CtInfoOption[] {
    const r = this.row;
    if (!r) return [];
    return [
      { label: this.translate.instant('night-audit.checkCount'), isTranslate: false, value: r.checkCount },
      { label: this.translate.instant('night-audit.warningCount'), isTranslate: false, value: r.warningCount },
      { label: this.translate.instant('night-audit.highWarningCount'), isTranslate: false, value: r.highWarningCount },
      { label: this.translate.instant('night-audit.checkDurationMs'), isTranslate: false, value: r.checkDurationMs },
    ];
  }

  /** Nhóm Niêm phong (tiền đúng dấu lưu). */
  get sealInfo(): CtInfoOption[] {
    const r = this.row;
    if (!r) return [];
    return [
      { label: this.translate.instant('night-audit.sealTransactionCount'), isTranslate: false, value: r.sealTransactionCount },
      { label: this.translate.instant('night-audit.sealRevenue'), isTranslate: false, value: this.money(r.sealRevenue) },
      { label: this.translate.instant('night-audit.sealPayment'), isTranslate: false, value: this.money(r.sealPayment) },
      { label: this.translate.instant('night-audit.sealCash'), isTranslate: false, value: this.money(r.sealCash) },
    ];
  }

  /** Nhãn + icon của Loại (pill đầu hộp). */
  get actionView(): { key: string; icon: string } { return logActionView(this.row?.action); }

  /** Khoá dịch của mức trong tóm tắt kiểm (`R` · `W` · `H`). */
  levelKey(level: string | null): string {
    return level === 'R' ? 'night-audit.level.REASON' : level === 'H' ? 'night-audit.level.HIGH' : level === 'W' ? 'night-audit.level.WARN' : 'night-audit.level.OTHER';
  }

  /** Tông pill của mức trong tóm tắt kiểm. */
  levelTone(level: string | null): string {
    return level === 'H' ? 'error' : level === 'R' || level === 'W' ? 'warn' : 'info';
  }

  /** Cột «Số vướng theo người». */
  users(line: NightAuditSummaryLineDTO): string { return summaryUsersText(line, this.translate.instant('night-audit.log.otherUsers')); }

  /** Tiền đúng dấu lưu; trống ⇒ null (ct-info hiện «—»). */
  money(value: number | null | undefined): string | null { return value === null || value === undefined ? null : formatMoneyVi(value, { maxDecimals: 2 }); }

  /** Nạp lại dòng theo Id: thành công ⇒ 'ready'; máy chủ báo không tồn tại ⇒ 'missing'; lỗi HTTP ⇒ 'error'. */
  reload(): void {
    this.sub?.unsubscribe();
    this.loadState = 'loading';
    this.errorMessage = '';
    this.row = null;
    this.sub = this.service.logById(this.data.id).subscribe({
      next: (res) => {
        const result = this.responseAdapter.mutation(res);
        const dto = this.responseAdapter.payload<NightAuditLogDetailDTO>(res) ?? null;
        if (result.ok && dto) { this.row = dto; this.loadState = 'ready'; }
        else { this.loadState = 'missing'; this.errorMessage = result.message ?? ''; }
        this.cdr.markForCheck();
      },
      error: () => { this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }
}
