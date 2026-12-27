import assert from 'node:assert/strict'
import { validate } from './check-i18n.mjs'

const files = new Map()
for (const domain of ['Menu', 'Hud', 'Classic']) {
  const id = domain.toLowerCase() + '.count'
  for (const locale of ['en', 'es']) {
    const template = locale === 'en' ? '{{score}} {0} of {1:N0}' : '{1:N0} / {0} {{score}}'
    const labels = domain === 'Hud' ? { 'hud.play': 'Play', 'hud.quit': 'Quit' } : {}
    files.set('game/' + domain + '.' + locale + '.json', JSON.stringify({ [id]: template, ...labels }))
  }
}
files.set('game/Test.cs', [
  '// Text("Ignored comment");',
  'Label(T("classic.count", a, b));',
  'Text(0,0,string.Concat(T("hud.play"), T("hud.quit")));',
  'DrawString(font, new(0,0), T(flag ? "menu.count" : "hud.count", f(1,2), b));'
].join('\n'))
assert.deepEqual(validate(files), { errors: [], count: 5 })

// A table can contain plain labels only. Changing both translations in sync
// must still fail if the table lookup supplies no format arguments.
const indirect = new Map(files)
indirect.set('game/Tools.cs', 'string[] tools = ["hud.tool.type"]; Label(T(tools[i]));')
for (const value of ['Tool', 'Tool {0}']) {
  for (const locale of ['en', 'es']) {
    const path = 'game/Hud.' + locale + '.json'
    indirect.set(path, JSON.stringify({ ...JSON.parse(files.get(path)), 'hud.tool.type': value }))
  }
  const { errors } = validate(indirect)
  if (value === 'Tool') assert.deepEqual(errors, [])
  else assert.match(errors.join('\n'), /Tools\.cs:1: parameterized key hud\.tool\.type/)
}

const target = 'game/Menu.es.json'
const screen = 'game/screens/NewScreen.cs'
const mutations = [
  [target, null, /missing catalog/],
  [target, '{}', /missing menu\.count/],
  [target, '{"menu.count":" ","menu.\\u0063ount":" "}', /duplicate key menu\.count/],
  [target, '{"menu.count":"  "}', /non-empty string/],
  [target, '{"menu.count":"\\u200B"}', /non-empty string/],
  [target, '{"menu.count":"\\uDEAD"}', /invalid Unicode/],
  [target, '{"menu.count":false}', /non-empty string/],
  [target, '{"menu.count":"{0} {1:N0}", "menu.extra":"X"}', /missing menu\.extra/],
  [target, '{"menu.count":"{0}"}', /placeholder mismatch/],
  [target, '{"menu.count":"{0} {2:N0}"}', /placeholder mismatch/],
  [target, '{"menu.count":"{0} {1:F1}"}', /placeholder mismatch/],
  [target, '{"menu.count":"{0} {1:N0"}', /invalid placeholder/],
  [target, '{"menu.count":"{x} {1:N0}"}', /invalid placeholder/],
  [target, '{"menu.count":"{0} {1:INVALID}"}', /invalid placeholder/],
  [target, '{"menu.count":"{0} {1:N0}}"}', /invalid placeholder/],
  [screen, 'T("menu.unknown");', /unknown translation key/],
  [screen, 'T("menu.count", first);', /expects 2 arguments/],
  [screen, 'T("menu.count", first, second, third);', /expects 2 arguments/],
  [screen, 'var key = "classic.count"; Label(T(key));', /parameterized key classic\.count/],
  [screen, 'T(Resolve("menu.count"), a, b);', /parameterized key menu\.count/],
  [screen, 'T("classic.count", "hud.count", b);', /parameterized key hud\.count/],
  [screen, 'Text(0,0, "menu.count");', /use T\(\)/],
  [screen, 'DrawString(font, pos, string.Concat("hud.play", "hud.quit"));', /use T\(\)/],
  [screen, 'button.Text = "menu.count";', /use T\(\)/],
  [screen, 'Text(0,0, "DECADE");', /uncatalogued/],
  [screen, 'var key = "menu.missing";', /unknown translation key/],
  [screen, '\nDrawString(font, pos, "Play");', /NewScreen\.cs:2: uncatalogued/],
  [screen, 'var title = "Bare title"; Custom(title);', /uncatalogued/],
  [screen, 'Title(a ? "Play" : "Resume");', /uncatalogued/],
  [screen, 'new Label { Text = $"Score {count}" };', /uncatalogued/],
  [screen, 'CustomButton(@"Options");', /uncatalogued/],
  [screen, 'Say("""Start a new run""");', /uncatalogued/],
  ['game/Menu.tscn', 'text = "Play"', /Menu\.tscn:1/],
  ['game/Hint.tres', 'tooltip_text = "Hover"', /Hint\.tres:1/]
]
for (const [path, source, expected] of mutations) {
  const changed = new Map(files)
  if (source === null) changed.delete(path)
  else changed.set(path, source)
  const { errors } = validate(changed)
  assert.match(errors.join('\n'), expected, path + ' ' + source + ' -> ' + errors)
}
console.log('Passed ' + (mutations.length + 1) + ' localization mutation tests.')
