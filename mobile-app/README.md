# DocVault Mobile

React Native (Expo) Client für das DocVault-Dokumentenmanagement-Backend.
Eigenständiges Projekt – das Backend wird nicht verändert, nur per REST angesprochen.

## Setup

1. LAN-IP deines PCs ermitteln (Handy und PC müssen im selben WLAN sein):

   ```powershell
   ipconfig
   ```

   Suche nach "IPv4-Adresse" unter deinem WLAN-Adapter (z.B. `192.168.0.42`).

2. Trage die IP in [src/config/config.ts](src/config/config.ts) ein:

   ```ts
   export const API_BASE_URL = "http://192.168.0.42:8081";
   ```

   (Port an dein Backend-Setup anpassen.)

3. Dependencies installieren (bereits erledigt beim Setup):

   ```bash
   npm install
   ```

## App auf dem Handy testen (Expo Go)

1. [Expo Go](https://expo.dev/go) auf dem Smartphone installieren.
2. Im Projektverzeichnis starten:

   ```bash
   npm start
   ```

3. Den angezeigten QR-Code mit der Expo-Go-App scannen (Android: direkt in der App; iOS: über die Kamera-App).
4. Die App lädt auf dem Handy. Stelle sicher, dass das Backend (Docker) läuft und über die eingetragene IP erreichbar ist.

## Tests

```bash
npm test
```

Die Anzeige-Logik (Status-Farben, Dateigrößen-Formatierung, Fehlertexte) liegt in [src/logic/documentDisplay.ts](src/logic/documentDisplay.ts) und ist unabhängig von der UI testbar.

## Status

- [x] Feature 1: Dokumentenliste (Home)
- [ ] Feature 2: Suche
- [ ] Feature 3: Dokument-Detail
- [ ] Feature 4: Upload
- [ ] Feature 5: Löschen
