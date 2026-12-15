// tax-lookup-source.sample-data.ts — DỮ LIỆU GIẢ của bản mẫu «Nguồn tra cứu mã số thuế» (EInvoice decisions #41). Không gọi mạng: `fakeCall` trả sẵn hai dạng kết quả khác nhau để thấy việc ánh xạ.
import { SAMPLE_COMPANIES } from '../e-invoice-list/e-invoice-list.sample-data';

export interface LookupHeader {
  name: string;
  value: string;
  /** Khoá đã lưu ở máy chủ: không bao giờ trả lại giá trị. */
  stored: boolean;
}

export interface LookupSource {
  id: number;
  order: number;
  name: string;
  active: boolean;
  method: 'GET' | 'POST';
  url: string;
  body: string;
  timeoutSeconds: number;
  headers: LookupHeader[];
  successPath: string;
  successValue: string;
  mapName: string;
  mapAddress: string;
  mapStatus: string;
  mapEmail: string;
  lastTest: { ok: boolean; at: string } | null;
}

export const LOOKUP_CASES = ['default', 'empty', 'add', 'edit', 'tested'] as const;
export type LookupCase = (typeof LOOKUP_CASES)[number];
export const lookupCaseOf = (raw: string | null): LookupCase => (LOOKUP_CASES.includes(raw as LookupCase) ? (raw as LookupCase) : 'default');

export function sampleSources(): LookupSource[] {
  return [
    {
      id: 1, order: 1, name: 'Nguồn miễn phí (ví dụ)', active: true, method: 'GET', url: 'https://api.vidu-tracuu.vn/business/{mst}', body: '', timeoutSeconds: 10, headers: [],
      successPath: 'code', successValue: '00', mapName: 'data.name', mapAddress: 'data.address', mapStatus: 'data.status', mapEmail: '', lastTest: { ok: true, at: '15/12/2026 08:30' },
    },
    {
      id: 2, order: 2, name: 'Nguồn trả phí dự phòng (ví dụ)', active: false, method: 'POST', url: 'https://mst.vidu-doanhnghiep.vn/v1/search', body: '{"taxNo":"{mst}"}', timeoutSeconds: 15,
      headers: [{ name: 'x-api-key', value: '', stored: true }], successPath: 'success', successValue: 'true', mapName: 'result.company.fullName', mapAddress: 'result.company.headOffice',
      mapStatus: 'result.company.state', mapEmail: 'result.company.email', lastTest: { ok: false, at: '10/12/2026 16:05' },
    },
  ];
}

export interface LookupReply {
  ok: boolean;
  status: number;
  body: unknown;
}

/** Thay cho việc máy chủ gọi nguồn: nguồn thứ hai đòi khoá và trả dạng khác nguồn thứ nhất. */
export function fakeCall(url: string, headers: readonly LookupHeader[], code: string): LookupReply {
  const needsKey = url.includes('vidu-doanhnghiep');
  if (needsKey && !headers.some((h) => h.name.trim() && (h.stored || h.value.trim()))) return { ok: false, status: 401, body: { success: false, message: 'Sai hoặc thiếu khoá API' } };
  const company = SAMPLE_COMPANIES[code];
  if (needsKey) {
    const body = company ? { success: true, result: { company: { fullName: company.name, headOffice: company.address, state: 'Đang hoạt động', email: 'ketoan@vidu.vn' } } } : { success: false, message: 'Không có dữ liệu' };
    return { ok: true, status: 200, body };
  }
  const body = company ? { code: '00', desc: 'Thành công', data: { id: code, name: company.name, address: company.address, status: 'Đang hoạt động' } } : { code: '51', desc: 'Không tìm thấy', data: null };
  return { ok: true, status: 200, body };
}

/** Kết quả JSON ⇒ danh sách «đường dẫn → giá trị» của các trường lá. */
export function responsePaths(body: unknown, prefix = ''): { path: string; value: string }[] {
  if (body === null || typeof body !== 'object') return prefix ? [{ path: prefix, value: String(body) }] : [];
  return Object.entries(body).flatMap(([key, value]) => responsePaths(value, prefix ? `${prefix}.${key}` : key));
}
