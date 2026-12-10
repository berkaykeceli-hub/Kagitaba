# Changelog

Alle nennenswerten Änderungen an Kagitaba werden in dieser Datei dokumentiert.
Das Format basiert auf Keep a Changelog.

## [Unreleased]
### Geplant
- Finales UI/UX-Design (aus isoliertem Design-Projekt) in die Blazor-Komponentenstruktur integrieren
- Master-Passwort-Änderung inkl. Client-seitiger Re-Encryption aller Tresor-Einträge umsetzen
- 30-Sekunden Clipboard-Auto-Clear nach dem Kopieren eines Passworts ergänzen
- Security-Toolbox (`IToolboxModule`) mit ersten Mini-Tools (z. B. Entropie-Checker, 2FA/TOTP-Generator) erweitern

## [0.4.0] - 2026-12-10
### Hinzugefügt & Geändert (Added & Changed)
- **Supabase-Backend & Row-Level Security (RLS):** `SupabaseAuthService` und `SupabaseVaultRepository` vollständig an Supabase Auth und PostgreSQL angebunden (`user_profiles`, `password_entries`, `password_history`).
- **Geschützter Pre-Login-Salt-Abruf:** `SECURITY DEFINER`-RPC-Funktion `get_profile_for_unlock` eingerichtet, um das Benutzer-Salt beim Entsperren abzurufen, ohne `user_profiles` öffentlich lesbar zu machen.
- **Browser-Kryptografie (WebCrypto API):** Clientseitige PBKDF2-Schlüsselableitung und AES-256-GCM-Verschlüsselung über `window.kagitabaCrypto` (`WebCryptoService`) in Blazor WebAssembly integriert.
- **RAM-Session & Auto-Lock:** `VaultSessionState` um einen 5-Minuten-Inaktivitäts-Timer sowie `Array.Clear`-Bereinigung des Master-Keys beim Sperren erweitert.
- **Vorläufiges Tresor-Dashboard (`Kagitaba.Web`):** Funktionale MudBlazor-Oberfläche für Registrierung, Login, Eintragsverwaltung (CRUD), Passwort-Rotation inkl. 5er-Historie, Live-Suche, Zufallspasswort-Generator sowie verschlüsselten JSON-Backup-Export/-Import umgesetzt.
- **Konfigurations-Sicherheit:** Supabase-Verbindungsdaten in `Kagitaba.Web/wwwroot/appsettings.json` ausgelagert und über `.gitignore` vom Repository ausgeschlossen.

## [0.3.0] - 2026-12-09
### Hinzugefügt (Added)
- Kryptografischen Passwort-Generator (CryptoPasswordGenerator) inkl. Ausschluss mehrdeutiger Zeichen implementiert.
- Zentralen VaultService mit AES-256-GCM Ver-/Entschlüsselung, 30-Tage-Rotations-Tracking, verschlüsselter 5er-Historie und JSON-Backup-Export/-Import erstellt.
- xUnit-Testsuite auf 11 Unit-Tests für Kryptografie, Passwort-Generierung und Tresor-Logik erweitert.

## [0.2.0] - 2026-12-08
### Geändert & Hinzugefügt (Changed & Added)
- Architektur auf 5-Projekt-Clean-Architecture erweitert (Kagitaba.UI als Razor Class Library ergänzt, Kagitaba.Web auf Blazor WebAssembly Standalone umgestellt).
- Domain-Modelle und Interfaces erweitert (ICryptoService mit AES-256-GCM Payload, PasswordHistoryItem, IToolboxModule, Rotations-Tracking).
- Clientseitigen Zero-Knowledge AesGcmCryptoService (PBKDF2-SHA256 mit 600.000 Iterationen + AES-256-GCM) in Kagitaba.Infrastructure implementiert.
- Nicht mehr benötigte lokale EF-Core-SQLite-Pakete zugunsten der Supabase-Cloud-Architektur entfernt.

## [0.1.0] - 2026-12-06
### Hinzugefügt (Added)
- Initiale Multi-Project Solution nach Clean-Architecture-Prinzipien auf .NET 10 aufgesetzt.
- Basis-Pakete (MudBlazor) integriert und Projekt-Dokumentation (README.md, CHANGELOG.md) angelegt.