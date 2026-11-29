// Renames local variables and parameters called `t` (for example `technicians.map((t) => ...)`) so that a file can
// import t() from src/shared/i18n/language. wrap-texts.cjs skips a file while it declares its own `t`.
// Run from Client/:
//
//   node tools/i18n/rename-local-t.cjs apps/admin-web/src/features/x/presentation/pages/XPage.tsx [more files] [--write]
//
// It uses the TypeScript language service, so every reference of each variable is renamed, including shorthand
// properties. The new name is `row`, or `row2`, `row3`, ... when that name is already used in the file.
const fs = require("fs");
const path = require("path");

const args = process.argv.slice(2);
const WRITE = args.includes("--write");
const APP = path.resolve(__dirname, "..", "..", "apps", "admin-web");
const ts = require(path.resolve(__dirname, "..", "..", "node_modules", "typescript"));

const configPath = path.join(APP, "tsconfig.json");
const config = ts.parseJsonConfigFileContent(ts.readConfigFile(configPath, ts.sys.readFile).config, ts.sys, APP);
const norm = (file) => path.resolve(file).replace(/\\/g, "/");
const edited = new Map(); // file -> { version, text }

const host = {
  getScriptFileNames: () => config.fileNames,
  getScriptVersion: (file) => String(edited.get(norm(file))?.version ?? 0),
  getScriptSnapshot: (file) => {
    const text = edited.get(norm(file))?.text ?? (ts.sys.fileExists(file) ? ts.sys.readFile(file) : undefined);
    return text === undefined ? undefined : ts.ScriptSnapshot.fromString(text);
  },
  getCurrentDirectory: () => APP,
  getCompilationSettings: () => config.options,
  getDefaultLibFileName: (options) => ts.getDefaultLibFilePath(options),
  fileExists: ts.sys.fileExists,
  readFile: ts.sys.readFile,
  readDirectory: ts.sys.readDirectory,
  directoryExists: ts.sys.directoryExists,
  getDirectories: ts.sys.getDirectories,
};
const service = ts.createLanguageService(host, ts.createDocumentRegistry());

function firstLocalT(sf) {
  let found;
  (function visit(node) {
    if (found) return;
    const declares = (ts.isParameter(node) || ts.isVariableDeclaration(node) || ts.isBindingElement(node) || ts.isFunctionDeclaration(node))
      && node.name && ts.isIdentifier(node.name) && node.name.text === "t";
    if (declares) { found = node.name; return; }
    ts.forEachChild(node, visit);
  })(sf);
  return found;
}

for (const arg of args.filter((a) => a !== "--write")) {
  const file = norm(arg);
  let text = fs.readFileSync(file, "utf8");
  let version = 0;
  let renamed = 0;
  for (;;) {
    const sf = ts.createSourceFile(file, text, ts.ScriptTarget.Latest, true, file.endsWith(".tsx") ? ts.ScriptKind.TSX : ts.ScriptKind.TS);
    const declaration = firstLocalT(sf);
    if (!declaration) break;
    edited.set(file, { version: ++version, text });
    const locations = service.findRenameLocations(file, declaration.getStart(sf), false, false, { providePrefixAndSuffixTextForRename: true });
    if (!locations || locations.some((l) => norm(l.fileName) !== file)) {
      console.log(`SKIP ${arg}: cannot rename the declaration at offset ${declaration.getStart(sf)}`);
      break;
    }
    let name = "row";
    for (let i = 2; new RegExp(`\\b${name}\\b`).test(text); i++) name = `row${i}`;
    for (const l of [...locations].sort((a, b) => b.textSpan.start - a.textSpan.start)) {
      const replacement = (l.prefixText ?? "") + name + (l.suffixText ?? "");
      text = text.slice(0, l.textSpan.start) + replacement + text.slice(l.textSpan.start + l.textSpan.length);
    }
    renamed++;
    if (renamed > 200) { console.log(`STOP ${arg}: too many renames`); break; }
  }
  edited.set(file, { version: ++version, text });
  if (renamed && WRITE) fs.writeFileSync(file, text, "utf8");
  console.log(`${WRITE ? "renamed" : "would rename"} ${renamed} declaration(s) of t in ${arg}`);
}
