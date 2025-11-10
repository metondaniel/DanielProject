import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from '../core/auth.jsx'

const API_BASE = import.meta.env.VITE_API_URL ?? '/api/v1'

function mapApiDoc(d) {
  return {
    id: d.Id,
    title: d.Title,
    ownerEmail: d.OwnerEmail,
    createdAt: d.CreatedAt,
    accessType: d.AccessType,
    fileSizeBytes: d.FileSizeBytes
  }
}

export default function Dashboard() {
  const { api } = useAuth()
  const [docs, setDocs] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const pageSize = 20

  async function load() {
    setLoading(true)
    setError('')
    try {
      const res = await api(`/documents?search=${encodeURIComponent(search)}&page=${page}&pageSize=${pageSize}`)
      const data = await res.json()

      const items = Array.isArray(data?.Items) ? data.Items.map(mapApiDoc) : []
      const totalCount = Number.isFinite(data?.Total) ? data.Total : items.length

      setDocs(items)
      setTotal(totalCount)
    } catch (e) {
      setDocs([])
      setTotal(0)
      setError(e.message || 'Failed to load documents.')
    } finally {
      setLoading(false)
    }
  }

  function filenameFromContentDisposition(h) {
  if (!h) return null;
  // e.g. attachment; filename="My File.pdf"
  const m = /filename\*=UTF-8''([^;]+)|filename="?([^"]+)"?/i.exec(h);
  return decodeURIComponent(m?.[1] || m?.[2] || '').trim() || null;
}

  async function downloadDoc(d) {
  try {
    const res = await api(`/documents/${d.id}/download`, { method: 'GET' });
    const blob = await res.blob();

    const cd = res.headers.get('Content-Disposition');
    const guessed = filenameFromContentDisposition(cd) || `${d.title}.bin`;

    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = guessed;
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(url);
  } catch (e) {
    alert(e.message || 'Failed to download');
  }
}

  useEffect(() => { load() }, [page])

  function pagesCount() { return Math.max(1, Math.ceil(total / pageSize)) }

  return (
    <div>
      <div className="card">
        <div className="row">
          <input
            className="input"
            placeholder="Search by title, description, tag, content-type..."
            value={search}
            onChange={e => setSearch(e.target.value)}
          />
          <button className="button" onClick={() => { setPage(1); load() }}>Search</button>
          <Link to="/upload" className="button secondary">Upload</Link>
        </div>
        {error && <div className="card" style={{background:'#fee2e2', borderColor:'#fecaca'}}>{error}</div>}
      </div>

      <div className="card">
        <table className="table">
          <thead>
            <tr>
              <th>Title</th>
              <th>Owner</th>
              <th>Date</th>
              <th>Access</th>
              <th>Size</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            {docs.map(d => (
              <tr key={d.id}>
                <td>{d.title}</td>
                <td>{d.ownerEmail}</td>
                <td>{new Date(d.createdAt).toLocaleString()}</td>
                <td><span className="badge">{AccessTypeName(d.accessType)}</span></td>
                <td>{(d.fileSizeBytes/1024).toFixed(1)} KB</td>
                <td className="flex">
                  <Link className="button secondary" to={`/docs/${d.id}`}>View</Link>
  <button className="button" onClick={() => downloadDoc(d)}>Download</button>
                </td>
              </tr>
            ))}
            {!loading && docs.length === 0 && !error && (
              <tr><td colSpan="6" style={{textAlign:'center', padding:'1rem'}}>No documents found.</td></tr>
            )}
          </tbody>
        </table>

        {loading && <div className="card">Loading...</div>}

        <div className="pagination">
          <button className="button secondary" disabled={page <= 1} onClick={() => setPage(p => p - 1)}>Prev</button>
          <span style={{alignSelf:'center'}}>Page {page} of {pagesCount()}</span>
          <button className="button secondary" disabled={page >= pagesCount()} onClick={() => setPage(p => p + 1)}>Next</button>
        </div>
      </div>
    </div>
  )
}

function AccessTypeName(x) {
  switch (x) {
    case 0: return 'Public'
    case 1: return 'Private'
    case 2: return 'Restricted'
    default: return String(x)
  }
}
