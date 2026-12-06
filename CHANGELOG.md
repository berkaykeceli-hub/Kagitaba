# Changelog

Alle nennenswerten Änderungen an Kagitaba werden in dieser Datei dokumentiert.
Das Format basiert auf Keep a Changelog.

## [Unreleased]
### Geplant
- Domain-Entities (UserProfile, PasswordEntry) und Kern-Interfaces definieren
- AES-256 Verschlüsselungs-Service und PBKDF2 Master-Passwort-Hashing implementieren
- SQLite-Datenbank mit Entity Framework Core anbinden

## [0.1.0] - 2026-12-06
### Hinzugefügt (Added)
- Initiale Multi-Project Solution nach Clean-Architecture-Prinzipien (Domain, Application, Infrastructure, Web) auf .NET 10 aufgesetzt.
- Projektreferenzen zur strikten Trennung der Schichten konfiguriert.
- Basis-Pakete (MudBlazor, Microsoft.EntityFrameworkCore.Sqlite, Microsoft.EntityFrameworkCore.Design) integriert.
- Projekt-Dokumentation (README.md und CHANGELOG.md) angelegt.