// Lists the texts passed to t("...") in apps/admin-web/src that have no English entry in src/shared/i18n/en.ts.
// Run from Client/:  node tools/i18n/check-texts.cjs
// Add each listed text to en.ts as  "Vietnamese text": "English text",  keeping the {0}, {1}, ... placeholders.
const fs = require("fs");
const path = require("path");

const APP = path.resolve(__dirname, "..", "..", "apps", "admin-web");
const ts = require(path.resolve(__dirname, "..", "..", "node_modules", "typescript"));
const SRC = path.join(APP, "src");

const dictionary = fs.readFileSync(path.join(SRC, "shared", "i18n", "en.ts"), "utf8");
const known = new Set([...dictionary.matchAll(/^\s*("(?:[^"\\]|\\.)*"):/gm)].map((m) => JSON.parse(m[1])));

const missing = new Map();
function walk(dir) {
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) walk(full);
    else if (/\.(ts|tsx)$/.test(entry.name) && !full.includes(`${path.sep}i18n${path.sep}`)) scan(full);
  }
}
function scan(file) {
  const source = fs.readFileSync(file, "utf8");
  const sf = ts.createSourceFile(file, source, ts.ScriptTarget.Latest, true, file.endsWith(".tsx") ? ts.ScriptKind.TSX : ts.ScriptKind.TS);
  (function visit(node) {
    if (ts.isCallExpression(node) && ts.isIdentifier(node.expression) && node.expression.text === "t" && node.arguments.length > 0) {
      const first = node.arguments[0];
      if ((ts.isStringLiteral(first) || ts.isNoSubstitutionTemplateLiteral(first)) && !known.has(first.text)) {
        missing.set(first.text, path.relative(SRC, file).replace(/\\/g, "/"));
      }
    }
    ts.forEachChild(node, visit);
  })(sf);
}
walk(SRC);
for (const [text, file] of [...missing].sort()) console.log(`${file}\t${JSON.stringify(text)}`);
console.log(`${missing.size} texts without English`);
