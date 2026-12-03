import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const catalog = JSON.parse(fs.readFileSync(path.join(root, 'catalog/examples.json'), 'utf8'));
const check = process.argv.slice(2).includes('--check');
if (process.argv.slice(2).some(arg => arg !== '--check')) throw new Error('Usage: node scripts/sync-examples.mjs [--check]');
const outputs = new Map(), references = new Map();
for (const example of catalog.examples) {
  const base = `skills/${example.skill}`;
  const relative = `assets/${example.directory}`;
  const directory = `${base}/${relative}`;
  const packages = [...example.packages.map(name => [name, '$(TouchSocketSampleVersion)']), ...Object.entries(example.dependencies || {})];
  const project = [
    '<Project Sdk="Microsoft.NET.Sdk">', '  <PropertyGroup>', '    <OutputType>Exe</OutputType>',
    `    <TargetFramework>${catalog.framework}</TargetFramework>`, '    <ImplicitUsings>enable</ImplicitUsings>',
    '    <Nullable>enable</Nullable>',
    `    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">${example.version || catalog.version}</TouchSocketSampleVersion>`,
    ...(example.symbols ? ['    <LangVersion>14.0</LangVersion>', `    <DefineConstants>$(DefineConstants);${example.symbols.join(';')}</DefineConstants>`] : []),
    '  </PropertyGroup>', '  <ItemGroup>',
    ...packages.map(([name, version]) => `    <PackageReference Include="${name}" Version="${version}" />`),
    ...(example.frameworkReferences || []).map(name => `    <FrameworkReference Include="${name}" />`),
    '  </ItemGroup>', '</Project>', '',
  ].join('\n');
  outputs.set(`${directory}/Demo.csproj`, project);
  if (!references.has(base)) references.set(base, [
    '# 内置完整示例', '',
    '以下代码与工程随本技能分发，不需要框架源码或外部文档。安装 .NET 10 SDK 后，在本技能目录运行下列命令；第一次运行会还原正常的 NuGet 依赖。每个工程在项目配置中固定自己的包基线，不要求已有业务项目升级到此版本。', '',
    '可通过 `-p:TouchSocketSampleVersion=目标版本` 修改样板包版本；先构建验证 API 差异。实际项目保留原目标框架和中央包管理；需要旧框架时调整不受支持的等待/流 API。', '',
  ]);
  const lines = references.get(base);
  lines.push(`## ${example.title}`, '', `包基线：\`${example.version || catalog.version}\`。${example.packages.includes('TouchSocketPro') ? '编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。' : ''}`, '', example.note, '', '```powershell',
    `dotnet ${example.mode === 'build' ? 'build' : 'run --project'} ${relative}/Demo.csproj -c Release`, '```', '',
    `成功${example.mode === 'build' ? '运行' : ''}标记：\`${example.marker}\`。${example.mode === 'build' ? '构建通过只表示编译成功，不代表认证、授权或远端互通通过。' : ''}`, '',
    `完整项目：[Demo.csproj](../${relative}/Demo.csproj)。依赖及编译配置：`, '', '```xml', project.trimEnd(), '```', '');
  const sources = fs.readdirSync(path.join(root, directory)).filter(name => name.endsWith('.cs')).sort();
  for (const name of sources) {
    const code = fs.readFileSync(path.join(root, directory, name), 'utf8').replace(/\r\n/g, '\n').trimEnd();
    lines.push(`### ${name}`, '', `[内置文件](../${relative}/${name})；可复制到目标消费工程：`, '', '```csharp', code, '```', '');
  }
}
for (const [base, lines] of references) outputs.set(`${base}/references/examples.md`, lines.join('\n'));
let changed = 0;
for (const [relative, content] of outputs) {
  const target = path.join(root, relative);
  const previous = fs.existsSync(target) ? fs.readFileSync(target, 'utf8').replace(/\r\n/g, '\n') : null;
  if (previous === content) continue;
  changed++;
  if (check) { console.error(`Out of date: ${relative}`); continue; }
  fs.mkdirSync(path.dirname(target), {recursive: true});
  fs.writeFileSync(target, content);
}
if (check && changed) process.exitCode = 1;
else console.log(`${check ? 'Checked' : 'Synchronized'} ${outputs.size} bundled example projects/references; ${changed} changed.`);
