# Changelog

Alle nennenswerten Änderungen an Kagitaba werden in dieser Datei dokumentiert.
Das Format basiert auf Keep a Changelog.

## [Unreleased]
### Geplant
- Kryptografischer Passwort-Generator, 30-Tage-Überfälligkeitslogik & Historie in Kagitaba.Application umsetzen
- Supabase-Datenbankschema (inkl. Row-Level-Security) & IVaultRepository in Kagitaba.Infrastructure anbinden
- MudBlazor-Oberfläche in Kagitaba.UI entwickeln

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