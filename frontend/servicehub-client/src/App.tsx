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
import { CategoriesPage, ServicesPage, ServiceDetailsPage } from './features/catalogue/BrowsePages';
import { ProfessionalServicesPage } from './features/catalogue/ProfessionalServicesPage';
import { AdminCategoriesPage, AdminServicesPage } from './features/catalogue/AdminCataloguePages';
import {
  CreateServiceRequestPage,
  CustomerRequestDetailsPage,
  CustomerRequestsPage,
} from './features/serviceRequests/CustomerRequestsPage';

export default function App() {
  return (
    <Routes>
      <Route element={<AppLayout />}>
        <Route path="/" element={<HomePage />} />
        <Route path="/login" element={<LoginPage />} />
        <Route path="/register" element={<RegisterPage />} />
        <Route path="/categories" element={<CategoriesPage />} />
        <Route path="/categories/:categoryId/services" element={<ServicesPage />} />
        <Route path="/services/:id" element={<ServiceDetailsPage />} />
        <Route element={<ProtectedRoute />}>
          <Route path="/profile" element={<ProfilePage />} />
        </Route>
        <Route element={<ProtectedRoute role="Customer" />}>
          <Route path="/customer" element={<CustomerPage />} />
          <Route path="/customer/requests" element={<CustomerRequestsPage />} />
          <Route path="/customer/requests/new" element={<CreateServiceRequestPage />} />
          <Route path="/customer/requests/:id" element={<CustomerRequestDetailsPage />} />
        </Route>
        <Route element={<ProtectedRoute role="Professional" />}>
          <Route path="/professional" element={<ProfessionalPage />} />
          <Route path="/professional/services" element={<ProfessionalServicesPage />} />
        </Route>
        <Route element={<ProtectedRoute role="Admin" />}>
          <Route path="/admin" element={<AdminPage />} />
          <Route path="/admin/categories" element={<AdminCategoriesPage />} />
          <Route path="/admin/services" element={<AdminServicesPage />} />
        </Route>
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  );
}
