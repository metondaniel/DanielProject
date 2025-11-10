import React, { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../core/auth.jsx'

export default function Upload() {
  const { api } = useAuth()
  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [accessType, setAccessType] = useState('Public')
  const [tags, setTags] = useState('')
  const [file, setFile] = useState(null)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const nav = useNavigate()

  async function submit(e) {
    e.preventDefault()
    setError('')
    if (!file) { setError('Select a file'); return }
    const form = new FormData()
    form.append('Title', title)
    form.append('Description', description)
    form.append('AccessType', accessType)
    form.append('Tags', tags)
    form.append('file', file)
    setLoading(true)
    try {
      const res = await api('/documents', { method: 'POST', body: form })
      if (!res.ok) {
        const pb = await res.json().catch(() => ({}))
        throw new Error(pb.title || 'Upload error')
      }
      nav('/')
    } catch (ex) {
      setError(ex.message)
    } finally {
      setLoading(false)
    }
  }

  function onFile(e) {
    const f = e.target.files?.[0]
    if (!f) return
    const allowed = ['application/pdf', 'application/vnd.openxmlformats-officedocument.wordprocessingml.document', 'text/plain']
    if (!allowed.includes(f.type)) { setError('UnSupported type'); return }
    if (f.size <= 0 || f.size > 10_000_000) { setError('Length need to be > 0 e <= 10MB.'); return }
    setFile(f)
  }

  return (
    <div className="card">
      <h2>Upload de Documento</h2>
      <form onSubmit={submit}>
        <div className="row">
          <label style={{minWidth:120}}>Título*</label>
          <input className="input" value={title} onChange={e => setTitle(e.target.value)} required />
        </div>
        <div className="row">
          <label style={{minWidth:120}}>Descrição</label>
          <textarea className="input" value={description} onChange={e => setDescription(e.target.value)} />
        </div>
        <div className="row">
          <label style={{minWidth:120}}>Acesso</label>
          <select className="select" value={accessType} onChange={e => setAccessType(e.target.value)}>
            <option>Public</option>
            <option>Private</option>
            <option>Restricted</option>
          </select>
        </div>
        <div className="row">
          <label style={{minWidth:120}}>Tags</label>
          <input className="input" placeholder="Ex: contract, financial" value={tags} onChange={e => setTags(e.target.value)} />
        </div>
        <div className="row">
          <label style={{minWidth:120}}>Arquivo*</label>
          <input className="input" type="file" onChange={onFile} accept=".pdf,.docx,.txt" />
        </div>
        {error && <div className="card" style={{background:'#fee2e2', borderColor:'#fecaca'}}>{error}</div>}
        <div className="row">
          <button className="button" disabled={loading}>{loading ? 'Sending...' : 'Send'}</button>
        </div>
      </form>
    </div>
  )
}
