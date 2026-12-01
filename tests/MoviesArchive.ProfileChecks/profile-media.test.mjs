import test from 'node:test'
import assert from 'node:assert/strict'
import { readFile } from 'node:fs/promises'
import { validateProfileImage, loadPresetProfileImage } from '../../MoviesArchive.Client/src/utils/profileMediaFiles.js'

const preset = { src: '/profile-media/example.jpg' }

test('own files respect image formats, empty files and the separate photo/cover limits', () => {
  for (const type of ['image/jpeg', 'image/png', 'image/webp']) {
    assert.equal(validateProfileImage(new File(['image'], 'image', { type }), 'photo'), null)
    assert.equal(validateProfileImage(new File(['image'], 'image', { type }), 'cover'), null)
  }
  assert.ok(validateProfileImage(null, 'photo'))
  assert.ok(validateProfileImage(new File([], 'empty.jpg', { type: 'image/jpeg' }), 'photo'))
  assert.ok(validateProfileImage(new File(['html'], 'fake.jpg', { type: 'text/html' }), 'cover'))
  const coverLimit = new File([new Uint8Array(512 * 1024)], 'cover.jpg', { type: 'image/jpeg' })
  assert.equal(validateProfileImage(coverLimit, 'cover'), null)
  assert.ok(validateProfileImage(new File([coverLimit, 'x'], 'cover.jpg', { type: 'image/jpeg' }), 'cover'))
  const photoLimit = new File([new Uint8Array(5 * 1024 * 1024)], 'photo.jpg', { type: 'image/jpeg' })
  assert.equal(validateProfileImage(photoLimit, 'photo'), null)
  assert.ok(validateProfileImage(new File([photoLimit, 'x'], 'photo.jpg', { type: 'image/jpeg' }), 'photo'))
})

test('a gallery choice becomes the same File accepted by the existing multipart upload', async (context) => {
  const bytes = new Uint8Array([0xff, 0xd8, 0xff, 0xe0])
  const controller = new AbortController()
  context.mock.method(globalThis, 'fetch', async (src, options) => {
    assert.equal(src, preset.src)
    assert.equal(options.signal, controller.signal)
    return new Response(bytes, { headers: { 'Content-Type': 'image/jpeg' } })
  })
  const file = await loadPresetProfileImage(preset, 'cover', { signal: controller.signal })
  assert.ok(file instanceof File)
  assert.equal(file.name, 'example.jpg')
  assert.equal(file.type, 'image/jpeg')
  assert.deepEqual(new Uint8Array(await file.arrayBuffer()), bytes)
  const form = new FormData()
  form.append('cover', file)
  assert.equal(form.get('cover').name, file.name)
  assert.equal(form.get('cover').size, bytes.length)
})

test('failed or non-image responses cannot replace a profile image', async (context) => {
  const fetchMock = context.mock.method(globalThis, 'fetch', async () => new Response('missing', { status: 404 }))
  await assert.rejects(loadPresetProfileImage(preset, 'photo'), /carregar esta imagem/)
  fetchMock.mock.mockImplementation(async () => new Response('<html>fallback</html>', { headers: { 'Content-Type': 'text/html' } }))
  await assert.rejects(loadPresetProfileImage(preset, 'photo'), /JPEG, PNG ou WebP/)
  fetchMock.mock.mockImplementation(async () => new Response(new Uint8Array(512 * 1024 + 1), { headers: { 'Content-Type': 'image/jpeg' } }))
  await assert.rejects(loadPresetProfileImage(preset, 'cover'), /512 KB/)
})

test('gallery loading stays local and forwards cancellation', async (context) => {
  const fetchMock = context.mock.method(globalThis, 'fetch', async (_src, { signal }) => {
    signal.throwIfAborted()
    throw new Error('fetch should have been cancelled')
  })
  await assert.rejects(loadPresetProfileImage({ src: 'https://example.invalid/photo.jpg' }, 'photo'), /não está disponível/)
  await assert.rejects(loadPresetProfileImage({ src: '/profile-media/../private.jpg' }, 'photo'), /não está disponível/)
  assert.equal(fetchMock.mock.callCount(), 0)
  const controller = new AbortController()
  controller.abort()
  await assert.rejects(loadPresetProfileImage(preset, 'photo', { signal: controller.signal }), { name: 'AbortError' })
})

test('bundled gallery files are real supported images within the API limits, with credits', async () => {
  const { PROFILE_AVATARS, PROFILE_COVERS } = await import('../../MoviesArchive.Client/src/constants/profileMedia.js')
  assert.ok(PROFILE_COVERS.length >= 6)
  assert.ok(PROFILE_AVATARS.length >= 6)
  const ids = new Set()
  for (const [kind, assets] of [['cover', PROFILE_COVERS], ['photo', PROFILE_AVATARS]]) {
    for (const asset of assets) {
      assert.ok(!ids.has(asset.id), `Duplicate image: ${asset.id}`)
      ids.add(asset.id)
      assert.match(asset.src, /^\/profile-media\/[a-z0-9-]+\.(jpg|png|webp)$/)
      assert.ok(asset.title && asset.credit && asset.license)
      assert.match(asset.sourceUrl, /^https:\/\//)
      const fileUrl = new URL(`../../MoviesArchive.Client/public${asset.src}`, import.meta.url)
      const bytes = await readFile(fileUrl)
      const jpeg = bytes.subarray(0, 3).equals(Buffer.from([0xff, 0xd8, 0xff]))
      const png = bytes.subarray(0, 8).equals(Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]))
      const webp = bytes.subarray(0, 4).toString() === 'RIFF' && bytes.subarray(8, 12).toString() === 'WEBP'
      assert.ok(jpeg || png || webp, `Invalid image bytes: ${asset.src}`)
      const type = jpeg ? 'image/jpeg' : png ? 'image/png' : 'image/webp'
      assert.equal(validateProfileImage(new File([bytes], asset.src, { type }), kind), null, asset.src)
    }
  }
})
