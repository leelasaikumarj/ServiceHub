import { AppBar, Box, Button, Container, Toolbar, Typography } from '@mui/material';
import { Link, Outlet } from 'react-router-dom';

export function AppLayout() {
  return (
    <Box sx={{ minHeight: '100vh', bgcolor: 'grey.50' }}>
      <AppBar position="static">
        <Toolbar>
          <Typography component={Link} to="/" variant="h6" sx={{ flexGrow: 1, color: 'inherit', textDecoration: 'none' }}>
            ServiceHub
          </Typography>
          <Button component={Link} to="/customer" color="inherit">
            Customer
          </Button>
          <Button component={Link} to="/professional" color="inherit">
            Professional
          </Button>
          <Button component={Link} to="/admin" color="inherit">
            Admin
          </Button>
        </Toolbar>
      </AppBar>
      <Container component="main" sx={{ py: 4 }}>
        <Outlet />
      </Container>
    </Box>
  );
}
