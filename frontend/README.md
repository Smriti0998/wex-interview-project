# WEX Purchase Exchange Client

React client for creating USD purchases, searching saved purchases, and converting selected purchases by Treasury-supported country.

## Run

```powershell
cd frontend
npm install
npm run dev
```

The client expects the API at `http://localhost:5088`. Override with:

```powershell
$env:VITE_API_BASE_URL="http://localhost:5088"
npm run dev
```

## UI Behavior

- The Store Purchase button is disabled until all required fields are filled.
- Purchase and search date pickers prevent future dates.
- USD amount fields accept more than two decimal places and normalize to cents.
- Search results open in a modal with pagination, edit/delete actions, multi-select conversion, and a searchable Treasury country dropdown.
- Converted purchases open in a separate paginated modal.
- Closing the search or converted modal clears the related form fields and results.
- Styling follows the WEX red, white, and dark text palette and uses the logo at `src/assets/wex-logo.png`.
