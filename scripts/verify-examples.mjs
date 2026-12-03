import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import assert from 'node:assert/strict';
import {spawn} from 'node:child_process';
import {fileURLToPath} from 'node:url';

const repo = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const catalog = JSON.parse(fs.readFileSync(path.join(repo, 'catalog/examples.json'), 'utf8'));
const args = process.argv.slice(2);
const values = {};
for (let i = 0; i < args.length; i++) {
  if (args[i] === '--build-only') { values['build-only'] = true; continue; }
  if (!['--skill', '--nuget-config', '--pro-props', '--configuration', '--example'].includes(args[i]) || !args[i + 1] || args[i + 1].startsWith('--'))
    throw new Error('Usage: node scripts/verify-examples.mjs [--skill NAME] [--example DIRECTORY] [--configuration Debug|Release] [--build-only] [--nuget-config FILE] [--pro-props FILE]');
  values[args[i].slice(2)] = args[++i];
}
const configuration = values.configuration || 'Release';
if (!['Debug', 'Release'].includes(configuration)) throw new Error('Choose Debug or Release');
if (configuration === 'Debug' && !values['build-only']) throw new Error('Debug validation must be --build-only; it does not establish runtime authorization');
const examples = catalog.examples.filter(example => example.mode !== 'interactive' && (!values.skill || example.skill === values.skill) && (!values.example || example.directory === values.example));
if (!examples.length) throw new Error('No automatic example selected; use verify-first-message.mjs for the interactive pair');
const root = fs.mkdtempSync(path.join(os.tmpdir(), 'touchsocket-bundled-examples-'));
function run(command, arguments_, cwd, timeout = 180000) {
  return new Promise((resolve, reject) => {
    const child = spawn(command, arguments_, {cwd, stdio: ['ignore', 'pipe', 'pipe']});
    let output = '';
    child.stdout.on('data', data => { output += data; });
    child.stderr.on('data', data => { output += data; });
    const timer = setTimeout(() => child.kill(), timeout);
    child.on('error', reject);
    child.on('close', code => {
      clearTimeout(timer);
      if (code !== 0) reject(new Error(`${command} ${arguments_.join(' ')} failed (${code})\n${output}`));
      else resolve(output);
    });
  });
}
try {
  // 验证真正独立安装后的样板；运行位置与框架/本仓库检出无关。
  for (const skill of new Set(examples.map(example => example.skill))) {
    await run(process.execPath, [path.join(repo, 'scripts/install-skills.mjs'), '--skill', skill, '--dest', root], root);
  }
  const failures = [];
  let verified = 0, skipped = 0;
  for (const example of examples) {
    const directory = path.join(root, example.skill, 'assets', example.directory);
    if (example.packages.includes('TouchSocketPro') && !values['pro-props'] && configuration !== 'Debug') {
      skipped++;
      console.log(`NOT VERIFIED ${example.skill}: Pro build and runtime require a valid license; supply --pro-props FILE to build with your configuration.`);
      continue;
    }
    try {
      if (example.packages.includes('TouchSocketPro') && values['pro-props'])
        fs.copyFileSync(path.resolve(values['pro-props']), path.join(directory, 'TouchSocketPro.props'));
      await run('dotnet', ['restore', 'Demo.csproj', ...(values['nuget-config'] ? ['--configfile', path.resolve(values['nuget-config'])] : [])], directory);
      await run('dotnet', ['build', 'Demo.csproj', '-c', configuration, '--no-restore'], directory);
      const execute = example.mode === 'run' && !values['build-only'];
      if (execute) {
        const output = await run('dotnet', [path.join(directory, 'bin', configuration, catalog.framework, 'Demo.dll')], directory, 60000);
        assert(output.includes(example.marker), `${example.skill}: missing ${example.marker}\n${output}`);
        console.log(output.trim());
      }
      console.log(`PASS ${example.skill}/${example.directory} (${execute ? 'built and ran' : 'built only'}, ${example.version || catalog.version}, ${configuration})`);
      verified++;
    } catch (error) { failures.push(example.skill); console.error(error.message); }
  }
  if (failures.length) throw new Error(`Failed samples: ${failures.join(', ')}`);
  console.log(`Verified ${verified} installed standalone sample projects; ${skipped} require Pro configuration (${catalog.framework}, ${configuration}${values['build-only'] ? ', no runtime verification' : ''}).`);
} catch (error) { console.error(error.stack || error.message); process.exitCode = 1; }
finally {
  assert.equal(path.dirname(path.resolve(root)), path.resolve(os.tmpdir()));
  assert(path.basename(root).startsWith('touchsocket-bundled-examples-'));
  fs.rmSync(root, {recursive: true, force: true});
}
