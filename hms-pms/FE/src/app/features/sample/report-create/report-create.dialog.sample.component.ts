// report-create.dialog.sample.component.ts — BẢN MẪU hộp «Tạo báo cáo» bằng truy vấn, toàn màn hình (D-CORE-206 đợt 5). Chỉ FE, dữ liệu giả.
// Hộp toàn màn hình KHÔNG có chân hộp (UL10; kinds/detail-dialog.md «Footer theo cỡ hộp»): «Phát hành» đi qua luồng lưu của lõi ở ĐẦU hộp (`[saveFlow]`), «Lưu nháp» là nút riêng ở đầu hộp.
// Diện tích ưu tiên ô truy vấn (trái); cột phải hai tab: tham số · xem thử bằng ĐÚNG hàng ô lọc của màn «Báo cáo».
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormArray, FormControl, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { debounceTime, firstValueFrom, of } from 'rxjs';
import { ControlOptions } from '@core/models/app.model';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import { createDialogSaveFlow } from '@ui/dialogs/dialog-save-flow/dialog-save-flow.factory';
import type { InvalidFocusHook } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { MonacoEditorComponent } from '@ui/editors/monaco-editor/monaco-editor.component';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { SharedModule } from '@ui/shared.module';
import { ReportFilterBarComponent } from '../report-view/parts/report-filter-bar.component';
import { buildParamForm, paramControlNames, toIsoDate } from '../report-view/parts/report-param-form';
import type { ReportParam } from '../report-view/parts/report.model';
import { SAMPLE_TODAY } from '../report-view/report-view.sample-data';
import { guessType, newParamRow, queryParamNames, sqlNames, toReportParams } from './parts/report-draft';
import type { ParamRow, ParamRowForm } from './parts/report-draft';
import { ReportParamEditorComponent } from './parts/report-param-editor.component';

export interface ReportCreateData {
  command: null;
  /** Chỉ bản mẫu: `new` = trống · `default` = đã khai · `unused` = có tham số truy vấn chưa dùng. */
  mode: 'default' | 'new' | 'unused';
  categories: { id: number; name: string }[];
}

const SAMPLE_QUERY = `SELECT LoaiPhong,
       COUNT(*)   AS SoDem,
       SUM(SoTien) AS DoanhThu
FROM rpt.DoanhThuPhong
WHERE Ngay BETWEEN @ngayFrom AND @ngayTo
  AND (@loaiPhong IS NULL OR LoaiPhongId = @loaiPhong)
GROUP BY LoaiPhong
ORDER BY DoanhThu DESC`;

const SAMPLE_ROWS: Partial<ParamRow>[] = [
  { name: 'ngay', label: 'Kỳ báo cáo', type: 'date-range', required: true, def: 'month-to-date' },
  { name: 'loaiPhong', label: 'Loại phòng', type: 'select', optionsQuery: 'SELECT LoaiPhongId, TenLoaiPhong FROM rpt.LoaiPhong' },
];

const ROOM_TYPES = [{ id: 1, name: 'Phòng tiêu chuẩn' }, { id: 2, name: 'Phòng cao cấp' }, { id: 3, name: 'Phòng gia đình' }];

interface Preview {
  version: number;
  params: ReportParam[];
  form: FormGroup;
}

@Component({
  selector: 'app-report-create-dialog-sample',
  standalone: true,
  imports: [SharedModule, MonacoEditorComponent, ReportParamEditorComponent, ReportFilterBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './report-create.dialog.sample.component.html',
  styleUrl: './report-create.dialog.sample.component.scss',
})
export class ReportCreateDialogSampleComponent implements OnInit {
  readonly data = inject<ReportCreateData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<ReportCreateDialogSampleComponent>);
  private readonly dialog = inject(MatDialog);
  private readonly translate = inject(TranslateService);
  private readonly snack = inject(GSnackbarService);
  private readonly destroyRef = inject(DestroyRef);

  readonly form = this.buildForm();
  readonly fields = this.buildFields();
  /** Ô truy vấn lấy hết chiều cao còn lại của hộp (không có chân hộp: chỉ trừ đầu hộp, khối thông tin và lề). */
  readonly editorHeight = 'max(260px, calc(100vh - 260px))';
  tab = 0;

  readonly used = signal<ReadonlySet<string>>(new Set<string>());
  readonly preview = signal<Preview>({ version: 0, params: [], form: new FormGroup({}) });
  /** Giá trị của lần «Xem» gần nhất, dạng `@tên = …`. */
  readonly sent = signal<string[] | null>(null);
  readonly problems = signal<string[]>([]);

  get rows(): FormArray<ParamRowForm> { return this.form.controls.params; }

  ngOnInit(): void {
    this.form.valueChanges.pipe(debounceTime(250), takeUntilDestroyed(this.destroyRef)).subscribe(() => this.rebuild());
    this.rebuild();
  }

  /** Rời ô truy vấn: thêm tham số còn thiếu, bỏ dòng tự nhận (chưa sửa) không còn dùng. */
  readQuery(): void {
    const rows = this.rows;
    const names = queryParamNames(this.form.controls.query.value);
    const used = new Set(names.map((n) => n.toLowerCase()));
    for (let i = rows.length - 1; i >= 0; i--) {
      const row = rows.at(i);
      if (row.controls.auto.value && row.pristine && !sqlNames(row).some((n) => used.has(n.toLowerCase()))) rows.removeAt(i);
    }
    const declared = new Set(rows.controls.flatMap(sqlNames).map((n) => n.toLowerCase()));
    for (const name of names) {
      if (!declared.has(name.toLowerCase())) rows.push(newParamRow({ name, label: name, type: guessType(name), auto: true }));
    }
  }

  run(): void {
    const { params, form } = this.preview();
    this.sent.set(params.flatMap(paramControlNames).map((key) => `@${key} = ${this.literal(form.get(key)?.value)}`));
  }

  resetPreview(): void { this.rebuild(); }

  saveDraft(): void { this.snack.success({ title: this.t('report-create.draftSaved') }); }

  /** «Phát hành»: ô trống / sai do chân hộp nhảy tới; còn lại kiểm ở đây (màn thật: máy chủ kiểm lại). */
  readonly saveApi = () => {
    this.readQuery();
    const found: string[] = [];
    const names = this.rows.controls.flatMap(sqlNames).map((n) => n.toLowerCase());
    if (new Set(names).size !== names.length) found.push(this.t('report-create.problem.duplicate'));
    if (this.rows.controls.some((r) => r.controls.type.value === 'select' && !r.controls.optionsQuery.value.trim())) found.push(this.t('report-create.problem.options'));
    this.problems.set(found);
    if (found.length) return of({ status: false, message: found[0] });
    this.form.markAsPristine();
    return of({ status: true, message: this.t('report-create.published') });
  };

  /** Ô lỗi nằm ở tab tham số ⇒ mở tab đó trước khi nhảy tới. */
  readonly showInvalid: InvalidFocusHook = (info) => {
    if (info.path?.startsWith('params')) this.tab = 0;
  };

  readonly canClose = async (): Promise<boolean> => !this.form.dirty || firstValueFrom(confirmDiscard(this.dialog, this.translate));
  readonly closeFn = (): void => this.ref.close();

  /** Đóng hộp sau khi lưu: có kết quả ⇒ đóng thẳng; không có ⇒ hỏi bỏ thay đổi chưa lưu trước. */
  readonly closeAfterSave = (result?: unknown): void => {
    if (result) {
      this.ref.close(result);
      return;
    }
    void this.canClose().then((ok) => { if (ok) this.ref.close(); });
  };

  /** Luồng lưu của lõi cho nút «Phát hành» ở đầu hộp: kiểm form, nhảy tới ô lỗi đầu tiên (mở tab chứa ô đó), gọi `saveApi`, rồi đóng. */
  readonly saveFlow = createDialogSaveFlow(() => ({ form: this.form, data: this.data, saveApi: this.saveApi, close: this.closeAfterSave, beforeFocusInvalid: this.showInvalid }));

  /** Nút riêng ở đầu hộp cạnh «Phát hành»: «Lưu nháp» (viền, không chạy kiểm bắt buộc). */
  readonly headerActions: DialogHeaderAction[] = [
    { icon: 'save', label: this.t('report-create.saveDraft'), out: true, click: () => this.saveDraft() },
  ];

  private rebuild(): void {
    this.used.set(new Set(queryParamNames(this.form.controls.query.value).map((n) => n.toLowerCase())));
    const params = toReportParams(this.rows.controls, ROOM_TYPES);
    this.preview.update((old) => ({ version: old.version + 1, params, form: buildParamForm(params, undefined, SAMPLE_TODAY, 'filter') }));
    this.sent.set(null);
  }

  private buildForm() {
    const filled = this.data.mode !== 'new';
    const rows = filled ? SAMPLE_ROWS.map(newParamRow) : [];
    if (this.data.mode === 'unused') rows.push(newParamRow({ name: 'tuNgay', label: 'Ngày đặt phòng từ', type: 'date' }));
    const text = (value: string) => new FormControl(value, { nonNullable: true, validators: [Validators.required] });
    return new FormGroup({
      name: text(filled ? 'Doanh thu theo loại phòng' : ''),
      code: text(filled ? 'doanh-thu-loai-phong' : ''),
      categoryId: new FormControl<number | null>(filled ? this.data.categories[0]?.id ?? null : null, Validators.required),
      query: text(filled ? SAMPLE_QUERY : ''),
      params: new FormArray<ParamRowForm>(rows),
    });
  }

  private buildFields() {
    const of_ = (key: 'name' | 'code' | 'categoryId' | 'query') => new ControlOptions({ form: this.form, key, label: `report-create.field.${key}`, required: true });
    return { name: of_('name'), code: of_('code'), categoryId: of_('categoryId'), query: of_('query') };
  }

  private literal(value: unknown): string {
    if (value === null || value === undefined || value === '') return 'NULL';
    if (value instanceof Date) return `'${toIsoDate(value)}'`;
    if (typeof value === 'boolean') return value ? '1' : '0';
    return typeof value === 'number' ? String(value) : `N'${String(value)}'`;
  }

  private t(key: string): string { return this.translate.instant(key) as string; }
}
