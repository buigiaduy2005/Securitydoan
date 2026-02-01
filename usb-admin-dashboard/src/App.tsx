import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { ConfigProvider, theme, App as AntDesignApp } from 'antd';
import viVN from 'antd/locale/vi_VN';
import LoginPage from './pages/LoginPage';
import DashboardPage from './pages/DashboardPage';
import WhitelistPage from './pages/WhitelistPage';
import AgentsPage from './pages/AgentsPage';
import LogsPage from './pages/LogsPage';
import GroupsPage from './pages/GroupsPage';
import UsersPage from './pages/UsersPage';
import ChatPage from './pages/ChatPage';
import ChatLoginPage from './pages/ChatLoginPage';
import VideoConferencePage from './pages/VideoConferencePage';
import PostsPage from './pages/PostsPage';
import MainLayout from './components/MainLayout';

// Helper to check token expiry
const isTokenExpired = (token: string): boolean => {
  try {
    const payload = JSON.parse(atob(token.split('.')[1]));
    // Buffer of 10 seconds
    return Date.now() >= (payload.exp * 1000) - 10000;
  } catch (e) {
    return true;
  }
};

// Protected Route component
const ProtectedRoute = ({ children }: { children: React.ReactNode }) => {
  const token = localStorage.getItem('token');

  if (!token || isTokenExpired(token)) {
    // Clear invalid token
    localStorage.removeItem('token');
    return <Navigate to="/login" replace />;
  }
  return <>{children}</>;
};

// Chat Protected Route component
const ChatProtectedRoute = ({ children }: { children: React.ReactNode }) => {
  const chatUser = localStorage.getItem('chatUser');
  if (!chatUser) {
    return <Navigate to="/chat/login" replace />;
  }
  return <>{children}</>;
};

function App() {
  return (
    <ConfigProvider
      locale={viVN}
      theme={{
        algorithm: theme.darkAlgorithm,
        token: {
          colorPrimary: '#1890ff',
          borderRadius: 8,
        },
      }}
    >
      <AntDesignApp>
        <BrowserRouter>
          <Routes>
            {/* Default route - redirect to Chat Login */}
            <Route path="/" element={<Navigate to="/chat/login" replace />} />

            {/* Dashboard Login (separate from Chat) */}
            <Route path="/login" element={<LoginPage />} />

            {/* Protected Dashboard Routes with Layout */}
            <Route
              path="/dashboard"
              element={
                <ProtectedRoute>
                  <MainLayout />
                </ProtectedRoute>
              }
            >
              <Route index element={<DashboardPage />} />
              <Route path="whitelist" element={<WhitelistPage />} />
              <Route path="agents" element={<AgentsPage />} />
              <Route path="logs" element={<LogsPage />} />
              <Route path="groups" element={<GroupsPage />} />
              <Route path="users" element={<UsersPage />} />
              <Route path="posts" element={<PostsPage />} />
            </Route>

            {/* Chat System Routes (Separate Authentication) */}
            <Route path="/chat/login" element={<ChatLoginPage />} />
            <Route path="/chat" element={
              <ChatProtectedRoute>
                <ChatPage />
              </ChatProtectedRoute>
            } />
            <Route path="/chat/meeting/:roomId" element={
              <ChatProtectedRoute>
                <VideoConferencePage />
              </ChatProtectedRoute>
            } />

            {/* Fallback - redirect to Chat Login */}
            <Route path="*" element={<Navigate to="/chat/login" replace />} />
          </Routes>
        </BrowserRouter>
      </AntDesignApp>
    </ConfigProvider>
  );
}

export default App;
