# Kagitaba

Kagitaba ist ein modularer Zero-Knowledge Passwort-Manager mit integrierter Security-Toolbox auf Basis von C# (.NET 10), Blazor WebAssembly und Supabase.
Das Projekt folgt den Prinzipien der Clean Architecture und ist durch eine ausgelagerte Razor Class Library (Kagitaba.UI) direkt für Cross-Platform-Erweiterungen (.NET MAUI Blazor Hybrid für Desktop & Mobile) vorbereitet.

## Sicherheitsprinzip (Zero-Knowledge / Zero-Plaintext)
- Clientseitige Kryptografie: Alle kryptografischen Operationen laufen zu 100 % lokal im Client über die Browser WebCrypto API (Blazor WebAssembly).
- Key-Derivation: Aus dem Master-Passwort und einem individuellen Salt wird lokal per PBKDF2-SHA256 der 256-Bit-Schlüssel abgeleitet.
- Auth-Verifier: Zur Anmeldung wird ein zweiter, abgeleiteter Prüf-Hash erzeugt – weder das Master-Passwort noch der echte Entschlüsselungsschlüssel verlassen jemals das Gerät.
- Authenticated Encryption: Passwörter, Notizen und Passwort-Historien werden vor dem Speichern mit AES-256-GCM (inkl. individueller Nonce und Integritäts-Tag) verschlüsselt.
- Datenbank-Isolation & RAM-Schutz: Supabase Row-Level Security (RLS) trennt alle Nutzerdaten strikt über `auth.uid()`, während der entschlüsselte Master-Key ausschließlich im RAM gehalten und bei Sperrung bzw. nach 5 Minuten Inaktivität genullt wird.

## Kernfunktionen & Security-Toolbox
- [X] Multi-Profil-Verwaltung (Basis): Registrierung und Tresor-Entsperrung via Zero-Knowledge-Auth (Master-Passwort-Änderung inkl. Re-Encryption folgt).
- [X] Tresor-Dashboard (MVP): Übersichtliche Passwort-Verwaltung mit Live-Suche, Eye-Toggle, Ein-Klick-Kopieren und CRUD-Formular (finales UI/UX-Redesign in Arbeit).
- [X] Kryptografischer Passwort-Generator: Sichere Passwortgenerierung über `System.Security.Cryptography.RandomNumberGenerator`.
- [X] 30-Tage-Rotations-Tracker & Historie: Überwacht das Passwort-Alter, zeigt überfällige Tage prominent an und sichert bis zu 5 abgelöste Passwörter verschlüsselt in einer Historie.
- [X] Auto-Lock & Verschlüsseltes Backup: Automatische Tresor-Sperre nach 5 Minuten Inaktivität (inkl. RAM-Bereinigung) sowie verschlüsselter JSON-Export und -Import.
- [ ] Security-Toolbox (IToolboxModule): Erweiterbares Plugin-System für Mini-Tools (z. B. Entropie-Checker, 2FA/TOTP-Generator, Recovery-Notizen).

## Architektur & Tech-Stack
- Kagitaba.Domain: Kernmodelle (UserProfile, PasswordEntry, PasswordHistoryItem) & Interfaces (0 externe Abhängigkeiten)
- Kagitaba.Application: Geschäftslogik (Passwort-Generator, Rotations-Tracking, Backup & Tresor-Orchestrierung)
- Kagitaba.Infrastructure: Client-Kryptografie (WebCrypto PBKDF2 + AES-256-GCM) & Datenzugriff (Supabase PostgreSQL inkl. RLS)
- Kagitaba.UI: Wiederverwendbare Razor Class Library für das kommende finale UI/UX-Design & Toolbox-Widgets
- Kagitaba.Web: Eigenständige Blazor WebAssembly Standalone App (inkl. vorläufigem MudBlazor-MVP & `VaultSessionState`)
- Kagitaba.Tests: Automatisierte xUnit-Testsuite für Kryptografie, Passwort-Generierung und Tresor-Logik

## Lokales Setup
1. Repository klonen und `Kagitaba.sln` in Visual Studio 2026 öffnen.
2. Im Ordner `Kagitaba.Web/wwwroot/` eine lokale `appsettings.json` mit den eigenen Supabase-Zugangsdaten anlegen (wird von Git ignoriert):
   ```json
   {
     "Supabase": {
       "Url": "[https://DEIN-PROJEKT.supabase.co](https://DEIN-PROJEKT.supabase.co)",
       "AnonKey": "DEIN-ANON-KEY"
     }
   }
3. In Supabase die Tabellen (user_profiles, password_entries, password_history), RLS-Policies sowie die RPC-Funktion get_profile_for_unlock einrichten.
4. Kagitaba.Web als Startprojekt festlegen und Anwendung starten (F5) oder Unit-Tests über den Test-Explorer ausführen.