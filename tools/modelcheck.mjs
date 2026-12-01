// The model gate (docs/model.md "The gate", engineering rule 14): the engine works out every number a view shows, so a
// page script or an overlay's C# that sums, counts, ranks or thresholds page data is a second model. This scans the
// page scripts (web/js) and the overlay and meter C# for those patterns, and fails on a site that isn't in
// tools/modelcheck.allow, and on an allow-list entry whose site is gone: the list only shrinks.
//
// Usage: node tools/modelcheck.mjs [app folder] [allow file]   (the arguments are for tools/check.ps1's samples)
//        node tools/modelcheck.mjs --print                     (every site, in the allow-list's own format, to read)
//        node tools/modelcheck.mjs --write                     (the same, written over the allow-list: the refresh)
//   Both keep the reason of each list line that still matches a site and write TODO for a new site (a TODO fails the
//   check until a reason replaces it). --write exists because `--print > tools/modelcheck.allow` empties the list
//   before it can be read.
//
// Allow-list line:  file :: text from the line :: why it stays, or what moves it to the engine
//   The text must appear in the site's line (whitespace collapsed); one entry covers one site, so two sites that read
//   alike need two entries. No line numbers: they drift.
//
// A site is one line that has:
//   JS  .reduce(, .filter(..).length, Date.now(), Math.min/max over rows (a spread or .map), or a comparison of a name,
//       a field or a `)` with a number other than 0 and 1, on either side (a threshold: `ks >= 0.85`, `0.5 < x`).
//   C#  .Sum( .Where( .Max( .Min( .Count( .Average( .Any( .All( .Select( ..., Rates.Early/MinKills, `is > N`, or the
//       same comparison with a number.
// Layout is never a site: a line whose code ends in a `// layout` comment, or sets a style, a size or a position (px,
// %, style, width, height, innerWidth, clientX, getBoundingClientRect, ctx., Rect, GridLength, Margin, Thickness, ...).
// Strings and comments are blanked first, so markup in a template never reads as a comparison or as layout.
// Fails closed: a file it can't read, a template still open at the end of a script, a missing folder or list, or an
// allow-list line it can't parse is a failure.
import { existsSync, readdirSync, readFileSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const args = process.argv.slice(2);
const print = args.includes("--print");
const write = args.includes("--write");
const pos = args.filter(a => !a.startsWith("--"));
const here = dirname(fileURLToPath(import.meta.url));
const app = pos[0] ?? join(here, "..", "src", "EqlPathfinder.App");
const allowFile = pos[1] ?? join(here, "modelcheck.allow");

const MARK = /^\/\/\s*layout\b/; // tested on the line's trailing comment only: a string with the words is not the marker
const LAYOUT =
  /\bpx\b|\d(?:px|%|em|rem)|style|[Ww]idth|[Hh]eight|inner(?:Width|Height)|client[XY]|offset[XY]|getBoundingClientRect|ctx\.|\bRect\b|GridLength|Margin|Thickness|FontSize|Canvas\.|Opacity|viewBox/;

// A comparison of a name, a field or a `)` with a number other than 0 and 1, or a number other than 0 and 1 on the left.
// A list's length against a small count is layout of the list, not a data threshold.
const NUM = String.raw`-?(?!(?:0|1)(?![\d.]))\d`;
const cmpAfter = new RegExp(String.raw`([A-Za-z_][\w.?]*|\))\s*(?:>=|<=|>|<)(?!=)\s*${NUM}`, "g");
const cmpBefore = new RegExp(String.raw`(?<![\w.])${NUM}[\d.]*\s*(?:>=|<=|>|<)\s*[\w(]`);
const comparesToNumber = code =>
  [...code.matchAll(cmpAfter)].some(m => !m[1].endsWith(".length")) || cmpBefore.test(code);

const jsRules = [
  ["reduce", /\.reduce\(/],
  ["filter-count", /\.filter\(.*\)\.length/],
  ["date-now", /Date\.now\(\)/],
  ["math-over-rows", /Math\.(?:min|max)\((?:[^()]*\.\.\.|.*\.map\()/],
  ["threshold", comparesToNumber],
];
const csRules = [
  ["linq", /(?<!Math)\.(?:Sum|Where|Max|Min|Count|Average|Any|All|Select|OrderBy|OrderByDescending|First|Last)\(/],
  ["rates", /\bRates\.(?:Early|MinKills)/],
  ["threshold", code => /\bis\s*[<>]=?\s*-?\d/.test(code) || comparesToNumber(code)],
];

// JS: blank the text of strings and of templates, keep the code in ${...}; cut a trailing // comment (kept in
// st.comment). A template can run over many lines, so the state (st) goes from one line to the next.
function stripJs(line, st) {
  let out = "";
  st.comment = "";
  for (let i = 0; i < line.length; i++) {
    const c = line[i];
    if (st.mode === "code") {
      if (c === "/" && line[i + 1] === "/" && line[i - 1] !== ":") {
        st.comment = line.slice(i);
        break;
      }
      if (c === "/" && /(^|[(,=:[!&|?{};>]|return)\s*$/.test(line.slice(0, i))) {
        // a regex literal: its quotes are not strings
        let j = i + 1,
          cls = false;
        while (j < line.length && (cls || line[j] !== "/")) {
          if (line[j] === "\\") j++;
          else if (line[j] === "[") cls = true;
          else if (line[j] === "]") cls = false;
          j++;
        }
        out += "/r/";
        i = j;
        continue;
      }
      if (c === '"' || c === "'" || c === "`") {
        st.mode = c;
        out += c + c;
        continue;
      }
      if (st.depth.length) {
        if (c === "{") st.depth[st.depth.length - 1]++;
        else if (c === "}") {
          if (st.depth[st.depth.length - 1] === 0) {
            st.depth.pop();
            st.mode = "`";
            out += " ";
            continue;
          }
          st.depth[st.depth.length - 1]--;
        }
      }
      out += c;
    } else {
      if (c === "\\") {
        i++;
        continue;
      }
      if (c === st.mode) {
        st.mode = "code";
        continue;
      }
      if (st.mode === "`" && c === "$" && line[i + 1] === "{") {
        st.depth.push(0);
        st.mode = "code";
        out += " ";
        i++;
      }
    }
  }
  if (st.mode === '"' || st.mode === "'") throw new Error("a string that doesn't end on its line");
  return out;
}
// C#: keep the holes of an interpolated string, blank the rest of every string; cut a trailing // comment.
function stripCs(line, st) {
  const m = /^((?:[^"/]|"(?:[^"\\]|\\.)*"|\/(?!\/))*)(\/\/.*)$/.exec(line);
  st.comment = m ? m[2] : "";
  return (m ? m[1] : line).replace(/(\$)?@?"((?:[^"\\]|\\.)*)"/g, (_, dollar, body) =>
    dollar ? [...body.matchAll(/\{([^{}]*)\}/g)].map(m => ` ${m[1]} `).join("") : '""',
  );
}

const problems = [];
const sites = [];
function scan(file, lang, rules) {
  const rel = file.slice(app.length + 1).replaceAll("\\", "/");
  let src;
  try {
    src = readFileSync(file, "utf8");
  } catch (e) {
    problems.push(`${rel}: can't read it (${e.message})`);
    return;
  }
  let inBlock = false;
  const st = { mode: "code", depth: [], comment: "" };
  src.split(/\r?\n/).forEach((raw, i) => {
    const t = raw.trim();
    // A comment line counts only in plain code: inside a template, a line that starts `//` or `*` is template text.
    const plain = st.mode === "code" && !st.depth.length;
    if (inBlock) {
      if (t.includes("*/")) inBlock = false;
      return;
    }
    if (plain && t.startsWith("/*")) {
      if (!t.includes("*/")) inBlock = true;
      return;
    }
    if (!t || (plain && (t.startsWith("//") || t.startsWith("*")))) return;
    let code;
    try {
      code = lang === "js" ? stripJs(raw, st) : stripCs(raw, st);
    } catch (e) {
      st.mode = "code";
      st.depth = [];
      problems.push(`${rel}:${i + 1}: can't read this line (${e.message})`);
      return;
    }
    if (MARK.test(st.comment) || LAYOUT.test(code)) return;
    for (const [kind, re] of rules) {
      if (typeof re === "function" ? re(code) : re.test(code)) {
        sites.push({ file: rel, text: t.replace(/\s+/g, " "), kind });
        return;
      }
    }
  });
  if (lang === "js" && (st.mode !== "code" || st.depth.length))
    problems.push(`${rel}: a template or string is still open at the end of the file, so the rest was not read`);
}

const js = join(app, "web", "js");
if (!existsSync(js)) problems.push(`${js}: no page scripts folder`);
else {
  const files = readdirSync(js).filter(f => f.endsWith(".js"));
  if (!files.length) problems.push(`${js}: no page scripts in it`);
  for (const f of files) scan(join(js, f), "js", jsRules);
}
for (const f of ["OverlayWindow.xaml.cs", "MeterWindow.cs", "MeterBar.cs", "OverlayChrome.cs"]) {
  const p = join(app, f);
  if (!existsSync(p)) problems.push(`${f}: not found (the overlay and meter code the gate covers)`);
  else scan(p, "cs", csRules);
}

const entries = [];
const header = [];
if (!existsSync(allowFile)) problems.push(`${allowFile}: the allow-list isn't there`);
else {
  readFileSync(allowFile, "utf8")
    .split(/\r?\n/)
    .forEach((l, i) => {
      const t = l.trim();
      if (t.startsWith("#")) {
        if (!entries.length) header.push(t);
        return;
      }
      if (!t) return;
      const p = t.split(" :: ").map(x => x.trim());
      if (p.length < 3 || !p[0] || !p[1] || !p[2]) {
        problems.push(`modelcheck.allow line ${i + 1}: needs "file :: text from the line :: why"`);
        return;
      }
      entries.push({
        file: p[0],
        text: p[1].replace(/\s+/g, " "),
        why: p.slice(2).join(" :: "),
        used: false,
        n: i + 1,
      });
    });
}
// Each site takes the first unused entry of its file whose text is in the site's line.
const fresh = [];
for (const s of sites) {
  const e = entries.find(x => !x.used && x.file === s.file && s.text.includes(x.text));
  if (e) {
    e.used = true;
    s.entry = e;
  } else fresh.push(s);
}

if (print || write) {
  // The list as it should be: the header, then each site with the reason it had (TODO for a new one).
  if (problems.length) {
    console.error(problems.join("\n"));
    process.exit(1);
  }
  const out = [
    ...header,
    "",
    ...sites.map(
      s => `${s.file} :: ${s.entry ? s.entry.text : s.text.slice(0, 80)} :: ${s.entry ? s.entry.why : "TODO"}`,
    ),
  ].join("\n");
  if (write) writeFileSync(allowFile, out + "\n");
  else console.log(out);
  console.error(`modelcheck: ${sites.length} sites, ${fresh.length} new (TODO)`);
  process.exit(0);
}

for (const s of fresh)
  problems.push(
    `NEW ${s.kind} in ${s.file}: ${s.text.slice(0, 140)}\n    The engine works this out and the view shows it (engineering rule 14): add the number to the model. If it is layout, end the line with // layout.`,
  );
for (const e of entries) {
  if (!e.used)
    problems.push(
      `GONE: modelcheck.allow line ${e.n} (${e.file} :: ${e.text}) matches no site now. Delete the line: the list only shrinks.`,
    );
  else if (e.why === "TODO")
    problems.push(`modelcheck.allow line ${e.n} (${e.file} :: ${e.text}) still says TODO: write why it stays.`);
}

if (problems.length) {
  console.error(problems.join("\n"));
  console.error(`modelcheck: ${problems.length} problem(s)`);
  process.exit(1);
}
console.log(`modelcheck: ${sites.length} known sites, no new ones`);
