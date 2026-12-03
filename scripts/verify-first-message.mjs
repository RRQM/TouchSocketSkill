import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import net from 'node:net';
import assert from 'node:assert/strict';
import {spawn, spawnSync} from 'node:child_process';
import {once} from 'node:events';
import {fileURLToPath} from 'node:url';

const repo = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const args = process.argv.slice(2);
let version, framework, config;
for (let index = 0; index < args.length; index++) {
  const name = args[index];
  if (!['--version', '--framework', '--nuget-config'].includes(name) || !args[index + 1] || args[index + 1].startsWith('--')) throw new Error('Usage: node scripts/verify-first-message.mjs --version PACKAGE_VERSION --framework TFM [--nuget-config FILE]');
  const value = args[++index];
  if (name === '--version') version = value;
  else if (name === '--framework') framework = value;
  else config = path.resolve(value);
}
if (!version || !/^[0-9][a-zA-Z0-9.+-]*$/.test(version)) throw new Error('An explicit package version is required');
if (!framework || !/^net(?:[89]|[1-9][0-9])\.0$/.test(framework)) throw new Error('Choose an installed modern target framework, e.g. net8.0 or net10.0');
if (config && !fs.statSync(config).isFile()) throw new Error('NuGet config must be an existing file');

const root = fs.mkdtempSync(path.join(os.tmpdir(), 'touchsocket-first-message-'));
let server;
function command(args) {
  const result = spawnSync('dotnet', args, {cwd: root, encoding: 'utf8', timeout: 180000});
  if (result.error || result.status !== 0) throw new Error(`dotnet ${args[0]} failed\n${result.error?.message || ''}\n${result.stdout}\n${result.stderr}`);
  return result.stdout;
}
async function exited(child, timeout = 15000) {
  if (child.exitCode !== null && child.stdout?.readableEnded && child.stderr?.readableEnded) return child.exitCode;
  const timer = setTimeout(() => child.kill(), timeout);
  try { const [code] = await once(child, 'close'); return code; }
  finally { clearTimeout(timer); }
}
try {
  const installation = path.join(root, 'installed');
  const installed = spawnSync(process.execPath, [path.join(repo, 'scripts/install-skills.mjs'), '--skill', 'touchsocket-start', '--dest', installation], {cwd: root, encoding: 'utf8'});
  assert.equal(installed.status, 0, installed.stderr);
  const sample = path.join(installation, 'touchsocket-start/assets/tcp-echo');
  const properties = [`-p:TouchSocketSampleVersion=${version}`, `-p:TargetFramework=${framework}`];
  for (const role of ['server', 'client']) {
    const project = path.join(sample, role, 'Demo.csproj');
    command(['restore', project, ...properties, ...(config ? ['--configfile', config] : [])]);
    command(['build', project, '-c', 'Release', '--no-restore', ...properties]);
  }
  const dll = role => path.join(sample, role, 'bin/Release', framework, 'Demo.dll');
  server = spawn('dotnet', [dll('server'), '0'], {cwd: root, stdio: ['pipe', 'pipe', 'pipe']});
  let output = '', errors = '';
  server.stderr.setEncoding('utf8').on('data', text => { errors += text; });
  const port = await new Promise((resolve, reject) => {
    const finish = value => { clearTimeout(timer); resolve(value); };
    const timer = setTimeout(() => reject(new Error(`Server did not become ready: ${output}\n${errors}`)), 15000);
    server.once('error', error => { clearTimeout(timer); reject(error); });
    server.once('exit', code => { clearTimeout(timer); reject(new Error(`Server exited before READY: ${code}\n${errors}`)); });
    server.stdout.setEncoding('utf8').on('data', text => {
      output += text;
      const match = output.match(/TCP_READY (\d+)/);
      if (match) finish(Number(match[1]));
    });
  });
  const client = spawnSync('dotnet', [dll('client'), String(port)], {cwd: root, encoding: 'utf8', timeout: 20000});
  assert.equal(client.status, 0, `${client.error || ''}\n${client.stdout}\n${client.stderr}`);
  assert(client.stdout.includes('ECHO 你好，TouchSocket'), client.stdout);
  assert(client.stdout.includes('TCP_PASS'), client.stdout);
  server.stdin.end('\n');
  assert.equal(await exited(server), 0, `${output}\n${errors}`);
  assert(output.includes('TCP_STOPPED'), output);
  await new Promise((resolve, reject) => {
    const probe = net.createServer();
    probe.once('error', reject);
    probe.listen(port, '127.0.0.1', () => probe.close(error => error ? reject(error) : resolve()));
  });
  console.log(`PASS: ${version}, ${framework}; both projects built, UTF-8 echo matched, client exited, server stopped and port released.`);
} catch (error) {
  console.error(error.stack || error.message);
  process.exitCode = 1;
} finally {
  if (server && server.exitCode === null) { server.kill(); await exited(server); }
  assert.equal(path.dirname(path.resolve(root)), path.resolve(os.tmpdir()));
  assert(path.basename(root).startsWith('touchsocket-first-message-'));
  fs.rmSync(root, {recursive: true, force: true});
}
