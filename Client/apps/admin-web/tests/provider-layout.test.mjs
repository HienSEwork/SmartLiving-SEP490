import assert from "node:assert/strict";
import { after, test } from "node:test";
import { build } from "esbuild";
import { mkdtemp, rm, writeFile } from "node:fs/promises";
import { tmpdir } from "node:os";
import { join, resolve } from "node:path";
import { createRequire } from "node:module";
import { fileURLToPath } from "node:url";

// Exercise the real App routes, role guard, Sidebar and feature page shells.
// Only the session is a fixture; server rendering performs no API or DB writes.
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
      import {navForRole} from "./src/app/navigation";
      import {setTestRole} from "layout-test-session";
      export function render(role, path) {
        setTestRole(role);
        return renderToString(React.createElement(MemoryRouter, {initialEntries: [path]}, React.createElement(App)));
      }
      export {navForRole};
    `,
    resolveDir: appRoot,
    loader: "tsx",
  },
  bundle: true, platform: "node", format: "cjs", write: false, jsx: "automatic",
  define: { "import.meta.env": "{}", "process.env.NODE_ENV": '"production"' },
  plugins: [{
    name: "fixture-session",
    setup(builder) {
      builder.onResolve({ filter: /(?:^layout-test-session$|(?:^|\/)AuthProvider$)/ }, () => ({ path: "session", namespace: "fixture" }));
      builder.onLoad({ filter: /.*/, namespace: "fixture" }, () => ({ contents: sessionFixture, loader: "js" }));
    },
  }],
});
const bundlePath = join(temporary, "layout.cjs");
await writeFile(bundlePath, result.outputFiles[0].contents);
const { render, navForRole } = createRequire(import.meta.url)(bundlePath);

for (const [role, path, heading] of [
  ["ADMIN", "/providers", "Hồ sơ nhà cung cấp"],
  ["ADMIN", "/local-services", "Quản lý và xét duyệt dịch vụ"],
  ["PROVIDER", "/providers", "Hồ sơ doanh nghiệp của tôi"],
  ["PROVIDER", "/local-services", "Dịch vụ của tôi"],
]) {
  test(`${role} ${path} retains the shared sidebar and active menu`, () => {
    const html = render(role, path);
    assert.match(html, /aria-label="Main Navigation"/);
    assert.ok(html.includes(heading));
    assert.equal((html.match(/<main\b/g) ?? []).length, 1, "No standalone nested page shell");
    assert.ok(new RegExp(`<a[^>]*aria-current="page"[^>]*href="${path}"`).test(html));
    assert.equal((html.match(/>Log out<\/button>/g) ?? []).length, 1);
    assert.ok(!html.includes(">Đăng xuất</button>"), "Logout belongs to Sidebar");
  });
}

test("provider navigation exposes only profile and services", () => {
  const links = navForRole("PROVIDER").flatMap(group => group.items);
  assert.deepEqual(links.map(item => [item.to, item.label]), [
    ["/providers", "Hồ sơ doanh nghiệp"], ["/local-services", "Dịch vụ của tôi"],
  ]);
  assert.ok(!render("PROVIDER", "/rooms").includes("Quản lý phòng"));
});

test("owner keeps the existing local-service catalogue in the portal", () => {
  for (const path of ["/providers", "/local-services"]) {
    const html = render("OWNER", path);
    assert.match(html, /aria-label="Main Navigation"/);
    assert.ok(html.includes("Dịch vụ Thiết yếu &amp; Đối tác Địa phương"));
    assert.ok(!html.includes("Quản lý và xét duyệt dịch vụ"));
  }
});

test("resident discovery retains its sidebar without provider management links", () => {
  const html = render("RESIDENT", "/discovery");
  assert.match(html, /aria-label="Main Navigation"/);
  assert.ok(html.includes("Khám phá dịch vụ gần bạn"));
  assert.ok(!html.includes('href="/providers"'));
  assert.ok(!html.includes('href="/local-services"'));
});

test("anonymous users cannot render protected provider pages", () => {
  for (const path of ["/providers", "/provider-profile", "/local-services"]) {
    const html = render(null, path);
    assert.ok(!html.includes('aria-label="Main Navigation"'));
    assert.ok(!html.includes("Hồ sơ doanh nghiệp của tôi"));
    assert.ok(!html.includes("Dịch vụ của tôi"));
  }
});
