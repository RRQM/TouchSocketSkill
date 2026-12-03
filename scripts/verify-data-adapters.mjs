import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';

const repo = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const values = {};
const args = process.argv.slice(2);
for (let i = 0; i < args.length; i++) {
  if (!['--version', '--framework', '--nuget-config'].includes(args[i]) || !args[i + 1] || args[i + 1].startsWith('--')) throw new Error('Usage: node scripts/verify-data-adapters.mjs --version PACKAGE_VERSION --framework TFM [--nuget-config FILE]');
  values[args[i].slice(2)] = args[++i];
}
if (!/^[0-9][a-zA-Z0-9.+-]*$/.test(values.version || '')) throw new Error('Choose an explicit Core package version');
if (!/^net(?:[89]|[1-9][0-9])\.0$/.test(values.framework || '')) throw new Error('Choose an installed modern target framework');
const config = values['nuget-config'] && path.resolve(values['nuget-config']);
if (config && !fs.statSync(config).isFile()) throw new Error('NuGet config must be an existing file');
const root = fs.mkdtempSync(path.join(os.tmpdir(), 'touchsocket-data-adapters-'));
try {
  const source = path.join(repo, 'skills/touchsocket-data-adapters/assets/sensor-protocol');
  for (const name of fs.readdirSync(source).filter(name => name.endsWith('.cs'))) fs.copyFileSync(path.join(source, name), path.join(root, name));
  const project = path.join(root, 'Verify.csproj');
  fs.writeFileSync(project, `<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>${values.framework}</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup><ItemGroup><PackageReference Include="TouchSocket.Core" Version="${values.version}" /></ItemGroup></Project>\n`);
  const commands = [
    ['restore', project, ...(config ? ['--configfile', config] : [])],
    ['build', project, '-c', 'Release', '--no-restore'],
    [path.join(root, 'bin/Release', values.framework, 'Verify.dll')],
  ];
  for (const command of commands) {
    const result = spawnSync('dotnet', command, {cwd: root, encoding: 'utf8', timeout: 180000});
    if (result.error || result.status !== 0) throw new Error(`Verification failed\n${result.error?.message || ''}\n${result.stdout}\n${result.stderr}`);
    if (command === commands.at(-1)) {
      if (!result.stdout.includes('CUSTOM_PROTOCOL_PASS')) throw new Error('Missing verification completion');
      process.stdout.write(result.stdout);
    }
  }
  console.log(`Verified TouchSocket.Core ${values.version}, ${values.framework}, Release.`);
} catch (error) {
  console.error(error.stack || error.message);
  process.exitCode = 1;
} finally {
  if (path.dirname(path.resolve(root)) !== path.resolve(os.tmpdir()) || !path.basename(root).startsWith('touchsocket-data-adapters-')) throw new Error('Unexpected cleanup target');
  fs.rmSync(root, {recursive: true, force: true});
}
