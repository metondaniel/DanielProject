import React, { useEffect, useState } from 'react'
import { useParams, useNavigate } from 'react-router-dom'
import { useAuth } from '../core/auth.jsx'

const API_BASE = import.meta.env.VITE_API_URL ?? '/api/v1'

function mapDocDetails(d) {
  // Normalize API PascalCase to camelCase the UI expects
  return {
    id: d.Id,
    title: d.Title,
    ownerEmail: d.OwnerEmail,
    createdAt: d.CreatedAt,
    accessType: d.AccessType,
    fileSizeBytes: d.FileSizeBytes,
    contentType: d.ContentType,
    description: d.Description,
    tags: Array.isArray(d.Tags) ? d.Tags : [],
    shares: Array.isArray(d.Shares)
      ? d.Shares.map(s => ({
          id: s.Id,
          sharedWithEmail: s.SharedWithEmail,
          sharedWithRole: s.SharedWithRole,
          permission: s.Permission,
          createdAt: s.CreatedAt,
        }))
      : []
  }
}

function filenameFromContentDisposition(h) {
  if (!h) return null
  const m = /filename\*=UTF-8''([^;]+)|filename="?([^"]+)"?/i.exec(h)
  return decodeURIComponent(m?.[1] || m?.[2] || '').trim() || null
}

export default function DocumentDetails() {
  const { id } = useParams()
  const { api } = useAuth()
  const [doc, setDoc] = useState(null)
  const [email, setEmail] = useState('')
  const [role, setRole] = useState('')
  const [perm, setPerm] = useState('Read')
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const nav = useNavigate()

  async function load() {
    setLoading(true)
    setError('')
    try {
      const res = await api(`/documents/${id}`)
      const raw = await res.json()
      setDoc(mapDocDetails(raw))
    } catch (e) {
      setError(e.message || 'Failed to load document')
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { load() }, [id])

  async function removeDoc() {
    if (!confirm('Delete document?')) return
    const res = await api(`/documents/${id}`, { method: 'DELETE' })
    if (res.ok) nav('/')
  }

  async function share() {
    const body = { email: email || null, role: role || null, permission: perm }
    const res = await api(`/documents/${id}/share`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body)
    })
    if (res.ok) { setEmail(''); setRole(''); load() }
  }

  async function unshare(shareId) {
    const res = await api(`/documents/${id}/share/${shareId}`, { method: 'DELETE' })
    if (res.ok) load()
  }

  async function download() {
    try {
      const res = await api(`/documents/${id}/download`, { method: 'GET' })
      const blob = await res.blob()
      const cd = res.headers.get('Content-Disposition')
      const guessed = filenameFromContentDisposition(cd) || `${doc?.title || 'file'}.bin`
      const url = URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = url
      a.download = guessed
      document.body.appendChild(a)
      a.click()
      a.remove()
      URL.revokeObjectURL(url)
    } catch (e) {
      alert(e.message || 'Failed to download')
    }
  }

  if (loading && !doc) return <div className="card">Loading…</div>
  if (error && !doc) return <div className="card" style={{background:'#fee2e2', borderColor:'#fecaca'}}>{error}</div>
  if (!doc) return null

  return (
    <div className="card">
      <h2>{doc.title}</h2>
      <p><b>Owner:</b> {doc.ownerEmail}</p>
      <p>
        <b>Access:</b> {accessType(doc.accessType)} &nbsp;|&nbsp;
        <b>Type:</b> {doc.contentType} &nbsp;|&nbsp;
        <b>Size:</b> {(doc.fileSizeBytes/1024).toFixed(1)} KB
      </p>
      <p><b>Description:</b> {doc.description || '-'}</p>
      <p><b>Tags:</b> {doc.tags.length ? doc.tags.join(', ') : '-'}</p>

      <div className="row">
        <button className="button" onClick={download}>Download</button>
        <button className="button secondary" onClick={removeDoc}>Delete</button>
      </div>

      <hr />

      <h3>Shares</h3>
      <div className="row">
        <input className="input" placeholder="user email (optional)" value={email} onChange={e => setEmail(e.target.value)} />
        <select className="select" value={role} onChange={e => setRole(e.target.value)}>
          <option value="">(or by role)</option>
          <option>Admin</option>
          <option>Manager</option>
          <option>Contributor</option>
          <option>Viewer</option>
        </select>
        <select className="select" value={perm} onChange={e => setPerm(e.target.value)}>
          <option>Read</option>
          <option>Write</option>
        </select>
        <button className="button" onClick={share}>Share</button>
      </div>

      {doc.shares?.length > 0 ? (
        <table className="table">
          <thead>
            <tr>
              <th>Email</th>
              <th>Role</th>
              <th>Permission</th>
              <th>When</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {doc.shares.map(s => (
              <tr key={s.id}>
                <td>{s.sharedWithEmail || '-'}</td>
                <td>{s.sharedWithRole || '-'}</td>
                <td>{s.permission}</td>
                <td>{new Date(s.createdAt).toLocaleString()}</td>
                <td><button className="button secondary" onClick={() => unshare(s.id)}>Revoke</button></td>
              </tr>
            ))}
          </tbody>
        </table>
      ) : <p>No shares.</p>}
    </div>
  )
}

function accessType(x) {
  switch (x) {
    case 0: return 'Public'
    case 1: return 'Private'
    case 2: return 'Restricted'
    default: return String(x)
  }
}
