import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

const repo = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const read = file => fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n');
export function files(directory) {
  return fs.readdirSync(directory, {withFileTypes: true}).flatMap(entry => {
    if (['.git', 'node_modules', 'bin', 'obj', '.vs', '.idea', 'touchsocketpro.props'].includes(entry.name.toLowerCase())) return [];
    const full = path.join(directory, entry.name);
    if (entry.isSymbolicLink()) throw new Error(`Unexpected symlink in skill package: ${full}`);
    return entry.isDirectory() ? files(full) : [full];
  });
}
function isInside(parent, value) {
  const relative = path.relative(parent, value);
  return !path.isAbsolute(relative) && relative !== '..' && !relative.startsWith(`..${path.sep}`);
}
export function validateSkill(directory, name) {
  const root = path.resolve(directory);
  const content = read(path.join(root, 'SKILL.md'));
  const front = content.match(/^---\n([\s\S]*?)\n---(?:\n|$)/)?.[1];
  if (!front || front.match(/^name:\s*(.+)$/m)?.[1] !== name || !/^description:\s*\S/m.test(front)) throw new Error(`Invalid entrypoint: ${name}`);
  const metadata = read(path.join(root, 'agents/openai.yaml'));
  if (!metadata.includes(`$${name}`) || !/^interface:/m.test(metadata)) throw new Error(`Invalid UI metadata: ${name}`);
  let links = 0;
  for (const file of files(root).filter(file => file.endsWith('.md'))) {
    const text = read(file);
    if (/https?:\/\/(?:www\.)?touchsocket\.net\b/i.test(text)) throw new Error(`External documentation dependency: ${file}`);
    if (/(?:\bSrc|\bSimpleTest2?|\bXUnitTest|\bexamples(?:-pro)?)[/\\]/.test(text) || /\b\w+\.Shared[/\\]/.test(text)) throw new Error(`External framework source path: ${file}`);
    if (/\[TODO(?::|\])|\[INSERT_|TODO_REPLACE/.test(text)) throw new Error(`Unfinished scaffold: ${file}`);
    for (const match of text.matchAll(/(?<!!)\[[^\]\n]+\]\(([^\s)]+)(?:\s+"[^"\n]*")?\)/g)) {
      const href = match[1];
      if (/^https?:/i.test(href)) throw new Error(`Skill instructions must embed guidance instead of linking out: ${file} -> ${href}`);
      if (/^(?:[a-z][a-z\d+.-]*:|#)/i.test(href)) continue;
      const relative = decodeURIComponent(href.split('#')[0]);
      if (!relative) continue;
      const target = path.resolve(path.dirname(file), relative);
      if (!isInside(root, target)) throw new Error(`Standalone skill link escapes package: ${file} -> ${href}`);
      if (!fs.existsSync(target)) throw new Error(`Missing skill resource: ${file} -> ${href}`);
      links++;
    }
  }
  return links;
}

function main() {
  const args = process.argv.slice(2);
  let installed;
  for (let index = 0; index < args.length; index++) {
    const option = args[index];
    if (option !== '--installed' || !args[index + 1] || args[index + 1].startsWith('--')) throw new Error('Usage: node scripts/validate-skills.mjs [--installed DIRECTORY]');
    installed = path.resolve(args[++index]);
  }
  const manifest = JSON.parse(read(path.join(repo, 'catalog/skills.json'))).skills;
  const catalog = JSON.parse(read(path.join(repo, 'catalog/components.json'))).components;
  const modules = JSON.parse(read(path.join(repo, 'catalog/pro-modules.json'))).modules;
  if (new Set(manifest.map(item => item.name)).size !== manifest.length) throw new Error('Duplicate skill names');
  if (new Set(catalog.map(item => item.id)).size !== catalog.length) throw new Error('Duplicate component IDs');
  let links = 0, count = 0;
  for (const skill of manifest) {
    if (!/^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(skill.name) || skill.name.length > 64) throw new Error(`Invalid skill name: ${skill.name}`);
    const directory = installed ? path.join(installed, skill.name) : path.join(repo, skill.path);
    if (installed && !fs.existsSync(directory)) continue;
    links += validateSkill(directory, skill.name);
    count++;
    if (!installed && skill.path !== '.' && !read(path.join(repo, 'SKILL.md')).includes(`${skill.path}/SKILL.md`)) throw new Error(`Missing root route: ${skill.name}`);
  }
  if (!count) throw new Error('No installed skill found');
  for (const component of catalog) {
    if (!manifest.some(skill => skill.name === component.skill)) throw new Error(`Unknown component skill: ${component.id}`);
    if (component.package?.startsWith('TouchSocketPro.')) throw new Error(`Obsolete Pro package in catalog: ${component.id}`);
    if (Object.hasOwn(component, 'sources')) throw new Error(`Catalog must be usable without a framework checkout: ${component.id}`);
  }
  if (new Set(modules.map(module => module.id)).size !== modules.length) throw new Error('Duplicate Pro modules');
  for (const module of modules) {
    const skill = manifest.find(skill => skill.name === module.skill);
    if (!skill || !fs.existsSync(path.join(repo, skill.path, module.reference))) throw new Error(`Missing Pro module guidance: ${module.id}`);
    if (module.dependencies.some(id => !modules.some(other => other.id === id))) throw new Error(`Unknown module dependency: ${module.id}`);
    if (module.symbol && !catalog.some(component => component.symbol === module.symbol)) throw new Error(`Pro module absent from component catalog: ${module.id}`);
  }
  console.log(`Validated ${count} self-contained skills, ${catalog.length} components, ${modules.length} Pro modules and ${links} bundled resource links.`);
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try { main(); } catch (error) { console.error(error.message); process.exitCode = 1; }
}
