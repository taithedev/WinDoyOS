import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';
const base=new URL('../ui/themes/',import.meta.url);
const themes=JSON.parse(await readFile(new URL('catalog.json',base),'utf8'));
assert.equal(themes.length,100);
assert.equal(new Set(themes.map(x=>x.id)).size,100);
for(const theme of themes){assert.equal(theme.colors.length,3);assert.deepEqual(JSON.parse(await readFile(new URL(theme.id+'/theme.json',base),'utf8')),theme);}
console.log('All 100 theme folders validated');