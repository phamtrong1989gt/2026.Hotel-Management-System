// parts/ops-dash-chart.base.ts — LỚP NỀN của hai biểu đồ Dashboard (7 ngày · 14 đêm; vòng 4 đã bỏ vòng tròn tình trạng phòng — không còn nạp PieChart) (ECharts qua ngx-echarts — mẫu doc-v3 `pattern-analytics-dashboard/analytics-echarts`).
// Canvas không đọc `var(--g-*)` ⇒ MÀU đọc từ token của skin SAU khi vẽ (`afterNextRender`); chưa đọc xong thì chưa vẽ biểu đồ (không hex cứng trong mã).
// Vòng 2 (2026-12-16): token có thể là `color-mix(...)`, `oklch(...)`, `light-dark(...)` — ECharts KHÔNG đọc được (rơi về bảng màu mặc định). Nay màu được TÍNH bằng chính trình duyệt
// (phần tử dò `color: var(--token)` → `getComputedStyle().color`, màu hiện đại đổi tiếp qua canvas 1px) rồi mới đưa cho ECharts dạng `rgb()` / `rgba()`; và đọc LẠI khi đổi skin / theme
// (MutationObserver trên `<html>` · `<body>` · `#app`, cộng `prefers-color-scheme`).
// Chỉ nạp loại biểu đồ cần dùng (tree-shake). Chiều cao biểu đồ đặt ở SCSS (class), không inline.
import { DestroyRef, ElementRef, NgZone, Signal, afterNextRender, inject, signal } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { BarChart, LineChart } from 'echarts/charts';
import { GridComponent, LegendComponent, TooltipComponent } from 'echarts/components';
import * as echarts from 'echarts/core';
import { CanvasRenderer } from 'echarts/renderers';
import { drawQuietly } from './operations-dashboard.util';
import { DashFmt, injectDashFmt } from './ops-dash-fmt';

echarts.use([BarChart, LineChart, GridComponent, LegendComponent, TooltipComponent, CanvasRenderer]);

/** Gói ECharts đã đăng ký — dùng cho `provideEchartsCore({ echarts: OPS_DASH_ECHARTS })` ở providers của khối biểu đồ. */
export const OPS_DASH_ECHARTS = echarts;

/** Màu biểu đồ lấy từ token (chuỗi rỗng / thiếu ⇒ ECharts dùng bảng màu mặc định) và phông chữ của trang. */
export interface ChartPalette {
  primary?: string;
  tertiary?: string;
  secondary?: string;
  info?: string;
  success?: string;
  error?: string;
  neutral?: string;
  text?: string;
  muted?: string;
  line?: string;
  surface?: string;
  /** Phông chữ đang dùng ở trang: canvas không thừa hưởng CSS, không khai thì ECharts tự lấy phông riêng, chữ trục / chú giải lệch với cả màn. */
  font?: string;
}

const TOKENS: Record<Exclude<keyof ChartPalette, 'font'>, string> = {
  primary: '--g-color-primary',
  tertiary: '--g-color-tertiary',
  secondary: '--g-color-secondary',
  info: '--g-color-info',
  success: '--g-color-success',
  error: '--g-color-error',
  neutral: '--g-color-neutral-300',
  text: '--g-color-on-surface',
  muted: '--g-color-on-surface-muted',
  line: '--g-color-outline-variant',
  surface: '--g-color-surface',
};

type Rgba = [number, number, number, number];

/** `rgb(r, g, b)` · `rgba(r, g, b, a)` · `rgb(r g b / a)` (màu CÓ SẴN dạng rgb sau khi tính). */
const RGB = /^rgba?\(\s*([\d.]+)[\s,]+([\d.]+)[\s,]+([\d.]+)(?:\s*[,/]\s*([\d.]+%?))?\s*\)$/i;

/** Tách một chuỗi màu rgb / rgba đã tính thành [đỏ, lục, lam, độ đục]; không đúng dạng ⇒ null. */
function parseRgb(value: string): Rgba | null {
  const m = RGB.exec(value.trim());
  if (!m) return null;
  const alpha = m[4] === undefined ? 1 : m[4].endsWith('%') ? parseFloat(m[4]) / 100 : parseFloat(m[4]);
  return [Math.round(+m[1]), Math.round(+m[2]), Math.round(+m[3]), alpha];
}

let converter: CanvasRenderingContext2D | null | undefined;

/** Màu CSS hiện đại (`color(srgb …)`, `oklch(…)`, `color-mix(…)`, tên màu) → rgba qua canvas 1px; không hiểu được ⇒ null. */
function viaCanvas(value: string): Rgba | null {
  if (converter === undefined) converter = document.createElement('canvas').getContext('2d', { willReadFrequently: true });
  const ctx = converter;
  if (!ctx) return null;
  const mark = '#010203';
  ctx.clearRect(0, 0, 1, 1);
  ctx.fillStyle = mark;
  ctx.fillStyle = value;   // giá trị không hiểu được thì fillStyle GIỮ nguyên mốc
  if (ctx.fillStyle === mark && value.trim().toLowerCase() !== mark) return null;
  ctx.fillRect(0, 0, 1, 1);
  const d = ctx.getImageData(0, 0, 1, 1).data;
  return [d[0], d[1], d[2], d[3] / 255];
}

/** Màu ĐÃ TÍNH của một token tại `host` dạng `rgb()` / `rgba()` ECharts đọc được; token thiếu hoặc trong suốt ⇒ undefined. */
function resolveToken(host: HTMLElement, token: string): string | undefined {
  const probe = document.createElement('span');
  probe.style.position = 'absolute';
  probe.style.visibility = 'hidden';
  probe.style.pointerEvents = 'none';
  probe.style.color = `var(${token}, transparent)`;   // token thiếu ⇒ trong suốt (không lẫn với màu chữ thừa hưởng)
  host.appendChild(probe);
  const computed = getComputedStyle(probe).color;
  probe.remove();
  const rgba = parseRgb(computed) ?? viaCanvas(computed);
  if (!rgba || rgba[3] <= 0) return undefined;
  const [r, g, b, a] = rgba;
  return a >= 1 ? `rgb(${r}, ${g}, ${b})` : `rgba(${r}, ${g}, ${b}, ${+a.toFixed(3)})`;
}

/** Đọc bảng màu từ token của skin tại phần tử `host` (màu đã tính — dùng được cả khi token là `color-mix` / `var` lồng nhau) và phông chữ `host` đang thừa hưởng. */
export function readPalette(host: HTMLElement): ChartPalette {
  const out: ChartPalette = { font: getComputedStyle(host).fontFamily || undefined };
  for (const key of Object.keys(TOKENS) as (keyof typeof TOKENS)[]) {
    const value = resolveToken(host, TOKENS[key]);
    if (value) out[key] = value;
  }
  return out;
}

/** Danh sách màu series; thiếu BẤT KỲ màu nào ⇒ undefined để ECharts tự chọn bảng mặc định (không trộn nửa token nửa mặc định). */
export function seriesColors(...colors: (string | undefined)[]): string[] | undefined {
  return colors.every((c): c is string => !!c) ? colors : undefined;
}

/** Cùng màu với độ đặc `alpha` (0–1) — cột nhạt để đường vẽ chồng lên vẫn đọc rõ; màu thiếu ⇒ undefined. */
export function tint(color: string | undefined, alpha: number): string | undefined {
  const rgba = color ? parseRgb(color) : null;
  return rgba ? `rgba(${rgba[0]}, ${rgba[1]}, ${rgba[2]}, ${alpha})` : undefined;
}

/**
 * Lớp nền của khối biểu đồ: `palette()` null tới khi đọc xong token (và đọc lại khi đổi skin / theme); `fmt()` đổi khi đổi ngôn ngữ; `t()` dịch có phụ thuộc ngôn ngữ ⇒ `option` (computed) dựng lại khi đổi ngôn ngữ.
 * Khối con khai `providers: [provideEchartsCore({ echarts: OPS_DASH_ECHARTS })]`, `imports: [NgxEchartsDirective]` và nối `(chartInit)="onChartInit($event)"`.
 */
export abstract class OpsDashChartBase {
  protected readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  protected readonly translate = inject(TranslateService);
  protected readonly fmt: Signal<DashFmt> = injectDashFmt();
  protected readonly palette = signal<ChartPalette | null>(null);
  private readonly destroyRef = inject(DestroyRef);
  private readonly zone = inject(NgZone);

  /** Sau lần vẽ đầu: đọc bảng màu từ token của trang và đọc lại khi giao diện đổi; khối bị huỷ thì ngừng theo dõi. */
  constructor() {
    afterNextRender(() => {
      const refresh = (): void => {
        const next = readPalette(this.host.nativeElement);
        const prev = this.palette();
        if (!prev || JSON.stringify(prev) !== JSON.stringify(next)) this.palette.set(next);
      };
      refresh();

      // Đổi skin / theme: lớp hoặc biến CSS đổi ở `<html>` · `<body>` · `#app` ⇒ đọc lại (gộp theo khung hình, chỉ cập nhật khi màu thật sự đổi).
      let frame = 0;
      const schedule = (): void => {
        cancelAnimationFrame(frame);
        frame = requestAnimationFrame(refresh);
      };
      const observer = new MutationObserver(schedule);
      const roots = new Set<HTMLElement>([document.documentElement, document.body]);
      const app = document.getElementById('app');
      if (app) roots.add(app);
      for (const el of roots) observer.observe(el, { attributes: true, attributeFilter: ['class', 'style', 'data-theme', 'data-skin'] });
      const scheme = window.matchMedia('(prefers-color-scheme: dark)');
      scheme.addEventListener('change', schedule);
      this.destroyRef.onDestroy(() => {
        observer.disconnect();
        scheme.removeEventListener('change', schedule);
        cancelAnimationFrame(frame);
      });
    });
  }

  /** Biểu đồ vừa dựng, chưa vẽ lần nào: vẽ ngoài vùng theo dõi của Angular, nạp lại thì thay số tại chỗ (`drawQuietly`). */
  protected onChartInit(chart: echarts.ECharts): void { drawQuietly(chart, (draw) => this.zone.runOutsideAngular(draw)); }

  /** Chữ dịch, phụ thuộc ngôn ngữ (đọc `fmt()` để `computed` theo dõi). */
  protected t(key: string, params?: Record<string, unknown>): string {
    this.fmt();
    return this.translate.instant(key, params);
  }
}
