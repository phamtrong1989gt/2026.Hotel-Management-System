// merge/customer-merge.component.ts — M9 «Gộp khách» (screens.yaml extraScreens CustomerMergeForm, dialog-xl danger; F-03-07 M1, UI-03-07-1…8). Mở từ menu ⋮ của dòng khách (M1).
// Bốn khối: Chọn hai hồ sơ (A = dòng, nạp lại; «Hồ sơ còn lại*» = ô tìm gọi SearchPaged `excludeReadOnly=true` — decisions #44, loại A) · So sánh ba cột + «Giữ hồ sơ này» (KHÔNG chọn sẵn — R-03-07-5)
// · Lý do* (1–500, ghi vào nhật ký) · Kiểm tra điều kiện (GATE-11, không ghi). «Tiếp tục» khi thiếu hồ sơ giữ / lý do ⇒ ô đỏ + nhảy tới ô (validator của ô + lõi `focusFirstInvalid`, không toast — R9); đủ ⇒ LUÔN chạy GATE-11: chặn ⇒ vướng hiện trong hộp; không chặn ⇒ M10 xác nhận (customer-merge-confirm) — ghi ở đó.
// Mốc `UpdatedDate` hai hồ sơ gửi lại NGUYÊN CHUỖI (R-03-07-12) từ lần nạp lại GetById (lessons #27: chưa nạp xong ⇒ khoá «Tiếp tục»). RequestId theo ý định (lessons #22). Khách sạn = khách sạn của vai trò.
// ERR-STATE: g-note lỗi đầu hộp + «Tải lại» (nạp lại hai hồ sơ, mã mới). Thành công: toast «Đã gộp [bị gộp] vào [giữ]», đóng hai hộp, M1 nạp lại. Đổi vai trò ⇒ đóng cả hai hộp (lessons #25).

import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { formatDate } from '@angular/common';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import type { ContextChange } from '@core/services/role-context.service';
import {
  CUSTOMER_CATEGORY, CUSTOMER_GATE_COLUMNS, CUSTOMER_GATE_LEVEL, CUSTOMER_TEXT_SEARCH_DELAY_MS, CUSTOMER_REASON_MAX, CustomerCommand, CustomerDTO, CustomerGateIssue, CustomerGateResult,
} from '../customer.model';
import { CustomerOpsService } from '../customer-ops.service';
import { categoryNameOf, createDebouncer, positiveIntOrNull } from '../customer.util';
import {
  MergeCompareRow, buildMergePayload, canContinueMerge, gateResultOf, hasBlockingIssue, issuesAt, issuesOf, mergeCandidatesOf, mergeCompareRows, mergeFingerprint, mergePair, opsOutcomeKind,
  keepCustomerValidator, reasonValidator, truncatedOf, closesOnHotelChange, gateSourceKey, trackById, trackByKey, trackGateIssue,
} from '../customer-ops.util';
import { newCustomerIntent, sendCustomerIntent } from '../customer-ops.intent';
import { RequestIntent } from '../../../shared/request-intent.util';
import { CustomerMergeConfirmComponent, CustomerMergeConfirmData, MergeSubmitResult } from './customer-merge-confirm.component';

/** Bảng vướng rỗng dùng chung (tham chiếu ổn định). */
const NO_ISSUES: CustomerGateIssue[] = [];

/** Cột kết quả tìm hồ sơ còn lại (mỗi lựa chọn hiện họ tên, số giấy tờ, quốc tịch, điện thoại — UI-03-07-5). */
const CANDIDATE_COLUMNS: readonly SimpleTableColumn<CustomerDTO>[] = [
  { key: 'fullName', label: 'customer.fullName' },
  { key: 'identificationCard', label: 'customer.identificationCard', width: '12rem' },
  { key: 'nationalityName', label: 'customer.nationalityId', width: '9rem' },
  { key: 'phone', label: 'customer.phone', width: '9rem' },
  { key: 'pick', label: 'customer.merge.colPick', hideLabel: true, width: '7rem' },
];

/** Cột bảng so sánh ba cột (UI-03-07-1). */
const COMPARE_COLUMNS: readonly SimpleTableColumn<MergeCompareRow>[] = [
  { key: 'key', label: 'customer.merge.colField', width: '11rem' },
  { key: 'a', label: 'customer.merge.colA' },
  { key: 'b', label: 'customer.merge.colB' },
];

/** Dữ liệu mở hộp: dòng khách A + khách sạn của vai trò. */
export interface CustomerMergeDialogData {
  dto: CustomerDTO;
  roleKey: any;
  currentHotelId: number | null;
}

@Component({
  selector: 'app-customer-merge',
  templateUrl: './customer-merge.component.html',
  imports: [SharedModule],
  providers: [CustomerOpsService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class CustomerMergeComponent extends BaseDialogModuleComponent<CustomerDTO, CustomerCommand, CustomerOpsService> implements OnInit, OnDestroy {
  override modulePrefix = 'customer.merge';

  readonly candidateColumns = CANDIDATE_COLUMNS;
  readonly compareColumns = COMPARE_COLUMNS;
  readonly gateColumns: readonly SimpleTableColumn<CustomerGateIssue>[] = CUSTOMER_GATE_COLUMNS;
  /** Khoá theo dõi dòng của ba bảng (dev 2026-12-24 chốt review UX S4) + tên đọc được của bên báo vướng (S1a). */
  readonly trackId = trackById;
  readonly trackKey = trackByKey;
  readonly trackIssue = trackGateIssue;
  readonly sourceKey = gateSourceKey;
  readonly reasonMax = CUSTOMER_REASON_MAX;
  readonly level = CUSTOMER_GATE_LEVEL;

  /** Hồ sơ A (dòng) và B (đã chọn), cả hai NẠP LẠI bằng GetById. */
  a: CustomerDTO | null = null;
  b: CustomerDTO | null = null;
  loadState: 'loading' | 'ready' | 'failed' = 'loading';
  loadingB = false;

  /** Ô tìm hồ sơ còn lại: chuỗi tìm (dữ liệu cá nhân — không lưu, không URL trang), kết quả, trạng thái. */
  term = '';
  candidates: CustomerDTO[] = [];
  searching = false;
  searched = false;
  /** Lượt tìm vừa rồi không lấy được kết quả (máy chủ từ chối / mất mạng) — khác với «không có hồ sơ phù hợp». */
  searchFailed = false;

  /** Bảng so sánh + lựa chọn hồ sơ giữ (dựng lại khi đổi A / B). */
  compare: MergeCompareRow[] = [];
  keepOptions: Array<{ id: number; name: string }> = [];

  gate: CustomerGateResult | null = null;
  checking = false;
  saving = false;

  /** Lỗi chặn cả hộp (GATE-11 / cặp sai / ERR-STATE) hiện ở đầu thân; `stale` = có nút «Tải lại». */
  topError = '';
  stale = false;

  private intent: RequestIntent | null = null;
  private confirmRef: MatDialogRef<CustomerMergeConfirmComponent, boolean> | null = null;
  private closed = false;
  /** Đơn vị (⇒ khách sạn) lúc mở hộp — làm mới tài khoản cùng khách sạn không đóng hộp (A-145). */
  private readonly openedDepartment = this.roleContext.currentDepartment;
  private searchToken = 0;
  /** Khung hộp — vùng tìm ô lỗi cho `focusFirstInvalid` (nút «Tiếp tục» tự dựng, không qua `g-dialog-footer`). */
  private readonly hostElement: ElementRef<HTMLElement>;

  /** Ô tìm chờ 500 ms sau lần gõ cuối (cùng nhịp ô tìm của M1). */
  private readonly searchDebounce = createDebouncer(CUSTOMER_TEXT_SEARCH_DELAY_MS, () => void this.search());

  /** Dựng hộp: Hồ sơ giữ* (không chọn sẵn; chưa chọn ⇒ ô đỏ + câu dưới nhóm khi bấm «Tiếp tục») · Lý do* 1–500. */
  constructor(
    dialogRef: MatDialogRef<CustomerMergeComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: CustomerMergeDialogData,
    injector: Injector,
  ) {
    super(injector, CustomerOpsService, dialogRef);
    this.hostElement = injector.get(ElementRef);
    this.form = this.fb.group({
      keepCustomerId: [null, [keepCustomerValidator('customer.merge.needKeep')]],
      reason: ['', [reasonValidator('customer.merge.reasonRequired')]],
    });
  }

  /** Mở hộp: nhãn ô + nạp lại hồ sơ A. */
  ngOnInit(): void {
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, this.modulePrefix);
    this.form.get('keepCustomerId')!.valueChanges.pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe(() => { this.gate = null; });   // đổi hồ sơ giữ ⇒ phải kiểm lại
    void this.loadA();
  }

  /** Đóng hộp: dừng ô tìm và phản hồi về muộn. */
  ngOnDestroy(): void {
    this.closed = true;
    this.searchDebounce.cancel();
  }

  /** Nạp hồ sơ MỚI NHẤT theo Id; lỗi / khác Id ⇒ null. */
  private async fetch(id: number): Promise<CustomerDTO | null> {
    const res = await firstValueFrom(this.service.getById(id));
    const mutation = this.responseAdapter.mutation(res);
    if (!mutation.ok && mutation.message) this.gSnack.warn({ title: mutation.message });
    const dto = mutation.ok ? this.responseAdapter.payload<CustomerDTO>(res) : null;
    return dto && dto.id === id ? dto : null;
  }

  /** Nạp lại hồ sơ A (và B nếu đã chọn) — mở hộp, «Thử lại», «Tải lại» sau ERR-STATE. */
  async loadA(): Promise<void> {
    const id = positiveIntOrNull(this.data?.dto?.id);
    this.loadState = 'loading';
    if (id === null) { this.loadState = 'failed'; return; }
    try {
      const a = await this.fetch(id);
      if (this.closed) return;
      this.a = a;
      this.loadState = a ? 'ready' : 'failed';
      if (a) this.intent ??= newCustomerIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `merge:${a.id}`);
      if (a && this.b) await this.pick(this.b);
      else this.rebuild();
    } catch {
      if (!this.closed) this.loadState = 'failed';
    } finally {
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** «Tải lại» sau ERR-STATE: nạp lại hai hồ sơ, bỏ kết quả kiểm; mã ý định đã được khép (lần gửi sau mã MỚI). */
  async reload(): Promise<void> {
    this.stale = false;
    this.topError = '';
    this.gate = null;
    await this.loadA();
  }

  /** Gõ ô tìm hồ sơ còn lại. */
  onTermInput(value: unknown): void {
    this.term = typeof value === 'string' ? value : '';
    this.searchDebounce.push();
  }

  /** Enter ở ô tìm: tìm ngay. */
  onTermEnter(): void { this.searchDebounce.flush(); }

  /** Tìm hồ sơ còn lại (≥ 2 ký tự): khách của khách sạn đang mở, chưa ẩn danh / chưa gộp, loại A. Chỉ nhận kết quả của lượt mới nhất. */
  async search(): Promise<void> {
    const term = this.term.trim();
    const token = ++this.searchToken;
    this.searchFailed = false;
    if (term.length < 2 || !this.a) { this.candidates = []; this.searched = false; this.searching = false; return; }
    this.searching = true;
    try {
      const res = await firstValueFrom(this.service.searchMergeCandidates(term));
      if (this.closed || token !== this.searchToken) return;
      const { ok } = this.responseAdapter.mutation(res);
      this.candidates = ok ? mergeCandidatesOf(this.responseAdapter.payload<unknown>(res), this.a.id) : [];
      this.searched = ok;
      this.searchFailed = !ok;
    } catch {
      if (!this.closed && token === this.searchToken) { this.candidates = []; this.searched = false; this.searchFailed = true; }
    } finally {
      if (token === this.searchToken) this.searching = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** Chọn hồ sơ còn lại: NẠP LẠI bản đầy đủ (mốc UpdatedDate, cột so sánh); bỏ lựa chọn giữ (và dấu «đã chạm» của ô) cùng kết quả kiểm. */
  async pick(row: CustomerDTO): Promise<void> {
    if (!this.a || row.id === this.a.id) return;
    this.loadingB = true;
    this.b = null;
    this.form.get('keepCustomerId')!.reset(null);   // reset (không chỉ setValue): bỏ luôn «đã chạm» để hai ô chọn mới không đỏ sẵn
    this.gate = null;
    this.rebuild();
    try {
      const b = await this.fetch(row.id);
      if (this.closed) return;
      this.b = b;
      if (!b) this.gSnack.warn({ title: this.translate.instant('customer.ops.loadFailed') });
    } catch {
      if (!this.closed) this.gSnack.error({ title: this.translate.instant('customer.ops.loadFailed') });
    } finally {
      this.loadingB = false;
      if (!this.closed) { this.rebuild(); this.cdr.markForCheck(); }
    }
  }

  /** Dựng lại bảng so sánh + hai lựa chọn hồ sơ giữ. */
  private rebuild(): void {
    const a = this.a;
    const b = this.b;
    if (!a || !b) { this.compare = []; this.keepOptions = []; return; }
    const yes = this.translate.instant('customer.merge.yes');
    const no = this.translate.instant('customer.merge.no');
    this.compare = mergeCompareRows(a, b, {
      idType: (t) => categoryNameOf(this.categoryData?.[CUSTOMER_CATEGORY.identificationType], t),
      yesNo: (v) => (v ? yes : no),
      date: (v) => (typeof v === 'string' && v ? formatDate(v, 'dd/MM/yyyy', 'en-US') : ''),
    });
    this.keepOptions = [
      { id: a.id, name: this.translate.instant('customer.merge.keepA') },
      { id: b.id, name: this.translate.instant('customer.merge.keepB') },
    ];
  }

  /** Nhãn i18n của một hàng so sánh. */
  fieldLabel(key: string): string { return `customer.${key}`; }

  /** Hồ sơ giữ người dùng đã chọn (null = chưa chọn — không chọn sẵn). */
  get keepId(): number | null { return positiveIntOrNull(this.form.get('keepCustomerId')!.value); }

  /** Dòng bảng vướng (mảng ổn định khi chưa kiểm). */
  get gateRows(): CustomerGateIssue[] { return this.gate?.issues ?? NO_ISSUES; }

  /** Có vướng chặn (fail-closed). */
  get hasBlocking(): boolean { return hasBlockingIssue(this.gate); }

  /** «Tiếp tục» dùng được (UI-03-07-2): đủ hai hồ sơ hợp lệ, đã chọn hồ sơ giữ, lý do hợp lệ, biết khách sạn, không đang xử lý. */
  get canContinue(): boolean {
    return this.loadState === 'ready' && !this.loadingB && !this.stale && this.data?.currentHotelId != null
      && canContinueMerge({ a: this.a, b: this.b, keepId: this.keepId, reason: this.form.get('reason')!.value, busy: this.checking || this.saving });
  }

  /** Nút «Tiếp tục» bấm được (thiếu gì thì bấm sẽ báo, không khoá câm). */
  get canPressContinue(): boolean {
    return this.loadState === 'ready' && !this.loadingB && !this.stale && !this.checking && !this.saving && this.data?.currentHotelId != null;
  }

  /**
   * Bộ của LÕI cho nút tự dựng: hiện MỌI lỗi dưới ô (`markAllAsTouched` — «Hồ sơ giữ lại», «Lý do»), vẽ lại rồi đưa con trỏ tới ô lỗi ĐẦU (`focusFirstInvalid`).
   * Không toast, không cờ «đã bấm», không tự focus khi mở hộp (Validate = chỉ lõi).
   */
  private async revealErrors(): Promise<void> {
    this.form.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.hostElement.nativeElement);
  }

  /** «Kiểm tra điều kiện» được khi đã có cặp và hồ sơ giữ. */
  get canCheck(): boolean {
    return mergePair(this.a, this.b, this.keepId) !== null && !this.checking && !this.saving && !this.stale && this.data?.currentHotelId != null;
  }

  /** «Kiểm tra điều kiện» (GATE-11 cho cả hai hồ sơ, không ghi). Trả true khi đọc được kết quả. */
  async check(): Promise<boolean> {
    const pair = mergePair(this.a, this.b, this.keepId);
    if (!pair || this.checking) return false;
    this.checking = true;
    this.topError = '';
    try {
      const res = await firstValueFrom(this.service.checkMerge(buildMergePayload(pair, this.data.currentHotelId ?? null, null, null)));
      if (this.closed) return false;
      const mutation = this.responseAdapter.mutation(res);
      this.gate = mutation.ok ? gateResultOf(this.responseAdapter.payload<unknown>(res)) : null;
      if (!mutation.ok) this.topError = mutation.message || this.translate.instant('customer.ops.failed');
      return this.gate !== null;
    } catch {
      if (!this.closed) { this.gate = null; this.topError = this.translate.instant('customer.ops.failed'); }
      return false;
    } finally {
      this.checking = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /**
   * «Tiếp tục»: chưa chọn hồ sơ còn lại ⇒ toast (ô tìm không thuộc form); form còn lỗi (chưa chọn hồ sơ giữ, lý do trống…) ⇒ ô đỏ + nhảy tới ô đầu (lõi), không toast;
   * đủ ⇒ chạy GATE-11; chặn ⇒ hiện trong hộp; không chặn ⇒ mở M10 (ghi ở đó). Xong ⇒ đóng M9, M1 nạp lại.
   */
  async next(): Promise<void> {
    if (!this.canPressContinue) return;
    if (!this.b) { this.gSnack.warn({ title: this.translate.instant('customer.merge.needOther') }); return; }
    if (this.form.invalid) { await this.revealErrors(); return; }
    if (!this.canContinue || !(await this.check()) || this.closed) return;
    if (this.hasBlocking) { this.topError = this.translate.instant('customer.merge.blocked'); return; }
    const pair = mergePair(this.a, this.b, this.keepId)!;
    const data: CustomerMergeConfirmData = {
      keep: pair.keep,
      merged: pair.merged,
      warnings: issuesAt(this.gate?.issues ?? [], CUSTOMER_GATE_LEVEL.warn),
      truncatedSources: this.gate?.truncatedSources ?? [],
      reason: String(this.form.get('reason')!.value ?? '').trim(),
      idTypeName: (t) => categoryNameOf(this.categoryData?.[CUSTOMER_CATEGORY.identificationType], t),
      submit: () => this.submit(),
    };
    this.confirmRef = this.dialog.open<CustomerMergeConfirmComponent, CustomerMergeConfirmData, boolean>(CustomerMergeConfirmComponent, { data, disableClose: true, autoFocus: false, panelClass: 'dialog-lg' });
    const done = await firstValueFrom(this.confirmRef.afterClosed());
    this.confirmRef = null;
    if (done === true && !this.closed) {
      this.closed = true;
      this.close({ reload: true });
    }
  }

  /**
   * Ghi gộp (gọi từ M10): POST /Merge với RequestId của ý định. OK / kết quả cũ ⇒ toast «Đã gộp…», 'done'. GATE_BLOCKED / cặp sai / ERR-STATE ⇒ lỗi đầu M9, 'back'.
   * Mất phản hồi ⇒ giữ mã, 'stay' (bấm lại gửi CÙNG mã).
   */
  async submit(): Promise<MergeSubmitResult> {
    const pair = mergePair(this.a, this.b, this.keepId);
    if (!pair || !this.intent || this.saving || this.closed) return 'back';
    const reason = this.form.get('reason')!.value;
    this.saving = true;
    try {
      const sent = await sendCustomerIntent(this.intent, mergeFingerprint(pair.keep.id, pair.merged.id), (requestId) =>
        this.service.merge(buildMergePayload(pair, this.data.currentHotelId ?? null, reason, requestId)));
      if (this.closed) return 'back';
      const payload = this.responseAdapter.payload<unknown>(sent.res);
      switch (opsOutcomeKind(sent.outcome)) {
        case 'ok':
        case 'duplicate':
          this.gSnack.success({ title: this.translate.instant(sent.outcome.duplicate ? 'customer.merge.doneBefore' : 'customer.merge.done', { merged: pair.merged.fullName, keep: pair.keep.fullName }) });
          return 'done';
        case 'blocked':
          this.gate = { operation: 2, issues: issuesOf(payload), hasBlocking: true, truncatedSources: truncatedOf(payload) };
          this.topError = sent.outcome.message || this.translate.instant('customer.merge.blocked');
          return 'back';
        case 'stale':
          this.stale = true;
          this.topError = sent.outcome.message || this.translate.instant('customer.ops.stale');
          return 'back';
        case 'fieldError':
          if (sent.outcome.field.toLowerCase() === 'reason') {
            const control = this.form.get('reason')!;
            control.setErrors({ ...(control.errors ?? {}), server: sent.outcome.message });
            control.markAsTouched();
          } else {
            this.topError = sent.outcome.message || this.translate.instant('customer.ops.failed');
          }
          return 'back';
        case 'refused':
          this.topError = sent.outcome.message || this.translate.instant('customer.ops.failed');
          return 'back';
        default:
          this.gSnack.warn({ title: sent.outcome.message || this.translate.instant('customer.ops.lost') });
          return 'stay';
      }
    } catch {
      if (!this.closed) this.gSnack.error({ title: this.translate.instant('customer.ops.lost') });
      return 'stay';
    } finally {
      this.saving = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** Đóng (khoá khi đang ghi). */
  closeDialog(): void {
    if (this.saving) return;
    this.closed = true;
    this.close(null);
  }

  /** Đổi tài khoản / vai trò khi hộp mở ⇒ đóng cả M10 lẫn M9, bỏ phản hồi về muộn (lessons #25). */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (!closesOnHotelChange(change.kind, this.closed, this.openedDepartment, this.roleContext.currentDepartment)) return;   // chỉ khi khách sạn THẬT SỰ đổi (A-145)
    this.closed = true;
    this.searchDebounce.cancel();
    this.confirmRef?.close(false);
    this.close(null);
  }
}
