// tax-lookup-source.dialog.sample.component.ts — BẢN MẪU hộp «Thêm / Sửa nguồn tra cứu» (decisions #41): Nguồn → Lời gọi API → Gọi thử → Điền vào hoá đơn.
// Gọi thử xong thì ô «Lấy từ trường» thành ô CHỌN trong các trường vừa trả về (không phải gõ đường dẫn). Khoá đã lưu không hiện lại.
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormArray, FormBuilder, Validators } from '@angular/forms';
import type { FormGroup } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { delay, of } from 'rxjs';
import type { ControlOptions } from '@core/models/app.model';
import { AppCommonService } from '@core/services/app.common.service';
import { patternWithMessage } from '@core/utils/field-validators.util';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { fakeCall, responsePaths } from './tax-lookup-source.sample-data';
import type { LookupHeader, LookupReply, LookupSource } from './tax-lookup-source.sample-data';

export interface LookupSourceDialogData {
  /** Nguồn đang sửa; vắng = thêm mới. */
  source?: LookupSource;
  nextOrder: number;
  /** Ca bản mẫu: mở ra đã bấm «Gọi thử». */
  autoTest?: boolean;
}

interface HeaderRow {
  key: number;
  form: FormGroup;
  options: Record<string, ControlOptions>;
  stored: boolean;
}

type MapKey = 'mapName' | 'mapAddress' | 'mapStatus' | 'mapEmail';
interface MapRow {
  key: MapKey;
  required: boolean;
}

const PREFIX = 'e-invoice.lookupSource';
const CODE = '{mst}';

@Component({
  selector: 'app-tax-lookup-source-dialog-sample',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './tax-lookup-source.dialog.sample.component.html',
  styleUrl: './tax-lookup-source.dialog.sample.component.scss',
})
export class TaxLookupSourceDialogSampleComponent {
  readonly data = inject<LookupSourceDialogData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<TaxLookupSourceDialogSampleComponent, LookupSource>);
  private readonly translate = inject(TranslateService);
  private readonly snack = inject(GSnackbarService);
  private readonly common = inject(AppCommonService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder);

  private readonly source = this.data.source;
  readonly title: string = this.translate.instant(this.source ? `${PREFIX}.titleEdit` : `${PREFIX}.titleNew`);

  readonly form = this.fb.group({
    name: [this.source?.name ?? '', [Validators.required, Validators.maxLength(100)]],
    order: [this.source?.order ?? this.data.nextOrder, [Validators.required]],
    timeoutSeconds: [this.source?.timeoutSeconds ?? 10, [Validators.required]],
    active: [this.source?.active ?? true],
    method: [this.source?.method ?? 'GET'],
    url: [this.source?.url ?? '', [Validators.required, Validators.maxLength(500), patternWithMessage(/^https:\/\/\S+$/, `${PREFIX}.urlHttps`)]],
    body: [this.source?.body ?? ''],
    testCode: ['0101234567'],
    successPath: [this.source?.successPath ?? '', [Validators.required]],
    successValue: [this.source?.successValue ?? '', [Validators.required]],
    mapName: [this.source?.mapName ?? '', [Validators.required]],
    mapAddress: [this.source?.mapAddress ?? '', [Validators.required]],
    mapStatus: [this.source?.mapStatus ?? ''],
    mapEmail: [this.source?.mapEmail ?? ''],
  });
  readonly options = this.common.getAllControlOptions(this.form, PREFIX) as Record<string, ControlOptions>;

  readonly methods = [{ id: 'GET', name: 'GET' }, { id: 'POST', name: 'POST' }];
  get isPost(): boolean { return this.form.controls.method.value === 'POST'; }

  // ── Khoá API / tiêu đề gửi kèm ──
  private seq = 0;
  readonly headerForms = new FormArray<FormGroup>([]);
  headerRows: HeaderRow[] = [];
  readonly headerColumns: readonly SimpleTableColumn<HeaderRow>[] = [
    { key: 'name', label: `${PREFIX}.headerName`, width: '16rem' },
    { key: 'value', label: `${PREFIX}.headerValue` },
    { key: 'remove', label: 'e-invoice.actions', width: '3rem', align: 'center', hideLabel: true },
  ];
  readonly trackHeader = (_index: number, row: HeaderRow): number => row.key;

  // ── Gọi thử ──
  readonly testing = signal(false);
  readonly reply = signal<LookupReply | null>(null);
  readonly paths = signal<{ path: string; value: string }[]>([]);
  readonly pathOptions = signal<{ id: string; name: string }[]>([]);

  readonly mapRows: MapRow[] = [{ key: 'mapName', required: true }, { key: 'mapAddress', required: true }, { key: 'mapStatus', required: false }, { key: 'mapEmail', required: false }];
  readonly mapColumns: readonly SimpleTableColumn<MapRow>[] = [
    { key: 'target', label: `${PREFIX}.target`, width: '13rem' },
    { key: 'source', label: `${PREFIX}.source`, width: '22rem' },
    { key: 'sample', label: `${PREFIX}.sample` },
  ];
  readonly trackMap = (_index: number, row: MapRow): string => row.key;

  readonly actions: DialogHeaderAction[] = [{ label: this.translate.instant(`${PREFIX}.save`), icon: 'save', out: true, primary: true, click: () => this.save() }];

  constructor() {
    for (const key of ['mapName', 'mapAddress', 'mapStatus', 'mapEmail']) this.options[key].label = ''; // tên đã ở cột «Ô trên hoá đơn»
    for (const header of this.source?.headers ?? []) this.addHeader(header);
    if (this.data.autoTest) this.test();
  }

  addHeader(header?: LookupHeader): void {
    const stored = !!header?.stored;
    const form = this.fb.group({
      name: [header?.name ?? '', [Validators.required, Validators.maxLength(100)]],
      value: [{ value: header?.value ?? '', disabled: stored }, [Validators.required, Validators.maxLength(500)]],
    });
    this.headerForms.push(form);
    this.headerRows = [...this.headerRows, { key: ++this.seq, form, options: this.headerOptions(form), stored }];
  }

  private headerOptions(form: FormGroup): Record<string, ControlOptions> {
    const options = this.common.getAllControlOptions(form, PREFIX) as Record<string, ControlOptions>;
    for (const option of Object.values(options)) option.label = '';
    return options;
  }

  replaceKey(row: HeaderRow): void {
    row.form.get('value')!.enable();
    row.options = this.headerOptions(row.form); // ô vẽ sau đó đọc trạng thái khoá từ bộ ô ⇒ dựng lại
    row.stored = false;
  }

  removeHeader(row: HeaderRow): void {
    this.headerForms.removeAt(this.headerRows.indexOf(row));
    this.headerRows = this.headerRows.filter((r) => r !== row);
  }

  private headers(): LookupHeader[] {
    return this.headerRows.map((row) => {
      const value = row.form.getRawValue() as { name: string; value: string };
      return { name: value.name, value: value.value, stored: row.stored };
    });
  }

  private hasCodeSlot(): boolean {
    return (this.form.controls.url.value ?? '').includes(CODE) || (this.isPost && (this.form.controls.body.value ?? '').includes(CODE));
  }

  test(): void {
    const { url, testCode } = this.form.controls;
    url.markAsTouched();
    if (url.invalid) return;
    if (!this.hasCodeSlot()) { this.snack.warn({ title: this.translate.instant(`${PREFIX}.needPlaceholder`) }); return; }
    const code = (testCode.value ?? '').trim();
    if (!code) { this.snack.warn({ title: this.translate.instant(`${PREFIX}.needCode`) }); return; }
    this.testing.set(true);
    of(fakeCall(url.value ?? '', this.headers(), code)).pipe(delay(700), takeUntilDestroyed(this.destroyRef)).subscribe((reply) => this.applyReply(reply));
  }

  private applyReply(reply: LookupReply): void {
    const paths = reply.ok ? responsePaths(reply.body) : [];
    const options = paths.map((p) => ({ id: p.path, name: `${p.path} → ${p.value}` }));
    // Trường đã khai mà lần gọi này không trả về vẫn phải còn trong danh sách chọn, kẻo ô trông như trống. Gọi hỏng ⇒ không có danh sách, ô giữ dạng gõ.
    for (const key of reply.ok ? (['successPath', 'mapName', 'mapAddress', 'mapStatus', 'mapEmail'] as const) : []) {
      const value = this.form.controls[key].value;
      if (value && !options.some((o) => o.id === value)) options.push({ id: value, name: value });
    }
    this.testing.set(false);
    this.reply.set(reply);
    this.paths.set(paths);
    this.pathOptions.set(options);
  }

  get responseText(): string { return JSON.stringify(this.reply()?.body, null, 2); }

  /** Giá trị của một đường dẫn trong lần gọi thử; `null` = kết quả không có trường đó. */
  valueAt(path: string | null | undefined): string | null { return this.paths().find((p) => p.path === path)?.value ?? null; }

  mapValue(key: MapKey): string { return this.form.controls[key].value ?? ''; }

  /** Câu kết luận của lần gọi thử. */
  get verdict(): { tone: 'error' | 'warn' | 'success' | 'info'; key: string; status: number } | null {
    const reply = this.reply();
    if (!reply) return null;
    if (!reply.ok) return { tone: 'error', key: `${PREFIX}.testFailed`, status: reply.status };
    const { successPath, successValue } = this.form.controls;
    if (!successPath.value || !successValue.value) return { tone: 'info', key: `${PREFIX}.testDone`, status: reply.status };
    const found = this.valueAt(successPath.value) === successValue.value.trim();
    return { tone: found ? 'success' : 'warn', key: `${PREFIX}.${found ? 'testFound' : 'testNotFound'}`, status: reply.status };
  }

  save(): void {
    this.form.markAllAsTouched();
    this.headerForms.markAllAsTouched();
    if (this.form.invalid || this.headerForms.invalid) return;
    if (!this.hasCodeSlot()) { this.snack.warn({ title: this.translate.instant(`${PREFIX}.needPlaceholder`) }); return; }
    const v = this.form.getRawValue();
    const reply = this.reply();
    this.ref.close({
      id: this.source?.id ?? 0, order: Number(v.order), name: v.name!.trim(), active: !!v.active, method: v.method as LookupSource['method'], url: v.url!.trim(), body: v.body ?? '',
      timeoutSeconds: Number(v.timeoutSeconds), headers: this.headers().map((h) => ({ name: h.name, value: '', stored: true })),
      successPath: v.successPath!, successValue: v.successValue!, mapName: v.mapName!, mapAddress: v.mapAddress!, mapStatus: v.mapStatus ?? '', mapEmail: v.mapEmail ?? '',
      lastTest: reply ? { ok: reply.ok, at: '15/12/2026 09:00' } : this.source?.lastTest ?? null,
    });
  }

  readonly closeFn = (): void => this.ref.close();
}
