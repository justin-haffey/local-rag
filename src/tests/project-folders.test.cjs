const test = require('node:test');
const assert = require('node:assert/strict');
const folders = require('../LocalRag.Host/wwwroot/project-folders.js');
test('absolute folder selection is converted only within the chosen project', () => {
  assert.equal(folders.relative('C:/Projects/One', 'C:/Projects/One/docs'), 'docs');
  assert.equal(folders.relative('C:/Projects/One', 'c:/projects/one/docs'), 'docs');
  for (const path of ['C:/Projects/Other/docs', 'C:/Projects/OneMore/docs', 'C:/Projects/One', '../docs', '/docs']) assert.throws(() => folders.relative('C:/Projects/One', path));
});
test('empty selection is explicit; duplicate, nested and invalid paths cannot broaden it', () => {
  assert.deepEqual(folders.normalize([]), []);
  assert.deepEqual(folders.normalize(['docs', '.swe']), ['docs', '.swe']);
  for (const list of [['docs', 'DOCS'], ['docs', 'docs/plan'], ['CON'], ['docs.'], ['docs//plan'], ['docs/*'], Array(65).fill('x')]) assert.throws(() => folders.normalize(list));
});
test('explicit upgrade retains project identity and only global references, without mutating input', () => {
  const original = {schemaVersion:1, solution:{name:'Studio',description:'Creative work'},instanceId:'retained',knowledgeBases:[{sourceId:'local'},{sourceId:'global'}]};
  const upgraded=folders.upgrade(JSON.stringify(original),'different','C:/Projects/One',[{sourceId:'local',scope:'local'},{sourceId:'global',scope:'global'}]);
  assert.equal(upgraded.schemaVersion,2); assert.equal(upgraded.instanceId,'retained'); assert.deepEqual(upgraded.solution,original.solution);
  assert.deepEqual(upgraded.indexedFolders,[]); assert.deepEqual(upgraded.knowledgeBases,[{sourceId:'global'}]); assert.equal(original.schemaVersion,1);
  assert.throws(()=>folders.upgrade(JSON.stringify(original),'different','C:/Projects/One',[]));
});

test('Browse expands typed relative paths inside the chosen project', () => {
  assert.equal(folders.browsePath('C:/Projects/One','docs'), 'C:/Projects/One/docs');
  assert.equal(folders.browsePath('C:/Projects/One',''), 'C:/Projects/One');
  assert.equal(folders.browsePath('C:/Projects/One','C:/Projects/One'), 'C:/Projects/One');
  assert.throws(()=>folders.browsePath('C:/Projects/One','C:/Projects/Other/docs'));
});
test('optional globals preserve v2 folder declarations instead of broadening to catalog locals', async () => {
  const value={schemaVersion:2,solution:{name:'Project',description:''},instanceId:'id',knowledgeBases:[{sourceId:'saved-global'}],indexedFolders:['docs']};
  let validated=false;
  const result=await folders.scopeWithGlobals('C:/Projects/One',['chosen-global'],[{sourceId:'omitted-local',scope:'local',owningProjectRoot:'C:/Projects/One'}],async()=>({content:JSON.stringify(value)}),async()=>{validated=true;});
  assert.equal(validated,true); assert.equal(result.sourceIds,undefined);
  assert.deepEqual(JSON.parse(result.projectConfiguration).indexedFolders,['docs']);
  assert.deepEqual(JSON.parse(result.projectConfiguration).knowledgeBases,[{sourceId:'saved-global'},{sourceId:'chosen-global'}]);
  assert.deepEqual(value.knowledgeBases,[{sourceId:'saved-global'}]);
  await assert.rejects(()=>folders.scopeWithGlobals('C:/Projects/One',[],[],async()=>({content:JSON.stringify(value)}),async()=>{throw Error('invalid or unapplied config');}),/invalid/);
});
