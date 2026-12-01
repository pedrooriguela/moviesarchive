import { useState } from 'react'
import TextField from '../components/TextField.jsx'
import { sendSupportMessage } from '../services/api.js'

export default function SupportPage({ onGoToLogin }) {
  const [form, setForm] = useState({ name: '', email: '', description: '' })
  const [error, setError] = useState('')
  const [sent, setSent] = useState(false)
  const [loading, setLoading] = useState(false)

  function change(event) {
    setForm((current) => ({ ...current, [event.target.name]: event.target.value }))
    setError('')
  }

  async function submit(event) {
    event.preventDefault()
    setError('')
    setLoading(true)
    try {
      await sendSupportMessage({ name: form.name.trim(), email: form.email.trim(), description: form.description.trim() })
      setSent(true)
    } catch (requestError) {
      setError(requestError.message)
    } finally {
      setLoading(false)
    }
  }

  return <section className="card support-card">
    <h1>Fale com o suporte</h1>
    {sent ? <>
      <div className="alert alert-success" role="status">Mensagem enviada aos administradores. Eles poderão responder pelo e-mail informado.</div>
      <button type="button" className="btn-secondary" onClick={onGoToLogin}>Voltar para o login</button>
    </> : <>
      <p className="subtitle">Conte como podemos entrar em contato e explique o problema que está enfrentando.</p>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <form onSubmit={submit}>
        <TextField label="Seu nome" name="name" autoComplete="name" maxLength={80} required value={form.name} onChange={change} />
        <TextField label="E-mail para contato" name="email" type="email" autoComplete="email" maxLength={254} required value={form.email} onChange={change} />
        <div className="field">
          <label htmlFor="support-description">O que aconteceu?</label>
          <textarea id="support-description" name="description" required minLength={10} maxLength={4000} rows={6} value={form.description} onChange={change} />
          <small className="support-counter">{form.description.length}/4000</small>
        </div>
        <button type="submit" className="btn-primary" disabled={loading}>{loading ? 'Enviando…' : 'Enviar mensagem'}</button>
      </form>
      <p className="switch"><button type="button" className="link" onClick={onGoToLogin}>Voltar para o login</button></p>
    </>}
  </section>
}
