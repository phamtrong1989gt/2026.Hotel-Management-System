// adjust-after/folio-adjust-after-form.component.ts — M21 «Màn Điều chỉnh sau Check-out / sau đóng ngày» (form-dialog fullscreen, tông warn; F-08-08 K19, quyền Adjust — nhạy cảm) + M22 xác nhận + M23 «Không mở được».
// Mở từ M1 với các giao dịch ĐÃ CHỌN (doanh thu ⇒ dòng điều chỉnh có gốc; thanh toán ⇒ đảo dấu) và có thể thêm dòng bổ sung. MỌI số tiền do máy chủ tính (Adjust chế độ xem trước — R-08-08-24, 30):
// «Tính lại» trả từng dòng, tổng S theo bill và dòng cân gợi ý; «Xác nhận điều chỉnh» chỉ mở khi bản xem trước MỚI NHẤT của chính nội dung đang nhập cho mọi bill bị chạm về 0 và có lý do.
// RequestId theo Ý ĐỊNH (lessons #22). KHÔNG SCSS riêng.
// H6 (ui-design.md v2.2, 2026-12-06): lượt nạp đầu (ngữ cảnh + điều kiện mở) là `loadAdjustAfterStart` — M1 gọi TRƯỚC khi mở (`openWhenReady`); bị chặn ⇒ M1 chỉ hiện hộp thông báo,
// KHÔNG mở hộp toàn màn hình; được mở ⇒ hộp dùng lại kết quả đó (`takeReady`) — Thử lại / mở không qua M1 thì gọi mới.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable, catchError, firstValueFrom, forkJoin, map, of, switchMap } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { OpenShiftButtonComponent } from '../../../shared/open-shift-button.component';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { FOLIO_TEXT_MAX, FolioAdjustAfterStart, FolioAdjustBillDTO, FolioAdjustBalancePayload, FolioAdjustLineDTO, FolioAdjustLinePayload, FolioAdjustResultDTO, FolioPostContextDTO, FolioTransactionDTO } from '../folio.model';
import { takeReady } from '../../../shared/stable-load.util';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { fingerprintOf, folioMoney, folioRate, mustStop, txLabel } from '../folio.util';
import { trackRowUid } from '../folio.row-uid.util';
import { dupIsSame, sendWithIntent } from '../folio.intent';
import { adjustCanConfirm, adjustLinesFromRows, adjustSignature, buildAdjustPayload, suggestBalances } from '../folio.dot3.util';
import { balanceToneClass } from '../../../shared/balance-tone.util';

export interface FolioAdjustAfterData extends FolioWriteData {
  /** Giao dịch đã chọn ở M1 (gốc điều chỉnh / đảo dấu). */
  rows: FolioTransactionDTO[];
  /** Kết quả lượt nạp đầu M1 đã gọi trước khi mở (H6) — dùng MỘT lần rồi bỏ (`takeReady`). */
  ready?: Observable<FolioAdjustAfterStart> | null;
}

/**
 * Lượt nạp ĐẦU của M21 (H6): bốn ngữ cảnh song song (dịch vụ doanh thu cho dòng bổ sung · dịch vụ phương thức của dòng cân 0 / 2 / 3 — lỗi ⇒ null) rồi bản xem trước KHÔNG dòng
 * với ngày hệ thống của ngữ cảnh doanh thu (điều kiện mở + bill mặc định — R-08-08-24, 26). Cùng thứ tự gọi như trước; M1 và hộp dùng CHUNG hàm này.
 *
 * @param service dịch vụ Folio của nơi gọi
 * @param reservationId đơn đang mở
 * @param read bóc DTO ngữ cảnh từ phản hồi (`responseAdapter.payload` của nơi gọi)
 */
export function loadAdjustAfterStart(service: FolioService, reservationId: number, read: (res: unknown) => FolioPostContextDTO | null): Observable<FolioAdjustAfterStart> {
  const context = (kind: 'service' | 'payment', paymentKind: number | null): Observable<FolioPostContextDTO | null> =>
    service.postContext(reservationId, kind, paymentKind).pipe(map((res) => read(res)), catchError(() => of(null)));
  return forkJoin([context('service', null), context('payment', 0), context('payment', 2), context('payment', 3)]).pipe(
    switchMap(([revenue, payment, refund, debt]) => service.adjustAfter(buildAdjustPayload(reservationId, null, [], [], null, revenue?.systemDate ?? null, true, null)).pipe(
      map((head) => ({ revenue, payment, refund, debt, head })),
    )),
  );
}

@Component({
  selector: 'app-folio-adjust-after-form',
  templateUrl: './folio-adjust-after-form.component.html',
  imports: [SharedModule, OpenShiftButtonComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioAdjustAfterFormComponent extends FolioWriteBase implements OnInit {
  /** Màu số dư dùng chung của mọi màn (A-237). */
  readonly toneClass = balanceToneClass;
  head: FolioAdjustResultDTO | null = null;
  preview: FolioAdjustResultDTO | null = null;
  lines: FolioAdjustLinePayload[] = [];
  balances: FolioAdjustBalancePayload[] = [];
  revenueOptions: { id: number; name: string }[] = [];
  /** Kiểu nhập của dòng điều chỉnh có gốc (R-08-08-9) — nhãn đã dịch khi dựng hộp. */
  modeOptions: { id: string; name: string }[] = [];
  readonly lineColumns: SimpleTableColumn<FolioAdjustLinePayload>[] = [
    { key: 'kind', label: 'folio.adjustAfter.col.kind' },
    { key: 'source', label: 'folio.adjustAfter.col.source' },
    { key: 'input', label: 'folio.adjustAfter.col.input' },
    { key: 'totalFirstTax', label: 'folio.col.totalFirstTax', type: 'number' },
    { key: 'totalService', label: 'folio.col.totalService', type: 'number' },
    { key: 'taxRate', label: 'folio.amountBox.col.taxRate', type: 'number' },
    { key: 'totalTax', label: 'folio.col.totalTax', type: 'number' },
    { key: 'total', label: 'folio.adjustAfter.col.total', type: 'number' },
    { key: 'remove', label: 'folio.adjustAfter.removeLine', hideLabel: true, width: '3.5rem' },
  ];
  readonly billColumns: SimpleTableColumn<FolioAdjustBillDTO>[] = [
    // Bill điều chỉnh LUÔN ở sổ quỹ chung: «Sổ quỹ chung · Trang 1» (không còn chữ «MAIN», dev 2026-12-24, S1b).
    { key: 'page', label: 'folio.col.page', value: (b) => `${this.translate.instant('folio.card.main')} · ${this.translate.instant('folio.ctx.page', { n: b.page })}` },
    { key: 'balanceBefore', label: 'folio.adjustAfter.col.before', type: 'number', format: (v) => folioMoney(v as number) },
    { key: 'sum', label: 'folio.adjustAfter.col.sum', type: 'number', format: (v) => folioMoney(v as number) },
    { key: 'balancingTotal', label: 'folio.adjustAfter.col.balancing', type: 'number', format: (v) => folioMoney(v as number) },
    { key: 'balanceAfter', label: 'folio.adjustAfter.col.after', type: 'number' },
  ];
  /** Dịch vụ phương thức theo loại dòng cân: 0 thanh toán · 2 hoàn tiền · 3 công nợ đối tác. */
  paymentOptions: Record<number, { id: number; name: string }[]> = { 0: [], 2: [], 3: [] };
  private previewSignature: string | null = null;
  /** Các dòng đã gửi ở lần xem trước gần nhất (theo THỨ TỰ của máy chủ): số tính ra của một dòng tìm theo chính dòng, không theo chỉ số — xoá / thêm dòng không làm lệch số (dev 2026-12-24, S4). */
  private previewLines: FolioAdjustLinePayload[] = [];
  /** Khoá theo dõi dòng điều chỉnh (uid theo dòng, không theo chỉ số). */
  readonly trackLine = trackRowUid;
  /** Ngày hệ thống lúc mở màn (ExpectedDate của lệnh — R-08-08-26). */
  systemDate: string | null = null;

  /** Dựng form (bill điều chỉnh + lý do 1..500 — R-08-08-15, 19) và bộ giữ mã RequestIntent theo đơn. */
  constructor(
    dialogRef: MatDialogRef<FolioAdjustAfterFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioAdjustAfterData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `adjustafter:${data.reservationId}`);
    this.form = this.fb.group({
      page: [null, [Validators.min(1), Validators.max(99)]],
      reason: [null, [Validators.required, Validators.maxLength(FOLIO_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn form rồi nạp dữ liệu đầu của hộp. */
  ngOnInit(): void {
    this.initFormWithDto();
    this.modeOptions = ['amount', 'percent', 'quantity'].map((id) => ({ id, name: this.translate.instant(`folio.adjustAfter.mode.${id}`) }));
    this.lines = adjustLinesFromRows(this.data.rows ?? [], null);
    void this.open();
  }

  /** Tiêu đề hộp (đã dịch). */
  get titleText(): string { return this.translate.instant('folio.adjustAfter.title'); }

  /**
   * Mở màn: dùng lượt nạp đầu M1 đã gọi trước (H6) hoặc gọi mới (Thử lại) — dịch vụ cho dòng bổ sung / dòng cân + xem trước KHÔNG dòng ⇒ điều kiện mở + bill mặc định;
   * không thoả ⇒ M23 rồi đóng (M1 đã chặn trước khi mở — nhánh này chỉ còn cho lần mở không qua M1 / điều kiện đổi giữa chừng).
   */
  async open(): Promise<void> {
    this.loadState = 'loading';
    const turn = this.roleContext.currentDepartment;
    try {
      const start = await firstValueFrom(takeReady(this.data, () => loadAdjustAfterStart(this.service, this.reservationId, (r) => this.responseAdapter.payload<FolioPostContextDTO>(r))));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
      this.applyServices(start);
      const res = start.head;
      const dto = this.responseAdapter.payload<FolioAdjustResultDTO>(res);
      if (!this.responseAdapter.mutation(res).ok || !dto) {
        this.loadState = 'failed';
        this.cdr.markForCheck();
        return;
      }
      this.head = dto;
      if (!dto.eligible) {
        await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, {
          data: { title: this.translate.instant('folio.adjustAfter.notEligibleTitle'), message: dto.notEligibleMessage ?? '', icon: 'block', variant: 'warn', okLabel: this.translate.instant('folio.close'), hideCancel: true },
          disableClose: true, autoFocus: false, panelClass: ['dialog-sm', 'dialog-confirmation'],
        }).afterClosed());
        this.close();
        return;
      }
      this.form.patchValue({ page: dto.defaultPage ?? 1 }, { emitEvent: false });
      this.loadState = 'ready';
    } catch {
      this.loadState = 'failed';
    }
    this.cdr.markForCheck();
  }

  /** Áp ngày hệ thống + dịch vụ doanh thu (dòng bổ sung) và dịch vụ phương thức theo loại dòng cân (0 · 2 · 3) của lượt nạp đầu. */
  private applyServices(start: FolioAdjustAfterStart): void {
    const { revenue: rev, payment: pay, refund, debt } = start;
    this.revenueOptions = (rev?.services ?? []).map((s) => ({ id: s.id, name: `${s.serviceTypeName} › ${s.name}` }));
    this.paymentOptions = { 0: (pay?.services ?? []).map((s) => ({ id: s.id, name: s.name })), 2: (refund?.services ?? []).map((s) => ({ id: s.id, name: s.name })), 3: (debt?.services ?? []).map((s) => ({ id: s.id, name: s.name })) };
    if (rev?.systemDate) this.systemDate = rev.systemDate;
  }

  /** Giao dịch gốc đã chọn ở M1 theo mã (để hiện tên dịch vụ / số tiền / cờ tiền mặt). */
  rowOf(rootId: number | null): FolioTransactionDTO | null { return this.data.rows?.find((r) => r.id === rootId) ?? null; }

  /** Sửa một ô của dòng điều chỉnh (ô số đổi chuỗi rỗng / sai thành null); bản xem trước cũ hết hiệu lực qua dấu nội dung. */
  setLine(line: FolioAdjustLinePayload, key: keyof FolioAdjustLinePayload, value: unknown): void {
    const numeric = !['kind', 'mode', 'hasRealCash'].includes(key);
    const n = value === '' || value === null || value === undefined ? null : Number(value);
    (line as unknown as Record<string, unknown>)[key] = numeric ? (n === null || Number.isNaN(n) ? null : n) : value;
    this.cdr.markForCheck();
  }

  /** Sửa một ô của dòng cân (mã tham chiếu cắt khoảng trắng, rỗng ⇒ null). */
  setBalance(b: FolioAdjustBalancePayload, key: keyof FolioAdjustBalancePayload, value: unknown): void {
    const n = value === '' || value === null || value === undefined ? null : Number(value);
    (b as unknown as Record<string, unknown>)[key] = key === 'paymentRef' ? (String(value ?? '').trim() || null) : (n === null || Number.isNaN(n) ? null : n);
    this.cdr.markForCheck();
  }

  /** Thêm một dòng bổ sung trống (số lượng 1). */
  addLine(): void {
    this.lines = [...this.lines, { kind: 'add', rootId: null, mode: null, quantity: 1, amount: null, percent: null, products: null, serviceId: null, price: null, useReservationRoomId: null, hasRealCash: null, page: null }];
  }

  /** Xoá MỘT dòng điều chỉnh (theo chính dòng đó, không theo chỉ số). */
  removeLine(line: FolioAdjustLinePayload): void { this.lines = this.lines.filter((l) => l !== line); }

  /** Số máy chủ tính cho một dòng ở lần xem trước gần nhất; dòng thêm sau đó chưa có số ⇒ null. */
  calcOf(line: FolioAdjustLinePayload): FolioAdjustLineDTO | null {
    const at = this.previewLines.indexOf(line);
    return at < 0 ? null : (this.preview?.lines?.[at] ?? null);
  }

  /** Tên đọc được của giao dịch gốc: «Minibar · 12/12/2026 · 50.000» (không Id giao dịch). */
  rootLabel(rootId: number | null): string { return txLabel(this.rowOf(rootId)); }

  /** Dấu nội dung đang nhập — so với dấu của lần xem trước để biết bảng xem trước còn đúng không. */
  private get signature(): string { return adjustSignature(this.form?.get('page')?.value ?? null, this.lines, this.balances); }

  /** Nút xác nhận mở được (xem trước khớp nội dung, đủ điều kiện, có ngày hệ thống). */
  get canConfirm(): boolean { return adjustCanConfirm(this.preview, this.previewSignature, this.signature, this.form?.get('reason')?.value ?? null) && !!this.systemDate; }

  /** Thuế suất «10%» / «8,5%» — cùng kiểu cột tỷ lệ của bảng tóm tắt tiền (vòng 4 R4-4, thay pipe `number`). */
  rate(value: number | null | undefined): string { return folioRate(value); }

  /** «Tính lại»: máy chủ tính dòng + S theo bill; lần đầu (chưa có dòng cân) điền dòng cân gợi ý rồi tính lại một lượt nữa để thấy số dư sau. */
  async recompute(): Promise<void> {
    if (this.saving) return;
    this.saving = true;
    this.topNote = null;
    try {
      let dto = await this.previewOnce();
      if (dto && this.balances.length === 0) {
        this.balances = suggestBalances(dto, { 0: this.paymentOptions[0][0]?.id ?? null, 2: this.paymentOptions[2][0]?.id ?? null, 3: this.paymentOptions[3][0]?.id ?? null });
        if (this.balances.length > 0) dto = await this.previewOnce();
      }
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }

  /** Gọi xem trước MỘT lượt với nội dung đang nhập; lưu bản xem trước + dấu, lỗi thì báo ở đầu thân. */
  private async previewOnce(): Promise<FolioAdjustResultDTO | null> {
    const signature = this.signature;
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.adjustAfter(buildAdjustPayload(this.reservationId, this.form.get('page')!.value, this.lines, this.balances, this.form.get('reason')!.value, this.systemDate, true, null)));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return null;
      const dto = this.responseAdapter.payload<FolioAdjustResultDTO>(res);
      if (this.responseAdapter.mutation(res).ok && dto) {
        this.preview = dto;
        this.previewLines = [...this.lines];
        this.previewSignature = signature;
        return dto;
      }
      this.preview = null;
      this.topNote = { tone: 'error', text: this.responseAdapter.mutation(res).message || this.translate.instant('folio.saveFailed') };
    } catch {
      this.preview = null;
    }
    return null;
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking || this.saving) return null;
    if (!this.canConfirm) return this.errorResult(this.translate.instant('folio.adjustAfter.recomputeFirst'));
    return this.save();
  };

  /** M22 xác nhận (hành động nhạy cảm) rồi ghi MỘT lệnh nguyên tử. */
  private async save(): Promise<any> {
    const ok = await this.askConfirm({
      title: this.translate.instant('folio.adjustAfter.confirmTitle'),
      message: this.translate.instant('folio.adjustAfter.confirmMessage', { n: this.preview?.lines.length ?? 0, bills: (this.preview?.bills ?? []).map((b) => b.page).join(', ') }),
      icon: 'warning', variant: 'warn', okLabel: this.translate.instant('folio.adjustAfter.ok'), cancelLabel: this.translate.instant('folio.back'),
    });
    if (!ok || this.destroyed) return null;
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    const draft = buildAdjustPayload(this.reservationId, this.form.get('page')!.value, this.lines, this.balances, this.form.get('reason')!.value, this.systemDate, false, '');
    try {
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.adjustAfter({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return null;
      if (sent.outcome.ok && (!sent.outcome.duplicate || dupIsSame(sent))) {
        this.data.onChanged?.();
        return { ...(sent.res as object), message: this.translate.instant('folio.adjustAfter.done', { n: this.responseAdapter.payload<FolioAdjustResultDTO>(sent.res)?.transactionIds.length ?? 0 }) };
      }
      if (sent.outcome.duplicate) {
        this.data.onChanged?.();
        this.topNote = { tone: 'warn', text: this.translate.instant('folio.duplicateCheck') };
        return null;
      }
      this.preview = null;   // bản xem trước cũ không còn đáng tin sau một lần bị từ chối
      this.topNote = { tone: sent.outcome.code === 'ERR-STATE' || sent.outcome.code === 'ERR-DAY' || sent.outcome.code === 'ERR-BUSY' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('folio.saveFailed'), code: sent.outcome.code };
      return null;
    } catch {
      return null;   // lỗi mạng: giữ mã chờ để bấm lại
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }
}
