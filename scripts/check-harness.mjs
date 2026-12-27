import assert from 'node:assert/strict'
import { spawnSync } from 'node:child_process'
import { readFileSync } from 'node:fs'
import { parse as parseToml } from 'smol-toml'
import { parse as parseYaml } from 'yaml'

process.chdir(import.meta.dirname + '/..')
const read = path => readFileSync(path, 'utf8')
const packageDir = 'node_modules/@fission-ai/openspec'
const expected = JSON.parse(read('package.json')).devDependencies['@fission-ai/openspec']
assert.equal(JSON.parse(read(packageDir + '/package.json')).version, expected, 'Run npm ci')

function runSpec(args) {
  const result = spawnSync(process.execPath, [packageDir + '/bin/openspec.js', ...args], {
    env: { ...process.env, OPENSPEC_TELEMETRY: '0' },
    stdio: 'inherit'
  })
  if (result.error) throw result.error
  if (result.status !== 0) process.exit(result.status ?? 1)
}

if (process.argv[2] === 'spec') {
  runSpec(process.argv.slice(3))
  process.exit(0)
}

const roles = { implementer: 'medium', researcher: 'high', reviewer: 'medium', scout: 'high', worker: 'high' }
const skills = ['orchestrate', 'openspec-explore', 'openspec-propose', 'openspec-update-change',
  'openspec-apply-change', 'openspec-sync-specs', 'openspec-archive-change']

for (const [name, effort] of Object.entries(roles)) {
  const path = `.codex/agents/${name}.toml`
  const role = parseToml(read(path))
  assert.equal(role.name, name, path)
  assert.equal(role.model_reasoning_effort, effort, path)
  assert.ok(!('model' in role) && role.description?.trim() && role.developer_instructions?.trim(), path)
}
for (const name of skills) {
  const path = `.agents/skills/${name}/SKILL.md`
  const match = read(path).match(/^---\r?\n([\s\S]+?)\r?\n---\r?\n([\s\S]+)/)
  assert.ok(match?.[2].trim(), path)
  const header = parseYaml(match[1])
  assert.equal(header.name, name, path)
  assert.ok(header.description?.trim(), path)
}
assert.ok(read('CLAUDE.md').includes('@AGENTS.md') && read('AGENTS.md').trim())
assert.equal(parseYaml(read('openspec/config.yaml')).schema, 'spec-driven')
assert.ok(read('openspec/specs/development-harness/spec.md').trim())
console.log(`Verified ${Object.keys(roles).length} roles, ${skills.length} skills and OpenSpec ${expected}.`)
runSpec(['validate', '--all', '--strict', '--no-interactive'])
