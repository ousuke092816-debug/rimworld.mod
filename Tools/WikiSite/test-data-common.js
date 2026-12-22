'use strict';
const fs = require('fs'), vm = require('vm'), path = require('path');
module.exports = function(file, globalName, validate) {
  const src = fs.readFileSync(path.join(__dirname, file), 'utf8');
  const context = {window: {}}; vm.runInNewContext(src, context, {timeout: 1000});
  const data = context.window[globalName], errors = [];
  function check(value, label) { if (!value) errors.push(label); }
  function unique(items, n, label) { check(Array.isArray(items) && items.length === n, label + ' count'); if (Array.isArray(items)) { const ids = items.map(x => x && x.id); check(ids.every(x => typeof x === 'string' && x.length) && new Set(ids).size === n, label + ' IDs'); } }
  function local(obj, label) { for (const lang of ['ja','en']) check(obj && typeof obj[lang] === 'string' && obj[lang].trim(), label + '.' + lang); }
  check(data && typeof data === 'object', 'missing data');
  if (data) {
    const text = JSON.stringify(data);
    check(!/anomaly|アノマリー|異常事態/i.test(src + text), 'excluded DLC');
    check(!/[\u6c49\u8bed\u9f99\u95e8\u8fd9\u4e3a\u4e2a\u4eec\u8bf4\u5bf9\u8fc7\u8fd8\u8fdb\u957f\u4e1c\u98ce\u4e91\u65e0]/u.test(text), 'distinctive simplified characters');
    validate(data, check, unique, local);
  }
  if (errors.length) { console.error(file + ' FAIL\n' + errors.join('\n')); process.exitCode = 1; }
  else console.log(file + ' PASS');
};
