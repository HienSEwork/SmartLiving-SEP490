import assert from "node:assert/strict";
import { after, test } from "node:test";
import { build } from "esbuild";
import { mkdtemp, readFile, rm, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { createRequire } from "node:module";
import { fileURLToPath } from "node:url";

const root = fileURLToPath(new URL("../", import.meta.url));
const temporary = await mkdtemp(join(tmpdir(), "smartliving-service-location-"));
after(() => rm(temporary, { recursive: true, force: true }));
const bundle = await build({
  stdin: { contents: `
    import React from "react";
    import {renderToStaticMarkup} from "react-dom/server";
    import {ServiceLocationPicker} from "./src/features/serviceprovider/presentation/widgets/ServiceLocationPicker";
    import {BusinessLocationPicker} from "./src/features/serviceprovider/presentation/widgets/BusinessLocationPicker";
    export {serviceLocationPayload} from "./src/features/serviceprovider/presentation/widgets/ServiceLocationPicker";
    export {createLocalServiceApi} from "./src/features/serviceprovider/data/localServiceApi";
    export {placeProviderPin} from "./src/features/serviceprovider/domain/providerLocation";
    export function render(props) { return renderToStaticMarkup(React.createElement(ServiceLocationPicker, props)); }
    export function renderBusiness(props) { return renderToStaticMarkup(React.createElement(BusinessLocationPicker, props)); }
  `, resolveDir: root, loader: "tsx" },
  bundle: true, platform: "node", format: "cjs", jsx: "automatic", write: false,
  define: { "import.meta.env": "{}", "process.env.NODE_ENV": '"production"' },
  plugins: [{ name: "leaflet-ssr", setup(builder) {
    builder.onResolve({ filter: /^leaflet(?:\/dist\/leaflet\.css)?$/ }, () => ({ path: "leaflet", namespace: "fixture" }));
    builder.onLoad({ filter: /.*/, namespace: "fixture" }, () => ({ contents: "module.exports = {};" }));
  } }],
});
const path = join(temporary, "location.cjs");
await writeFile(path, bundle.outputFiles[0].contents);
const { render, renderBusiness, serviceLocationPayload, createLocalServiceApi, placeProviderPin } = createRequire(import.meta.url)(path);
const empty = { address: "", latitude: "", longitude: "" };
const props = { value: empty, useStation: true, station: { latitude: 10.0305, longitude: 105.7679 }, onChange() {}, onModeChange() {}, search: async () => [] };

test("create/edit form replaces the legacy coordinate entry with the service map picker", async () => {
  const page = await readFile(join(root, "src/features/serviceprovider/presentation/pages/LocalServiceManagementPage.tsx"), "utf8");
  assert.doesNotMatch(page, /Vĩ độ|Kinh độ|Để trống cả hai tọa độ/);
  assert.match(page, /<ServiceLocationPicker/);
  assert.match(page, /serviceLocationPayload\(/);
  assert.match(page, /setUseStation\(!service \|\| \(service.latitude === null && service.longitude === null\)\)/);
});

test("provider inheritance previews a read-only map without manual coordinates", () => {
  const html = render(props);
  assert.match(html, /Dùng vị trí của cơ sở/);
  assert.match(html, /Chọn vị trí riêng cho dịch vụ/);
  assert.match(html, /Bản đồ vị trí dịch vụ/);
  assert.match(html, /tự cập nhật khi vị trí cơ sở thay đổi/);
  assert.doesNotMatch(html, /10\.0305|105\.7679|type="number"|Dùng vị trí hiện tại/);
});

test("custom location offers lookup, GPS and a map with a required address and no nested form", () => {
  const html = render({ ...props, useStation: false });
  for (const label of ["Tìm địa điểm dịch vụ", "Tìm địa điểm", "Dùng vị trí hiện tại", "Bản đồ vị trí dịch vụ", "Bấm bản đồ hoặc kéo ghim"]) assert.ok(html.includes(label));
  assert.doesNotMatch(html, /type="number"|<form|Vĩ độ|Kinh độ/);
  assert.match(html, /name="address" required=""/);
});

test("a provider without a stored location places the service directly; custom/read-only controls respect locking", () => {
  const direct = render({ ...props, station: null });
  assert.match(direct, /service-location-query/); assert.match(direct, /name="address"/); assert.doesNotMatch(direct, /type="radio"/);
  const disabled = render({ ...props, useStation: false, disabled: true });
  assert.match(disabled, /<fieldset disabled=""/);
  assert.match(disabled, /id="service-location-query"[^>]*disabled=""/);
  const readOnly = render({ ...props, useStation: false, readOnly: true, value: { ...empty, latitude: "10", longitude: "105" } });
  assert.doesNotMatch(readOnly, /type="radio"|Dùng vị trí hiện tại|service-location-query/);
});

test("provider payload clears any previous override rather than copying provider coordinates", () => {
  assert.deepEqual(serviceLocationPayload({ ...empty, latitude: "10", longitude: "105" }, true), { address: null, latitude: null, longitude: null });
});

test("map/GPS points keep six-decimal precision and custom mode rejects a missing or invalid pin", () => {
  const placed = { ...empty, address: " 1 Ninh Kiều " };
  const point = placeProviderPin(placed, { latitude: 10.011801234, longitude: 105.758301234 });
  assert.deepEqual(serviceLocationPayload(point, false), { address: "1 Ninh Kiều", latitude: 10.011801, longitude: 105.758301 });
  assert.deepEqual(serviceLocationPayload({ ...placed, latitude: "0", longitude: "0" }, false), { address: "1 Ninh Kiều", latitude: 0, longitude: 0 });
  for (const value of [empty, { ...empty, latitude: "10" }, { ...empty, latitude: "91", longitude: "105" }, { ...empty, latitude: "10", longitude: "181" }, { ...empty, latitude: "NaN", longitude: "105" }]) {
    assert.throws(() => serviceLocationPayload(value, false), error => error.field === "latitude");
  }
  assert.throws(() => serviceLocationPayload({ ...empty, latitude: "10", longitude: "105" }, false), error => error.field === "address");
});

test("create and update retain the Gateway request contract for custom and inherited locations", async () => {
  const calls = [];
  const api = createLocalServiceApi(async (url, options) => {
    calls.push({ url: new URL(url), ...options, body: JSON.parse(options.body) });
    return new Response(JSON.stringify({ success: true, data: { id: "listing-id" } }));
  });
  const draft = { categoryId: "category", name: "Demo", description: null, priceFrom: null, priceTo: null, priceNote: null, openingHours: null, imageUrl: null };
  await api.create({ ...draft, ...serviceLocationPayload({ ...empty, address: "1 Ninh Kiều", latitude: "10.011801", longitude: "105.758301" }, false) });
  await api.update("listing-id", { ...draft, ...serviceLocationPayload(empty, true) });
  assert.equal(calls[0].url.origin, "http://localhost:8088");
  assert.equal(calls[0].url.pathname, "/api/v1/local-services");
  assert.equal(calls[0].method, "POST");
  assert.equal(calls[0].body.latitude, 10.011801);
  assert.equal(calls[0].body.longitude, 105.758301);
  assert.equal(calls[1].url.pathname, "/api/v1/local-services/listing-id");
  assert.equal(calls[1].method, "PUT");
  assert.equal(calls[1].body.latitude, null);
  assert.equal(calls[1].body.longitude, null);
  assert.equal(calls[0].body.address, "1 Ninh Kiều");
  assert.equal(calls[1].body.address, null);
});

test("business profile picker keeps its existing required address and labels", () => {
  const html = renderBusiness({ value: empty, onChange() {}, search: async () => [] });
  assert.match(html, /Tìm vị trí doanh nghiệp/);
  assert.match(html, /name="address" required=""/);
  assert.match(html, /Bản đồ chọn vị trí doanh nghiệp/);
});
