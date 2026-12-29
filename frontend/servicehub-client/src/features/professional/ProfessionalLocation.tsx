import { Alert, Stack, Typography } from '@mui/material';
import { CircleMarker, MapContainer, TileLayer } from 'react-leaflet';
import 'leaflet/dist/leaflet.css';
import { locationLabel } from './professionalQuotationApi';

interface Location {
  city: string | null;
  locality: string | null;
  state: string | null;
  postalCode: string | null;
  latitude: number;
  longitude: number;
}

export function ProfessionalLocation({ location }: { location: Location }) {
  const position: [number, number] = [location.latitude, location.longitude];
  const tileUrl = import.meta.env.VITE_MAP_TILE_URL || 'https://tile.openstreetmap.org/{z}/{x}/{y}.png';
  return <Stack spacing={1}>
    <Typography>Location: {locationLabel(location)}</Typography>
    <Typography>Coordinates: {location.latitude}, {location.longitude}</Typography>
    <Alert severity="info">Displaying the map requests tiles from the configured map provider.</Alert>
    <MapContainer center={position} zoom={15} style={{ height: 300, width: '100%' }} scrollWheelZoom={false}>
      <TileLayer url={tileUrl} attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors' />
      <CircleMarker center={position} radius={8} />
    </MapContainer>
  </Stack>;
}
