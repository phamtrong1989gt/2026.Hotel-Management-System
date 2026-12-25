// report.model.ts — hình DTO DỰ KIẾN của quản lý báo cáo (đợt 3; `report-platform.md` mục 9.2). Không import gì của phần mềm: chuyển nguyên sang module lõi.

/** Kiểu ô lọc sinh từ định nghĩa tham số. */
export type ReportParamType = 'date' | 'date-range' | 'number' | 'text' | 'select' | 'checkbox';

/** Nguồn báo cáo ở đợt 3: hệ thống (đi theo bản phát hành) hoặc bản sao (tạo trên màn quản lý). */
export type ReportSource = 'system' | 'copy';

export type ReportValue = string | number | boolean | null;

export interface ReportOption {
  id: number;
  name: string;
}

export interface ReportParam {
  /** Tên tham số; khoảng ngày sinh hai ô `<name>From` / `<name>To`. */
  name: string;
  /** Nhãn do bộ dữ liệu khai (đến từ CSDL, không phải khoá i18n). */
  label: string;
  type: ReportParamType;
  required: boolean;
  /** Mặc định: ngày nhận `'today'` · `'month-start'` · `'yyyy-MM-dd'`; khoảng ngày nhận `'month-to-date'`. */
  defaultValue?: ReportValue;
  options?: ReportOption[];
}

export interface ReportDataset {
  code: string;
  name: string;
  params: ReportParam[];
}

export interface ReportCategory {
  id: number;
  name: string;
  order: number;
  active: boolean;
}

export interface ReportItem {
  id: number;
  code: string;
  name: string;
  description: string;
  categoryId: number;
  source: ReportSource;
  datasetCode: string;
  /** Mã báo cáo được sao chép (chỉ bản sao). */
  copiedFrom?: string;
  /** Tham số đặt sẵn, khoá theo tên ô (khoảng ngày: `<name>From`, `<name>To`), ngày là `yyyy-MM-dd`. */
  preset?: Record<string, ReportValue>;
  active: boolean;
  order: number;
}

export interface ReportRole {
  code: string;
  name: string;
}
