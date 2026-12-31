// Chạy: node --test scripts/hotellink-sim/server.test.mjs
import test from 'node:test';
import assert from 'node:assert/strict';
import { createSim } from './server.mjs';

const CRED = { HotelId: 'SIM-HOTEL', HotelAuthenticationChannelKey: 'SIM-KEY' };
async function start(t, options = {}) {
  const sim = createSim({ port: 0, gapSeconds: 0, ...options });
  const base = `http://127.0.0.1:${await sim.listen()}`;
  t.after(() => sim.close());
  const post = async (path, body = {}, headers = {}) => { const r = await fetch(`${base}${path}`, { method: 'POST', headers: { 'content-type': 'application/json', ...headers }, body: JSON.stringify(body) }); const s = await r.text(); let json = null; try { json = JSON.parse(s); } catch { /* thân hỏng cố ý */ } return { status: r.status, json }; };
  const login = async () => (await post('/v2/external/oAuth/token', {}, { authorization: `Basic ${Buffer.from('sim:sim').toString('base64')}` })).json.data.Access_token;
  const token = await login();
  const call = (name, body = {}, tk = token) => post(`/v2/external/${name}`, { Credential: CRED, Lang: 'vi', ...body }, { authorization: `Bearer ${tk}` });
  return { base, post, call, login, state: async () => (await fetch(`${base}/sim/state`)).json() };
}

test('sai mật khẩu, sai khoá khách sạn, mã thông báo hết hạn đều bị từ chối', async (t) => {
  const s = await start(t);
  assert.equal((await s.post('/v2/external/oAuth/token', {}, { authorization: 'Basic c2FpOnNhaQ==' })).status, 401);
  assert.equal((await s.call('pms/getRatePlans', { Credential: { ...CRED, HotelAuthenticationChannelKey: 'sai' } })).json.result, false);
  await s.post('/sim/expire-tokens');
  assert.equal((await s.call('pms/getRatePlans')).status, 401);
  assert.equal((await s.call('pms/getRatePlans', {}, await s.login())).json.data.Rooms.length, 4);
});

test('số phòng: ngày chưa đặt thì vắng mặt, lưu rồi đọc lại đúng, quá 10 ngày thì từ chối', async (t) => {
  const s = await start(t);
  const read = async () => (await s.call('pms/getInventory', { Rooms: ['SIM-STD'], DateRange: { From: '2027-01-01', To: '2027-01-05' } })).json.data.Inventories[0].Availabilities;
  assert.deepEqual(await read(), []);
  await s.call('pms/saveInventory', { Inventories: [{ RoomId: 'SIM-STD', Availabilities: [{ DateRange: { From: '2027-01-02', To: '2027-01-03' }, Quantity: 4, ReleasePeriod: '0', Action: 'Set' }] }] });
  assert.deepEqual((await read()).map((x) => [x.DateRange.From, x.Quantity]), [['2027-01-02', 4], ['2027-01-03', 4]]);
  assert.equal((await s.call('pms/getInventory', { Rooms: null, DateRange: { From: '2027-01-01', To: '2027-01-31' } })).json.result, false);
});

test('đơn mới trừ phòng, sửa đổi ngày, huỷ trả phòng; danh sách trả bản mới nhất', async (t) => {
  const s = await start(t);
  await s.post('/sim/stock', { roomId: 'SIM-STD', from: '2027-01-01', to: '2027-01-05', quantity: 5 });
  const at = async (d) => (await s.state()).stock.find((x) => x.roomId === 'SIM-STD' && x.date === d).quantity;
  await s.post('/sim/order', { id: 'A1', checkIn: '2027-01-01', checkOut: '2027-01-03', rooms: [{ roomId: 'SIM-STD', quantity: 2 }] });
  assert.deepEqual([await at('2027-01-01'), await at('2027-01-03')], [3, 5]);
  await s.post('/sim/modify', { id: 'A1', checkIn: '2027-01-03', checkOut: '2027-01-04' });
  assert.deepEqual([await at('2027-01-01'), await at('2027-01-03')], [5, 3]);
  await s.post('/sim/cancel', { id: 'A1' });
  assert.equal(await at('2027-01-03'), 5);
  const list = (await s.call('pms/getBookings', { StartDate: '2027-01-01', EndDate: '2027-01-31', DateFilter: 'CheckOut' })).json.data.Bookings;
  assert.deepEqual(list.map((x) => [x.BookingId, x.NotificationType]), [['A1', 'Cancelled']]);
});

test('báo đã nhận từng đơn một', async (t) => {
  const s = await start(t);
  await s.post('/sim/order', { id: 'A1', checkIn: '2027-01-01', checkOut: '2027-01-02' });
  assert.equal((await s.call('pms/readNotification', { Bookings: ['A1'] })).json.result, true);
  assert.equal((await s.call('pms/readNotification', { Bookings: ['A1', 'A2'] })).json.result, false);
  assert.deepEqual((await s.state()).acks.map((x) => x.id), ['A1']);
});

test('gọi dồn quá nhanh thì 429; lỗi cài sẵn chỉ xảy ra đúng số lần; lịch sử gọi không giữ khoá', async (t) => {
  const s = await start(t, { gapSeconds: 1 });
  assert.equal((await s.call('pms/getRatePlans')).status, 200);
  assert.equal((await s.call('pms/getRatePlans')).status, 429);
  const f = await start(t);
  await f.post('/sim/fault', { kind: 503, path: 'getRatePlans' });
  assert.equal((await f.call('pms/getRatePlans')).status, 503);
  assert.equal((await f.call('pms/getRatePlans')).status, 200);
  assert.ok(!JSON.stringify(await f.state()).includes('SIM-KEY'));
});

test('webhook chỉ gọi về chính máy này', async (t) => {
  const s = await start(t);
  assert.equal((await s.post('/sim/webhook', { url: 'https://example.com/x' })).status, 400);
});
