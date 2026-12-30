'use strict';

const {execFileSync} = require('node:child_process');

// Тот же источник шаблонов и чисел, что и у команды «Обновить из Excel».
module.exports = function readBook() {
  const windows = process.platform === 'win32';
  const inspect = 'import json,talent_book;print(json.dumps(talent_book.read(),ensure_ascii=True))';
  return JSON.parse(execFileSync(windows ? 'py' : 'python3', [...(windows ? ['-3'] : []), '-B', '-c', inspect],
    {cwd:__dirname, encoding:'utf8'}));
};
