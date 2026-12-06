import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const manifest = JSON.parse(fs.readFileSync(path.join(root, 'catalog/skills.json'), 'utf8')).skills;
const help = 'Usage: node scripts/install-skills.mjs --list | (--all | --skill NAME [--skill NAME]) [--dest DIRECTORY]';
const copyOptions = {recursive: true, errorOnExist: true, force: false,
  filter: source => !['.git', 'node_modules', 'bin', 'obj', '.vs', '.idea', 'touchsocketpro.props'].includes(path.basename(source).toLowerCase())};

function canonical(value) {
  const resolved = path.resolve(value);
  if (fs.existsSync(resolved)) return fs.realpathSync(resolved);
  return path.join(canonical(path.dirname(resolved)), path.basename(resolved));
}
function within(parent, child) {
  const relative = path.relative(parent, child);
  return relative === '' || (!relative.startsWith(`..${path.sep}`) && relative !== '..' && !path.isAbsolute(relative));
}

function main() {
  const args = process.argv.slice(2);
  if (!args.length || args.includes('--help')) { console.log(help); return; }
  let all = false, list = false, destination;
  const names = [];
  for (let index = 0; index < args.length; index++) {
    const argument = args[index];
    if (argument === '--all') all = true;
    else if (argument === '--list') list = true;
    else if (argument === '--skill' || argument === '--dest') {
      const value = args[++index];
      if (!value || value.startsWith('--')) throw new Error(`Missing value for ${argument}`);
      if (argument === '--skill') names.push(value);
      else {
        if (destination) throw new Error('--dest may only be specified once');
        destination = value;
      }
    } else throw new Error(`Unknown argument: ${argument}`);
  }
  if (list) {
    if (all || names.length || destination) throw new Error('--list cannot be combined with install options');
    for (const skill of manifest) console.log(`${skill.name}\t${skill.title}`);
    return;
  }
  if (all && names.length) throw new Error('Choose --all or --skill, not both');
  if (!all && !names.length) throw new Error(help);
  const selected = all ? manifest : [...new Set(names)].map(name => {
    const skill = manifest.find(item => item.name === name);
    if (!skill) throw new Error(`Unknown skill: ${name}`);
    return skill;
  });
  const dest = canonical(destination || path.join(process.env.CODEX_HOME || path.join(os.homedir(), '.codex'), 'skills'));
  const sourceRoot = canonical(root);
  if (within(sourceRoot, dest)) throw new Error('Destination must be outside the source checkout');
  const targets = selected.map(skill => ({skill, target: path.join(dest, skill.name)}));
  // 全量预检，不能先复制前一个技能再发现后一个目录已有用户定制。
  for (const {skill, target} of targets) {
    if (fs.existsSync(target)) throw new Error(`Destination already exists; preserve local changes: ${target}`);
    if (within(canonical(target), sourceRoot)) throw new Error('Destination would contain the source checkout');
    const source = path.resolve(root, skill.path);
    if (!within(sourceRoot, canonical(source)) || !fs.existsSync(path.join(source, 'SKILL.md'))) throw new Error(`Invalid source: ${skill.name}`);
  }
  fs.mkdirSync(dest, {recursive: true});
  const created = [];
  try {
    for (const {skill, target} of targets) {
      // 独占创建成功后才登记回滚，避免预检后出现的同名目录被删除。
      fs.mkdirSync(target);
      created.push(target);
      if (skill.path === '.') {
        // 根技能内置专项供按需读取；不复制 Git、临时验证或其他工作目录。
        for (const entry of ['SKILL.md', 'agents', 'references', 'skills', 'catalog', 'scripts', 'tests', 'docs', 'README.md', 'LICENSE']) {
          fs.cpSync(path.join(root, entry), path.join(target, entry), copyOptions);
        }
      } else {
        // 目标根目录已由本次安装独占创建，逐项复制以兼容会拒绝现有目录的 Node/Windows 组合。
        const source = path.join(root, skill.path);
        for (const entry of fs.readdirSync(source)) {
          fs.cpSync(path.join(source, entry), path.join(target, entry), copyOptions);
        }
        fs.copyFileSync(path.join(root, 'LICENSE'), path.join(target, 'LICENSE'), fs.constants.COPYFILE_EXCL);
      }
      console.log(`Installed ${skill.name} -> ${target}`);
    }
  } catch (error) {
    for (const target of created.reverse()) {
      if (within(dest, target) && path.dirname(target) === dest) fs.rmSync(target, {recursive: true, force: true});
    }
    throw error;
  }
}

try { main(); }
catch (error) { console.error(error.message); process.exitCode = 1; }
