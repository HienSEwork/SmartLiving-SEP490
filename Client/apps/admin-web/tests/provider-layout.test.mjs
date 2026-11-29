import assert from "node:assert/strict";
import { after, test } from "node:test";
import { build } from "esbuild";
import { mkdtemp, readFile, rm, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import { dirname, join, resolve } from "node:path";
import { createRequire } from "node:module";
import { fileURLToPath } from "node:url";

// Exercise the real App routes, role guard, Sidebar and feature page shells.
// Session is a fixture; the Leaflet DOM widget is tested in-browser rather than server-rendered.
// These tests perform no API or DB writes.
const appRoot = fileURLToPath(new URL("../", import.meta.url));
const temporary = await mkdtemp(join(tmpdir(), "smartliving-provider-layout-"));
after(async () => {
  if (!resolve(temporary).startsWith(resolve(tmpdir()) + "/") && !resolve(temporary).startsWith(resolve(tmpdir()) + "\\")) {
    throw new Error("Unexpected test output directory");
  }
  await rm(temporary, { recursive: true, force: true });
});
const sessionFixture = `
let role = null;
export function setTestRole(value) { role = value; }
export function AuthProvider({children}) { return children; }
export function errorMessage(error) { return String(error); }
export function useAuth() {
  return {
    status: role ? "authenticated" : "anonymous",
    user: role ? {id: "test-user", email: "layout@example.test", displayName: "Layout test", role, status: "ACTIVE"} : null,
    authFetch: async () => { throw new Error("Layout tests must not request the API"); },
    logout: async () => {}, applySession: () => {}
  };
}`;
const result = await build({
  stdin: {
    contents: `
      import React from "react";
      import {renderToString} from "react-dom/server";
      import {MemoryRouter} from "react-router-dom";
      import {App} from "./src/app/App";
      import {AccountMenuForTest} from "./src/app/Topbar";
      import {navForRole} from "./src/app/navigation";
      import {setTestRole} from "layout-test-session";
      export function render(role, path) {
        setTestRole(role);
        return renderToString(React.createElement(MemoryRouter, {initialEntries: [path]}, React.createElement(App)));
      }
      // SSR replays a render-phase state update, allowing the actual toggle and menu to run without a DOM.
      function OpenAccountMenu() {
        const menu = AccountMenuForTest();
        const toggle = React.Children.toArray(menu.props.children).find(child =>
          React.isValidElement(child) && child.type === "button" && child.props["aria-haspopup"] === "menu");
        if (!toggle) throw new Error("Missing account menu toggle");
        if (!toggle.props["aria-expanded"]) toggle.props.onClick();
        return menu;
      }
      export function openAccountMenu(role) {
        setTestRole(role);
        return renderToString(React.createElement(MemoryRouter, {}, React.createElement(OpenAccountMenu)));
      }
      export {navForRole};
      export {discoveryApi} from "./src/features/discovery/data/discoveryApi";
      export {createBusinessProfileApi} from "./src/features/serviceprovider/data/businessProfileApi";
      export {placeProviderPin, providerPoint, changeProviderAddress} from "./src/features/serviceprovider/domain/providerLocation";
      import {BusinessLocationPicker} from "./src/features/serviceprovider/presentation/widgets/BusinessLocationPicker";
      export function renderLocation(value, options = {}) {
        return renderToString(React.createElement(BusinessLocationPicker, {value, onChange: () => {}, search: async () => [], ...options}));
      }
    `,
    resolveDir: appRoot,
    loader: "tsx",
  },
  bundle: true, platform: "node", format: "cjs", write: false, jsx: "automatic",
  define: { "import.meta.env": "{}", "process.env.NODE_ENV": '"production"' },
  plugins: [{
    name: "fixture-session",
    setup(builder) {
      // Expose the private component only inside the temporary test bundle.
      builder.onLoad({ filter: /[\\/]app[\\/]Topbar\.tsx$/ }, async args => ({
        contents: (await readFile(args.path, "utf8")) + "\nexport { AccountMenu as AccountMenuForTest };",
        loader: "tsx", resolveDir: dirname(args.path),
      }));
      builder.onResolve({ filter: /(?:^layout-test-session$|(?:^|\/)AuthProvider$)/ }, () => ({ path: "session", namespace: "fixture" }));
      builder.onResolve({ filter: /\/widgets\/DiscoveryMap$/ }, () => ({ path: "map", namespace: "fixture" }));
      // Map effects need a browser. Render the real picker controls in SSR without initializing Leaflet.
      builder.onResolve({ filter: /^leaflet(?:\/dist\/leaflet\.css)?$/ }, () => ({ path: "leaflet", namespace: "fixture" }));
      builder.onLoad({ filter: /.*/, namespace: "fixture" }, args => ({ contents: args.path === "leaflet" ? "module.exports = {};" : args.path === "map" ? "export function DiscoveryMap() { return null; }" : sessionFixture, loader: "js" }));
    },
  }],
});
const bundlePath = join(temporary, "layout.cjs");
await writeFile(bundlePath, result.outputFiles[0].contents);
const { render, openAccountMenu, navForRole, discoveryApi, createBusinessProfileApi, renderLocation, placeProviderPin, providerPoint, changeProviderAddress } = createRequire(import.meta.url)(bundlePath);

function portalSidebar(html) {
  const nav = html.match(/<nav\b[^>]*aria-label="Điều hướng chính"[^>]*>([\s\S]*?)<\/nav>/);
  assert.ok(nav, "Expected the shared navigation landmark");
  return nav[1];
}

function assertActivePage(role, path, heading) {
  const html = render(role, path);
  const sidebar = portalSidebar(html);
  assert.equal((html.match(/<main\b/g) ?? []).length, 1, "Expected one portal workspace");
  assert.match(html, new RegExp(`<h1[^>]*>${heading}</h1>`));
  const activeLinks = [...sidebar.matchAll(/<a\b[^>]*aria-current="page"[^>]*>/g)];
  assert.equal(activeLinks.length, 1, "Expected exactly one active sidebar entry");
  assert.ok(activeLinks[0][0].includes(`href="${path}"`));
  assert.ok(!sidebar.includes("Đăng xuất"), "The account menu owns the logout action");
  assert.match(html, /<button[^>]*aria-expanded="false"[^>]*aria-haspopup="menu"[^>]*aria-label="Tài khoản"/);
  return sidebar;
}

for (const [role, path, heading] of [
  ["ADMIN", "/providers", "Trạm dịch vụ"],
  ["ADMIN", "/local-services", "Dịch vụ địa phương"],
  ["PROVIDER", "/provider-profile", "Hồ sơ trạm dịch vụ"],
  ["PROVIDER", "/local-services", "Dịch vụ của trạm"],
]) {
  test(`${role} ${path} retains the shared sidebar and active menu`, () => {
    assertActivePage(role, path, heading);
  });
}

test("provider navigation separates account actions from its two workspaces", () => {
  const links = navForRole("PROVIDER").flatMap(group => group.items);
  const sidebar = portalSidebar(render("PROVIDER", "/provider-profile"));
  assert.deepEqual(links.filter(item => !item.accountMenu).map(item => [item.to, item.label]), [
    ["/provider-profile", "Hồ sơ trạm"], ["/local-services", "Dịch vụ địa phương"],
  ]);
  const accountLinks = links.filter(item => item.accountMenu).map(item => item.to);
  assert.deepEqual(accountLinks, ["/profile", "/account/password", "/notifications"]);
  for (const path of accountLinks) assert.ok(!sidebar.includes(`href="${path}"`));
  for (const role of ["PROVIDER", "ADMIN", "OWNER", "RESIDENT", "TECHNICIAN"]) {
    const account = openAccountMenu(role);
    assert.match(account, /aria-expanded="true"/);
    const menu = account.slice(account.indexOf('role="menu"'));
    assert.ok(menu.startsWith('role="menu"'));
    for (const path of accountLinks) {
      assert.match(menu, new RegExp(`<a(?=[^>]*role="menuitem")(?=[^>]*href="${path}")[^>]*>`));
    }
    assert.equal((menu.match(/<button[^>]*>Đăng xuất<\/button>/g) ?? []).length, 1);
  }
  const denied = render("PROVIDER", "/rooms");
  assert.ok(!denied.includes('href="/rooms"'));
  assert.ok(!denied.includes("Quản lý phòng"));
  // Provider /providers is a legacy redirect. It never renders the admin station-management page.
  assert.ok(!/<h1[^>]*>Trạm dịch vụ<\/h1>/.test(render("PROVIDER", "/providers")));
});

test("owner can invite providers and confirm sponsored services; the admin catalogue is protected", () => {
  assertActivePage("OWNER", "/provider-invitations", "Mã mời trạm dịch vụ");
  assertActivePage("OWNER", "/sponsored-services", "Xác nhận dịch vụ");
  assertActivePage("ADMIN", "/provider-invitations", "Mã mời trạm dịch vụ");
  for (const [role, path] of [
    ["OWNER", "/providers"], ["OWNER", "/local-services"], ["ADMIN", "/sponsored-services"],
  ]) {
    const html = render(role, path);
    assert.ok(!portalSidebar(html).includes(`href="${path}"`));
    assert.match(html, /<h1[^>]*>Không tìm thấy trang<\/h1>/);
  }
});

test("resident discovery retains its sidebar without provider management links", () => {
  const sidebar = assertActivePage("RESIDENT", "/discovery", "Dịch vụ gần bạn");
  for (const path of ["/providers", "/provider-profile", "/local-services", "/provider-invitations", "/sponsored-services"]) {
    assert.ok(!sidebar.includes(`href="${path}"`));
  }
});

test("anonymous users cannot render protected provider pages", () => {
  for (const path of ["/providers", "/provider-profile", "/local-services", "/provider-invitations", "/sponsored-services"]) {
    assert.equal(render(null, path), "", "The anonymous guard redirects before rendering protected content");
  }
});

test("discovery offers address and GPS without coordinate inputs or invented results", () => {
  const html = render("RESIDENT", "/discovery");
  for (const label of ["Bạn muốn tìm quanh đâu?", "Tìm địa điểm", "Vị trí của tôi", "Danh sách", "Tìm dịch vụ"]) assert.ok(html.includes(label));
  assert.ok(!html.includes('type="number"'));
  assert.ok(!html.includes("Vĩ độ")); assert.ok(!html.includes("Kinh độ"));
  assert.ok(!html.includes("Sơ đồ vị trí tương đối"));
  assert.ok(html.includes("OpenStreetMap contributors"));
  assert.ok(!html.includes("Giặt ủi Sạch Thơm"));
});

test("address lookup uses the shared gateway, encodes queries and forwards cancellation", async () => {
  const calls = []; const abort = new AbortController();
  const api = discoveryApi(async (url, options) => {
    calls.push({ url, options });
    return new Response(JSON.stringify({ success: true, data: [{ id: "node:42", label: "Cần Thơ", latitude: 10, longitude: 105 }] }));
  });
  assert.equal(calls.length, 0);
  const addresses = await api.addresses("Xuân Khánh & Cần Thơ", abort.signal);
  assert.equal(calls.length, 1);
  const url = new URL(calls[0].url);
  assert.equal(url.origin, "http://localhost:8088");
  assert.equal(url.pathname, "/api/v1/discovery/addresses");
  assert.equal(url.searchParams.get("query"), "Xuân Khánh & Cần Thơ");
  assert.equal(calls[0].options.signal, abort.signal);
  assert.equal(addresses[0].id, "node:42");
});

test("geocoder outage remains an error rather than a fabricated location", async () => {
  const api = discoveryApi(async () => new Response(JSON.stringify({ success: false, message: "Chọn điểm trên bản đồ" }), { status: 503 }));
  await assert.rejects(api.addresses("Cần Thơ"), error => error.status === 503 && error.message === "Chọn điểm trên bản đồ");
});

test("nearby search keeps coordinate, keyword, radius and category filters", async () => {
  let target;
  const api = discoveryApi(async url => { target = new URL(url); return new Response(JSON.stringify({ success: true, data: [] })); });
  await api.search({ latitude: 10.0305, longitude: 105.7679, radiusMeters: 2000, keyword: "giặt", categoryId: "category-id" });
  assert.equal(target.pathname, "/api/v1/discovery/nearby");
  for (const [key, value] of Object.entries({ latitude: "10.0305", longitude: "105.7679", radiusMeters: "2000", keyword: "giặt", categoryId: "category-id" })) assert.equal(target.searchParams.get(key), value);
});

test("provider address entry offers a real map and human address without coordinate inputs", () => {
  const html = renderLocation({ address: "", latitude: "", longitude: "" });
  for (const text of ["Tìm vị trí doanh nghiệp", "Tìm địa điểm", "Dùng vị trí hiện tại", "Địa chỉ chi tiết", "Bản đồ chọn vị trí doanh nghiệp", "Chưa chọn vị trí"]) assert.ok(html.includes(text));
  assert.ok(!html.includes('type="number"')); assert.ok(!html.includes('name="latitude"')); assert.ok(!html.includes('name="longitude"'));
  assert.match(html, /name="address" required=""/);
  assert.ok(!html.includes("<form"), "Picker cannot submit or nest the profile form");
});

test("provider pin selection rounds to backend precision and rejects invalid points", () => {
  const initial = { address: "48 Đường 3/2", latitude: "", longitude: "" };
  const chosen = placeProviderPin(initial, { latitude: 10.030512345, longitude: 105.767912345 });
  assert.deepEqual(chosen, { address: initial.address, latitude: "10.030512", longitude: "105.767912" });
  assert.deepEqual(providerPoint(chosen), { latitude: 10.030512, longitude: 105.767912 });
  for (const point of [{ latitude: 91, longitude: 105 }, { latitude: 10, longitude: 181 }, { latitude: NaN, longitude: 105 }]) assert.equal(placeProviderPin(initial, point), initial);
  assert.deepEqual(providerPoint({ address: "", latitude: "0", longitude: "0" }), { latitude: 0, longitude: 0 });
  assert.equal(providerPoint({ address: "", latitude: "", longitude: "105" }), null);
});

test("editing the detailed address clears the old pin until a new point is chosen", () => {
  const value = { address: "Old address", latitude: "10.030512", longitude: "105.767912" };
  assert.equal(changeProviderAddress(value, value.address), value);
  const changed = changeProviderAddress(value, "New address");
  assert.deepEqual(changed, { address: "New address", latitude: "", longitude: "" });
  assert.equal(providerPoint(changed), null);
  assert.equal(placeProviderPin(changed, { latitude: 11, longitude: 106 }).address, "New address");
});

test("read-only provider profile hides location editing and locked picker disables controls", () => {
  const value = { address: "48 Đường 3/2", latitude: "10", longitude: "105" };
  const html = renderLocation(value, { readOnly: true });
  assert.ok(html.includes("Bản đồ vị trí doanh nghiệp")); assert.ok(html.includes("Đã có ghim"));
  assert.ok(!html.includes("Tìm địa điểm")); assert.ok(!html.includes('name="address"'));
  const locked = renderLocation(value, { disabled: true });
  assert.match(locked, /id="address"[^>]*disabled=""/);
  assert.match(locked, /<button[^>]*disabled=""[^>]*>Tìm địa điểm/);
});

test("provider geocoding uses its own gateway endpoint with cancellation and explicit errors", async () => {
  let target, options; const controller = new AbortController();
  const api = createBusinessProfileApi(async (url, init) => { target = new URL(url); options = init; return new Response(JSON.stringify({success: true, data: []})); });
  assert.deepEqual(await api.addresses("Xuân Khánh & Cần Thơ", controller.signal), []);
  assert.equal(target.origin, "http://localhost:8088"); assert.equal(target.pathname, "/api/v1/providers/addresses");
  assert.equal(target.searchParams.get("query"), "Xuân Khánh & Cần Thơ"); assert.equal(options.signal, controller.signal);
  const unavailable = createBusinessProfileApi(async () => new Response(JSON.stringify({success: false, message: "Chọn điểm trên bản đồ"}), {status: 503}));
  await assert.rejects(unavailable.addresses("Can Tho"), /Chọn điểm trên bản đồ/);
});
