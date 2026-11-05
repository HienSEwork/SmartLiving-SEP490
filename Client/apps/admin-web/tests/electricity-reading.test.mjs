import assert from "node:assert/strict";
import { test } from "node:test";
import { build } from "esbuild";
import { createRequire } from "node:module";
import { fileURLToPath } from "node:url";

const root = fileURLToPath(new URL("../", import.meta.url));
const bundle = await build({ stdin: { contents: `export {createUtilityApi} from "./src/features/utility/data/datasources/utilityApi";
  export {validateElectricity} from "./src/features/utility/domain/entities/utility";`, resolveDir: root },
  bundle: true, platform: "node", format: "cjs", write: false, define: { "import.meta.env": "{}" } });
const module = { exports: {} };
new Function("module", "exports", "require", bundle.outputFiles[0].text)(module, module.exports, createRequire(import.meta.url));
const { createUtilityApi, validateElectricity } = module.exports;

test("records real readings through Gateway and passes server values including zero unchanged", async () => {
  const calls = [];
  const api = createUtilityApi(async (url, options) => {
    calls.push({ url: new URL(url), ...options });
    return new Response(JSON.stringify({ data: { previousIndex: 0, currentIndex: 0, consumption: 0 } }));
  });
  const body = { roomId: "room-1", periodMonth: "2026-11", previousIndex: 0, currentIndex: 0 };
  const result = await api.record(body);
  assert.equal(result.consumption, 0);
  assert.equal(calls[0].url.origin, "http://localhost:8088");
  assert.equal(calls[0].url.pathname, "/api/v1/utility/readings/electricity");
  assert.equal(calls[0].method, "POST");
  assert.deepEqual(JSON.parse(calls[0].body), body);
  await api.update("reading-1", body);
  assert.equal(calls[1].method, "PUT");
});

test("empty history stays empty and server failures do not become demo readings", async () => {
  assert.deepEqual(await createUtilityApi(async () => new Response(JSON.stringify({ data: [] }))).readings(), []);
  await assert.rejects(createUtilityApi(async () => new Response(JSON.stringify({ message: "Chỉ số đã khóa" }), { status: 409 })).record({}), /Chỉ số đã khóa/);
  await assert.rejects(createUtilityApi(async () => { throw new Error("offline"); }).readings(), /Không kết nối được/);
  await assert.rejects(createUtilityApi(async () => new Response("", { status: 503 })).readings(), /Vui lòng thử lại sau/);
  await assert.rejects(createUtilityApi(async () => new Response("invalid")).readings(), /Không tải được dữ liệu/);
});

test("transfer sends independent source and destination indices in a single request", async () => {
  let captured;
  const api = createUtilityApi(async (url, options) => { captured = { url, ...options }; return new Response(JSON.stringify({ data: [] })); });
  const body = { destinationOccupancyId: "stay", sourcePreviousIndex: 100, sourceClosingIndex: 140, destinationStartingIndex: 200 };
  await api.transfer(body);
  assert.match(captured.url, /\/utility\/readings\/electricity\/transfers$/);
  assert.deepEqual(JSON.parse(captured.body), body);
});

test("client rejects invalid index pairs and preserves valid decimal consumption", () => {
  const base = { roomId: "room", periodMonth: "2026-11", previousIndex: 0, currentIndex: 0 };
  assert.equal(validateElectricity(base), null);
  assert.equal(validateElectricity({ ...base, previousIndex: 1.23, currentIndex: 2.34 }), null);
  for (const pair of [{ previousIndex: -1, currentIndex: 1 }, { previousIndex: 2, currentIndex: 1 }, { currentIndex: Infinity }, { currentIndex: 1.234 }])
    assert.ok(validateElectricity({ ...base, ...pair }));
  assert.ok(validateElectricity({ ...base, periodMonth: "2026-13" }));
});
