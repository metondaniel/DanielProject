import React from 'react'
import { Routes, Route, Navigate, Link } from 'react-router-dom'
import Login from './pages/Login.jsx'
import Dashboard from './pages/Dashboard.jsx'
import Upload from './pages/Upload.jsx'
import DocumentDetails from './pages/DocumentDetails.jsx'
import { AuthProvider, useAuth } from './core/auth.jsx'

function Layout({ children }) {
  const { user, logout } = useAuth()
  return (
    <div className="container">
      <header className="header">
        <h1>EDMS (DDD)</h1>
        <nav>
          {user ? (
            <>
              <span className="chip">{user.email} ({user.role})</span>
              <Link to="/">Dashboard</Link>
              <Link to="/upload">Upload</Link>
              <button onClick={logout}>Sair</button>
            </>
          ) : (
            <Link to="/login">Login</Link>
          )}
        </nav>
      </header>
      <main>{children}</main>
      <footer className="footer">© {new Date().getFullYear()} EDMS</footer>
    </div>
  )
}

function PrivateRoute({ children }) {
  const { user } = useAuth()
  return user ? children : <Navigate to="/login" replace />
}

export default function App() {
  return (
    <AuthProvider>
      <Layout>
        <Routes>
          <Route path="/login" element={<Login />} />
          <Route path="/" element={<PrivateRoute><Dashboard /></PrivateRoute>} />
          <Route path="/upload" element={<PrivateRoute><Upload /></PrivateRoute>} />
          <Route path="/docs/:id" element={<PrivateRoute><DocumentDetails /></PrivateRoute>} />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </Layout>
    </AuthProvider>
  )
}
