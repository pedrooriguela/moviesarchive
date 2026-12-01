import { useEffect, useState } from 'react'
import { authBlobFetch, onProfileMediaChange, onSessionChange } from '../services/api.js'
import { loadToken } from '../services/token.js'

// Profile media uses the same authenticated request and renewal flow as profile data.
// Object URLs keep credentials out of image URLs and are released when no longer used.
export default function useProfileMedia(path) {
  const [media, setMedia] = useState({ path: null, token: null, src: null })
  const [version, setVersion] = useState(0)
  const token = loadToken()
  const protectedPath = typeof path === 'string' && /^\/api\/users\/[^/]+\/(photo|cover)(\?|$)/.test(path)

  useEffect(() => {
    const update = () => setVersion((value) => value + 1)
    const unsubscribeMedia = onProfileMediaChange(update)
    const unsubscribeSession = onSessionChange(update)
    return () => { unsubscribeMedia(); unsubscribeSession() }
  }, [])

  useEffect(() => {
    if (!protectedPath || !token) return undefined
    let active = true
    let objectUrl = null
    authBlobFetch(path, token).then((blob) => {
      if (!active) return
      objectUrl = URL.createObjectURL(blob)
      setMedia({ path, token, src: objectUrl })
    }).catch(() => {
      if (active) setMedia({ path, token, src: null })
    })
    return () => {
      active = false
      if (objectUrl) URL.revokeObjectURL(objectUrl)
    }
  }, [path, token, protectedPath, version])

  if (!path) return null
  if (!protectedPath) return path
  return media.path === path && media.token === token ? media.src : null
}
