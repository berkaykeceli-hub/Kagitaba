# Kagitaba

Kagitaba ist ein modularer Passwort-Manager mit integrierter Security-Toolbox auf Basis von C# (.NET 10) und Blazor WebAssembly.
Das Projekt folgt den Prinzipien der Clean Architecture und ist durch eine ausgelagerte Razor Class Library (Kagitaba.UI) direkt für Cross-Platform-Erweiterungen (.NET MAUI Blazor Hybrid für Desktop & Mobile) vorbereitet.

## Sicherheitsprinzip (Zero-Knowledge / Zero-Plaintext)
- Clientseitige Kryptografie: Alle kryptografischen Operationen laufen zu 100 % lokal im Client (Blazor WebAssembly).
- Key-Derivation: Aus dem Master-Passwort und einem individuellen Salt wird lokal per PBKDF2-SHA256 (600.000 Iterationen) der 256-Bit-Schlüssel abgeleitet.
- Auth-Verifier: Zur Anmeldung wird ein zweiter, abgeleiteter Prüf-Hash erzeugt – weder das Master-Passwort noch der echte Entschlüsselungsschlüssel verlassen jemals das Gerät.
- Authenticated Encryption: Passwörter, Notizen und Passwort-Historien werden vor dem Speichern mit AES-256-GCM (inkl. individueller Nonce und Integritäts-Tag) verschlüsselt.

## Kernfunktionen & Security-Toolbox
- [ ] Multi-Profil-Verwaltung: Registrierung, Tresor-Entsperrung und Master-Passwort-Änderung inkl. Re-Encryption.
- [ ] Passwort-Grids: Übersichtliches Karten-Layout mit Live-Suche, Kategorie-Filtern, Eye-Toggle und Ein-Klick-Kopieren (inkl. 30-Sekunden Clipboard-Auto-Clear).
- [X] Kryptografischer Passwort-Generator: Sichere Passwortgenerierung über System.Security.Cryptography.RandomNumberGenerator.
- [X] 30-Tage-Rotations-Tracker & Historie: Überwacht das Passwort-Alter, zeigt überfällige Tage prominent an und sichert abgelöste Passwörter verschlüsselt in einer Historie.
- [X] Verschlüsseltes Backup: JSON-Export und -Import aller verschlüsselten Tresor-Einträge.
- [ ] Security-Toolbox (IToolboxModule): Erweiterbares Plugin-System für Mini-Tools (z. B. Entropie-Checker, 2FA/TOTP-Generator, Recovery-Notizen).
- [ ] Auto-Lock & Backup: Automatische Tresor-Sperre bei Inaktivität sowie verschlüsselter JSON-Export/Import.

## Architektur & Tech-Stack
- Kagitaba.Domain: Kernmodelle (UserProfile, PasswordEntry, PasswordHistoryItem) & Interfaces (0 externe Abhängigkeiten)
- Kagitaba.Application: Geschäftslogik (Passwort-Generator, Rotations-Tracking, Backup & Tresor-Orchestrierung)
- Kagitaba.Infrastructure: Client-Kryptografie (PBKDF2 + AES-256-GCM) & Datenzugriff (Supabase PostgreSQL / optional SQLite)
- Kagitaba.UI: Wiederverwendbare Razor Class Library (MudBlazor-Komponenten, Grids & Toolbox-Widgets)
- Kagitaba.Web: Eigenständige Blazor WebAssembly Standalone App
- Kagitaba.Tests: Automatisierte xUnit-Testsuite für Kryptografie, Passwort-Generierung und Tresor-Logik

## Lokales Setup
1. Repository klonen und Kagitaba.sln in Visual Studio 2026 öffnen.
2. Kagitaba.Web als Startprojekt festlegen.
3. Anwendung starten (F5) oder Unit-Tests über den Test-Explorer ausführen.