import test from 'node:test'
import assert from 'node:assert/strict'
import { DEFAULT_PREFERENCES, changeVisibility, getProfileState, sectionVisibilityOptions, requiresPrivateSectionChoice, choosePrivateSection } from '../../MoviesArchive.Client/src/pages/profileOptions.js'

test('manual public/private presets preserve particular sections', () => {
  const draft = { ...DEFAULT_PREFERENCES, photoVisibility: 'particular' }
  const publicDraft = changeVisibility(draft, 'isPrivate', false)
  assert.equal(publicDraft.photoVisibility, 'particular')
  assert.equal(publicDraft.birthdayVisibility, 'particular')
  assert.equal(publicDraft.reviewsVisibility, 'public')
  assert.equal(publicDraft.isPrivate, false)
  assert.equal(publicDraft.applyPrivacyPreset, true)
  const privateDraft = changeVisibility(publicDraft, 'isPrivate', true)
  assert.equal(privateDraft.photoVisibility, 'particular')
  assert.equal(privateDraft.coverVisibility, 'public')
  assert.equal(privateDraft.reviewsVisibility, 'private')
  assert.equal(privateDraft.isPrivate, true)
})

test('a section change after a manual preset preserves later choices when saved', () => {
  const publicDraft = changeVisibility(DEFAULT_PREFERENCES, 'isPrivate', false)
  const privateDraft = changeVisibility(publicDraft, 'isPrivate', true)
  const draft = changeVisibility(privateDraft, 'reviewsVisibility', 'public')
  assert.equal(draft.isPrivate, true)
  assert.equal(draft.applyPrivacyPreset, false)
  assert.equal(draft.reviewsVisibility, 'public')
  assert.equal(draft.listsVisibility, 'private')
  assert.equal(draft.connectionsVisibility, 'private')
})

test('removing the last private section reclassifies without resetting other fields', () => {
  const fields = Object.keys(DEFAULT_PREFERENCES).filter(key => key.endsWith('Visibility'))
  let draft = { ...DEFAULT_PREFERENCES }
  for (const field of fields) draft = changeVisibility(draft, field, 'particular')
  assert.equal(draft.isPrivate, false)
  assert.equal(getProfileState(draft), 'particular')
  const manual = changeVisibility(draft, 'isPrivate', true)
  assert.equal(manual.isPrivate, false)
  for (const field of fields) assert.equal(manual[field], 'particular')
  assert.equal(getProfileState(manual), 'particular')
})

test('Public only offers Public or Particular; private defaults remain editable in Private mode', () => {
  const publicDraft = changeVisibility(DEFAULT_PREFERENCES, 'isPrivate', false)
  assert.deepEqual(sectionVisibilityOptions(publicDraft), ['public', 'particular'])
  assert.equal(changeVisibility(publicDraft, 'reviewsVisibility', 'private'), publicDraft)
  assert.deepEqual(sectionVisibilityOptions(DEFAULT_PREFERENCES), ['public', 'private', 'particular'])
  assert.equal(changeVisibility(DEFAULT_PREFERENCES, 'reviewsVisibility', 'public').reviewsVisibility, 'public')
  assert.equal(changeVisibility(DEFAULT_PREFERENCES, 'reviewsVisibility', 'particular').reviewsVisibility, 'particular')
})

test('Particular can only be exited by editing a section, preserving the other sections', () => {
  const allParticular = Object.fromEntries(Object.entries(DEFAULT_PREFERENCES).map(([key, value]) =>
    [key, key.endsWith('Visibility') ? 'particular' : value]))
  assert.deepEqual(sectionVisibilityOptions(allParticular), ['public', 'private', 'particular'])
  for (const mode of [true, false]) assert.equal(changeVisibility(allParticular, 'isPrivate', mode), allParticular)
  for (const level of ['public', 'private']) {
    const draft = changeVisibility(allParticular, 'reviewsVisibility', level)
    assert.equal(getProfileState(draft), level)
    assert.equal(draft.listsVisibility, 'particular')
    assert.equal(draft.connectionsVisibility, 'particular')
    assert.equal(draft.applyPrivacyPreset, false)
  }
})

function publicHeaderOnly() {
  return Object.fromEntries(Object.entries(DEFAULT_PREFERENCES).map(([key, value]) =>
    [key, key.endsWith('Visibility') ? ['photoVisibility', 'coverVisibility', 'bioVisibility'].includes(key) ? 'public' : 'particular' : value]))
}

test('the limited Public profile asks for a section without changing the pending preferences', () => {
  const current = publicHeaderOnly()
  const original = structuredClone(current)
  assert.equal(requiresPrivateSectionChoice(current), true)
  assert.deepEqual(current, original)
  assert.equal(getProfileState(current), 'public')
  assert.equal(requiresPrivateSectionChoice(DEFAULT_PREFERENCES), false)
  assert.equal(requiresPrivateSectionChoice(changeVisibility(DEFAULT_PREFERENCES, 'isPrivate', false)), false)
})

test('each eligible Public section can make the profile Private and persists as an explicit choice', () => {
  for (const field of ['photoVisibility', 'coverVisibility', 'bioVisibility']) {
    const current = publicHeaderOnly()
    const next = choosePrivateSection(current, field)
    assert.equal(getProfileState(next), 'private')
    assert.equal(next.isPrivate, true)
    assert.equal(next[field], 'private')
    assert.equal(next.applyPrivacyPreset, false)
    for (const key of Object.keys(current).filter(key => key.endsWith('Visibility') && key !== field)) {
      assert.equal(next[key], current[key])
    }
  }
})

test('empty, unknown and non-Public selections cannot change the profile', () => {
  const current = publicHeaderOnly()
  for (const field of ['', 'isPrivate', 'unknown', 'reviewsVisibility']) assert.equal(choosePrivateSection(current, field), current)
})

test('a Public birthday can be chosen when its usual Private preset would be Particular', () => {
  const current = publicHeaderOnly()
  current.photoVisibility = current.coverVisibility = current.bioVisibility = 'particular'
  current.birthdayVisibility = 'public'
  assert.equal(requiresPrivateSectionChoice(current), true)
  const next = choosePrivateSection(current, 'birthdayVisibility')
  assert.equal(getProfileState(next), 'private')
  assert.equal(next.birthdayVisibility, 'private')
  assert.equal(next.applyPrivacyPreset, false)
})
