// parts/ops-dash-fmt.ts — ĐỊNH DẠNG SỐ / NGÀY của Dashboard theo ngôn ngữ đang dùng (số kiểu Việt «500.000» · «12,5»; dd/MM/yyyy) — chỉ dùng hàm có sẵn của lõi và của module.
// `injectDashFmt()` trả một signal: đổi ngôn ngữ ⇒ bộ định dạng mới ⇒ mọi `computed` / mẫu đọc nó tự dựng lại (không để chữ cũ sau khi đổi ngôn ngữ).
import { Signal, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslateService } from '@ngx-translate/core';
import { map } from 'rxjs';
import { formatNumberText, resolveNumberLocale } from '@core/utils/number-format.util';
import { formatDmy, metricText } from '../operations-report.util';

/** Bộ định dạng của một ngôn ngữ. */
export interface DashFmt {
  /** Mã ngôn ngữ (đọc để `computed` phụ thuộc vào ngôn ngữ). */
  lang: string;
  /** Số; null / không hữu hạn ⇒ «—» (mẫu số 0 — KHÔNG «0%»). */
  num(v: number | null | undefined, decimals?: number): string;
  /** Số có dấu «+» / «-» (0 sau khi làm tròn ⇒ không dấu). */
  signed(v: number, decimals?: number): string;
  /** «dd/MM». */
  dm(day: string | null | undefined): string;
  /** «dd/MM/yyyy». */
  dmy(day: string | null | undefined): string;
}

/** Dựng bộ định dạng cho một ngôn ngữ. */
export function makeFmt(lang: string | null | undefined): DashFmt {
  const locale = resolveNumberLocale(lang);
  const digits = (d: number) => ({ min: d, max: d });
  const num = (v: number | null | undefined, d = 0): string => metricText(v, (n) => formatNumberText(n, locale, digits(d)));
  return {
    lang: lang ?? '',
    num,
    signed: (v, d = 1) => {
      const k = 10 ** d;
      const rounded = Math.round(v * k) / k;
      const text = formatNumberText(Math.abs(rounded), locale, digits(d));
      return rounded > 0 ? `+${text}` : rounded < 0 ? `-${text}` : text;
    },
    dm: (day) => formatDmy(day).slice(0, 5),
    dmy: (day) => formatDmy(day),
  };
}

/** Trong ngữ cảnh inject: signal bộ định dạng theo ngôn ngữ đang dùng, tự đổi khi người dùng đổi ngôn ngữ. */
export function injectDashFmt(): Signal<DashFmt> {
  const translate = inject(TranslateService);
  const lang = toSignal(translate.onLangChange.pipe(map((e) => e.lang)), { initialValue: translate.getCurrentLang() ?? '' });
  return computed(() => makeFmt(lang()));
}
