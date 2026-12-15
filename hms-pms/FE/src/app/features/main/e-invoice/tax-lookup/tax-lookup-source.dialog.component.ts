// tax-lookup/tax-lookup-source.dialog.component.ts — HỘP «Thêm / Sửa nguồn tra cứu» (decisions #41; theo bản mẫu đã chốt): Nguồn → Lời gọi API → Gọi thử → Điền vào hoá đơn.
// Gọi thử xong thì ô «Lấy từ trường» thành ô CHỌN trong các trường vừa trả về (không phải gõ đường dẫn). Khoá đã lưu KHÔNG hiện lại: ô chỉ có «Đã lưu» + «Thay khoá»; đổi cách gọi, địa chỉ (từng ký tự) hoặc nội dung gửi thì phải nhập lại.
// [Bảo mật] Giá trị khoá chỉ nằm trong ô mật khẩu rồi đi lên body của lệnh; kết quả gọi thử là chữ máy chủ trả (khoá không có trong đó); không ghi vào log.
// Luật ở ô (validator thuần, khớp máy chủ — tax-lookup.util): https · tên miền công khai (không IP / tên nội bộ) · cổng 443 / 8443 · thiếu {mst} (báo ở CẢ địa chỉ và nội dung gửi kèm) · khoảng số. Lưu bằng luồng lưu của lõi (nút ở đầu hộp).
// Kết quả «Gọi thử» do MÁY CHỦ ghi (khi gọi đúng cấu hình đã lưu) — hộp không gửi kết quả nào lên.

import { ChangeDetectionStrategy, Component, Inject, OnDestroy, signal } from '@angular/core';
import { AbstractControl, FormArray, FormBuilder, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import type { ControlOptions } from '@core/models/app.model';
import { AppCommonService } from '@core/services/app.common.service';
import { CheckRolesDirective } from '@core/services/app.check-role';
import { RoleContextService } from '@core/services/role-context.service';
import { notBlank, patternWithMessage, rangeWithMessage } from '@core/utils/field-validators.util';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { createDialogSaveFlow } from '@ui/dialogs/dialog-save-flow/dialog-save-flow.factory';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { taxCodeFormatOk } from '../e-invoice.util';
import { EInvoiceTaxLookupService } from './tax-lookup.service';
import {
  CreateEInvoiceTaxLookupSourceCommand, EInvoiceTaxLookupHeaderInput, EInvoiceTaxLookupSourceDTO, EInvoiceTaxLookupTestDTO, LOOKUP_METHOD, TaxLookupDialogData,
} from './tax-lookup.model';
import { callFingerprint, httpsUrlError, portError, publicHostError, sameCall, taxCodeSlotError, testVerdict } from './tax-lookup.util';

const PREFIX = 'e-invoice.lookupSource';

interface HeaderRow { key: number; form: FormGroup; options: Record<string, ControlOptions>; stored: boolean; }
type MapKey = 'namePath' | 'addressPath' | 'statusPath' | 'emailPath';
interface MapRow { key: MapKey; label: string; required: boolean; }

@Component({
  selector: 'app-e-invoice-tax-lookup-source-dialog',
  standalone: true,
  imports: [SharedModule],
  providers: [EInvoiceTaxLookupService],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './tax-lookup-source.dialog.component.html',
  styleUrl: './tax-lookup-source.dialog.component.scss',
})
export class EInvoiceTaxLookupSourceDialogComponent implements OnDestroy {
  readonly source: EInvoiceTaxLookupSourceDTO | null;
  readonly form: FormGroup;
  readonly options: Record<string, ControlOptions>;
  readonly testForm: FormGroup;
  readonly testOptions: Record<string, ControlOptions>;
  readonly methods = [{ id: LOOKUP_METHOD.Get, name: 'GET' }, { id: LOOKUP_METHOD.Post, name: 'POST' }];
  readonly headerForms = new FormArray<FormGroup>([]);
  headerRows: HeaderRow[] = [];
  readonly headerColumns: readonly SimpleTableColumn<HeaderRow>[] = [
    { key: 'name', label: `${PREFIX}.headerName`, width: '16rem' },
    { key: 'value', label: `${PREFIX}.headerValue` },
    { key: 'remove', label: 'e-invoice.actions', width: '3rem', align: 'center', hideLabel: true },
  ];
  readonly trackHeader = (_index: number, row: HeaderRow): number => row.key;

  readonly mapRows: MapRow[] = [
    { key: 'namePath', label: `${PREFIX}.mapName`, required: true }, { key: 'addressPath', label: `${PREFIX}.mapAddress`, required: true },
    { key: 'statusPath', label: `${PREFIX}.mapStatus`, required: false }, { key: 'emailPath', label: `${PREFIX}.mapEmail`, required: false },
  ];
  readonly mapColumns: readonly SimpleTableColumn<MapRow>[] = [
    { key: 'target', label: `${PREFIX}.target`, width: '13rem' },
    { key: 'source', label: `${PREFIX}.source`, width: '22rem' },
    { key: 'sample', label: `${PREFIX}.sample` },
  ];
  readonly trackMap = (_index: number, row: MapRow): string => row.key;

  // Gọi thử.
  readonly testing = signal(false);
  readonly reply = signal<EInvoiceTaxLookupTestDTO | null>(null);
  readonly pathOptions = signal<{ id: string; name: string }[]>([]);
  /** Dấu cấu hình gọi lúc gọi thử gần nhất — đổi cấu hình gọi thì kết quả cũ không còn đúng. */
  private testedFingerprint = '';
  /** Lời gọi (cách gọi / địa chỉ / nội dung gửi) khác bản đã lưu ⇒ khoá đã lưu phải nhập lại (máy chủ không gửi khoá cũ sang lời gọi mới). */
  readonly callChanged = signal(false);
  /** Lời gọi của bản đã lưu lúc mở hộp; null khi thêm mới. */
  private readonly storedCall: { method: unknown; url: unknown; body: unknown } | null;
  /** Đã có lần gọi thử được máy chủ ghi vào danh sách ⇒ đóng hộp thì danh sách nạp lại. */
  private recorded = false;
  private seq = 0;
  private destroyed = false;

  readonly saveFlow = createDialogSaveFlow(() => ({ form: this.form, data: this.data, saveApi: this.saveApi, close: this.closeAfterSave }));

  /** Dựng form nguồn (validator thuần khớp máy chủ), nạp tên khoá đã lưu và nối các ô để xoá kết quả gọi thử cũ khi đổi cấu hình gọi. */
  constructor(
    private readonly ref: MatDialogRef<EInvoiceTaxLookupSourceDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public readonly data: { dto: TaxLookupDialogData; roleKey: Record<string, string> },
    private readonly fb: FormBuilder,
    private readonly translate: TranslateService,
    private readonly common: AppCommonService,
    private readonly snack: GSnackbarService,
    private readonly dialog: MatDialog,
    private readonly service: EInvoiceTaxLookupService,
    private readonly roleContext: RoleContextService,
  ) {
    // Chụp nguồn đang sửa lúc mở: luồng lưu của lõi gán lại `data.dto` bằng bản ghi vừa lưu, không được làm đổi hộp giữa chừng.
    const s = data.dto.source;
    this.source = s;
    const slot = (control: AbstractControl): ValidationErrors | null => {
      const parent = control.parent;
      if (!parent) return null;
      const method = parent.get('method')?.value;
      // «Một trong hai»: GET chỉ cần ở địa chỉ; POST cần ở địa chỉ HOẶC nội dung gửi kèm — lỗi hiện trên CẢ hai ô.
      if (control === parent.get('body') && Number(method) !== LOOKUP_METHOD.Post) return null;
      const error = taxCodeSlotError(method, parent.get('url')?.value, parent.get('body')?.value);
      return error ? { slot: error } : null;
    };
    const https = (control: AbstractControl): ValidationErrors | null => {
      const error = httpsUrlError(control.value) ?? publicHostError(control.value) ?? portError(control.value);
      return error ? { https: error } : null;
    };
    this.form = this.fb.group({
      name: [s?.name ?? '', [Validators.required, notBlank, Validators.maxLength(100)]],
      sortOrder: [s?.sortOrder ?? this.data.dto.nextOrder, [Validators.required, rangeWithMessage(0, 9999, `${PREFIX}.range.sortOrder`)]],
      timeoutSeconds: [s?.timeoutSeconds ?? 10, [Validators.required, rangeWithMessage(1, 30, `${PREFIX}.range.timeoutSeconds`)]],
      isActive: [s?.isActive ?? true],
      method: [s?.method ?? LOOKUP_METHOD.Get],
      url: [s?.url ?? '', [Validators.required, Validators.maxLength(500), https, slot]],
      body: [s?.body ?? '', [Validators.maxLength(4000), slot]],
      successPath: [s?.successPath ?? '', [Validators.required, notBlank, Validators.maxLength(200)]],
      successValue: [s?.successValue ?? '', [Validators.required, notBlank, Validators.maxLength(200)]],
      namePath: [s?.namePath ?? '', [Validators.required, notBlank, Validators.maxLength(200)]],
      addressPath: [s?.addressPath ?? '', [Validators.required, notBlank, Validators.maxLength(200)]],
      statusPath: [s?.statusPath ?? '', [Validators.maxLength(200)]],
      emailPath: [s?.emailPath ?? '', [Validators.maxLength(200)]],
    });
    this.options = this.common.getAllControlOptions(this.form, PREFIX) as Record<string, ControlOptions>;
    this.form.addControl('headers', this.headerForms); // sau khi dựng bộ ô: để «Lưu khi còn lỗi» và «nhảy tới ô lỗi» thấy cả các dòng khoá
    for (const row of this.mapRows) this.options[row.key].label = ''; // tên đã ở cột «Ô trên hoá đơn»
    this.testForm = this.fb.group({ testCode: ['', [Validators.maxLength(20)]] });
    this.testOptions = this.common.getAllControlOptions(this.testForm, PREFIX) as Record<string, ControlOptions>;
    this.storedCall = s ? { method: s.method, url: s.url, body: s.body } : null;
    for (const header of s?.headerNames ?? []) this.addHeader(header.name, true);
    // Đổi phần gọi ⇒ tính lại luật «một trong hai», xoá kết quả gọi thử cũ, kiểm máy chủ.
    for (const name of ['method', 'url', 'body']) {
      this.form.get(name)!.valueChanges.subscribe(() => {
        this.form.get('url')!.updateValueAndValidity({ emitEvent: false });
        this.form.get('body')!.updateValueAndValidity({ emitEvent: false });
        this.syncCall();
        this.invalidateReply();
      });
    }
    this.form.get('timeoutSeconds')!.valueChanges.subscribe(() => this.invalidateReply());
  }

  /** Đánh dấu hộp đã đóng để lệnh gọi muộn không ghi vào trạng thái. */
  ngOnDestroy(): void { this.destroyed = true; }

  /** Cách gọi đang chọn là POST (hiện ô nội dung gửi kèm). */
  get isPost(): boolean { return Number(this.form.get('method')!.value) === LOOKUP_METHOD.Post; }
  /** Tiêu đề hộp: thêm hoặc sửa nguồn. */
  get title(): string { return this.translate.instant(`${PREFIX}.${this.source ? 'titleEdit' : 'titleNew'}`); }
  /** Khoá đã lưu không giải mã được: phải nhập lại. */
  get unreadable(): boolean { return !!this.source?.headersUnreadable; }
  /** Mã quyền của nút Lưu: Sửa khi đang sửa, Tạo khi thêm. */
  get saveRole(): string { return String(this.data.roleKey[this.source ? 'Edit' : 'Create'] ?? ''); }
  /** «Gọi thử» là quyền riêng (Test); khoá giả của fail-closed không ai có. */
  get canTest(): boolean { return CheckRolesDirective.allowed(this.data.roleKey['Test'], this.roleContext.allowActions); }

  // ── Khoá API / tiêu đề gửi kèm ────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Thêm một dòng khoá / tiêu đề gửi kèm (dòng đã lưu chỉ có tên, giá trị không hiện lại). */
  addHeader(name = '', stored = false): void {
    const form = this.fb.group({
      name: [name, [Validators.required, notBlank, Validators.maxLength(100), patternWithMessage(/^[A-Za-z0-9!#$%&'*+.^_`|~-]+$/, `${PREFIX}.headerNameFormat`)]],
      value: [{ value: '', disabled: stored }, [Validators.required, Validators.maxLength(500)]],
    });
    if (stored) form.get('name')!.disable({ emitEvent: false });
    this.headerForms.push(form);
    this.headerRows = [...this.headerRows, { key: ++this.seq, form, options: this.headerOptions(form), stored }];
    form.valueChanges.subscribe(() => this.invalidateReply());
    if (!stored) this.form.markAsDirty();
    this.invalidateReply();
  }

  /** Bộ ô của một dòng khoá (không nhãn vì tên cột đã nói rõ). */
  private headerOptions(form: FormGroup): Record<string, ControlOptions> {
    const options = this.common.getAllControlOptions(form, PREFIX) as Record<string, ControlOptions>;
    for (const option of Object.values(options)) option.label = '';
    return options;
  }

  /** «Thay khoá»: mở ô nhập giá trị mới (giá trị cũ không bao giờ hiện lại). */
  replaceKey(row: HeaderRow): void {
    row.form.get('value')!.enable();
    row.form.get('name')!.enable();
    row.options = this.headerOptions(row.form); // ô vẽ sau đó đọc trạng thái khoá từ bộ ô ⇒ dựng lại
    row.stored = false;
    this.cdrTick();
    this.invalidateReply();
  }

  /** Xoá một dòng khoá khỏi form. */
  removeHeader(row: HeaderRow): void {
    this.headerForms.removeAt(this.headerRows.indexOf(row));
    this.headerRows = this.headerRows.filter((r) => r !== row);
    this.form.markAsDirty();
    this.invalidateReply();
  }

  /** Đổi cách gọi, địa chỉ hoặc nội dung gửi ⇒ mọi khoá đã lưu phải nhập lại. */
  private syncCall(): void {
    const v = this.form.getRawValue() as Record<string, unknown>;
    const changed = !!this.storedCall && !sameCall(this.storedCall, { method: v['method'], url: v['url'], body: this.isPost ? v['body'] : null });
    this.callChanged.set(changed);
    if (!changed) return;
    for (const row of this.headerRows.filter((r) => r.stored)) this.replaceKey(row);
  }

  /** Tạo lại mảng dòng để bảng vẽ lại. */
  private cdrTick(): void { this.headerRows = [...this.headerRows]; }

  /** Danh sách khoá gửi lên: dòng đã lưu chưa thay gửi giá trị rỗng (= giữ khoá cũ). */
  private headerInputs(): EInvoiceTaxLookupHeaderInput[] {
    return this.headerRows.map((row) => {
      const raw = row.form.getRawValue() as { name: string; value: string };
      return { name: String(raw.name ?? '').trim(), value: row.stored ? '' : String(raw.value ?? '') };
    });
  }

  // ── Gọi thử ───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Dấu của phần cấu hình gọi hiện tại (không chứa giá trị khoá). */
  private fingerprint(): string {
    const v = this.form.getRawValue() as Record<string, unknown>;
    return callFingerprint(v['method'], v['url'], v['body'], v['timeoutSeconds'], this.headerRows.map((r) => `${String(r.form.getRawValue().name ?? '').trim()}|${r.stored ? 'S' : 'N'}`));
  }

  /** Cấu hình gọi đổi ⇒ kết quả gọi thử cũ không còn đúng (không gửi «đã thử đạt» cho cấu hình khác). */
  private invalidateReply(): void {
    if (!this.reply() || this.testedFingerprint === this.fingerprint()) return;
    this.reply.set(null);
    this.pathOptions.set([]);
  }

  /** Gọi thử qua máy chủ với mã số thuế nhập; chỉ làm khi ô địa chỉ / nội dung / khoá hợp lệ. */
  async test(): Promise<void> {
    const c = this.form.controls;
    c['url'].markAsTouched();
    c['body'].markAsTouched();
    if (c['url'].invalid || (this.isPost && c['body'].invalid) || c['timeoutSeconds'].invalid) return;
    this.headerForms.markAllAsTouched();
    if (this.headerForms.invalid) return;
    const code = String(this.testForm.get('testCode')!.value ?? '').trim();
    if (!code || !taxCodeFormatOk(code) || code.replace(/[\s-]/g, '').length < 10) {
      this.testForm.get('testCode')!.markAsTouched();
      this.snack.warn({ title: this.translate.instant(`${PREFIX}.needCode`) });
      return;
    }
    const v = this.form.getRawValue() as Record<string, unknown>;
    const fingerprint = this.fingerprint();
    this.testing.set(true);
    try {
      const res = await firstValueFrom(this.service.test({
        id: this.source?.id ?? null, method: Number(v['method']), url: String(v['url']).trim(), body: this.isPost ? String(v['body'] ?? '') || null : null,
        timeoutSeconds: Number(v['timeoutSeconds']), headers: this.headerInputs(), taxCode: code,
      }));
      if (this.destroyed) return;
      if (!res?.status || !res.data) { this.snack.error({ title: res?.message || this.translate.instant('e-invoice.failed') }); return; }
      this.testedFingerprint = fingerprint;
      this.recorded ||= !!res.data.recorded;
      this.applyReply(res.data);
    } catch {
      if (!this.destroyed) this.snack.error({ title: this.translate.instant('e-invoice.failed') });
    } finally {
      this.testing.set(false);
    }
  }

  /** Nhận kết quả gọi thử: dựng danh sách trường để chọn cho từng ô. */
  private applyReply(reply: EInvoiceTaxLookupTestDTO): void {
    const options = (reply.ok ? reply.paths : []).map((p) => ({ id: p.path, name: `${p.path} → ${p.value}` }));
    // Trường đã khai mà lần gọi này không trả về vẫn phải còn trong danh sách chọn, kẻo ô trông như trống. Gọi hỏng ⇒ không có danh sách, ô giữ dạng gõ.
    for (const key of reply.ok ? (['successPath', 'namePath', 'addressPath', 'statusPath', 'emailPath'] as const) : []) {
      const value = String(this.form.get(key)!.value ?? '');
      if (value && !options.some((o) => o.id === value)) options.push({ id: value, name: value });
    }
    this.reply.set(reply);
    this.pathOptions.set(options);
  }

  /** Nội dung trả về của lần gọi thử để hiện trong khung. */
  get responseText(): string { return this.reply()?.responseText ?? ''; }
  /** Kết luận lần gọi thử so với điều kiện thành công đã khai. */
  get verdict() { return testVerdict(this.reply(), this.form.get('successPath')!.value, this.form.get('successValue')!.value); }
  /** Giá trị của một đường dẫn trong lần gọi thử; `null` = kết quả không có trường đó. */
  sampleOf(path: string | null | undefined): string | null { return this.reply()?.paths.find((p) => p.path === path)?.value ?? null; }
  /** Đường dẫn đang chọn cho một ô trên hoá đơn. */
  mapValue(key: MapKey): string { return String(this.form.get(key)!.value ?? ''); }

  // ── Lưu / đóng ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Lệnh lưu: khoá trống = giữ khoá đã lưu (chỉ khi lời gọi không đổi). Không gửi kết quả gọi thử — máy chủ tự ghi. */
  private command(): CreateEInvoiceTaxLookupSourceCommand {
    const v = this.form.getRawValue() as Record<string, unknown>;
    const text = (key: string): string => String(v[key] ?? '').trim();
    const optional = (key: string): string | null => text(key) || null;
    return {
      sortOrder: Number(v['sortOrder']), name: text('name'), isActive: !!v['isActive'], method: Number(v['method']), url: text('url'), body: this.isPost ? optional('body') : null,
      timeoutSeconds: Number(v['timeoutSeconds']), headers: this.headerInputs(), successPath: text('successPath'), successValue: text('successValue'), namePath: text('namePath'),
      addressPath: text('addressPath'), statusPath: optional('statusPath'), emailPath: optional('emailPath'),
    };
  }

  readonly saveApi = () => {
    const cmd = this.command();
    const source = this.source;
    return source ? this.service.editSource({ ...cmd, id: source.id, expectedUpdatedDate: source.expectedUpdatedDate }) : this.service.createSource(cmd);
  };

  private readonly closeAfterSave = (result?: unknown): void => {
    this.destroyed = true;
    this.ref.close(result ? true : null);
  };

  readonly canClose = async (): Promise<boolean> => {
    if (!this.form.dirty) return true;
    const ref = this.dialog.open(ConfirmationDialogComponent, {
      data: { title: this.translate.instant('e-invoice.discard.title'), message: this.translate.instant('e-invoice.discard.message'), icon: 'help_outline', variant: 'warn',
        okLabel: this.translate.instant('e-invoice.discard.ok'), cancelLabel: this.translate.instant('e-invoice.discard.stay') },
      disableClose: true, autoFocus: false, panelClass: ['dialog-sm', 'dialog-confirmation'],
    });
    return !!(await firstValueFrom(ref.afterClosed()));
  };

  readonly closeFn = (): void => { this.destroyed = true; this.ref.close(this.recorded ? true : null); };

  /** Đóng khi bấm nút Đóng: hỏi «bỏ thay đổi?» nếu form đã sửa. */
  async tryClose(): Promise<void> {
    if (await this.canClose()) this.closeFn();
  }
}
