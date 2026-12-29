# React + TypeScript + Vite

## Service request location

Customers can enter an address and coordinates manually or use the map to search and refine
a position. Address, city and valid coordinates are required; the optional Indian PIN must
contain six digits. Existing requests without the new address fields remain readable.

`VITE_PHOTON_BASE_URL` selects the Photon server and defaults to the public
`https://photon.komoot.io` demo. Search text and selected coordinates are sent to that server.
The demo is best-effort and intended for very occasional use; use a suitable hosted or
self-hosted Photon service for other usage. `VITE_MAP_TILE_URL` configures the tile provider
and defaults to OpenStreetMap's public tile server. Map use sends tile requests to that
provider. Display attribution and follow the provider's
[tile usage policy](https://operations.osmfoundation.org/policies/tiles/); availability is not
guaranteed. Manual entry remains available if geocoding is unavailable.

This template provides a minimal setup to get React working in Vite with HMR and some Oxlint rules.

Currently, two official plugins are available:

- [@vitejs/plugin-react](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react) uses [Oxc](https://oxc.rs)
- [@vitejs/plugin-react-swc](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react-swc) uses [SWC](https://swc.rs/)

## React Compiler

The React Compiler is not enabled on this template because of its impact on dev & build performances. To add it, see [this documentation](https://react.dev/learn/react-compiler/installation).

## Expanding the Oxlint configuration

If you are developing a production application, we recommend enabling type-aware lint rules by installing `tsrs` and editing `.oxlintrc.json`:

```json
{
  "$schema": "./node_modules/oxlint/configuration_schema.json",
  "plugins": ["react", "typescript", "oxc"],
  "options": {
    "typeAware": true
  },
  "rules": {
    "react/rules-of-hooks": "error",
    "react/only-export-components": ["warn", { "allowConstantExport": true }]
  }
}
```

See the [Oxlint rules documentation](https://oxc.rs/docs/guide/usage/linter/rules) for the full list of rules and categories.
