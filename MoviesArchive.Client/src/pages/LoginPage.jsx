import { useState } from 'react'
import TextField from '../components/TextField.jsx'
import { signIn } from '../services/api.js'

export default function LoginPage({ onLoggedIn, onGoToSignUp, onGoToForgotPassword, onGoToSupport, notice }) {
  const [form, setForm] = useState({ name: '', password: '' })
  const [fieldErrors, setFieldErrors] = useState({})
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)

  function handleChange(e) {
    const { name, value } = e.target
    setForm((f) => ({ ...f, [name]: value }))
    setFieldErrors((errs) => ({ ...errs, [name]: undefined }))
  }

  async function handleSubmit(e) {
    e.preventDefault()
    setError('')

    const errs = {}
    if (!form.name.trim()) errs.name = 'Preencha o campo de e-mail ou nome de usuário'
    if (!form.password) errs.password = 'Preencha o campo de senha'
    setFieldErrors(errs)
    if (Object.keys(errs).length) return

    setLoading(true)
    try {
      const token = await signIn({ name: form.name.trim(), password: form.password })
      onLoggedIn(token)
    } catch (err) {
      const apiErrs = err.fieldErrors ?? {}
      setFieldErrors(apiErrs)
      // Erros de campo já aparecem sob o input; o alerta fica para erros gerais
      setError(Object.keys(apiErrs).length ? '' : err.message)
    } finally {
      setLoading(false)
    }
  }

  return (
    <>
      <p className="dialog-lead">Entre com seu e-mail ou nome de usuário e sua senha.</p>

      {notice && <div className="alert alert-success">{notice}</div>}
      {error && <div className="alert alert-error">{error}</div>}

      <form onSubmit={handleSubmit} noValidate>
        <TextField
          label="E-mail ou nome de usuário"
          name="name"
          autoComplete="username"
          value={form.name}
          onChange={handleChange}
          error={fieldErrors.name}
          autoFocus
        />
        <TextField
          label="Senha"
          name="password"
          type="password"
          autoComplete="current-password"
          value={form.password}
          onChange={handleChange}
          error={fieldErrors.password}
        />
        <button type="button" className="link forgot-link" onClick={onGoToForgotPassword}>
          Esqueci minha senha
        </button>
        <button type="submit" className="btn-primary dialog-submit" disabled={loading}>
          {loading ? 'Entrando…' : 'Entrar'}
        </button>
      </form>

      <button type="button" className="btn-secondary dialog-submit signup-from-login" onClick={onGoToSignUp}>
        Criar conta
      </button>
      <button type="button" className="link support-link" onClick={onGoToSupport}>
        Precisa de ajuda? Fale com o suporte
      </button>
    </>
  )
}
