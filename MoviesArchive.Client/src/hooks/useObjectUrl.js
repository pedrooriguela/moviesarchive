import { useEffect, useState } from 'react'

export default function useObjectUrl(file) {
  const [resource, setResource] = useState(null)
  useEffect(() => {
    if (!file) return undefined
    const url = URL.createObjectURL(file)
    setResource({ file, url })
    return () => URL.revokeObjectURL(url)
  }, [file])
  return file && resource?.file === file ? resource.url : ''
}
