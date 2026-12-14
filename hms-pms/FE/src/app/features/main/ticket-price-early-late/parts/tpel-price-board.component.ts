// parts/tpel-price-board.component.ts — CỘT PHẢI: một BẢNG PHỤ PHÍ (loại phòng × nhóm đối tác) sửa thẳng trên MỘT lưới mốc giờ × bảy thứ, chia hai phần «Đến sớm» / «Về muộn», lưu cả bảng một lần.
// Gõ một giá rồi rời ô ⇒ ô còn TRỐNG cùng mốc tự điền giá đó (ô đã có giá không bị đè). Khối giữ form và trạng thái đang sửa; KHÔNG gọi API — phát `saveTable` cho màn ghi.
// Trùng giờ, giá bất thường và thiếu giá giờ đầu xét TRONG TỪNG PHẦN (R-04-03-16, -19, -31).
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, ElementRef, OnChanges, SimpleChanges, inject, input, output } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormArray, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { TranslateService } from '@ngx-translate/core';
import { Subscription, firstValueFrom } from 'rxjs';
import { ControlOptions } from '@core/models/app.model';
import { fMoney, formatMoneyVi } from '@core/utils/money.util';
import { notBlank } from '@core/utils/field-validators.util';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import type { ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableCellSpan, SimpleTableCellTone, SimpleTableColumn } from '@ui/simple-table';
import { GEmptyStateComponent } from '@ui/states';
import { findAbnormalPrices, isZeroPrice, ratePriceValidator } from '../../../shared/rate-price.util';
import type { RatePriceWarning, RateTier } from '../../../shared/rate-price.util';
import { TPEL_DAYS, TPEL_HOUR_MAX, TPEL_HOUR_MIN, TPEL_MAX_TIERS, TPEL_PHASES, TPEL_WEEKEND, sameAsShown } from './tpel-board.model';
import type { TpelBoardSave, TpelDay, TpelPhase, TpelSetting, TpelTable, TpelTier } from './tpel-board.model';
import { gapUpTo, tierRange, validHours } from './tpel-tier-range.util';
import type { TpelRangeText } from './tpel-tier-range.util';

/** Số dòng lệch tối đa liệt kê trong hộp xác nhận giá bất thường. */
const MAX_WARNING_LINES = 15;
const NAME_MAX = 200;

type PriceControls = Record<TpelDay, FormControl<number | null>>;
type TierGroup = FormGroup<{ hour: FormControl<number | null> } & PriceControls>;

/** Một mốc trên lưới. `group` + các `*Options` giữ NGUYÊN suốt đời hàng; `tone` dựng lại mỗi lần giá trị đổi. */
export interface TpelTierRow {
  kind: 'tier';
  uid: string;
  phase: TpelPhase;
  tierId: number;
  group: TierGroup;
  hourOptions: ControlOptions;
  priceOptions: Record<TpelDay, ControlOptions>;
  tone: Partial<Record<TpelDay, SimpleTableCellTone>>;
}

/** Hàng của lưới: tiêu đề phần · một mốc · hàng «Thêm mốc» cuối phần. */
export type TpelRow =
  | TpelTierRow
  | { kind: 'head'; uid: string; phase: TpelPhase; gapTo: number | null }
  | { kind: 'add'; uid: string; phase: TpelPhase; count: number };

/** Câu diễn giải của một phần trong hộp ⓘ. */
export interface TpelExplain {
  phase: TpelPhase;
  tiers: { uid: string; hour: number; range: TpelRangeText }[];
  maxHour: number | null;
}

interface Problem {
  phase: TpelPhase;
  /** null = ô giờ. */
  day: TpelDay | null;
  hour: number | string;
  messageKey: string;
  params?: Record<string, unknown>;
}

@Component({
  selector: 'app-tpel-price-board',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './tpel-price-board.component.html',
  styleUrl: './tpel-price-board.component.scss',
  host: { class: 'g-fill' },
})
export class TpelPriceBoardComponent implements OnChanges {
  private readonly dialog = inject(MatDialog);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly roomName = input('');
  readonly groupName = input('');
  /** Mọi bảng phụ phí của (loại phòng, nhóm) đang chọn. */
  readonly tables = input<readonly TpelTable[]>([]);
  /** Bảng đang sửa; null = cặp này chưa có. `id = 0` = bảng mới chưa lưu. */
  readonly table = input<TpelTable | null>(null);
  readonly setting = input.required<TpelSetting>();
  readonly canEdit = input(true);
  readonly canDelete = input(true);
  readonly canHistory = input(true);
  /** Được tạo thêm bảng (loại phòng và nhóm còn Sử dụng). */
  readonly canCreate = input(true);
  readonly saving = input(false);
  /** Đọc lại ngay trước khi hỏi bật bảng: bảng khác cùng loại phòng đang áp dụng theo dữ liệu lúc này; `undefined` = không đọc được. */
  readonly readRival = input.required<(shown: TpelTable) => Promise<TpelTable | null | undefined>>();

  readonly saveTable = output<TpelBoardSave>();
  readonly pickTable = output<number>();
  readonly addTable = output<void>();
  readonly createTable = output<void>();
  readonly removeTable = output<void>();
  readonly showHistory = output<void>();

  readonly days = TPEL_DAYS;
  form = this.newForm();
  rows: TpelRow[] = [];
  explain: TpelExplain[] = [];
  nameOptions = new ControlOptions({ form: this.form, key: 'name', label: 'ticket-price-early-late.board.tableName' });
  activeOptions = this.toggleOptions(false);
  renaming = false;

  dirty = false;
  changedCount = 0;
  emptyCount = 0;
  abnormalCount = 0;
  hasZero = false;
  hasDuplicateHour = false;
  /** Ô sai đầu tiên của lưới — ô hẹp không đủ chỗ hiện câu lỗi nên câu đọc ở chân thẻ. */
  problem: Problem | null = null;

  private tiers: Record<TpelPhase, TpelTierRow[]> = { early: [], late: [] };
  private original = new Map<number, TpelTier>();
  private nextUid = 0;
  private focusValue: number | null = null;
  private focusTarget: EventTarget | null = null;
  /** Công tắc bị tắt vì hết mốc ⇒ thêm lại mốc thì bật lại. */
  private restoreActive = false;
  private busy = false;
  private formSub?: Subscription;

  readonly columns: SimpleTableColumn<TpelRow>[] = [
    { key: 'hour', label: 'ticket-price-early-late.board.hourCol', width: '84px' },
    ...TPEL_DAYS.map((day): SimpleTableColumn<TpelRow> => ({
      key: day,
      label: `ticket-price-early-late.${day}`,
      group: 'ticket-price-early-late.board.pricesGroup',
      align: 'end',
      cellTone: (_, row) => (row.kind === 'tier' ? row.tone[day] ?? null : null),
      headerClass: TPEL_WEEKEND.has(day) ? 'tpel__weekend' : undefined,
    })),
    { key: 'remove', label: 'ticket-price-early-late.item.delete', hideLabel: true, width: '36px', align: 'center' },
  ];

  readonly trackRow = (_: number, row: TpelRow): string => row.uid;
  /** Hàng tiêu đề phần và hàng «Thêm mốc» trải hết bề ngang. */
  readonly spanRow: SimpleTableCellSpan<TpelRow> = (row, column) => (row.kind !== 'tier' && column.key === 'hour' ? this.columns.length : null);
  readonly toneRow = (row: TpelRow): SimpleTableCellTone | null => (row.kind === 'head' ? 'primary' : null);

  /** Giá ở ô chỉ xem: phân tách nghìn; ô chưa nhập hiện «—». */
  money(value: number | null): string { return value === null ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Đổi bảng đang sửa / quyền sửa ⇒ dựng lại form; chỉ đổi cách tính mốc hay giờ chuẩn ⇒ tính lại phần diễn giải. */
  ngOnChanges(changes: SimpleChanges): void {
    if (changes['canEdit']) this.load();
    else if (changes['table']) {
      if (!this.adopt(changes['table'].previousValue)) this.load();
    } else if (changes['setting']) this.refresh();
  }

  /**
   * Bản mới ĐÚNG như đang hiện trên lưới (vừa lưu xong) ⇒ chỉ nhận mã mốc và bản gốc, KHÔNG dựng lại lưới (khỏi nháy, con trỏ đứng yên).
   * Tham số: `previous` bảng đang sửa trước đó. Trả false khi là bảng khác hoặc nội dung lệch — nơi gọi dựng lại.
   */
  private adopt(previous: TpelTable | null | undefined): boolean {
    const table = this.table();
    if (!table?.id || !previous || (previous.id && previous.id !== table.id)) return false;
    if (previous.roomTypeId !== table.roomTypeId || previous.partnerGroupId !== table.partnerGroupId) return false;
    const value = this.form.getRawValue();
    if (!sameAsShown(table, value.name, value.isActive, this.shownRows())) return false;
    for (const phase of TPEL_PHASES) {
      [...table[phase]].sort((a, b) => (a.hour ?? 0) - (b.hour ?? 0)).forEach((item, index) => (this.tiers[phase][index].tierId = item.id));
    }
    this.original = new Map([...table.early, ...table.late].map((item) => [item.id, item]));
    this.form.patchValue({ name: table.name }, { emitEvent: false });
    this.form.markAsUntouched();
    this.restoreActive = false;
    this.renaming = false;
    this.refresh();
    return true;
  }

  /** Có thứ người dùng sẽ mất khi rời bảng. */
  get hasTypedChanges(): boolean { return this.isNew ? this.draftEdited : this.dirty; }

  /** Bảng mới đã khác bản vừa mở (đổi giá, giờ, mốc, tên hay công tắc). */
  private draftEdited = false;

  /** Giá trị đang hiện của từng phần. */
  private shownRows(): Record<TpelPhase, ReturnType<TierGroup['getRawValue']>[]> {
    return { early: this.tiers.early.map((row) => row.group.getRawValue()), late: this.tiers.late.map((row) => row.group.getRawValue()) };
  }

  /** Bảng đang sửa là bảng mới chưa lưu. */
  get isNew(): boolean { return this.table()?.id === 0; }

  /** Phần đã đủ 25 mốc (giờ 0..24 không trùng) ⇒ không thêm nữa. */
  isFull(phase: TpelPhase): boolean { return this.tiers[phase].length >= TPEL_MAX_TIERS; }

  /** Số mốc của cả hai phần. */
  private get tierTotal(): number { return this.tiers.early.length + this.tiers.late.length; }

  /** Dựng lại form từ bảng đang chọn (cũng là «Hoàn tác»). */
  load(): void {
    this.formSub?.unsubscribe();
    const table = this.table();
    this.form = this.newForm();
    this.nameOptions = new ControlOptions({ form: this.form, key: 'name', label: 'ticket-price-early-late.board.tableName' });
    this.activeOptions = this.toggleOptions(!this.canEdit() || (!((table?.early.length ?? 0) + (table?.late.length ?? 0)) && !table?.isActive));
    this.renaming = false;
    this.restoreActive = false;
    const all = [...(table?.early ?? []), ...(table?.late ?? [])];
    this.original = new Map(all.filter((t) => t.id).map((t) => [t.id, t]));
    this.form.patchValue({ name: table?.name ?? '', isActive: table?.isActive ?? false });
    for (const phase of TPEL_PHASES) {
      this.tiers[phase] = [...(table?.[phase] ?? [])].sort((a, b) => (a.hour ?? 0) - (b.hour ?? 0)).map((t) => this.addRow(phase, t));
    }
    this.formSub = this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.refresh());
    this.refresh();
  }

  /** Rời ô giờ: «đã chạm» đổi mà giá trị không đổi ⇒ tính lại để câu lỗi ở chân thẻ ra cùng viền đỏ. */
  onHourBlur(): void { this.refresh(); }

  /** Thêm một mốc vào một phần (giờ kế tiếp mốc lớn nhất của phần đó), đưa con trỏ vào ô giờ vừa thêm. */
  addTier(phase: TpelPhase): void {
    if (this.isFull(phase)) return;
    const hours = validHours(this.tiers[phase].map((r) => r.group.controls.hour.value));
    const hour = hours.length ? (hours[hours.length - 1] < TPEL_HOUR_MAX ? hours[hours.length - 1] + 1 : null) : 1;
    const empty = Object.fromEntries(TPEL_DAYS.map((day) => [day, null])) as Record<TpelDay, number | null>;
    const row = this.addRow(phase, { id: 0, hour, ...empty });
    this.tiers[phase] = [...this.tiers[phase], row];
    if (this.restoreActive) {   // bỏ hết mốc rồi thêm lại ⇒ trả công tắc như trước
      this.restoreActive = false;
      this.form.controls.isActive.setValue(true, { emitEvent: false });
    }
    this.refresh();
    setTimeout(() => {
      const input = this.element.nativeElement.querySelector<HTMLInputElement>(`[data-row="${row.uid}"] input`);
      input?.focus();
      input?.select();
    });
  }

  /** Bỏ một mốc khỏi bảng đang sửa; chỉ mất thật khi bấm Lưu. */
  removeTier(row: TpelTierRow): void {
    this.tiers[row.phase] = this.tiers[row.phase].filter((r) => r.uid !== row.uid);
    const array = this.form.controls[row.phase];
    array.removeAt(array.controls.indexOf(row.group));
    const active = this.form.controls.isActive;
    if (!this.tierTotal && active.value) {   // hết mốc ở cả hai phần thì không áp dụng được (R-04-03-10)
      this.restoreActive = true;
      active.setValue(false, { emitEvent: false });
    }
    this.refresh();
  }

  /** Mở ô sửa tên bảng và đưa con trỏ vào đó. */
  startRename(): void {
    this.renaming = true;
    setTimeout(() => this.element.nativeElement.querySelector<HTMLInputElement>('.tpel__name input')?.focus());
  }

  /** Nhớ giá lúc vào ô và chọn sẵn cả số. */
  onFocus(event: FocusEvent, row: TpelTierRow, day: TpelDay): void {
    if (event.target === this.focusTarget) return;
    this.focusTarget = event.target;
    this.focusValue = row.group.controls[day].value;
    const target = event.target as HTMLInputElement;
    setTimeout(() => target.select?.());
  }

  /** Rời một ô giá vừa gõ: điền giá đó vào các ô còn trống cùng mốc. */
  onBlur(event: FocusEvent, row: TpelTierRow, day: TpelDay): void {
    if (this.element.nativeElement.ownerDocument.activeElement === event.target) return;
    this.focusTarget = null;
    const source = row.group.controls[day];
    const value = source.value;
    if (value === null || source.invalid || value === this.focusValue) return;
    for (const other of TPEL_DAYS) {
      const control = row.group.controls[other];
      if (other !== day && control.value === null && !control.errors?.['moneyInput']) control.setValue(value);
    }
  }

  /** Enter: sang ô nhập kế tiếp của lưới. */
  focusNext(event: Event): void {
    event.preventDefault();
    const inputs = Array.from(this.element.nativeElement.querySelectorAll<HTMLInputElement>('.tpel__grid input'));
    inputs[inputs.indexOf(event.target as HTMLInputElement) + 1]?.focus();
  }

  /** Lưu cả bảng: còn ô lỗi ⇒ nhảy tới ô đầu; giá bất thường ⇒ hỏi; sắp bật bảng ⇒ đọc lại, có bảng khác đang áp dụng thì hỏi. */
  async submit(): Promise<void> {
    if (this.busy || this.saving() || !this.canEdit()) return;
    if (this.form.invalid) {
      if (this.form.controls.name.invalid) this.renaming = true;
      this.form.markAllAsTouched();
      this.refresh();
      setTimeout(() => focusFirstInvalid(this.element.nativeElement));
      return;
    }
    this.busy = true;
    try {
      const lines = this.warningLines();
      if (lines.length && !(await this.confirmAbnormal(lines))) return;
      const shown = this.table();
      if (!shown) return;
      const value = this.form.getRawValue();
      const tiersOf = (phase: TpelPhase): TpelTier[] =>
        this.tiers[phase].map((row) => ({ id: row.tierId, ...row.group.getRawValue() })).sort((a, b) => (a.hour ?? 0) - (b.hour ?? 0));
      const save: TpelBoardSave = { name: (value.name ?? '').trim(), isActive: value.isActive === true, early: tiersOf('early'), late: tiersOf('late') };
      if (save.isActive && (this.isNew || !shown.isActive)) {
        const rival = await this.readRival()(shown);
        // Không đọc được, hoặc trong lúc đọc đã sang bảng khác ⇒ không lưu, giữ ô đang gõ.
        if (rival === undefined || this.table() !== shown || this.destroyRef.destroyed) return;
        if (rival && !(await this.confirmActivate(save.name, rival.name))) return;
      }
      this.saveTable.emit(save);
    } finally {
      this.busy = false;
    }
  }

  /** Dựng form rỗng của một bảng: tên, «Đang áp dụng», mốc của hai phần. */
  private newForm() {
    return new FormGroup({
      name: new FormControl<string>('', [notBlank, Validators.maxLength(NAME_MAX)]),
      isActive: new FormControl<boolean>(false, { nonNullable: true }),
      early: new FormArray<TierGroup>([]),
      late: new FormArray<TierGroup>([]),
    });
  }

  /** Ô ct-* tự khoá / mở control theo `options.disabled` lúc nhận options ⇒ muốn khoá / mở công tắc phải đưa options MỚI. */
  private toggleOptions(disabled: boolean): ControlOptions {
    return new ControlOptions({ form: this.form, key: 'isActive', label: 'ticket-price-early-late.board.active', disabled });
  }

  /** Dựng nhóm ô của một mốc (giờ + bảy giá kèm luật kiểm) và hàng tương ứng của lưới. */
  private addRow(phase: TpelPhase, tier: TpelTier): TpelTierRow {
    const unique = (control: AbstractControl): ValidationErrors | null => {
      const value = control.value;
      if (value === null || value === '') return null;
      const same = this.form.controls[phase].controls.filter((g) => g.controls.hour !== control && g.controls.hour.value === value);
      return same.length ? { hourDuplicate: { messageKey: 'ticket-price-early-late.board.hourDuplicate' } } : null;
    };
    const range = (control: AbstractControl): ValidationErrors | null => {
      const value = control.value;
      if (value === null || value === '') return null;
      return Number.isInteger(value) && value >= TPEL_HOUR_MIN && value <= TPEL_HOUR_MAX ? null : { hourRange: { messageKey: 'ticket-price-early-late.hourInvalid' } };
    };
    const disabled = !this.canEdit();
    const price = (day: TpelDay) => new FormControl<number | null>(tier[day], [Validators.required, ratePriceValidator('ticket-price-early-late.priceInvalid')]);
    const group: TierGroup = new FormGroup({
      hour: new FormControl<number | null>(tier.hour, [Validators.required, range, unique]),
      priceMonday: price('priceMonday'),
      priceTuesday: price('priceTuesday'),
      priceWednesday: price('priceWednesday'),
      priceThursday: price('priceThursday'),
      priceFriday: price('priceFriday'),
      priceSaturday: price('priceSaturday'),
      priceSunday: price('priceSunday'),
    });
    this.form.controls[phase].push(group, { emitEvent: false });
    return {
      kind: 'tier',
      uid: `t${++this.nextUid}`,
      phase,
      tierId: tier.id,
      group,
      hourOptions: new ControlOptions({ form: group, key: 'hour', disabled }),
      priceOptions: Object.fromEntries(TPEL_DAYS.map((day) => [day, new ControlOptions({ form: group, key: day, disabled })])) as Record<TpelDay, ControlOptions>,
      tone: {},
    };
  }

  /** Tính lại mọi thứ suy ra từ giá trị đang gõ. */
  private refresh(): void {
    const table = this.table();
    const mode = this.setting().hourTierMode;
    for (const phase of TPEL_PHASES) for (const row of this.tiers[phase]) row.group.controls.hour.updateValueAndValidity({ emitEvent: false });

    // Chưa có mốc ở cả hai phần thì không bật được, còn tắt thì luôn được (R-04-03-10); bảng đọc lên không mốc giữ cờ của máy chủ.
    const locked = !this.canEdit() || (!this.tierTotal && !this.form.controls.isActive.value);
    if (locked !== this.activeOptions.disabled) this.activeOptions = this.toggleOptions(locked);

    let changed = 0;
    let empty = 0;
    let abnormal = 0;
    let zero = false;
    let duplicate = false;
    let tierChange = this.tierTotal !== this.original.size;
    let problem: Problem | null = null;
    const rows: TpelRow[] = [];
    const explain: TpelExplain[] = [];

    for (const phase of TPEL_PHASES) {
      const warnings = this.warningsOf(phase);
      this.tiers[phase] = this.tiers[phase].map((row) => {
        const before = this.original.get(row.tierId);
        const hourControl = row.group.controls.hour;
        const hour = hourControl.value;
        if (!before || before.hour !== hour) tierChange = true;
        if (hourControl.hasError('hourDuplicate')) duplicate = true;
        else if (!problem && hourControl.invalid && (hour !== null || hourControl.touched)) {
          problem = { phase, day: null, hour: hour ?? '', ...this.errorText(hourControl) };
        }
        const tone: TpelTierRow['tone'] = {};
        for (const day of TPEL_DAYS) {
          const control = row.group.controls[day];
          const value = control.value;
          const wrong = control.invalid && !(control.errors?.['required'] && Object.keys(control.errors).length === 1);
          if (wrong) problem ??= { phase, day, hour: hour ?? '', ...this.errorText(control) };
          else if (value === null) empty++;
          else if (isZeroPrice(value)) zero = true;
          const isChanged = before ? value !== before[day] : value !== null;
          if (isChanged) changed++;
          const odd = warnings.some((w) => w.field === day && (w.kind === 'over' ? w.hour === hour : w.higherHour === hour));
          if (odd) abnormal++;
          if (wrong) tone[day] = 'error';
          else if (odd) tone[day] = 'warn';
          else if (isChanged) tone[day] = 'info';
          else if (TPEL_WEEKEND.has(day)) tone[day] = 'muted';
        }
        return { ...row, tone };
      });

      const hours = validHours(this.tiers[phase].map((r) => r.group.controls.hour.value));
      rows.push({ kind: 'head', uid: `head-${phase}`, phase, gapTo: this.form.controls.isActive.value ? gapUpTo(hours, mode) : null }, ...this.tiers[phase]);
      if (this.canEdit() || !this.tiers[phase].length) rows.push({ kind: 'add', uid: `add-${phase}`, phase, count: this.tiers[phase].length });
      explain.push({
        phase,
        tiers: hours.map((hour) => ({ uid: `${phase}-${hour}`, hour, range: tierRange(hour, hours, mode)! })),
        maxHour: hours.length ? hours[hours.length - 1] : null,
      });
    }

    this.rows = rows;
    this.explain = explain;
    this.changedCount = changed;
    this.emptyCount = empty;
    this.abnormalCount = abnormal;
    this.hasZero = zero;
    this.hasDuplicateHour = duplicate;
    this.problem = problem;
    const value = this.form.getRawValue();
    this.dirty = !!table && (table.id === 0 || changed > 0 || tierChange || value.isActive !== table.isActive || (value.name ?? '') !== table.name);
    this.draftEdited = !!table && table.id === 0 && !sameAsShown(table, value.name ?? '', value.isActive === true, this.shownRows());
    this.cdr.markForCheck();
  }

  /** Câu lỗi của một ô (ưu tiên lỗi khác «bắt buộc»): khoá i18n + tham số. */
  private errorText(control: AbstractControl): { messageKey: string; params?: Record<string, unknown> } {
    const errors = Object.entries(control.errors ?? {});
    const [, detail] = errors.find(([code]) => code !== 'required') ?? errors[0] ?? ['', null];
    const found = detail as { messageKey?: string; params?: Record<string, unknown> } | null;
    return { messageKey: found?.messageKey ?? 'validate.required', params: found?.params };
  }

  /** Giá bất thường của một phần (lớn hơn ngưỡng; mốc dài rẻ hơn mốc ngắn CÙNG phần), bỏ dòng trùng. */
  private warningsOf(phase: TpelPhase): RatePriceWarning[] {
    const tiers = this.tiers[phase].map((row, index) => ({ id: index + 1, ...row.group.getRawValue() }));
    const complete = tiers.filter((t) => t.hour !== null && TPEL_DAYS.every((day) => t[day] !== null)) as RateTier[];
    const found = new Map<string, RatePriceWarning>();
    for (const tier of tiers) for (const warning of findAbnormalPrices(tier, complete)) found.set(JSON.stringify(warning), warning);
    return [...found.values()];
  }

  /** Các dòng của hộp «giá bất thường», mỗi dòng nêu phần, mốc và thứ. */
  private warningLines(): string[] {
    return TPEL_PHASES.flatMap((phase) => {
      const name = this.translate.instant(`ticket-price-early-late.board.phase.${phase}`);
      return this.warningsOf(phase).map((w) => {
        const day = this.translate.instant(`ticket-price-early-late.${w.field}`);
        const line: string = w.kind === 'over'
          ? this.translate.instant('ticket-price-early-late.confirm.abnormal.over', { day, hour: w.hour, price: fMoney(w.price) })
          : this.translate.instant('ticket-price-early-late.confirm.abnormal.lower', {
            day, higher: w.higherHour, higherPrice: fMoney(w.higherPrice), lower: w.lowerHour, lowerPrice: fMoney(w.lowerPrice),
          });
        // Chèn tên phần ngay sau dấu chấm đầu dòng của câu sẵn có.
        return line.replace(/^•\s*/, `• ${name} — `);
      });
    });
  }

  /** Hỏi «Vẫn lưu?», liệt kê tối đa 15 dòng. */
  private confirmAbnormal(lines: string[]): Promise<boolean> {
    const shown = lines.slice(0, MAX_WARNING_LINES);
    if (lines.length > MAX_WARNING_LINES) shown.push(this.translate.instant('ticket-price-early-late.confirm.abnormal.more', { n: lines.length - MAX_WARNING_LINES }));
    return this.confirm({
      title: this.translate.instant('ticket-price-early-late.confirm.abnormal.title'),
      message: shown.join('\n'),
      okLabel: this.translate.instant('ticket-price-early-late.confirm.abnormal.ok'),
      cancelLabel: this.translate.instant('ticket-price-early-late.confirm.abnormal.cancel'),
      variant: 'warn',
    });
  }

  /** Hỏi khi bật bảng này sẽ tắt bảng đang áp dụng khác. */
  private confirmActivate(name: string, other: string): Promise<boolean> {
    return this.confirm({
      title: this.translate.instant('ticket-price-early-late.board.confirm.activate.title', { name }),
      message: this.translate.instant('ticket-price-early-late.board.confirm.activate.message', { other }),
      okLabel: this.translate.instant('ticket-price-early-late.confirm.activate.ok'),
      cancelLabel: this.translate.instant('ticket-price-early-late.confirm.cancel'),
      variant: 'warn',
    });
  }

  /** Mở hộp xác nhận chung; đóng bằng nút đồng ý ⇒ true. */
  private async confirm(data: ConfirmationDialogData): Promise<boolean> {
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return !!(await firstValueFrom(ref.afterClosed()));
  }
}
