import React, { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../core/auth.jsx'

export default function Login() {
  const { login } = useAuth()
  const [email, setEmail] = useState('admin@company.com')
  const [password, setPassword] = useState('Admin@123')
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const navigate = useNavigate()

  async function submit(e) {
    e.preventDefault()
    setLoading(true)
    setError('')
    try {
      await login(email, password)
      navigate('/')
    } catch (ex) {
      setError(ex.message)
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="card" style={{maxWidth: 420, margin: '2rem auto'}}>
      <h2>Login</h2>
      <form onSubmit={submit}>
        <div className="row">
          <label style={{minWidth: 80}}>Email</label>
          <input className="input" type="email" value={email} onChange={e => setEmail(e.target.value)} required/>
        </div>
        <div className="row">
          <label style={{minWidth: 80}}>Senha</label>
          <input className="input" type="password" value={password} onChange={e => setPassword(e.target.value)} required/>
        </div>
        {error && <div className="card" style={{background:'#fee2e2', borderColor:'#fecaca'}}>{error}</div>}
        <div className="row">
          <button className="button" disabled={loading}>{loading ? 'Entrando...' : 'Entrar'}</button>
        </div>
      </form>
      <p style={{fontSize:12, color:'#6b7280'}}>Use credentials of mock README.</p>
    </div>
  )
}
