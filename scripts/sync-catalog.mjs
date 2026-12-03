import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const check = process.argv.slice(2).includes('--check');
if (process.argv.slice(2).some(arg => arg !== '--check')) throw new Error('Usage: node scripts/sync-catalog.mjs [--check]');
const skills = JSON.parse(fs.readFileSync(path.join(root, 'catalog/skills.json'), 'utf8')).skills;
const components = JSON.parse(fs.readFileSync(path.join(root, 'catalog/components.json'), 'utf8')).components;
const outputs = new Map();
const table = [
  '# 组件与包索引', '',
  '由维护仓库的组件目录生成。先核实实际包及公开 API，不能把源码项目名当成 NuGet 分发名。Pro 列统一引用 TouchSocketPro，不安装旧专业版分包。没有开源包的记录不代表可以猜一个同名包。', '',
  '| 组件 | 开源 NuGet | 统一 Pro 模块 | 用途 |', '| --- | --- | --- | --- |',
  ...components.map(c => `| ${c.name}${c.isNew ? ' · NEW' : ''} | ${c.package || (c.verifyAvailability ? '先核实公开入口' : c.proOnly ? 'Pro 专有' : '按 Pro 能力选择')} | ${c.symbol || (c.defaultIncluded ? '默认包含' : '核实目标包')} | ${c.scenario} |`),
  '', '具体包版本、外部依赖、目标框架和授权以消费项目及包内 Readme 为准。此索引不固定默认安装版本，不承诺所有承载或设备支持范围。', '',
].join('\n');
outputs.set('references/assembly-catalog.md', table);
outputs.set('skills/touchsocket-setup/references/components.md', table);
for (const skill of skills) {
  const relative = path.posix.join(skill.path, 'agents/openai.yaml');
  const target = path.join(root, relative);
  let yaml = fs.existsSync(target) ? fs.readFileSync(target, 'utf8').replace(/\r\n/g, '\n') : 'interface:\n';
  if (!/^interface:\s*$/m.test(yaml)) throw new Error(`Missing interface in ${relative}`);
  for (const [key, value] of Object.entries({display_name: skill.title, short_description: skill.summary, default_prompt: skill.prompt})) {
    const pattern = new RegExp(`^  ${key}:.*$`, 'm');
    const line = `  ${key}: ${JSON.stringify(value)}`;
    yaml = pattern.test(yaml) ? yaml.replace(pattern, () => line) : yaml.replace(/^interface:\s*$/m, match => `${match}\n${line}`);
  }
  outputs.set(relative, yaml);
}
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
else console.log(`${check ? 'Checked' : 'Synchronized'} ${outputs.size} catalog/UI files; ${changed} changed.`);
