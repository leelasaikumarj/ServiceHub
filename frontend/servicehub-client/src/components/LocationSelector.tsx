import { useEffect, useRef, useState } from 'react';
import { Alert, Button, CircularProgress, Stack, TextField, ToggleButton, ToggleButtonGroup, Typography } from '@mui/material';
import { icon } from 'leaflet';
import { MapContainer, Marker, TileLayer, useMap } from 'react-leaflet';
import markerUrl from 'leaflet/dist/images/marker-icon.png';
import markerRetinaUrl from 'leaflet/dist/images/marker-icon-2x.png';
import markerShadowUrl from 'leaflet/dist/images/marker-shadow.png';
import 'leaflet/dist/leaflet.css';

export interface LocationValue {
  addressLine: string;
  city: string;
  locality: string;
  state: string;
  postalCode: string;
  landmark: string;
  latitude: string;
  longitude: string;
}

interface PhotonPlace {
  label: string;
  latitude: number;
  longitude: number;
  addressLine: string;
  city: string;
  state: string;
  postalCode: string;
}

interface LocationSelectorProps {
  value: LocationValue;
  confirmed: boolean;
  onChange: (value: LocationValue) => void;
  onConfirm: () => void;
}

const photonBaseUrl = (import.meta.env.VITE_PHOTON_BASE_URL || 'https://photon.komoot.io').replace(/\/+$/, '');
const tileUrl = import.meta.env.VITE_MAP_TILE_URL || 'https://tile.openstreetmap.org/{z}/{x}/{y}.png';
const markerIcon = icon({
  iconUrl: markerUrl,
  iconRetinaUrl: markerRetinaUrl,
  shadowUrl: markerShadowUrl,
  iconSize: [25, 41],
  iconAnchor: [12, 41],
  shadowSize: [41, 41],
});

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null;
}

function parsePlaces(data: unknown): PhotonPlace[] {
  if (!isRecord(data) || !Array.isArray(data.features)) throw new Error('Invalid geocoding response.');
  return data.features.flatMap((feature: unknown) => {
    if (!isRecord(feature) || !isRecord(feature.geometry) || !isRecord(feature.properties) ||
      !Array.isArray(feature.geometry.coordinates)) return [];
    const [longitude, latitude] = feature.geometry.coordinates;
    if (typeof latitude !== 'number' || typeof longitude !== 'number' ||
      !Number.isFinite(latitude) || !Number.isFinite(longitude) ||
      latitude < -90 || latitude > 90 || longitude < -180 || longitude > 180) return [];
    const properties = feature.properties;
    const text = (key: string) => typeof properties[key] === 'string' ? properties[key].trim() : '';
    const street = [text('housenumber'), text('street')].filter(Boolean).join(' ');
    const addressLine = street || text('name');
    const city = text('city') || text('district') || text('locality');
    const state = text('state');
    const postalCode = text('postcode');
    const label = [...new Set([text('name'), street, city, state, postalCode, text('country')].filter(Boolean))].join(', ');
    return [{ label: label || `${latitude}, ${longitude}`, latitude, longitude, addressLine, city, state, postalCode }];
  });
}

function point(value: LocationValue): [number, number] | null {
  if (!value.latitude.trim() || !value.longitude.trim()) return null;
  const latitude = Number(value.latitude);
  const longitude = Number(value.longitude);
  return Number.isFinite(latitude) && Number.isFinite(longitude) &&
    latitude >= -90 && latitude <= 90 && longitude >= -180 && longitude <= 180
    ? [latitude, longitude] : null;
}

function RecenterMap({ position }: { position: [number, number] }) {
  const map = useMap();
  const [latitude, longitude] = position;
  useEffect(() => {
    map.setView([latitude, longitude], map.getZoom());
  }, [map, latitude, longitude]);
  return null;
}

export function LocationSelector({ value, confirmed, onChange, onConfirm }: LocationSelectorProps) {
  const [mode, setMode] = useState<'manual' | 'map'>('manual');
  const [search, setSearch] = useState('');
  const [results, setResults] = useState<PhotonPlace[]>([]);
  const [searchStatus, setSearchStatus] = useState<'idle' | 'loading' | 'done' | 'error'>('idle');
  const [reverseStatus, setReverseStatus] = useState<'idle' | 'loading' | 'error'>('idle');
  const [validationError, setValidationError] = useState('');
  const cache = useRef(new Map<string, PhotonPlace[]>());
  const reverseRequest = useRef<AbortController | null>(null);
  const revision = useRef(0);
  const currentValue = useRef(value);
  const position = point(value);

  useEffect(() => {
    currentValue.current = value;
  }, [value]);

  useEffect(() => {
    const query = search.trim();
    if (mode !== 'map' || query.length < 3) return;
    const controller = new AbortController();
    const timer = window.setTimeout(async () => {
      const cached = cache.current.get(query);
      if (cached) {
        setResults(cached);
        setSearchStatus('done');
        return;
      }
      setSearchStatus('loading');
      try {
        const url = new URL(`${photonBaseUrl}/api/`);
        url.searchParams.set('q', query);
        url.searchParams.set('limit', '5');
        const signal = AbortSignal.any([controller.signal, AbortSignal.timeout(10000)]);
        const response = await fetch(url, { signal });
        if (!response.ok) throw new Error('Geocoding request failed.');
        const places = parsePlaces(await response.json());
        if (controller.signal.aborted) return;
        cache.current.set(query, places);
        setResults(places);
        setSearchStatus('done');
      } catch {
        if (!controller.signal.aborted) setSearchStatus('error');
      }
    }, 700);
    return () => { window.clearTimeout(timer); controller.abort(); };
  }, [mode, search]);

  useEffect(() => () => reverseRequest.current?.abort(), []);

  function update(next: LocationValue) {
    revision.current += 1;
    reverseRequest.current?.abort();
    setReverseStatus('idle');
    setValidationError('');
    currentValue.current = next;
    onChange(next);
  }

  async function selectPosition(latitude: number, longitude: number, place?: PhotonPlace) {
    const next = {
      ...currentValue.current,
      latitude: latitude.toFixed(6),
      longitude: longitude.toFixed(6),
      ...(place ? {
        addressLine: place.addressLine,
        city: place.city,
        state: place.state,
        postalCode: place.postalCode,
      } : {}),
    };
    update(next);
    const requestRevision = revision.current;
    const controller = new AbortController();
    reverseRequest.current = controller;
    setReverseStatus('loading');
    try {
      const url = new URL(`${photonBaseUrl}/reverse`);
      url.searchParams.set('lat', String(latitude));
      url.searchParams.set('lon', String(longitude));
      url.searchParams.set('limit', '1');
      const signal = AbortSignal.any([controller.signal, AbortSignal.timeout(10000)]);
      const response = await fetch(url, { signal });
      if (!response.ok) throw new Error('Reverse geocoding request failed.');
      const [address] = parsePlaces(await response.json());
      if (controller.signal.aborted || revision.current !== requestRevision) return;
      if (address) {
        const updated = {
          ...currentValue.current,
          addressLine: address.addressLine || currentValue.current.addressLine,
          city: address.city || currentValue.current.city,
          state: address.state || currentValue.current.state,
          postalCode: address.postalCode || currentValue.current.postalCode,
        };
        currentValue.current = updated;
        onChange(updated);
      }
      setReverseStatus('idle');
    } catch {
      if (!controller.signal.aborted) setReverseStatus('error');
    }
  }

  function confirm() {
    if (!value.addressLine.trim() || !value.city.trim()) {
      setValidationError('Address and city are required.');
    } else if (value.postalCode && !/^[0-9]{6}$/.test(value.postalCode)) {
      setValidationError('PIN code must contain exactly six digits.');
    } else if (!point(value)) {
      setValidationError('Enter valid latitude (-90 to 90) and longitude (-180 to 180).');
    } else {
      setValidationError('');
      onConfirm();
    }
  }

  return <Stack spacing={2}>
    <Typography variant="h6">Service location</Typography>
    <Alert severity="info">
      Professionals can see your general locality, city, state, PIN code and exact coordinates.
      Exact coordinates can reveal a precise address. Do not put private address details in the locality.
    </Alert>
    <ToggleButtonGroup exclusive value={mode} onChange={(_, selected: 'manual' | 'map' | null) => {
      if (selected) setMode(selected);
    }} aria-label="Location entry method" size="small">
      <ToggleButton value="manual">Manual entry</ToggleButton>
      <ToggleButton value="map">Select on map</ToggleButton>
    </ToggleButtonGroup>
    {mode === 'map' && <>
      <Typography variant="body2" color="text.secondary">
        Searching or moving the marker sends your search or coordinates to the configured geocoding provider.
        Map tiles are requested from the tile provider. You can use manual entry instead.
      </Typography>
      <TextField label="Search for a place" value={search} onChange={event => {
        setSearch(event.target.value);
        setResults([]);
        setSearchStatus('idle');
      }} slotProps={{ htmlInput: { maxLength: 200 } }} />
      {searchStatus === 'loading' && <CircularProgress size={24} aria-label="Searching locations" />}
      {searchStatus === 'error' && <Alert severity="warning">Location search is unavailable. Try again or enter the address manually.</Alert>}
      {searchStatus === 'done' && results.length === 0 && <Alert severity="info">No locations found.</Alert>}
      {results.map((result, index) => <Button key={`${result.latitude}:${result.longitude}:${index}`}
        type="button" onClick={() => { void selectPosition(result.latitude, result.longitude, result); }}
        sx={{ justifyContent: 'flex-start', textAlign: 'left' }}>{result.label}</Button>)}
      {position ? <MapContainer center={position} zoom={15} style={{ height: 320, width: '100%' }}>
        <TileLayer url={tileUrl} attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors' />
        <RecenterMap position={position} />
        <Marker position={position} icon={markerIcon} draggable eventHandlers={{
          dragend: event => {
            const coordinates = event.target.getLatLng();
            void selectPosition(coordinates.lat, coordinates.lng);
          },
        }} />
      </MapContainer> : <Alert severity="info">Search for a place or enter coordinates to show the map.</Alert>}
      {reverseStatus === 'loading' && <Typography variant="body2">Looking up the selected address...</Typography>}
      {reverseStatus === 'error' && <Alert severity="warning">Address lookup failed. You can enter or correct the address manually.</Alert>}
    </>}
    <TextField label="Service address" required value={value.addressLine}
      onChange={event => update({ ...value, addressLine: event.target.value })}
      slotProps={{ htmlInput: { maxLength: 500 } }} />
    <TextField label="City" required value={value.city}
      onChange={event => update({ ...value, city: event.target.value })}
      slotProps={{ htmlInput: { maxLength: 100 } }} />
    <TextField label="General locality (optional)" value={value.locality}
      onChange={event => update({ ...value, locality: event.target.value })}
      helperText="Shared with professionals. Do not enter your street address or apartment details."
      slotProps={{ htmlInput: { maxLength: 100 } }} />
    <TextField label="State" value={value.state} onChange={event => update({ ...value, state: event.target.value })}
      slotProps={{ htmlInput: { maxLength: 100 } }} />
    <TextField label="PIN code" value={value.postalCode} onChange={event => update({ ...value, postalCode: event.target.value })}
      helperText="Optional: six digits" slotProps={{ htmlInput: { maxLength: 6, inputMode: 'numeric', pattern: '[0-9]{6}' } }} />
    <TextField label="Landmark" value={value.landmark} onChange={event => update({ ...value, landmark: event.target.value })}
      slotProps={{ htmlInput: { maxLength: 250 } }} />
    <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
      <TextField label="Latitude" type="number" required value={value.latitude}
        onChange={event => update({ ...value, latitude: event.target.value })}
        slotProps={{ htmlInput: { step: 'any', min: -90, max: 90 } }} />
      <TextField label="Longitude" type="number" required value={value.longitude}
        onChange={event => update({ ...value, longitude: event.target.value })}
        slotProps={{ htmlInput: { step: 'any', min: -180, max: 180 } }} />
    </Stack>
    {validationError && <Alert severity="error">{validationError}</Alert>}
    <Button type="button" variant="outlined" onClick={confirm} disabled={reverseStatus === 'loading'}
      sx={{ alignSelf: 'flex-start' }}>Confirm location</Button>
    {confirmed && <Alert severity="success">Location confirmed.</Alert>}
  </Stack>;
}
