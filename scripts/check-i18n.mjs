import { readFileSync, readdirSync } from 'node:fs'
import { resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const languages = ['en', 'es']
const keyPattern = /^[a-z][a-z0-9_]*(?:\.[a-z0-9_]+)+$/

// Deliberately support a bounded subset of .NET composite formatting.
// Compare multisets so translators can reorder arguments without losing any.
function formats(text) {
  const fields = []
  let arity = 0
  for (let i = 0; i < text.length;) {
    if (text[i] !== '{' && text[i] !== '}') { i++; continue }
    if (text[i + 1] === text[i]) { i += 2; continue }
    const field = /^\{(0|[1-9]\d?)(?:,-?\d{1,2})?(?::(?:[dDfFgGnNpP]\d{0,2}|0+(?:\.[0#]+)?))?\}/.exec(text.slice(i))
    if (!field) throw Error('invalid placeholder at offset ' + i)
    fields.push(field[0])
    arity = Math.max(arity, Number(field[1]) + 1)
    i += field[0].length
  }
  return { signature: fields.sort().join(' '), arity }
}

function catalog(path, source, domain, errors) {
  const messages = new Map()
  try {
    const values = JSON.parse(source)
    if (!values || Array.isArray(values) || typeof values !== 'object') throw Error('expected an object')
    // JSON.parse overwrites duplicates. Recover every key token from valid, flat JSON.
    const seen = new Set()
    for (const [, token] of source.matchAll(/("(?:\\.|[^"\\])*")\s*:/g)) {
      const id = JSON.parse(token)
      if (seen.has(id)) errors.push(path + ': duplicate key ' + id)
      seen.add(id)
    }
    for (const [id, text] of Object.entries(values)) {
      try {
        if (!keyPattern.test(id) || !id.startsWith(domain + '.')) throw Error('invalid key or domain')
        if (typeof text !== 'string' || !text.replace(/\p{Cf}/gu, '').trim()) throw Error('expected a non-empty string')
        if (!text.isWellFormed() || /[\u0000-\u0008\u000b\u000c\u000e-\u001f]/.test(text))
          throw Error('invalid Unicode or control character')
        messages.set(id, formats(text))
      } catch (error) { errors.push(path + ': ' + id + ' ' + error.message) }
    }
    if (!seen.size) errors.push(path + ': empty catalog')
  } catch (error) { errors.push(path + ': ' + error.message) }
  return messages
}

// Scan every literal, including assignments passed to a custom UI helper later.
// Keep exceptions narrow and review them when new technical strings are added.
function technical(path, value, call) {
  if (!/[\p{L}\p{N}]/u.test(value)) return true
  if (call === 'Key' && /^(B|R)$/.test(value)) return true
  if (sinks.has(call) || call === 'T') return false
  if (/^(?:[+#]?[\da-f]{6}(?:[\da-f]{2})?|--[a-z-]+|(?:res|user):\/\/.+)$/i.test(value)) return true
  if (/^(?:Print|PushError|PushWarning|SetShaderParameter|TryGetProperty|[A-Za-z]+Exception)$/.test(call)) return true
  if (call === 'ToString' && /^[gGdDnNfFpP]\d{0,2}$/.test(value)) return true
  if (/^\.(?:tmp|lock|prefs|v(?:1|2|\{migratingFrom\})\.bak)$/.test(value)) return true
  if (value === 'headless' || (path === 'game/PrintFonts.cs' && value === 'wght')) return true
  if (path === 'game/Preferences.cs' && value === 'es') return true
  if (path === 'game/Words.cs' && call === 'Parse' && value === '{0}') return true
  if (path === 'game/Words.cs' && /^(?:\.(en|es)\.json|en_US|es_AR|WASD)$/.test(value)) return true
  if (call === 'GetCultureInfo' && /^(?:en-US|es-AR)$/.test(value)) return true
  if (/^game\/(?:Cinderwatch|SiegeDemo)\.cs$/.test(path) &&
    /^(attack|day|aim|blueprint|print|danger|loss|win|layout|proof|pause|menu|settings|saves|graphics|access|audio|mouse|render|impact|help|book|countdown|preview|dim|bright)$/.test(value)) return true
  if (path === 'game/SiegeDemo.cs' && (['Require', 'Check'].includes(call) || value.startsWith('{') ||
    /^\.(?:prefs|v[12])\.(?:lock|tmp|bak)$/.test(value))) return true
  if (path === 'game/SiegeHud.cs' && /^(I|II|III|IV)$/.test(value)) return true
  return false
}

const tokenPattern = /\/\/[^\n]*|\/\*[\s\S]*?\*\/|'(?:\\.|[^'\\])*'|\$*"""[\s\S]*?"""|\$?@"(?:""|[^"])*"|@?\$?"(?:\\.|[^"\\])*"|\w+|[(),{}[\]]/g
const sinks = new Set(['DrawString', 'DrawMultilineString', 'DrawStringOutline', 'Text', 'Tag', 'Title',
  'Label', 'Say', 'Hint', 'Ask', 'Key', 'WindowSetTitle', 'Add', 'Begin', 'End'])

function checkSource(path, source, messages, used, errors) {
  const stack = []
  let previous = ''
  for (const match of source.matchAll(tokenPattern)) {
    const token = match[0]
    if (token.startsWith('/') || token.startsWith("'")) continue
    const frame = stack.at(-1)
    const location = () => path + ':' + (source.slice(0, match.index).split('\n').length)
    if (['(', '[', '{'].includes(token)) {
      stack.push({ call: token === '(' ? previous : '', commas: 0, keys: [] })
    } else if ([')', ']', '}'].includes(token)) {
      if (frame?.call === 'T') {
        for (const [id, where] of frame.keys) {
          const required = messages.get(id)?.arity
          if (required !== undefined && required !== frame.commas)
            errors.push(where + ': ' + id + ' expects ' + required + ' arguments, got ' + frame.commas)
        }
      }
      stack.pop()
    } else if (token === ',' && frame) frame.commas++
    else if (token.includes('"')) {
      const value = token.replace(/^[$@]*("""|")|("""|")$/g, '')
      const enclosing = stack.findLast(entry => entry.call)
      const call = enclosing?.call
      const lookup = call === 'T' && !enclosing.commas ? enclosing : null
      const setter = /\b(?:Text|Title|TooltipText|PlaceholderText|DialogText|AccessibilityName|AccessibilityDescription)\s*=\s*$/
        .test(source.slice(Math.max(0, match.index - 64), match.index))
      if (technical(path, value, setter ? 'Text' : call)) continue
      if (keyPattern.test(value)) {
        if (!messages.has(value)) errors.push(location() + ': unknown translation key ' + value)
        // String helpers can sit between a draw call and its literal.
        const destination = stack.findLast(entry => sinks.has(entry.call) || entry.call === 'T')
        if (sinks.has(destination?.call) || setter) errors.push(location() + ': use T() before drawing ' + value)
        used.add(value)
        // Check each occurrence. A correct direct call cannot vouch for another
        // use of the same key in a table, helper argument or local variable.
        if (lookup) lookup.keys.push([value, location()])
        else if (messages.get(value)?.arity)
          errors.push(location() + ': parameterized key ' + value + ' must appear directly in T() with its arguments')
      } else {
        errors.push(location() + ': uncatalogued text ' + token.slice(0, 90))
      }
    }
    previous = token
  }
}

export function validate(files) {
  const errors = []
  const messages = new Map()
  const used = new Set()
  const domains = new Set(['Menu', 'Hud', 'Classic'])
  for (const path of files.keys()) {
    const match = /^game\/([A-Z][a-zA-Z]*)\.(en|es)\.json$/.exec(path)
    if (match) domains.add(match[1])
    else if (/\.[a-z]{2}(?:-[A-Za-z]+)?\.json$/.test(path))
      errors.push(path + ': expected game/Domain.{en,es}.json')
  }
  for (const domain of domains) {
    const [en, es] = languages.map(language => {
      const path = 'game/' + domain + '.' + language + '.json'
      if (files.has(path)) return catalog(path, files.get(path), domain.toLowerCase(), errors)
      errors.push(path + ': missing catalog')
      return new Map()
    })
    for (const id of new Set([...en.keys(), ...es.keys()])) {
      if (!en.has(id) || !es.has(id)) {
        errors.push('game/' + domain + (en.has(id) ? '.es' : '.en') + '.json: missing ' + id)
      } else if (en.get(id).signature !== es.get(id).signature) {
        errors.push('game/' + domain + '.es.json: placeholder mismatch for ' + id)
      }
      if (messages.has(id)) errors.push('duplicate key across catalogs ' + id)
      if (en.has(id)) messages.set(id, en.get(id))
    }
  }
  for (const [path, source] of files) {
    if (path.endsWith('.cs')) checkSource(path, source, messages, used, errors)
    if (/\.(tscn|tres)$/.test(path)) {
      source.split('\n').forEach((line, i) => {
        if (/^\s*(?:text|title|tooltip_text|placeholder_text|dialog_text|accessibility_name|accessibility_description|item_\d+\/text)\s*=\s*&?"[^"]/.test(line))
          errors.push(path + ':' + (i + 1) + ': set player text from the catalog in C#')
      })
    }
  }
  for (const id of messages.keys()) if (!used.has(id)) errors.push('unused translation key ' + id)
  return { errors, count: messages.size }
}

function collect(dir, files) {
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const path = dir + '/' + entry.name
    if (entry.isDirectory() && !['.godot', 'bin', 'obj'].includes(entry.name)) collect(path, files)
    if (entry.isFile() && /\.(cs|tscn|tres|json)$/.test(path)) files.set(path, readFileSync(path, 'utf8'))
  }
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  process.chdir(import.meta.dirname + '/..')
  const files = new Map()
  for (const dir of ['game', 'sim']) collect(dir, files)
  const { errors, count } = validate(files)
  if (errors.length) {
    for (const error of errors) console.error(error)
    process.exitCode = 1
  } else console.log('Verified ' + count + ' English and Spanish messages and checked interface literals.')
}
