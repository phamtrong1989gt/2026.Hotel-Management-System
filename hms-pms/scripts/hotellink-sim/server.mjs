// scripts/hotellink-sim/server.mjs — máy chủ Hotel Link GIẢ LẬP cho máy dev (MOD-16, A-255): đủ sáu lệnh PMS dùng, dữ liệu nằm trong bộ nhớ, tắt là mất.
// Chỉ nghe ở 127.0.0.1. Không nối ra ngoài, trừ lệnh /sim/webhook gọi về API PMS trên CHÍNH máy này. Cách dùng: README.md cạnh tệp.
import http from 'node:http';
import { randomBytes } from 'node:crypto';
import { pathToFileURL } from 'node:url';

export const DEFAULTS = { port: 5790, user: 'sim', password: 'sim', hotelId: 'SIM-HOTEL', key: 'SIM-KEY', gapSeconds: 3, maxDays: 10, tokenSeconds: 3600 };
const ROOMS = [
  { RoomId: 'SIM-STD', RoomCode: 'STD', Name: 'Standard Double' },
  { RoomId: 'SIM-SUP', RoomCode: 'SUP', Name: 'Superior Twin' },
  { RoomId: 'SIM-DLX', RoomCode: 'DLX', Name: 'Deluxe City View' },
  { RoomId: 'SIM-FAM', RoomCode: 'FAM', Name: 'Family Suite' },
];
const DAY = 86400000;
const isDate = (v) => typeof v === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(v) && !Number.isNaN(Date.parse(v));
const addDays = (d, n) => new Date(Date.parse(d) + n * DAY).toISOString().slice(0, 10);
const days = (from, to) => { const o = []; for (let d = from; d <= to; d = addDays(d, 1)) o.push(d); return o; };
/** Ngày giờ Việt Nam, cùng cách Hotel Link ghi giờ. */
const nowVn = () => new Date(Date.now() + 7 * 3600000).toISOString().slice(0, 19);
const isLoopback = (url) => { try { return ['localhost', '127.0.0.1', '[::1]'].includes(new URL(url).hostname); } catch { return false; } };

export function createSim(options = {}) {
  const cfg = { ...DEFAULTS, ...options };
  let state;
  const reset = () => { state = { tokens: new Map(), rooms: ROOMS.map((r) => ({ ...r })), stock: new Map(), orders: new Map(), acks: [], calls: [], faults: [], lastCall: 0, seq: 1000 }; };
  reset();

  const ok = (data) => ({ status: 200, body: { result: true, data, message: '', error: 0, trace_id: randomBytes(6).toString('hex') } });
  const no = (message, error = 1, status = 200) => ({ status, body: { result: false, data: null, message, error, trace_id: randomBytes(6).toString('hex') } });

  function buildOrder(id, input, type, previous) {
    const o = { ...(previous?.input ?? {}), ...input };
    if (!isDate(o.checkIn) || !isDate(o.checkOut) || o.checkOut <= o.checkIn) throw new Error('checkIn / checkOut phải là yyyy-MM-dd và ngày trả sau ngày nhận');
    const nights = days(o.checkIn, addDays(o.checkOut, -1));
    const lines = (o.rooms ?? [{ roomId: 'SIM-STD' }]).map((r) => {
      const quantity = r.quantity ?? 1;
      const rate = r.rate ?? 900000;
      return {
        RoomType: state.rooms.find((x) => x.RoomId === r.roomId)?.Name ?? r.roomId, RoomId: r.roomId, RoomCode: state.rooms.find((x) => x.RoomId === r.roomId)?.RoomCode ?? r.roomId,
        RatePlanId: null, RatePlanCode: null, Quantity: quantity, ExtraAdults: 0, ExtraChildren: 0, Adults: r.adults ?? 2, Children: r.children ?? 0, Infants: 0,
        Amount: rate * nights.length * quantity, BookingItemStatus: type === 'Cancelled' ? 'Cancelled' : 'Confirmed',
        // Giá là chuỗi có hai số lẻ, để thử đường đọc dung thứ của PMS.
        RoomRate: { RatePerNights: nights.filter((d) => !(r.missingNights ?? []).includes(d)).map((d) => ({ Date: d, Rate: rate.toFixed(2) })) },
      };
    });
    const [first, ...rest] = (o.guest ?? 'Khách Giả Lập').split(' ').reverse();
    const row = {
      NotificationType: o.notificationType ?? type, BookingId: id, ExtBookingRef: o.otaRef ?? `OTA-${id}`, BookingSource: { ID: 1, Name: o.source ?? 'Booking.com', Action: '' }, BookingSourceCode: o.source ?? 'Booking.com',
      BookingDate: previous?.row.BookingDate ?? nowVn(), BookingStatus: type === 'Cancelled' ? 'Cancelled' : 'Confirmed',
      Guests: { Title: '', FirstName: first, LastName: rest.reverse().join(' '), Email: o.email ?? 'khach@example.com', Phone: o.phone ?? '0900000000', Address: '', City: '', State: '', Country: 'Viet Nam', PostalCode: '', CountryCode: o.country ?? 'VN' },
      Rooms: lines, CurrencyISO: o.currency ?? 'VND', CheckIn: o.checkIn, CheckOut: o.checkOut, Deposit: o.deposit ?? 0, TaxFee: o.taxFee ?? 0, TaxFeeOnArrival: 0, Discount: String(o.discount ?? 0),
      Amount: lines.reduce((s, l) => s + l.Amount, 0), PayAtHotel: o.payAtHotel ?? 0, ConfirmIds: null, PaymentFee: 0, BookingExtras: o.extras ?? [], Comments: o.note ?? '',
    };
    return { input: o, row, modified: nowVn().slice(0, 10) };
  }

  /** Phòng bán được trên kênh đổi theo đơn: Hotel Link tự trừ khi có khách đặt, cộng lại khi huỷ. */
  function moveStock(row, sign) {
    for (const l of row.Rooms) for (const n of days(row.CheckIn, addDays(row.CheckOut, -1))) {
      const k = `${l.RoomId}|${n}`;
      if (state.stock.has(k)) state.stock.set(k, Math.max(0, state.stock.get(k) + sign * l.Quantity));
    }
  }

  const external = {
    'pms/getrateplans': () => ok({ Rooms: state.rooms }),
    'pms/getbookings': (b) => {
      if (!isDate(b.StartDate) || !isDate(b.EndDate)) return no('StartDate / EndDate không hợp lệ');
      const pick = { LastModifiedDate: (o) => o.modified, BookingDate: (o) => o.row.BookingDate.slice(0, 10), CheckIn: (o) => o.row.CheckIn, CheckOut: (o) => o.row.CheckOut }[b.DateFilter];
      if (!pick) return no('DateFilter không hợp lệ');
      return ok({ Bookings: [...state.orders.values()].filter((o) => pick(o) >= b.StartDate && pick(o) <= b.EndDate).map((o) => o.row) });
    },
    'pms/readnotification': (b) => {
      const ids = b.Bookings ?? [];
      if (ids.length !== 1 || !state.orders.has(String(ids[0]))) return no('Booking không tồn tại');
      state.acks.push({ id: String(ids[0]), at: nowVn() });
      return ok(true);
    },
    'pms/getinventory': (b) => {
      const bad = badRange(b.DateRange);
      if (bad) return bad;
      const want = b.Rooms ?? state.rooms.map((r) => r.RoomId);
      return ok({ Inventories: state.rooms.filter((r) => want.includes(r.RoomId)).map((r) => ({
        RoomId: r.RoomId, RoomCode: r.RoomCode,
        Availabilities: days(b.DateRange.From, b.DateRange.To).filter((d) => state.stock.has(`${r.RoomId}|${d}`)).map((d) => ({ DateRange: { From: d, To: d }, Quantity: state.stock.get(`${r.RoomId}|${d}`), ReleasePeriod: '0', Action: 'Set' })),
      })) });
    },
    'pms/saveinventory': (b) => {
      for (const i of b.Inventories ?? []) {
        if (!state.rooms.some((r) => r.RoomId === i.RoomId)) return no(`RoomId ${i.RoomId} không tồn tại`);
        for (const a of i.Availabilities ?? []) {
          const bad = badRange(a.DateRange);
          if (bad) return bad;
          if (a.Action !== 'Set' || !Number.isInteger(Number(a.Quantity)) || Number(a.Quantity) < 0) return no('Quantity / Action không hợp lệ');
        }
      }
      if (!(b.Inventories ?? []).length) return no('Inventories trống');
      for (const i of b.Inventories) for (const a of i.Availabilities) for (const d of days(a.DateRange.From, a.DateRange.To)) state.stock.set(`${i.RoomId}|${d}`, Number(a.Quantity));
      return ok(true);
    },
  };
  const badRange = (r) => {
    if (!isDate(r?.From) || !isDate(r?.To) || r.To < r.From) return no('DateRange không hợp lệ');
    return days(r.From, r.To).length > cfg.maxDays ? no(`Khoảng ngày vượt ${cfg.maxDays} ngày`) : null;
  };

  function callExternal(path, headers, body) {
    const auth = headers.authorization ?? '';
    const fault = state.faults.find((f) => f.count > 0 && (!f.path || path.toLowerCase().includes(f.path.toLowerCase())));
    if (fault) {
      fault.count -= 1;
      if (fault.kind === 'timeout') return { hang: true };
      if (fault.kind === 'broken') return { status: 200, raw: '<html>oops' };
      if (fault.kind === 'result-false') return no(fault.message ?? 'Lỗi do bản giả lập tạo ra');
      return { status: Number(fault.kind) || 500, body: { message: 'Lỗi do bản giả lập tạo ra' } };
    }
    if (path.toLowerCase() === 'oauth/token') {
      if (auth !== `Basic ${Buffer.from(`${cfg.user}:${cfg.password}`).toString('base64')}`) return { status: 401, body: { result: false, message: 'Unauthorized', error: 401 } };
      const token = randomBytes(24).toString('hex');
      state.tokens.set(token, Date.now() + cfg.tokenSeconds * 1000);
      return ok({ Access_token: token, Expires_in: cfg.tokenSeconds, Token_type: 'Bearer', Scope: '' });
    }
    if ((state.tokens.get(auth.replace(/^Bearer /, '')) ?? 0) < Date.now()) return { status: 401, body: { result: false, message: 'Token expired', error: 401 } };
    if (body.Credential?.HotelId !== cfg.hotelId || body.Credential?.HotelAuthenticationChannelKey !== cfg.key) return no('Hotel authentication failed', 403);
    const handler = external[path.toLowerCase()];
    if (!handler) return { status: 404, body: { message: 'Not found' } };
    // Trừ 150 ms sai số đồng hồ, để bên gọi giữ đúng nhịp không bị chặn oan.
    if (Date.now() - state.lastCall < cfg.gapSeconds * 1000 - 150) return { status: 429, body: { message: 'Too many requests' } };
    state.lastCall = Date.now();
    return handler(body);
  }

  const control = {
    'GET state': () => ({ rooms: state.rooms, orders: [...state.orders.values()].map((o) => o.row), acks: state.acks, calls: state.calls.slice(-200),
      stock: [...state.stock].map(([k, q]) => ({ roomId: k.split('|')[0], date: k.split('|')[1], quantity: q })) }),
    'POST reset': () => { reset(); return { ok: true }; },
    'POST rooms': (b) => { state.rooms = b.rooms; return { rooms: state.rooms }; },
    'POST order': (b) => {
      const id = String(b.id ?? ++state.seq);
      if (state.orders.has(id)) throw new Error(`Đơn ${id} đã có, dùng /sim/modify`);
      const o = buildOrder(id, b, 'New'); state.orders.set(id, o); moveStock(o.row, -1);
      return o.row;
    },
    'POST modify': (b) => {
      const old = state.orders.get(String(b.id)); if (!old) throw new Error(`Không có đơn ${b.id}`);
      const o = buildOrder(String(b.id), b, 'Modified', old); moveStock(old.row, 1); state.orders.set(String(b.id), o); moveStock(o.row, -1);
      return o.row;
    },
    'POST cancel': (b) => {
      const old = state.orders.get(String(b.id)); if (!old) throw new Error(`Không có đơn ${b.id}`);
      const o = buildOrder(String(b.id), {}, 'Cancelled', old); if (old.row.BookingStatus !== 'Cancelled') moveStock(old.row, 1); state.orders.set(String(b.id), o);
      return o.row;
    },
    'POST stock': (b) => { for (const d of days(b.from, b.to)) { if (b.quantity === null) state.stock.delete(`${b.roomId}|${d}`); else state.stock.set(`${b.roomId}|${d}`, b.quantity); } return { ok: true }; },
    'POST fault': (b) => { state.faults.push({ kind: String(b.kind), path: b.path, count: b.count ?? 1, message: b.message }); return { faults: state.faults }; },
    'POST expire-tokens': () => { state.tokens.clear(); return { ok: true }; },
    'POST webhook': async (b) => {
      if (!isLoopback(b.url)) throw new Error('Chỉ gọi webhook về chính máy này');
      const r = await fetch(b.url, { method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify(b.body ?? { event: 'booking' }) });
      return { status: r.status, body: await r.text() };
    },
  };

  const server = http.createServer(async (req, res) => {
    const send = (status, body) => { res.writeHead(status, { 'content-type': 'application/json; charset=utf-8' }); res.end(typeof body === 'string' ? body : JSON.stringify(body)); };
    try {
      const path = new URL(req.url, 'http://localhost').pathname;
      let raw = ''; for await (const c of req) raw += c;
      const body = raw ? JSON.parse(raw) : {};
      if (path.startsWith('/sim/')) {
        const fn = control[`${req.method} ${path.slice(5)}`];
        return fn ? send(200, await fn(body)) : send(404, { error: 'Không có lệnh này, xem README.md' });
      }
      const name = path.replace(/^\/v2\/external\//, '');
      if (name === path || req.method !== 'POST') return send(404, { message: 'Not found' });
      const r = callExternal(name, req.headers, body);
      // Không giữ khoá, mã thông báo trong lịch sử gọi.
      const { Credential, Lang, ...payload } = body;
      state.calls.push({ at: nowVn(), path: name, status: r.status ?? 0, result: r.body?.result ?? null, message: r.body?.message || undefined, payload });
      if (r.hang) return undefined;
      return send(r.status, r.raw ?? r.body);
    } catch (e) { return send(400, { error: e.message }); }
  });
  return { server, cfg, listen: () => new Promise((ok2, fail) => { server.once('error', fail); server.listen(cfg.port, '127.0.0.1', () => ok2(server.address().port)); }), close: () => new Promise((r) => { server.closeAllConnections(); server.close(r); }) };
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const arg = (n, d) => { const i = process.argv.indexOf(`--${n}`); return i > 0 ? process.argv[i + 1] : d; };
  const sim = createSim({ port: Number(arg('port', DEFAULTS.port)), gapSeconds: Number(arg('gap', DEFAULTS.gapSeconds)) });
  const port = await sim.listen();
  console.log(`Hotel Link giả lập: http://127.0.0.1:${port}/v2/external/ · khách sạn ${sim.cfg.hotelId} · điều khiển /sim/* (README.md). Ctrl+C để tắt.`);
}
