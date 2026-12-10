#!/usr/bin/env node
// Spec progress dashboard.
// Scans a repository for spec folders and task lists and writes a single
// self-contained HTML page with a board (Spec, Plan, Build, Review, Done).
// No dependencies. Usage:
//   node tools/dashboard.mjs            scan the current folder, write dashboard.html
//   node tools/dashboard.mjs --watch    keep regenerating while you work
//   node tools/dashboard.mjs <folder> --out <file> --title "My project"

import fs from "node:fs";
import path from "node:path";

const args = process.argv.slice(2);
const opt = { root: ".", out: "dashboard.html", title: "", watch: false };
for (let i = 0; i < args.length; i++) {
  const a = args[i];
  if (a === "--watch") opt.watch = true;
  else if (a === "--out") opt.out = args[++i];
  else if (a === "--title") opt.title = args[++i];
  else if (!a.startsWith("--")) opt.root = a;
}
const ROOT = path.resolve(opt.root);
const OUT = path.resolve(ROOT, opt.out);
const TITLE = opt.title || path.basename(ROOT);

const SKIP_DIRS = new Set([
  "node_modules", ".git", "bin", "obj", "dist", "build", "coverage", ".vs",
  ".idea", ".vscode", "templates", "_template", ".claude", ".github",
  ".azuredevops", "app_data", "packages", "venv", ".venv",
]);
const STAGES = ["Spec", "Plan", "Build", "Review", "Done"];

function read(file) {
  try { return fs.readFileSync(file, "utf8"); } catch { return ""; }
}
function mtime(file) {
  try { return fs.statSync(file).mtimeMs; } catch { return 0; }
}
function esc(s) {
  return String(s).replace(/[&<>"']/g, (c) =>
    ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
}
function rel(p) {
  return path.relative(ROOT, p).split(path.sep).join("/") || ".";
}

function findSpecFiles(dir, depth = 0, found = []) {
  if (depth > 8) return found;
  let entries = [];
  try { entries = fs.readdirSync(dir, { withFileTypes: true }); } catch { return found; }
  for (const e of entries) {
    const full = path.join(dir, e.name);
    if (e.isDirectory()) {
      if (SKIP_DIRS.has(e.name.toLowerCase())) continue;
      findSpecFiles(full, depth + 1, found);
    } else if (e.isFile() && e.name.toLowerCase() === "spec.md") {
      found.push(full);
    }
  }
  return found;
}

// Checkbox tasks, grouped under the nearest heading above them. Each group
// also keeps the headings it sits under (outermost first), so a "### Backend"
// group under "## US01: Search meals" can still be tied to US01.
function parseTasks(text) {
  const groups = [];
  const open = []; // headings above the current line: { level, text }
  let current = { heading: "", parents: [], tasks: [] };
  for (const line of text.split(/\r?\n/)) {
    const h = line.match(/^(#{1,6})\s+(.*)$/);
    if (h) {
      if (current.tasks.length) groups.push(current);
      const level = h[1].length;
      while (open.length && open[open.length - 1].level >= level) open.pop();
      current = { heading: cleanInline(h[2]), parents: open.map((o) => o.text), tasks: [] };
      open.push({ level, text: current.heading });
      continue;
    }
    const t = line.match(/^\s*[-*]\s+\[( |x|X)\]\s+(.*)$/);
    if (t) current.tasks.push({ done: t[1] !== " ", text: cleanInline(t[2]) });
  }
  if (current.tasks.length) groups.push(current);
  return groups;
}
function cleanInline(s) {
  return s.replace(/[*_`]/g, "").replace(/\s+/g, " ").trim();
}

function specTitle(text) {
  const m = text.match(/^#\s+(.*)$/m);
  if (!m) return "";
  return cleanInline(m[1]).replace(/^feature specification\s*[:\-]\s*/i, "");
}
function specStatus(text) {
  const head = text.split(/\r?\n/).slice(0, 40).join("\n");
  const line = head.match(/^\s*(?:[-*]\s*)?\**\s*status\s*\**\s*:\s*\**\s*([^\n|*]+)/im);
  if (line) return line[1].trim();
  const row = head.match(/^\s*\|\s*\**status\**\s*\|\s*([^|\n]+)\|/im);
  if (row) return row[1].trim();
  return "";
}
function countMatches(text, re) {
  return (text.match(re) || []).length;
}
function splitId(folder) {
  const m = folder.match(/^(?:\d{4}-\d{2}-\d{2}-)?((?:[A-Za-z]{1,6}-?)?\d+)[-_ ]+(.*)$/);
  if (m) return { id: m[1], name: m[2] };
  return { id: "", name: folder };
}
function humanize(s) {
  const t = s.replace(/[-_]+/g, " ").trim();
  return t.charAt(0).toUpperCase() + t.slice(1);
}

function stageFor({ archived, status, hasPlan, total, done }) {
  if (archived || /\b(done|complete|completed|merged|closed|shipped)\b/i.test(status)) return "Done";
  if (/review/i.test(status)) return "Review";
  if (total > 0) return done === total ? "Review" : "Build";
  if (hasPlan) return "Plan";
  return "Spec";
}

function featureFromFolder(specFile) {
  const dir = path.dirname(specFile);
  const folder = path.basename(dir);
  const spec = read(specFile);
  const planFile = path.join(dir, "plan.md");
  const tasksFile = path.join(dir, "tasks.md");
  const tasks = parseTasks(read(tasksFile)).flatMap((g) => g.tasks);
  const done = tasks.filter((t) => t.done).length;
  const { id, name } = splitId(folder);
  const status = specStatus(spec);
  const archived = /(^|\/)archive(\/|$)/i.test(rel(dir));
  const hasPlan = fs.existsSync(planFile);
  return {
    id,
    title: specTitle(spec) || humanize(name),
    where: rel(dir),
    status,
    stage: stageFor({ archived, status, hasPlan, total: tasks.length, done }),
    done,
    total: tasks.length,
    remaining: tasks.filter((t) => !t.done).map((t) => t.text),
    questions: countMatches(spec, /\[confirm\]/gi) + countMatches(spec, /NEEDS CLARIFICATION/g),
    criteria: countMatches(spec, /\bgiven\b[^\n]*\bwhen\b/gi),
    updated: Math.max(mtime(specFile), mtime(planFile), mtime(tasksFile)),
  };
}

// A heading that starts with an ID, such as "US01: Search meals" or "12 Login".
const HEADING_ID = /^((?:[A-Za-z]{1,6}-?)?\d+)\b[:\s\-]*(.*)$/;

// A single spec with one big task list (docs/spec.md + docs/tasks.md):
// show one card per heading group in the task list. A group whose own heading
// has no ID takes the ID of the nearest heading above it that has one.
function featuresFromSharedTasks(specFile) {
  const dir = path.dirname(specFile);
  let files = [];
  try {
    files = fs.readdirSync(dir).filter((f) => /^tasks.*\.md$/i.test(f));
  } catch { /* ignore */ }
  const out = [];
  for (const f of files) {
    const full = path.join(dir, f);
    for (const g of parseTasks(read(full))) {
      const done = g.tasks.filter((t) => t.done).length;
      const idm = g.heading.match(HEADING_ID);
      const parentIdm = [...g.parents].reverse().map((p) => p.match(HEADING_ID)).find(Boolean);
      out.push({
        id: idm ? idm[1] : parentIdm ? parentIdm[1] : "",
        title: (idm && idm[2]) ? idm[2] : (g.heading || humanize(f.replace(/\.md$/i, ""))),
        where: rel(full),
        status: "",
        stage: done === g.tasks.length ? "Done" : "Build",
        done,
        total: g.tasks.length,
        remaining: g.tasks.filter((t) => !t.done).map((t) => t.text),
        questions: 0,
        criteria: 0,
        updated: mtime(full),
      });
    }
  }
  return out;
}

function isSharedLayout(specFile) {
  const dir = path.dirname(specFile);
  const folder = path.basename(dir).toLowerCase();
  return dir === ROOT || folder === "docs" || folder === "baseline" || folder === "doc";
}

function collect() {
  const features = [];
  for (const specFile of findSpecFiles(ROOT)) {
    if (isSharedLayout(specFile)) features.push(...featuresFromSharedTasks(specFile));
    else features.push(featureFromFolder(specFile));
  }
  features.sort((a, b) => a.where.localeCompare(b.where, undefined, { numeric: true }));
  return features;
}

function meter(done, total) {
  const pct = total ? Math.round((done / total) * 100) : 0;
  return `<div class="meter" role="img" aria-label="${done} of ${total} tasks done" title="${done} of ${total} tasks done (${pct}%)"><span style="width:${pct}%"></span></div>`;
}

function card(f) {
  const bits = [];
  if (f.id) bits.push(`<div class="id">${esc(f.id)}</div>`);
  bits.push(`<div class="name">${esc(f.title)}</div>`);
  if (f.total) {
    bits.push(`<div class="meta">${f.done} of ${f.total} tasks</div>${meter(f.done, f.total)}`);
  }
  if (f.stage === "Build" && f.remaining[0]) {
    bits.push(`<div class="next"><span>Next</span> ${esc(f.remaining[0])}</div>`);
  }
  const tags = [];
  if (f.stage === "Done") tags.push(`<span class="tag good">&#10003; Done</span>`);
  if (f.stage !== "Done" && f.questions) {
    tags.push(`<span class="tag warn">! ${f.questions} open question${f.questions === 1 ? "" : "s"}</span>`);
  }
  if (f.criteria) tags.push(`<span class="tag">${f.criteria} criteria</span>`);
  if (f.status && f.stage !== "Done") tags.push(`<span class="tag">${esc(f.status)}</span>`);
  if (tags.length) bits.push(`<div class="tags">${tags.join("")}</div>`);
  bits.push(`<div class="where">${esc(f.where)}</div>`);
  return `<article class="card">${bits.join("")}</article>`;
}

function render(features) {
  const by = Object.fromEntries(STAGES.map((s) => [s, features.filter((f) => f.stage === s)]));
  const tasksDone = features.reduce((n, f) => n + f.done, 0);
  const tasksTotal = features.reduce((n, f) => n + f.total, 0);
  const pct = tasksTotal ? Math.round((tasksDone / tasksTotal) * 100) : 0;
  const questions = features.filter((f) => f.stage !== "Done").reduce((n, f) => n + f.questions, 0);
  const active = by.Plan.length + by.Build.length + by.Review.length;
  const now = new Date();
  const stamp = now.toLocaleString(undefined, { dateStyle: "medium", timeStyle: "short" });

  const tiles = [
    ["Features", String(features.length), ""],
    ["Done", String(by.Done.length), features.length ? `${Math.round((by.Done.length / features.length) * 100)}% of features` : ""],
    ["In progress", String(active), `${by.Spec.length} still in spec`],
    ["Tasks done", `${tasksDone} of ${tasksTotal}`, tasksTotal ? `${pct}%` : "No task lists yet"],
    ["Open questions", String(questions), questions ? "Answer these before planning" : "None"],
  ].map(([label, value, note]) =>
    `<div class="tile"><div class="label">${label}</div><div class="value">${esc(value)}</div><div class="note">${esc(note)}</div></div>`
  ).join("");

  const board = STAGES.map((s) => `
    <section class="col" aria-label="${s}">
      <h2>${s}<span>${by[s].length}</span></h2>
      ${by[s].map(card).join("") || `<p class="empty">Nothing here</p>`}
    </section>`).join("");

  const left = features.filter((f) => f.stage !== "Done" && f.remaining.length);
  const leftHtml = left.length
    ? left.map((f) => `
      <details>
        <summary>${f.id ? `<b>${esc(f.id)}</b> ` : ""}${esc(f.title)} <span>${f.remaining.length} left</span></summary>
        <ul>${f.remaining.slice(0, 60).map((t) => `<li>${esc(t)}</li>`).join("")}</ul>
      </details>`).join("")
    : `<p class="empty">No open tasks.</p>`;

  const empty = features.length ? "" : `
    <p class="callout">No specs found under <code>${esc(ROOT)}</code>. The dashboard looks for any
    folder that contains a <code>spec.md</code>, with optional <code>plan.md</code> and
    <code>tasks.md</code> beside it.</p>`;

  return `<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
${opt.watch ? '<meta http-equiv="refresh" content="5">' : ""}
<title>${esc(TITLE)} progress</title>
<style>
:root{--page:#f6f6f4;--surface:#fff;--ink:#191919;--ink2:#666;--line:#e7e7e7;--track:#e7e7e7;--fill:#1f6fd0;--good:#006c10;--warn:#8a5a00;--col:#efefec}
@media (prefers-color-scheme:dark){:root{--page:#0f0f0f;--surface:#191919;--ink:#efefef;--ink2:#9c9c9c;--line:#303030;--track:#303030;--fill:#6aa9f0;--good:#53c556;--warn:#f0b84a;--col:#141414}}
*{box-sizing:border-box}
body{margin:0;background:var(--page);color:var(--ink);font:15px/1.5 system-ui,-apple-system,"Segoe UI",Roboto,sans-serif}
main{max-width:1280px;margin:0 auto;padding:28px 20px 48px}
h1{font-size:22px;font-weight:600;margin:0}
.sub{color:var(--ink2);font-size:13px;margin:2px 0 22px}
.tiles{display:grid;grid-template-columns:repeat(auto-fit,minmax(170px,1fr));gap:12px;margin-bottom:26px}
.tile{background:var(--surface);border:1px solid var(--line);border-radius:10px;padding:14px 16px}
.tile .label{color:var(--ink2);font-size:13px}
.tile .value{font-size:26px;font-weight:600;line-height:1.25}
.tile .note{color:var(--ink2);font-size:12px;min-height:18px}
.board{display:grid;grid-template-columns:repeat(5,minmax(200px,1fr));gap:12px;overflow-x:auto;padding-bottom:6px}
.col{background:var(--col);border-radius:12px;padding:10px;min-height:120px}
.col h2{display:flex;justify-content:space-between;font-size:14px;font-weight:600;margin:2px 4px 10px}
.col h2 span{color:var(--ink2);font-weight:400}
.card{background:var(--surface);border:1px solid var(--line);border-radius:10px;padding:11px 12px;margin-bottom:8px}
.id{color:var(--ink2);font-size:12px}
.name{font-weight:500;line-height:1.35;margin:1px 0 6px;overflow-wrap:anywhere}
.meta{color:var(--ink2);font-size:12px;margin-bottom:4px}
.meter{height:6px;background:var(--track);border-radius:3px;overflow:hidden;margin-bottom:8px}
.meter span{display:block;height:6px;background:var(--fill);border-radius:3px}
.next{font-size:12px;color:var(--ink);margin-bottom:8px;overflow-wrap:anywhere}
.next span{color:var(--ink2)}
.tags{display:flex;flex-wrap:wrap;gap:6px;margin-bottom:6px}
.tag{font-size:11.5px;border:1px solid var(--line);border-radius:6px;padding:1px 7px;color:var(--ink2)}
.tag.good{color:var(--good);border-color:currentColor}
.tag.warn{color:var(--warn);border-color:currentColor}
.where{color:var(--ink2);font:11.5px/1.4 ui-monospace,Consolas,monospace;overflow-wrap:anywhere}
.empty{color:var(--ink2);font-size:13px;margin:4px}
h3{font-size:16px;font-weight:600;margin:30px 0 10px}
details{background:var(--surface);border:1px solid var(--line);border-radius:10px;padding:10px 14px;margin-bottom:8px}
summary{cursor:pointer}
summary span{color:var(--ink2);font-size:13px;margin-left:6px}
details ul{margin:8px 0 2px;padding-left:20px;color:var(--ink)}
details li{margin:2px 0;overflow-wrap:anywhere}
.rules{color:var(--ink2);font-size:13px;margin-top:30px;border-top:1px solid var(--line);padding-top:14px}
.rules code,.callout code{font:12px ui-monospace,Consolas,monospace}
.callout{background:var(--surface);border:1px solid var(--line);border-radius:10px;padding:14px 16px}
</style>
</head>
<body>
<main>
<h1>${esc(TITLE)}</h1>
<p class="sub">Progress by stage · generated ${esc(stamp)}${opt.watch ? " · refreshes every 5 seconds" : ""}</p>
${empty}
<div class="tiles">${tiles}</div>
<div class="board">${board}</div>
<h3>What is left</h3>
${leftHtml}
<div class="rules">
<b>How a stage is worked out.</b>
Spec: the folder has only <code>spec.md</code>.
Plan: it also has <code>plan.md</code>.
Build: <code>tasks.md</code> has unticked tasks.
Review: every task is ticked.
Done: <code>spec.md</code> says <code>Status: Done</code>, or the folder is under <code>archive/</code>.
A single shared task list is shown as one card per heading, and counts as Done when every task under it is ticked.
</div>
</main>
</body>
</html>
`;
}

function build() {
  const features = collect();
  fs.writeFileSync(OUT, render(features));
  return features;
}

const features = build();
const done = features.filter((f) => f.stage === "Done").length;
console.log(`Wrote ${rel(OUT)}: ${features.length} features, ${done} done.`);
if (opt.watch) {
  console.log("Watching for changes. Press Ctrl+C to stop.");
  setInterval(() => { try { build(); } catch (e) { console.error(e.message); } }, 2000);
}
