import test from 'node:test'
import assert from 'node:assert/strict'
import { DEFAULT_PREFERENCES, changeVisibility, getProfileState, sectionVisibilityOptions } from '../../MoviesArchive.Client/src/pages/profileOptions.js'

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
