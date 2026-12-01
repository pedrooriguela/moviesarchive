import test from 'node:test'
import assert from 'node:assert/strict'
import { DEFAULT_PREFERENCES, changeVisibility } from '../../MoviesArchive.Client/src/pages/profileOptions.js'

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
  const draft = changeVisibility(publicDraft, 'reviewsVisibility', 'private')
  assert.equal(draft.isPrivate, true)
  assert.equal(draft.applyPrivacyPreset, false)
  assert.equal(draft.reviewsVisibility, 'private')
  assert.equal(draft.listsVisibility, 'public')
  assert.equal(draft.connectionsVisibility, 'public')
})

test('removing the last private section reclassifies without resetting other fields', () => {
  const fields = Object.keys(DEFAULT_PREFERENCES).filter(key => key.endsWith('Visibility'))
  let draft = { ...DEFAULT_PREFERENCES }
  for (const field of fields) draft = changeVisibility(draft, field, 'particular')
  assert.equal(draft.isPrivate, false)
  const manual = changeVisibility(draft, 'isPrivate', true)
  assert.equal(manual.isPrivate, false)
  for (const field of fields) assert.equal(manual[field], 'particular')
})
