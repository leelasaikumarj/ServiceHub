import { Route, Routes } from 'react-router-dom';
import { AppLayout } from './layouts/AppLayout';
import { HomePage } from './features/home/HomePage';
import { CustomerPage } from './features/customer/CustomerPage';
import { ProfessionalPage } from './features/professional/ProfessionalPage';
import { AdminPage } from './features/admin/AdminPage';
import { NotFoundPage } from './components/NotFoundPage';

export default function App() {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        <Route path="/" element={<HomePage />} />
        <Route path="/customer" element={<CustomerPage />} />
        <Route path="/professional" element={<ProfessionalPage />} />
        <Route path="/admin" element={<AdminPage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  );
}
