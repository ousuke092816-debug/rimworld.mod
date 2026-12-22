'use strict';
const fs = require('fs');
const path = require('path');
const vm = require('vm');
const assert = require('assert');

class Element {
  constructor(tag) { this.tagName = tag; this.children = []; this.listeners = {}; this.attributes = {}; this.style = {}; this._text = ''; this.disabled = false; }
  set textContent(value) { this._text = String(value); this.children = []; }
  get textContent() { return this._text + this.children.map(child => child.textContent).join(''); }
  appendChild(child) { this.children.push(child); return child; }
  setAttribute(key, value) { this.attributes[key] = String(value); }
  addEventListener(type, fn) { this.listeners[type] = fn; }
  click() { assert(!this.disabled, 'attempted to click disabled button'); assert(this.listeners.click, 'missing click handler'); this.listeners.click(); }
}
function find(root, predicate) { const result = []; function visit(e) { if (predicate(e)) result.push(e); e.children.forEach(visit); } visit(root); return result; }
function withClass(root, name) { return find(root, e => (e.className || '').split(/\s+/).includes(name)); }
const html = fs.readFileSync(path.join(__dirname, 'index.html'), 'utf8');
const scripts = [...html.matchAll(/<script(?:\s[^>]*)?>([\s\S]*?)<\/script>/gi)];
assert.strictEqual(scripts.length, 1, 'expected one inline script');
const scenarioNames = ['Starmound: Last Record-Keepers', 'Irontree: New Roots', 'Forge: Clan Off the Hull', 'Whitecrown: Bannerless Hold', 'Tidering: Dry Channels', 'Skymark: Silent Relay', 'Mixed: Four Fires, One Home', 'Mixed: A Home Built by Six Hands'];
const cultureNames = ['Starmound', 'Irontree', 'Forge', 'Whitecrown', 'Tidering', 'Skymark'];
const presets = ['Peaceful', 'Community Builder', 'Strive to Survive'];
const counts = [4, 5, 4, 5, 4, 4, 8, 6];
let runs = 0; const reached = Array(8).fill(0);
function run(answers) {
  const app = new Element('div'), language = new Element('button');
  const document = { documentElement: {}, title: '', createElement: tag => new Element(tag), getElementById: id => { assert(['app', 'language'].includes(id)); return id === 'app' ? app : language; } };
  vm.runInNewContext(scripts[0][1], { document }, { timeout: 1000 });
  assert.strictEqual(document.documentElement.lang, 'ja');
  const jaIntro = app.textContent; language.click(); assert.strictEqual(document.documentElement.lang, 'en'); assert(app.textContent.includes('Start the quiz')); assert.notStrictEqual(app.textContent, jaIntro);
  withClass(app, 'primary')[0].click();
  answers.forEach((answer, step) => {
    assert(app.textContent.includes('Question ' + (step + 1) + ' / 6'));
    let next = withClass(app, 'primary')[0]; assert(next.disabled);
    let options = withClass(app, 'options')[0].children; assert.strictEqual(options.length, step < 3 ? 6 : 3);
    options[answer].click(); options = withClass(app, 'options')[0].children;
    assert.strictEqual(options[answer].attributes['aria-pressed'], 'true');
    next = withClass(app, 'primary')[0]; assert(!next.disabled);
    if (step === 2) { const en = app.textContent; language.click(); assert.strictEqual(document.documentElement.lang, 'ja'); assert.notStrictEqual(app.textContent, en); assert.strictEqual(withClass(app, 'options')[0].children[answer].attributes['aria-pressed'], 'true'); language.click(); assert.strictEqual(app.textContent, en); }
    withClass(app, 'primary')[0].click();
  });
  const scores = Array(6).fill(0); answers.slice(0, 3).forEach(i => scores[i]++);
  const best = scores.indexOf(Math.max(...scores)); const scenario = answers[3] === 0 ? best : answers[3] + 5;
  const level = Math.round((answers[4] + answers[5]) / 2);
  assert.strictEqual(find(app, e => e.tagName === 'h1')[0].textContent, scenarioNames[scenario]);
  const values = find(app, e => e.tagName === 'strong').map(e => e.textContent);
  assert.deepStrictEqual(values, [cultureNames[best], presets[level], String(counts[scenario])]);
  const enResult = app.textContent; language.click(); assert.strictEqual(document.documentElement.lang, 'ja'); assert.notStrictEqual(app.textContent, enResult); language.click(); assert.strictEqual(app.textContent, enResult);
  reached[scenario]++; runs++;
}
try {
  for (let a = 0; a < 6; a++) for (let b = 0; b < 6; b++) for (let c = 0; c < 6; c++) for (let d = 0; d < 3; d++) for (let e = 0; e < 3; e++) for (let f = 0; f < 3; f++) run([a,b,c,d,e,f]);
  assert.strictEqual(runs, 5832); assert(reached.every(n => n > 0));
  console.log('PASS: ' + runs + ' answer combinations; JA/EN switching; 0 exceptions');
  reached.forEach((n, i) => console.log(scenarioNames[i] + ': ' + n));
} catch (err) { console.error('FAIL after ' + runs + ' combinations:', err.stack || err); process.exitCode = 1; }
