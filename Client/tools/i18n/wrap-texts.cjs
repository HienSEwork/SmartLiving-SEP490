// Wrap the Vietnamese UI texts of web files with t() from src/shared/i18n/language, so the flag switch can show
// them in English. Run from Client/ after finishing a screen:
//
//   node tools/i18n/wrap-texts.cjs apps/admin-web/src/features/x/presentation/pages/XPage.tsx [more files] [--write]
//
// Without --write it only lists what it would change. It parses the files with the TypeScript compiler (texts in JSX,
// attributes, strings and template strings; `${expr}` becomes {0}, {1}, ...). Left alone and reported: texts compared
// with ===/!== or used in `case`, type literals, object keys, import paths, tagged templates, files that declare their
// own `t`. Then add the English of each new text to src/shared/i18n/en.ts (node tools/i18n/check-texts.cjs lists them).
const fs = require("fs");
const path = require("path");

const args = process.argv.slice(2);
const WRITE = args.includes("--write");
const APP = path.resolve(__dirname, "..", "..", "apps", "admin-web");
const ts = require(path.resolve(__dirname, "..", "..", "node_modules", "typescript"));
const VI = /[àáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđĐ]/;
const SRC = path.join(APP, "src");
const I18N = path.join(SRC, "shared", "i18n", "language");

const files = args.filter((a) => a !== "--write").map((f) => path.resolve(f));
const strings = new Map();
const skipped = [];

function isTCall(node) {
  const p = node.parent;
  return p && ts.isCallExpression(p) && ts.isIdentifier(p.expression) && p.expression.text === "t";
}

function skipReason(node) {
  const p = node.parent;
  if (!p) return "no parent";
  if (ts.isImportDeclaration(p) || ts.isExportDeclaration(p) || ts.isExternalModuleReference(p)) return "import";
  if (ts.isLiteralTypeNode(p)) return "type";
  if ((ts.isPropertyAssignment(p) || ts.isPropertySignature(p) || ts.isPropertyDeclaration(p) || ts.isMethodDeclaration(p)
      || ts.isEnumMember(p)) && p.name === node) return "key";
  if (ts.isComputedPropertyName(p)) return "key";
  if (ts.isBinaryExpression(p) && [ts.SyntaxKind.EqualsEqualsEqualsToken, ts.SyntaxKind.ExclamationEqualsEqualsToken,
      ts.SyntaxKind.EqualsEqualsToken, ts.SyntaxKind.ExclamationEqualsToken].includes(p.operatorToken.kind)) return "comparison";
  if (ts.isCaseClause(p)) return "case";
  if (ts.isTaggedTemplateExpression(p)) return "tagged";
  if (isTCall(node)) return "already";
  return null;
}

const lit = (text) => JSON.stringify(text);

for (const file of files) {
  const source = fs.readFileSync(file, "utf8");
  const sf = ts.createSourceFile(file, source, ts.ScriptTarget.Latest, true, file.endsWith(".tsx") ? ts.ScriptKind.TSX : ts.ScriptKind.TS);
  const edits = [];
  let declaresT = false;
  let importsT = false;
  const rel = path.relative(SRC, file).replace(/\\/g, "/");

  const add = (text) => strings.set(text, strings.get(text) ?? rel);

  function visit(node) {
    if ((ts.isParameter(node) || ts.isVariableDeclaration(node) || ts.isFunctionDeclaration(node)) && node.name
        && ts.isIdentifier(node.name) && node.name.text === "t") declaresT = true;
    if (ts.isImportSpecifier(node) && node.name.text === "t") {
      // Our own t (already imported by an earlier run) is fine; any other imported t would be shadowed.
      const from = node.parent.parent.parent.moduleSpecifier.text;
      if (/i18n\/language$/.test(from)) importsT = true; else declaresT = true;
    }

    if (ts.isJsxAttribute(node) && node.initializer && ts.isStringLiteral(node.initializer) && VI.test(node.initializer.text)) {
      add(node.initializer.text);
      edits.push([node.initializer.getStart(sf), node.initializer.end, `{t(${lit(node.initializer.text)})}`]);
      return;
    }
    if (ts.isJsxText(node) && VI.test(node.text)) {
      const raw = node.getText(sf);
      const trimmed = raw.trim();
      if (/[{}<>]/.test(trimmed) || /&#?\w+;/.test(trimmed)) { skipped.push([rel, "jsx-entity", trimmed]); return; }
      const text = trimmed.replace(/\s+/g, " ");
      const start = node.getStart(sf) + raw.indexOf(trimmed);
      add(text);
      edits.push([start, start + trimmed.length, `{t(${lit(text)})}`]);
      return;
    }
    if ((ts.isStringLiteral(node) || ts.isNoSubstitutionTemplateLiteral(node)) && VI.test(node.text)) {
      if (ts.isJsxAttribute(node.parent)) return;
      const why = skipReason(node);
      if (why) { if (why !== "already") skipped.push([rel, why, node.text]); return; }
      add(node.text);
      edits.push([node.getStart(sf), node.end, `t(${lit(node.text)})`]);
      return;
    }
    if (ts.isTemplateExpression(node)) {
      const parts = [node.head.text, ...node.templateSpans.map((s) => s.literal.text)];
      if (parts.some((p) => VI.test(p))) {
        const why = skipReason(node);
        if (why) { skipped.push([rel, why, node.getText(sf)]); return; }
        let template = node.head.text;
        const args = [];
        node.templateSpans.forEach((span, i) => {
          template += `{${i}}` + span.literal.text;
          args.push(span.expression.getText(sf));
        });
        add(template);
        edits.push([node.getStart(sf), node.end, `t(${lit(template)}, ${args.join(", ")})`]);
        // Vietnamese inside the inserted expressions is handled when those expressions are visited.
        node.templateSpans.forEach((span) => visit(span.expression));
        return;
      }
    }
    ts.forEachChild(node, visit);
  }
  visit(sf);

  if (edits.length === 0) continue;
  if (declaresT) { skipped.push([rel, "declares t", `${edits.length} texts not wrapped`]); continue; }

  // Nested edits (a template whose expression also had a text) are applied innermost-last by rebuilding.
  edits.sort((a, b) => a[0] - b[0] || b[1] - a[1]);
  const outer = [];
  for (const e of edits) {
    const parent = outer.find((o) => e[0] >= o.edit[0] && e[1] <= o.edit[1] && o.edit !== e);
    if (parent) parent.inner.push(e); else outer.push({ edit: e, inner: [] });
  }
  let result = source;
  for (const { edit, inner } of outer.sort((a, b) => b.edit[0] - a.edit[0])) {
    let replacement = edit[2];
    // Re-apply inner edits inside the argument list of the outer replacement.
    for (const e of inner.sort((a, b) => b[0] - a[0])) {
      const original = source.slice(e[0], e[1]);
      replacement = replacement.replace(original, e[2]);
    }
    result = result.slice(0, edit[0]) + replacement + result.slice(edit[1]);
  }

  let rel18 = path.relative(path.dirname(file), I18N).replace(/\\/g, "/");
  if (!rel18.startsWith(".")) rel18 = "./" + rel18;
  const importLine = `import { t } from "${rel18}";\n`;
  const imports = [...sf.statements].filter(ts.isImportDeclaration);
  if (importsT) {
    // Already imported.
  } else if (imports.length) {
    const lastEnd = imports[imports.length - 1].end;
    result = result.slice(0, lastEnd) + "\n" + importLine.trimEnd() + result.slice(lastEnd);
  } else {
    // After a leading comment block, if any.
    const first = sf.statements[0];
    const at = first ? first.getStart(sf) : 0;
    result = result.slice(0, at) + importLine + "\n" + result.slice(at);
  }
  if (WRITE) fs.writeFileSync(file, result, "utf8");
  console.log(`${WRITE ? "wrote" : "would write"} ${rel}: ${edits.length}`);
}

console.log(`${strings.size} texts, ${skipped.length} skipped`);
for (const s of skipped) console.log("SKIP", s.join(" | ").slice(0, 160));
