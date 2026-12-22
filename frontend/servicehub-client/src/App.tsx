import { Route, Routes } from 'react-router-dom';
import { AppLayout } from './layouts/AppLayout';
import { HomePage } from './features/home/HomePage';
import { CustomerPage } from './features/customer/CustomerPage';
import { ProfessionalPage } from './features/professional/ProfessionalPage';
import { AdminPage } from './features/admin/AdminPage';
import { NotFoundPage } from './components/NotFoundPage';
import { LoginPage } from './features/auth/LoginPage';
import { RegisterPage } from './features/auth/RegisterPage';
import { ProfilePage } from './features/auth/ProfilePage';
import { ProtectedRoute } from './features/auth/ProtectedRoute';

export default function App() {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        <Route path="/" element={<HomePage />} />
        <Route path="/login" element={<LoginPage />} />
        <Route path="/register" element={<RegisterPage />} />
        <Route element={<ProtectedRoute />}>
          <Route path="/profile" element={<ProfilePage />} />
        </Route>
        <Route element={<ProtectedRoute role="Customer" />}>
          <Route path="/customer" element={<CustomerPage />} />
        </Route>
        <Route element={<ProtectedRoute role="Professional" />}>
          <Route path="/professional" element={<ProfessionalPage />} />
        </Route>
        <Route element={<ProtectedRoute role="Admin" />}>
          <Route path="/admin" element={<AdminPage />} />
        </Route>
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  );
}
