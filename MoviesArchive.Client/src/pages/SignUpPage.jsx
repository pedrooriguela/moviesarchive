import { useState } from 'react'
import TextField from '../components/TextField.jsx'
import { signIn, signUp } from '../services/api.js'
import { todayIso } from '../utils/dates.js'

const EMAIL_REGEX = /^[^\s@]+@[^\s@]+\.[^\s@.]+$/

// Mesmas regras do CreateUserRequestDto no back-end
function validate(form) {
  const errs = {}
  if (!form.name.trim()) errs.name = 'Nome de usuário é obrigatório'
  else if (form.name.trim().length > 50) errs.name = 'Use até 50 caracteres no nome de usuário'
  else if (EMAIL_REGEX.test(form.name.trim())) errs.name = 'O nome de usuário não pode ser um endereço de e-mail'
  if (!form.email.trim()) errs.email = 'O email é obrigatório'
  else if (!EMAIL_REGEX.test(form.email.trim())) errs.email = 'Insira um email de formato válido'
  if (!form.password) errs.password = 'A senha é obrigatória'
  else if (form.password.length < 6) errs.password = 'A senha deve ter pelo menos 6 caracteres'
  if (form.confirmPassword !== form.password) errs.confirmPassword = 'As senhas não coincidem'
  if (!form.birthDate) errs.birthDate = 'A data de nascimento é obrigatória'
  else if (form.birthDate > todayIso() || form.birthDate < '1900-01-01')
    errs.birthDate = 'Informe uma data de nascimento válida'
  return errs
}

// hint: título que o visitante clicou na vitrine, para contextualizar o cadastro
export default function SignUpPage({ hint, onLoggedIn, onSignedUp, onGoToLogin }) {
  const [form, setForm] = useState({ name: '', email: '', password: '', confirmPassword: '', birthDate: '' })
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

    const errs = validate(form)
    setFieldErrors(errs)
    if (Object.keys(errs).length) return

    const payload = {
      name: form.name.trim(),
      email: form.email.trim(),
      password: form.password,
      birthDate: form.birthDate,
    }

    setLoading(true)
    try {
      await signUp(payload)
    } catch (err) {
      const apiErrs = err.fieldErrors ?? {}
      setFieldErrors(apiErrs)
      // Erros de campo já aparecem sob o input; o alerta fica para erros gerais
      setError(Object.keys(apiErrs).length ? '' : err.message)
      setLoading(false)
      return
    }

    // Conta criada: tenta entrar automaticamente
    try {
      const token = await signIn(payload)
      onLoggedIn(token)
    } catch {
      onSignedUp('Conta criada com sucesso! Faça login para continuar.')
    }
  }

  return (
    <>
      <p className="dialog-lead">
        {hint
          ? `Crie sua conta para abrir a ficha de ${hint}.`
          : 'Crie sua conta e comece a montar seu acervo de filmes.'}
      </p>

      {error && <div className="alert alert-error">{error}</div>}

      <form onSubmit={handleSubmit} noValidate>
        <TextField
          label="Nome de usuário"
          name="name"
          autoComplete="username"
          value={form.name}
          onChange={handleChange}
          error={fieldErrors.name}
          autoFocus
        />
        <TextField
          label="Email"
          name="email"
          type="email"
          autoComplete="email"
          value={form.email}
          onChange={handleChange}
          error={fieldErrors.email}
        />
        <TextField
          label="Data de nascimento"
          name="birthDate"
          type="date"
          autoComplete="bday"
          min="1900-01-01"
          max={todayIso()}
          value={form.birthDate}
          onChange={handleChange}
          error={fieldErrors.birthDate}
        />
        <TextField
          label="Senha"
          name="password"
          type="password"
          autoComplete="new-password"
          value={form.password}
          onChange={handleChange}
          error={fieldErrors.password}
        />
        <TextField
          label="Confirmar senha"
          name="confirmPassword"
          type="password"
          autoComplete="new-password"
          value={form.confirmPassword}
          onChange={handleChange}
          error={fieldErrors.confirmPassword}
        />
        <button type="submit" className="btn-primary dialog-submit" disabled={loading}>
          {loading ? 'Criando conta…' : 'Criar minha conta'}
        </button>
      </form>

      <p className="switch">
        Já tem conta?{' '}
        <button type="button" className="link" onClick={onGoToLogin}>
          Entrar
        </button>
      </p>
    </>
  )
}
