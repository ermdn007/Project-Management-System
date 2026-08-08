import { Navigate, Route, Routes } from 'react-router-dom'
import AppLayout from './components/AppLayout'
import ProtectedRoute from './components/ProtectedRoute'
import LoginPage from './features/auth/LoginPage'
import RegisterPage from './features/auth/RegisterPage'
import TaskDetailPage from './features/tasks/TaskDetailPage'
import ActivityPage from './pages/ActivityPage'
import AdminPage from './pages/AdminPage'
import CalendarPage from './pages/CalendarPage'
import EmployeeActivityPage from './pages/EmployeeActivityPage'
import HomePage from './pages/HomePage'
import PrivacyNoticePage from './pages/PrivacyNoticePage'
import ProfilePage from './pages/ProfilePage'
import ProjectsPage from './pages/ProjectsPage'
import ReportsPage from './pages/ReportsPage'
import RoutinePage from './pages/RoutinePage'
import SettingsPage from './pages/SettingsPage'
import TrashPage from './pages/TrashPage'

function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/register" element={<RegisterPage />} />
      <Route path="/gizlilik" element={<PrivacyNoticePage />} />
      <Route element={<ProtectedRoute />}>
        <Route element={<AppLayout />}>
          <Route path="/" element={<HomePage />} />
          <Route path="/projects" element={<ProjectsPage />} />
          <Route path="/tasks/:id" element={<TaskDetailPage />} />
          <Route path="/profile" element={<ProfilePage />} />
          <Route path="/settings" element={<SettingsPage />} />
          <Route path="/calendar" element={<CalendarPage />} />
          <Route path="/routine" element={<RoutinePage />} />
          <Route path="/trash" element={<TrashPage />} />
          <Route path="/reports" element={<ReportsPage />} />
          <Route element={<ProtectedRoute adminOnly />}>
            <Route path="/admin" element={<AdminPage />} />
            <Route path="/activity" element={<ActivityPage />} />
            <Route path="/activity/:userId" element={<EmployeeActivityPage />} />
          </Route>
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}

export default App
