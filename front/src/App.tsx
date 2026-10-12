import {
  Navigate,
  Outlet,
  Route,
  Routes,
} from 'react-router-dom'
import { getIsAuthenticated } from './helpers/getisauth'
import { LoginPage } from './pages/Login/Login'
import { WorkspaceListPage } from './pages/Workspacelist/Wslist'
import { WorkspaceDetailPage } from './pages/Workspacedetail/Wsdet'

function ProtectedRoute() {
  return getIsAuthenticated() ? <Outlet /> : <Navigate to="/login" replace />
}

function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<ProtectedRoute />}>
        <Route path="/workspaces" element={<WorkspaceListPage />} />
        <Route path="/workspaces/:workspaceId" element={<WorkspaceDetailPage />} />
        <Route path="*" element={<Navigate to="/workspaces" replace />} />
      </Route>
      <Route path="*" element={<Navigate to="/workspaces" replace />} />
    </Routes>
  )
}

export default App
