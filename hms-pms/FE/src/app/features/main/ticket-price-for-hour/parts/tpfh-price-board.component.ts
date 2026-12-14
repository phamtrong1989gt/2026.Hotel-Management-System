// parts/tpfh-price-board.component.ts — CỘT PHẢI: một BẢNG GIÁ (loại phòng × nhóm đối tác) sửa thẳng trên lưới mốc giờ × bảy thứ, lưu cả bảng một lần.
// Gõ một giá rồi rời ô ⇒ ô còn TRỐNG cùng mốc tự điền giá đó (ô đã có giá không bị đè). Khối giữ form và trạng thái đang sửa; KHÔNG gọi API — phát `saveTable` cho màn ghi.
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
import type { SimpleTableCellTone, SimpleTableColumn } from '@ui/simple-table';
import { GEmptyStateComponent } from '@ui/states';
import type { RatePriceWarning, RateTier } from '../../../shared/rate-price.util';
import { HOUR_MAX, HOUR_MAX_TIERS, HOUR_MIN, HOUR_NAME_MAX_LENGTH } from '../ticket-price-for-hour.model';
import { emptyPrices, findAbnormalPrices, isZeroPrice, priceValidator, sameAsShown } from '../ticket-price-for-hour.util';
import { HOUR_BOARD_DAYS, HOUR_BOARD_WEEKEND } from './tpfh-board.model';
import type { HourBoardDay, TpfhBoardSave, TpfhTable, TpfhTierDraft } from './tpfh-board.model';
import { beyondText, gapUpTo, tierRange, validHours } from './tpfh-tier-range.util';
import type { TpfhRangeText } from './tpfh-tier-range.util';

/** Số dòng lệch tối đa liệt kê trong hộp xác nhận giá bất thường. */
const MAX_WARNING_LINES = 15;

type PriceControls = Record<HourBoardDay, FormControl<number | null>>;
type TierGroup = FormGroup<{ hour: FormControl<number | null> } & PriceControls>;

/** Một hàng của lưới. `group` + các `*Options` giữ NGUYÊN suốt đời hàng; phần còn lại dựng lại mỗi lần giá trị đổi (bảng lõi là OnPush). */
export interface TpfhTierRow {
  uid: number;
  tierId: number;
  group: TierGroup;
  hourOptions: ControlOptions;
  priceOptions: Record<HourBoardDay, ControlOptions>;
  range: TpfhRangeText | null;
  tone: Partial<Record<HourBoardDay, SimpleTableCellTone>>;
}

@Component({
  selector: 'app-tpfh-price-board',
  standalone: true,
  imports: [SharedModule, GEmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './tpfh-price-board.component.html',
  styleUrl: './tpfh-price-board.component.scss',
  host: { class: 'g-fill' },
})
export class TpfhPriceBoardComponent implements OnChanges {
  private readonly dialog = inject(MatDialog);
  private readonly translate = inject(TranslateService);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly roomName = input('');
  readonly groupName = input('');
  /** Mọi bảng giá của (loại phòng, nhóm) đang chọn. */
  readonly tables = input<readonly TpfhTable[]>([]);
  /** Bảng đang sửa; null = cặp này chưa có giá. `id = 0` = bảng mới chưa lưu. */
  readonly table = input<TpfhTable | null>(null);
  /** Cách tính giờ của khách sạn — để diễn giải mốc và báo thiếu giá giờ đầu. */
  readonly setting = input.required<{ hourTierMode: number; hourToDayAfterHours?: number | null }>();
  readonly canEdit = input(true);
  /** Quyền Xoá: bỏ mốc ĐANG CÓ và xoá bảng (mốc mới chưa lưu thì quyền Sửa là đủ). */
  readonly canDelete = input(true);
  readonly canHistory = input(true);
  readonly saving = input(false);
  /** Đọc lại ngay trước khi hỏi bật bảng: bảng khác cùng loại phòng đang áp dụng theo dữ liệu lúc này; `undefined` = không đọc được. */
  readonly readRival = input.required<(shown: TpfhTable) => Promise<TpfhTable | null | undefined>>();
  /** Số phút ân hạn của khách sạn (trừ trước khi làm tròn lên giờ) — chỉ để diễn giải. */
  readonly graceMinutes = input(0);

  readonly saveTable = output<TpfhBoardSave>();
  readonly pickTable = output<number>();
  readonly addTable = output<void>();
  readonly createTable = output<void>();
  readonly removeTable = output<void>();
  readonly showHistory = output<void>();
  readonly openSetting = output<void>();

  readonly days = HOUR_BOARD_DAYS;
  form = this.newForm();
  rows: TpfhTierRow[] = [];
  nameOptions = new ControlOptions({ form: this.form, key: 'name', label: 'ticket-price-for-hour.board.tableName' });
  activeOptions = this.toggleOptions(false);
  renaming = false;

  dirty = false;
  changedCount = 0;
  emptyCount = 0;
  abnormalCount = 0;
  hasZero = false;
  hasDuplicateHour = false;
  /** Ô sai đầu tiên của lưới — ô hẹp không đủ chỗ hiện câu lỗi nên câu đọc ở chân thẻ. `day` null = ô giờ. */
  problem: { day: HourBoardDay | null; hour: number | string; messageKey: string; params?: Record<string, unknown> } | null = null;
  gapTo: number | null = null;
  beyond: ReturnType<typeof beyondText> = null;

  private original = new Map<number, TpfhTierDraft>();
  private nextUid = 0;
  private focusValue: number | null = null;
  /** Ô giá đang giữ con trỏ — cửa sổ mất rồi lấy lại tiêu điểm không tính là «vào ô» / «rời ô». */
  private focusTarget: EventTarget | null = null;
  /** Công tắc bị tắt vì hết mốc ⇒ thêm lại mốc thì bật lại. */
  private restoreActive = false;
  private busy = false;
  private formSub?: Subscription;

  readonly columns: SimpleTableColumn<TpfhTierRow>[] = [
    // Ô giờ đứng một mình (thẳng hàng với ô giá); «mốc nào áp cho khách ở bao lâu» xem ở nút ⓘ trên tiêu đề cột.
    { key: 'hour', label: 'ticket-price-for-hour.board.hourCol', width: '84px' },
    ...HOUR_BOARD_DAYS.map((day): SimpleTableColumn<TpfhTierRow> => ({
      key: day,
      label: `ticket-price-for-hour.${day}`,
      group: 'ticket-price-for-hour.board.pricesGroup',
      align: 'end',
      cellTone: (_, row) => row.tone[day] ?? null,
      headerClass: HOUR_BOARD_WEEKEND.has(day) ? 'tpfh__weekend' : undefined,
    })),
    { key: 'remove', label: 'ticket-price-for-hour.item.delete', hideLabel: true, width: '36px', align: 'center' },
  ];

  readonly trackRow = (_: number, row: TpfhTierRow): number => row.uid;

  /** Chữ một ô giá ở chế độ chỉ xem (cùng định dạng với ô nhập). */
  money(value: number | null): string { return value === null ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Đổi bảng đang sửa / quyền sửa ⇒ dựng lại form; chỉ đổi cách tính giờ ⇒ tính lại phần diễn giải. */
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
  private adopt(previous: TpfhTable | null | undefined): boolean {
    const table = this.table();
    if (!table?.id || !previous || (previous.id && previous.id !== table.id)) return false;
    if (previous.roomTypeId !== table.roomTypeId || previous.partnerGroupId !== table.partnerGroupId) return false;
    const value = this.form.getRawValue();
    if (!sameAsShown(table, value.name, value.isActive, this.rows.map((row) => row.group.getRawValue()))) return false;
    const items = [...table.items].sort((a, b) => (a.hour ?? 0) - (b.hour ?? 0));
    items.forEach((item, index) => (this.rows[index].tierId = item.id));
    this.original = new Map(items.map((item) => [item.id, item]));
    this.form.patchValue({ name: table.name }, { emitEvent: false });
    this.form.markAsUntouched();
    this.restoreActive = false;
    this.renaming = false;
    this.refresh();
    return true;
  }

  /** Có thứ người dùng sẽ mất khi rời bảng (bảng mới còn y như lúc mở thì không). */
  get hasTypedChanges(): boolean { return this.isNew ? this.draftEdited : this.dirty; }
  /** Bảng mới đã bị đổi gì so với lúc mở (giá, mốc, giờ, tên, «Đang áp dụng»). */
  private draftEdited = false;

  /** Bảng đang sửa là bảng mới chưa lưu. */
  get isNew(): boolean { return this.table()?.id === 0; }

  /** Đủ 25 mốc (giờ 0..24 không trùng) ⇒ không thêm nữa. */
  get isFull(): boolean { return this.rows.length >= HOUR_MAX_TIERS; }

  /** Dựng lại form từ bảng đang chọn (cũng là «Hoàn tác»). */
  load(): void {
    this.formSub?.unsubscribe();
    const table = this.table();
    this.form = this.newForm();
    this.nameOptions = new ControlOptions({ form: this.form, key: 'name', label: 'ticket-price-for-hour.board.tableName' });
    this.activeOptions = this.toggleOptions(!this.canEdit() || !table?.items.length);
    this.renaming = false;
    this.restoreActive = false;
    // Mốc mới (id = 0) không có bản gốc: mọi giá đã gõ đều tính là thay đổi.
    this.original = new Map((table?.items ?? []).filter((item) => item.id).map((item) => [item.id, item]));
    this.form.patchValue({ name: table?.name ?? '', isActive: table?.isActive ?? false });
    this.rows = [...(table?.items ?? [])].sort((a, b) => (a.hour ?? 0) - (b.hour ?? 0)).map((item) => this.addRow(item));
    this.formSub = this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.refresh());
    this.refresh();
  }

  /** Rời ô giờ: «đã chạm» đổi mà giá trị không đổi ⇒ tính lại để câu lỗi ở chân thẻ ra cùng viền đỏ. */
  onHourBlur(): void { this.refresh(); }

  /** Thêm một mốc (giờ kế tiếp mốc lớn nhất), giá để trống, đưa con trỏ vào ô giờ vừa thêm. */
  addTier(): void {
    if (this.isFull) return;
    const hours = validHours(this.rows.map((r) => r.group.controls.hour.value));
    const hour = hours.length ? (hours[hours.length - 1] < HOUR_MAX ? hours[hours.length - 1] + 1 : null) : 1;
    const row = this.addRow({ id: 0, hour, ...emptyPrices() });
    this.rows = [...this.rows, row];
    if (this.restoreActive) {   // bỏ hết mốc rồi thêm lại ⇒ trả công tắc như trước
      this.restoreActive = false;
      this.form.controls.isActive.setValue(true, { emitEvent: false });
    }
    this.refresh();
    setTimeout(() => {
      const inputs = this.element.nativeElement.querySelectorAll<HTMLInputElement>('.tpfh__hour input');
      const last = inputs[inputs.length - 1];
      last?.focus();
      last?.select();
    });
  }

  /** Bỏ một mốc khỏi bảng đang sửa; chỉ mất thật khi bấm Lưu. */
  removeTier(row: TpfhTierRow): void {
    this.rows = this.rows.filter((r) => r.uid !== row.uid);
    this.form.controls.tiers.removeAt(this.form.controls.tiers.controls.indexOf(row.group));
    const active = this.form.controls.isActive;
    if (!this.rows.length && active.value) {
      this.restoreActive = true;
      active.setValue(false, { emitEvent: false });
    }
    this.refresh();
  }

  /** Mở ô sửa tên bảng giá và đưa con trỏ vào đó. */
  startRename(): void {
    this.renaming = true;
    setTimeout(() => this.element.nativeElement.querySelector<HTMLInputElement>('.tpfh__name input')?.focus());
  }

  /** Nhớ giá lúc vào ô (để biết có gõ mới không) và chọn sẵn cả số. */
  onFocus(event: FocusEvent, row: TpfhTierRow, day: HourBoardDay): void {
    if (event.target === this.focusTarget) return;
    this.focusTarget = event.target;
    this.focusValue = row.group.controls[day].value;
    const target = event.target as HTMLInputElement;
    setTimeout(() => target.select?.());
  }

  /** Rời một ô giá vừa gõ: điền giá đó vào các ô còn trống cùng mốc. */
  onBlur(event: FocusEvent, row: TpfhTierRow, day: HourBoardDay): void {
    // Chỉ cửa sổ mất tiêu điểm (ô vẫn đang được chọn) ⇒ người dùng chưa gõ xong, chưa điền.
    if (this.element.nativeElement.ownerDocument.activeElement === event.target) return;
    this.focusTarget = null;
    const source = row.group.controls[day];
    const value = source.value;
    if (value === null || source.invalid || value === this.focusValue) return;
    for (const other of HOUR_BOARD_DAYS) {
      const control = row.group.controls[other];
      if (other !== day && control.value === null && !control.errors?.['moneyInput']) control.setValue(value);
    }
  }

  /** Enter: sang ô nhập kế tiếp của lưới (trái → phải, hết mốc thì xuống mốc sau). */
  focusNext(event: Event): void {
    event.preventDefault();
    const inputs = Array.from(this.element.nativeElement.querySelectorAll<HTMLInputElement>('.tpfh__grid input'));
    inputs[inputs.indexOf(event.target as HTMLInputElement) + 1]?.focus();
  }

  /** Lưu cả bảng: còn ô lỗi ⇒ nhảy tới ô đầu; giá bất thường ⇒ hỏi; sắp bật bảng ⇒ đọc lại, có bảng khác đang áp dụng thì hỏi. */
  async submit(): Promise<void> {
    if (this.busy || this.saving() || !this.canEdit()) return;
    if (this.form.invalid) {
      if (this.form.controls.name.invalid) this.renaming = true;   // ô tên đang ẩn thì mở ra để thấy lỗi và nhảy tới được
      this.form.markAllAsTouched();
      this.refresh();
      setTimeout(() => focusFirstInvalid(this.element.nativeElement));
      return;
    }
    this.busy = true;
    try {
      const warnings = this.warnings();
      if (warnings.length && !(await this.confirmAbnormal(warnings))) return;
      const shown = this.table();
      if (!shown) return;
      const value = this.form.getRawValue();
      const save: TpfhBoardSave = {
        name: (value.name ?? '').trim(),
        isActive: value.isActive === true,
        items: this.rows.map((row) => ({ id: row.tierId, ...row.group.getRawValue() })).sort((a, b) => (a.hour ?? 0) - (b.hour ?? 0)),
      };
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

  /** Dựng form rỗng của một bảng: tên, «Đang áp dụng», danh sách mốc. */
  private newForm() {
    return new FormGroup({
      name: new FormControl<string>('', [notBlank, Validators.maxLength(HOUR_NAME_MAX_LENGTH)]),
      isActive: new FormControl<boolean>(false, { nonNullable: true }),
      tiers: new FormArray<TierGroup>([]),
    });
  }

  /** Ô ct-* tự `enable()` / `disable()` control theo `options.disabled` lúc nhận options ⇒ muốn khoá / mở công tắc phải đưa options MỚI. */
  private toggleOptions(disabled: boolean): ControlOptions {
    return new ControlOptions({ form: this.form, key: 'isActive', label: 'ticket-price-for-hour.board.active', disabled });
  }

  /** Dựng nhóm ô của một mốc (giờ + bảy giá kèm luật kiểm) và hàng tương ứng của lưới. */
  private addRow(item: TpfhTierDraft): TpfhTierRow {
    const unique = (control: AbstractControl): ValidationErrors | null => {
      const value = control.value;
      if (value === null || value === '') return null;
      const same = this.form.controls.tiers.controls.filter((g) => g.controls.hour !== control && g.controls.hour.value === value);
      return same.length ? { hourDuplicate: { messageKey: 'ticket-price-for-hour.board.hourDuplicate' } } : null;
    };
    const range = (control: AbstractControl): ValidationErrors | null => {
      const value = control.value;
      if (value === null || value === '') return null;
      return Number.isInteger(value) && value >= HOUR_MIN && value <= HOUR_MAX ? null : { hourRange: { messageKey: 'ticket-price-for-hour.hourInvalid' } };
    };
    const disabled = !this.canEdit();
    const price = (day: HourBoardDay) => new FormControl<number | null>(item[day], [Validators.required, priceValidator]);
    const group: TierGroup = new FormGroup({
      hour: new FormControl<number | null>(item.hour, [Validators.required, range, unique]),
      priceMonday: price('priceMonday'),
      priceTuesday: price('priceTuesday'),
      priceWednesday: price('priceWednesday'),
      priceThursday: price('priceThursday'),
      priceFriday: price('priceFriday'),
      priceSaturday: price('priceSaturday'),
      priceSunday: price('priceSunday'),
    });
    this.form.controls.tiers.push(group, { emitEvent: false });
    return {
      uid: ++this.nextUid,
      tierId: item.id,
      group,
      hourOptions: new ControlOptions({ form: group, key: 'hour', disabled }),
      priceOptions: Object.fromEntries(HOUR_BOARD_DAYS.map((day) => [day, new ControlOptions({ form: group, key: day, disabled })])) as Record<HourBoardDay, ControlOptions>,
      range: null,
      tone: {},
    };
  }

  /** Tính lại mọi thứ suy ra từ giá trị đang gõ. */
  private refresh(): void {
    const setting = this.setting();
    const mode = setting.hourTierMode;
    const toDay = setting.hourToDayAfterHours ?? null;
    const table = this.table();

    // Trùng giờ phụ thuộc các dòng khác ⇒ kiểm lại mọi ô giờ (không phát sự kiện).
    for (const row of this.rows) row.group.controls.hour.updateValueAndValidity({ emitEvent: false });

    // Chưa có mốc thì không bật được (R-04-02-10) ⇒ khoá công tắc; chỉ xem cũng khoá. Tự tắt / trả lại nằm ở removeTier / addTier — bảng đọc lên đã không có mốc thì giữ đúng cờ của máy chủ.
    const locked = !this.canEdit() || !this.rows.length;
    if (locked !== this.activeOptions.disabled) this.activeOptions = this.toggleOptions(locked);

    const hours = validHours(this.rows.map((r) => r.group.controls.hour.value));
    const warnings = this.warnings();
    let changed = 0;
    let empty = 0;
    let zero = false;
    let tierChange = this.rows.length !== this.original.size;

    let problem: TpfhPriceBoardComponent['problem'] = null;
    this.rows = this.rows.map((row) => {
      const before = this.original.get(row.tierId);
      const hour = row.group.controls.hour.value;
      if (!before || before.hour !== hour) tierChange = true;
      const tone: TpfhTierRow['tone'] = {};
      const hourControl = row.group.controls.hour;
      // «Trùng giờ» đã có câu riêng ở chân thẻ; «bắt buộc» chỉ nói khi người dùng đã rời ô (hoặc đã bấm Lưu).
      if (!problem && hourControl.invalid && !hourControl.hasError('hourDuplicate') && (hour !== null || hourControl.touched)) {
        problem = { day: null, hour: hour ?? '', ...this.errorText(hourControl) };
      }
      for (const day of HOUR_BOARD_DAYS) {
        const control = row.group.controls[day];
        const value = control.value;
        const wrong = control.invalid && !(control.errors?.['required'] && Object.keys(control.errors).length === 1);   // ô trống đã đếm riêng
        if (wrong) problem ??= { day, hour: hour ?? '', ...this.errorText(control) };
        else if (value === null) empty++;
        else if (isZeroPrice(value)) zero = true;
        const isChanged = before ? value !== before[day] : value !== null;
        if (isChanged) changed++;
        const abnormal = warnings.some((w) => w.field === day && (w.kind === 'over' ? w.hour === hour : w.higherHour === hour));
        if (wrong) tone[day] = 'error';
        else if (abnormal) tone[day] = 'warn';
        else if (isChanged) tone[day] = 'info';
        else if (HOUR_BOARD_WEEKEND.has(day)) tone[day] = 'muted';
      }
      return { ...row, range: tierRange(hour, hours, mode, toDay), tone };
    });

    this.changedCount = changed;
    this.emptyCount = empty;
    this.abnormalCount = this.rows.reduce((n, row) => n + Object.values(row.tone).filter((t) => t === 'warn').length, 0);
    this.hasZero = zero;
    this.hasDuplicateHour = this.rows.some((row) => row.group.controls.hour.hasError('hourDuplicate'));
    this.problem = problem;
    this.gapTo = gapUpTo(hours, mode);
    this.beyond = beyondText(hours, mode, toDay);

    const value = this.form.getRawValue();
    this.dirty = !!table && (table.id === 0 || changed > 0 || tierChange || value.isActive !== table.isActive || (value.name ?? '') !== table.name);
    this.draftEdited = !!table && table.id === 0 && !sameAsShown(table, value.name ?? '', value.isActive === true, this.rows.map((row) => row.group.getRawValue()));
    this.cdr.markForCheck();
  }

  /** Câu lỗi (khoá i18n + tham số) của một ô đang sai; lỗi «bắt buộc» chỉ dùng khi không còn lỗi nào khác. */
  private errorText(control: AbstractControl): { messageKey: string; params?: Record<string, unknown> } {
    const errors = Object.entries(control.errors ?? {});
    const [, detail] = errors.find(([code]) => code !== 'required') ?? errors[0] ?? ['', null];
    const found = detail as { messageKey?: string; params?: Record<string, unknown> } | null;
    return { messageKey: found?.messageKey ?? 'validate.required', params: found?.params };
  }

  /** Giá bất thường của mọi mốc đang gõ (lớn hơn ngưỡng; mốc dài rẻ hơn mốc ngắn), bỏ dòng trùng. */
  private warnings(): RatePriceWarning[] {
    const tiers = this.rows.map((row) => ({ id: row.uid, ...row.group.getRawValue() }));
    const complete = tiers.filter((t) => t.hour !== null && HOUR_BOARD_DAYS.every((day) => t[day] !== null)) as RateTier[];
    const found = new Map<string, RatePriceWarning>();
    for (const tier of tiers) {
      for (const warning of findAbnormalPrices(tier, complete)) found.set(JSON.stringify(warning), warning);
    }
    return [...found.values()];
  }

  /** Hỏi «Vẫn lưu?» kèm danh sách chỗ giá bất thường; trả true khi người dùng chọn lưu. */
  private async confirmAbnormal(warnings: RatePriceWarning[]): Promise<boolean> {
    const lines = warnings.slice(0, MAX_WARNING_LINES).map((w) => {
      const day = this.translate.instant(`ticket-price-for-hour.${w.field}`);
      return w.kind === 'over'
        ? this.translate.instant('ticket-price-for-hour.confirm.abnormal.over', { day, hour: w.hour, price: fMoney(w.price) })
        : this.translate.instant('ticket-price-for-hour.confirm.abnormal.lower', {
          day, higher: w.higherHour, higherPrice: fMoney(w.higherPrice), lower: w.lowerHour, lowerPrice: fMoney(w.lowerPrice),
        });
    });
    if (warnings.length > MAX_WARNING_LINES) lines.push(this.translate.instant('ticket-price-for-hour.confirm.abnormal.more', { n: warnings.length - MAX_WARNING_LINES }));
    return this.confirm({
      title: this.translate.instant('ticket-price-for-hour.confirm.abnormal.title'),
      message: lines.join('\n'),
      okLabel: this.translate.instant('ticket-price-for-hour.confirm.abnormal.ok'),
      cancelLabel: this.translate.instant('ticket-price-for-hour.confirm.abnormal.cancel'),
      variant: 'warn',
    });
  }

  /** Hỏi trước khi bật bảng này thay bảng đang áp dụng. */
  private confirmActivate(name: string, other: string): Promise<boolean> {
    return this.confirm({
      title: this.translate.instant('ticket-price-for-hour.board.confirm.activate.title', { name }),
      message: this.translate.instant('ticket-price-for-hour.board.confirm.activate.message', { other }),
      okLabel: this.translate.instant('ticket-price-for-hour.confirm.activate.ok'),
      cancelLabel: this.translate.instant('ticket-price-for-hour.confirm.cancel'),
      variant: 'warn',
    });
  }

  /** Mở hộp xác nhận chung và trả về người dùng có đồng ý không. */
  private async confirm(data: ConfirmationDialogData): Promise<boolean> {
    const ref = this.dialog.open(ConfirmationDialogComponent, { data, disableClose: true, autoFocus: false, panelClass: ['dialog-md', 'dialog-confirmation'] });
    return !!(await firstValueFrom(ref.afterClosed()));
  }
}
