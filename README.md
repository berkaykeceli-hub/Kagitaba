# 🔐 Kagitaba

Kagitaba ist ein lokaler, modular aufgebauter Passwort-Manager auf Basis von C# (.NET 10) und Blazor. 
Das Projekt wurde nach den Prinzipien der Clean Architecture entworfen, um Sicherheitslogik, Datenhaltung und Benutzeroberfläche strikt voneinander zu trennen.

---

## ✨ Geplante & Umgesetzte Features

- [ ] Multi-Profil-Verwaltung: Registrierung und Login verschiedener Benutzerprofile mit geschütztem Master-Passwort.
- [ ] Passwort-Grids: Übersichtliche Verwaltung individueller App- und Dienst-Passwörter in benennbaren Karten/Grids.
- [ ] Kryptografischer Passwort-Generator: Erstellung hochsicherer, anpassbarer Passwörter.
- [ ] 30-Tage-Rotations-Erinnerung: Automatische Überwachung des Passwort-Alters mit visueller Warnung nach 30 Tagen.
- [ ] Zero-Plaintext-Sicherheit: Hashing der Master-Passwörter (PBKDF2) sowie symmetrische Verschlüsselung (AES-256) aller gespeicherten Zugangsdaten in einer lokalen SQLite-Datenbank.

---

## 🏗️ Architektur & Tech-Stack

Das Projekt ist als Multi-Project Solution aufgebaut:

- Kagitaba.Domain: Kernmodelle (Entities) & Interfaces (0 externe Abhängigkeiten)
- Kagitaba.Application: Geschäftslogik (Passwort-Generator, 30-Tage-Prüfung, Services)
- Kagitaba.Infrastructure: Datenzugriff (EF Core + SQLite) & Kryptografie (AES-256, PBKDF2)
- Kagitaba.Web: Benutzeroberfläche (Blazor Server & MudBlazor UI)

## 🚀 Lokales Setup

1. Repository klonen und Kagitaba.sln in Visual Studio 2022 öffnen.
2. Kagitaba.Web als Startprojekt festlegen.
3. Anwendung starten (F5).