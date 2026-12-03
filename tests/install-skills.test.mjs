import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
import {files, validateSkill} from '../scripts/validate-skills.mjs';

const repo = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const manifest = JSON.parse(fs.readFileSync(path.join(repo, 'catalog/skills.json'), 'utf8')).skills;
const run = args => spawnSync(process.execPath, [path.join(repo, 'scripts/install-skills.mjs'), ...args], {encoding: 'utf8'});
function temporary(action) {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'touchsocket-skill-install-'));
  try { action(root); }
  finally {
    assert.equal(path.dirname(path.resolve(root)), path.resolve(os.tmpdir()));
    assert(path.basename(root).startsWith('touchsocket-skill-install-'));
    fs.rmSync(root, {recursive: true, force: true});
  }
}

test('all skills install with portable resources, UI and license; root bundles its routes', () => temporary(dest => {
  const result = run(['--all', '--dest', dest]);
  assert.equal(result.status, 0, result.stderr);
  assert.equal(fs.readdirSync(dest).length, manifest.length);
  for (const skill of manifest) {
    const target = path.join(dest, skill.name);
    validateSkill(target, skill.name);
    assert(fs.existsSync(path.join(target, 'LICENSE')));
    if (skill.path !== '.') {
      for (const original of files(path.join(repo, skill.path))) {
        assert.deepEqual(fs.readFileSync(path.join(target, path.relative(path.join(repo, skill.path), original))), fs.readFileSync(original));
      }
      assert(fs.existsSync(path.join(dest, 'touchsocket', skill.path, 'SKILL.md')));
    }
  }
  assert(!fs.existsSync(path.join(dest, 'touchsocket', '.git')));
}));

test('standalone Redis installs without requiring parent skill or sibling resources', () => temporary(dest => {
  const result = run(['--skill', 'touchsocket-redis', '--dest', dest]);
  assert.equal(result.status, 0, result.stderr);
  assert.deepEqual(fs.readdirSync(dest), ['touchsocket-redis']);
  validateSkill(path.join(dest, 'touchsocket-redis'), 'touchsocket-redis');
}));

test('standalone adapter skill includes runnable codec and WaitPool assets without sibling dependencies', () => temporary(dest => {
  const result = run(['--skill', 'touchsocket-data-adapters', '--dest', dest]);
  assert.equal(result.status, 0, result.stderr);
  const target = path.join(dest, 'touchsocket-data-adapters');
  validateSkill(target, 'touchsocket-data-adapters');
  for (const name of ['SensorPacket.cs', 'SensorCommandChannel.cs', 'Program.cs']) {
    assert.deepEqual(fs.readFileSync(path.join(target, 'assets/sensor-protocol', name)), fs.readFileSync(path.join(repo, 'skills/touchsocket-data-adapters/assets/sensor-protocol', name)));
  }
  assert.deepEqual(fs.readdirSync(dest), ['touchsocket-data-adapters']);
}));

test('new Pro SMB skill installs alone with client and server examples and local configuration', () => temporary(dest => {
  const result = run(['--skill', 'touchsocket-smb', '--dest', dest]);
  assert.equal(result.status, 0, result.stderr);
  const target = path.join(dest, 'touchsocket-smb');
  validateSkill(target, 'touchsocket-smb');
  assert.deepEqual(fs.readdirSync(dest), ['touchsocket-smb']);
  for (const name of ['smb-client', 'smb-loopback']) {
    const project = fs.readFileSync(path.join(target, 'assets', name, 'Demo.csproj'), 'utf8');
    assert(project.includes('PackageReference Include="TouchSocketPro"'));
    assert(project.includes('TSP_SMB'));
    assert(!project.includes('ProjectReference'));
    assert(fs.existsSync(path.join(target, 'assets', name, 'Program.cs')));
  }
}));

test('all registered Pro modules have bundled guidance and dependencies remain in the module catalog', () => {
  const modules = JSON.parse(fs.readFileSync(path.join(repo, 'catalog/pro-modules.json'), 'utf8')).modules;
  const ids = new Set(modules.map(module => module.id));
  assert.equal(ids.size, modules.length);
  for (const module of modules) {
    const skill = manifest.find(item => item.name === module.skill);
    assert(skill, module.id);
    assert(fs.existsSync(path.join(repo, skill.path, module.reference)), module.id);
    for (const dependency of module.dependencies) assert(ids.has(dependency), `${module.id} -> ${dependency}`);
  }
  for (const id of ['MCP', 'SMB', 'S7', 'MODBUS', 'PLCBRIDGES', 'DMTP_PIXSTREAM', 'ASPNETCORE']) assert(ids.has(id));
});

test('existing user skill blocks the whole operation before any earlier selection is copied', () => temporary(dest => {
  const existing = path.join(dest, 'touchsocket-redis');
  fs.mkdirSync(existing);
  fs.writeFileSync(path.join(existing, 'SKILL.md'), 'user customization');
  const result = run(['--skill', 'touchsocket-start', '--skill', 'touchsocket-redis', '--dest', dest]);
  assert.notEqual(result.status, 0);
  assert.equal(fs.readFileSync(path.join(existing, 'SKILL.md'), 'utf8'), 'user customization');
  assert.deepEqual(fs.readdirSync(dest), ['touchsocket-redis']);
}));

test('invalid selection and arguments do not create destination', () => temporary(root => {
  const dest = path.join(root, 'not-created');
  for (const args of [
    ['--skill', '../escape'], ['--all', '--skill', 'touchsocket-redis'],
    ['--skill'], ['--unknown'], ['--dest', dest],
  ]) {
    const result = run([...args, '--dest', dest]);
    assert.notEqual(result.status, 0);
    assert(!fs.existsSync(dest));
  }
}));

test('listing is read-only and installation inside source is rejected', () => {
  const listed = run(['--list']);
  assert.equal(listed.status, 0, listed.stderr);
  assert.equal(listed.stdout.trim().split('\n').length, manifest.length);
  const result = run(['--all', '--dest', path.join(repo, 'installation-must-not-exist')]);
  assert.notEqual(result.status, 0);
  assert(!fs.existsSync(path.join(repo, 'installation-must-not-exist')));
});

test('standalone instructions reject external documentation and framework checkout dependencies', () => temporary(dest => {
  assert.equal(run(['--skill', 'touchsocket-redis', '--dest', dest]).status, 0);
  const target = path.join(dest, 'touchsocket-redis');
  const file = path.join(target, 'references', 'nonportable.md');
  for (const bad of [
    '[指南](https://touchsocket.net/docs/current/)',
    '查阅 https://www.touchsocket.net/docs/current/',
    '[示例](https://example.org/tutorial)',
    '请读取 Src/TouchSocket.Redis.Shared/RedisClient.cs',
    '请读取 SimpleTest2/RedisDemo/Program.cs',
    '[父目录](../../missing.md)',
  ]) {
    fs.writeFileSync(file, bad);
    assert.throws(() => validateSkill(target, 'touchsocket-redis'));
  }
  fs.writeFileSync(file, '[内置工程](../assets/redis-loopback/Demo.csproj)');
  validateSkill(target, 'touchsocket-redis');
}));

test('installed example has complete local sources and NuGet dependencies without project checkout references', () => temporary(dest => {
  assert.equal(run(['--skill', 'touchsocket-redis', '--dest', dest]).status, 0);
  const sample = path.join(dest, 'touchsocket-redis', 'assets', 'redis-loopback');
  const project = fs.readFileSync(path.join(sample, 'Demo.csproj'), 'utf8');
  assert(project.includes('PackageReference Include="TouchSocket.Redis"'));
  assert(!project.includes('ProjectReference'));
  assert(fs.existsSync(path.join(sample, 'Program.cs')));
  const reference = fs.readFileSync(path.join(dest, 'touchsocket-redis/references/examples.md'), 'utf8');
  assert(reference.includes(fs.readFileSync(path.join(sample, 'Program.cs'), 'utf8').trimEnd()));
}));

test('installation excludes local build products while preserving complete example sources', () => temporary(root => {
  const source = path.join(root, 'source');
  fs.mkdirSync(path.join(source, 'scripts'), {recursive: true});
  fs.mkdirSync(path.join(source, 'catalog'));
  fs.copyFileSync(path.join(repo, 'scripts/install-skills.mjs'), path.join(source, 'scripts/install-skills.mjs'));
  fs.copyFileSync(path.join(repo, 'catalog/skills.json'), path.join(source, 'catalog/skills.json'));
  fs.copyFileSync(path.join(repo, 'LICENSE'), path.join(source, 'LICENSE'));
  const skillSource = path.join(source, 'skills/touchsocket-redis');
  fs.cpSync(path.join(repo, 'skills/touchsocket-redis'), skillSource, {recursive: true});
  for (const name of ['bin', 'obj', '.vs', 'node_modules']) {
    const product = path.join(skillSource, 'assets/redis-loopback', name);
    fs.mkdirSync(product, {recursive: true});
    fs.writeFileSync(path.join(product, 'local-product.txt'), 'not distributable');
  }
  fs.writeFileSync(path.join(skillSource, 'assets/redis-loopback/TouchSocketPro.props'), 'local license configuration must not be distributed');
  const destination = path.join(root, 'installed');
  const result = spawnSync(process.execPath, [path.join(source, 'scripts/install-skills.mjs'), '--skill', 'touchsocket-redis', '--dest', destination], {encoding: 'utf8'});
  assert.equal(result.status, 0, result.stderr);
  const installed = path.join(destination, 'touchsocket-redis');
  validateSkill(installed, 'touchsocket-redis');
  const sample = path.join(installed, 'assets/redis-loopback');
  assert(fs.existsSync(path.join(sample, 'Demo.csproj')));
  assert(fs.existsSync(path.join(sample, 'Program.cs')));
  for (const name of ['bin', 'obj', '.vs', 'node_modules']) assert(!fs.existsSync(path.join(sample, name)));
  assert(!fs.existsSync(path.join(sample, 'TouchSocketPro.props')));
}));
