import { AppBar, Box, Button, Container, Toolbar, Typography } from '@mui/material';
import { Link, Outlet } from 'react-router-dom';
import { useAuth } from '../features/auth/authState';

export function AppLayout() {
  const { user, logout } = useAuth();
  return (
    <Box sx={{ minHeight: '100vh', bgcolor: 'grey.50' }}>
      <AppBar position="static">
        <Toolbar>
          <Typography component={Link} to="/" variant="h6" sx={{ flexGrow: 1, color: 'inherit', textDecoration: 'none' }}>
            ServiceHub
          </Typography>
          {user?.roles.includes('Customer') && <Button component={Link} to="/customer" color="inherit">
            Customer
          </Button>}
          {user?.roles.includes('Professional') && <Button component={Link} to="/professional" color="inherit">
            Professional
          </Button>}
          {user?.roles.includes('Admin') && <Button component={Link} to="/admin" color="inherit">
            Admin
          </Button>}
          {user ? <>
            <Button component={Link} to="/profile" color="inherit">Profile</Button>
            <Button onClick={logout} color="inherit">Logout</Button>
          </> : <>
            <Button component={Link} to="/login" color="inherit">Login</Button>
            <Button component={Link} to="/register" color="inherit">Register</Button>
          </>}
        </Toolbar>
      </AppBar>
      <Container component="main" sx={{ py: 4 }}>
        <Outlet />
      </Container>
    </Box>
  );
}
