# Schrittweise

Routinen, TODOs und ein ruhiger Fokus-Timer – in kleinen Schritten. Eine barrierearme Alltags-App als
**Blazor-WebAssembly**-Anwendung, die komplett im Browser läuft und über **GitHub Pages** ausgeliefert wird.
Die Oberfläche ist bewusst für das Smartphone gestaltet und wird auf großen Bildschirmen mittig in einem
Smartphone-Rahmen angezeigt.

## Funktionen

- **Heute**: Tagesleiste (7 Tage), Zeitleiste der Routinen mit Status (erledigt, jetzt dran, verpasst, später, ausgelassen).
- **Routinen**: Uhrzeit, Wochentage, Schritte mit Minuten, Vorlagen, Heute auslassen / Doch machen, Erinnerung zur Uhrzeit.
- **TODOs**: einmalige Aufgaben mit Schritten, Fortschritt, Erledigt-Liste.
- **Fokus-Timer**: *Schritt für Schritt* (eigene Zeit je Schritt, +5 Min, Überspringen, Vorziehen, Pause, „Zeit ist um“) oder
  *Pomodoro* (Fokusphasen, kurze und lange Pausen). Zeiten werden aus Zeitstempeln berechnet und überstehen Reload und Tab-Wechsel.
- **Einstellungen**: Erinnerungen, Pomodoro-Zeiten, Schriftgröße (wirkt app-weit), Datenschutz, Impressum.
- **Rückgängig** nach dem Löschen, Beispieldaten beim ersten Start.

### Anpassungen für den Browser

Funktionen, die es nur auf dem Smartphone gibt, wurden übernommen, wo der Browser es erlaubt:

| Im Design (Smartphone)                 | Im Browser                                                                                   |
|----------------------------------------|----------------------------------------------------------------------------------------------|
| Erinnerung auf dem Sperrbildschirm     | Browser-Benachrichtigung (Notification API) und ein Hinweis in der App, solange ein Tab offen ist |
| Timer auf dem Sperrbildschirm          | Restzeit im Titel des Browser-Tabs, Benachrichtigung bei „Zeit ist um“ und Phasenwechseln     |
| „Im System ausgeschaltet“ / Systemeinstellungen öffnen | Hinweis auf die Website-Einstellungen des Browsers, „Erneut prüfen“                  |
| Schriftgröße „Wie im System“           | „Wie im Browser“: folgt der Schriftgröße des Browsers                                        |

## Technik

- .NET 11, Blazor WebAssembly (standalone), C# mit Code-Behind (`.razor.cs`) und CSS-Isolation (`.razor.css`)
- DDD mit getrennten Aggregaten **Routine**, **Todo**, **FocusSession** und **UserSettings**
- [ErrorOr](https://github.com/amantinband/error-or) für Ergebnisse und Validierung
- [MediatR](https://github.com/jbogard/MediatR) **12.5.0** (letzte Version unter Apache-2.0-Lizenz) für Commands und Queries
- Speicherung im `localStorage` des Browsers (System.Text.Json mit Source-Generator), kein Server
- Schrift *Atkinson Hyperlegible* selbst gehostet (SIL Open Font License, siehe `wwwroot/fonts/OFL.txt`)

```
src/
  Schrittweise.Domain/          Aggregate, Value Objects, Fehler (nur ErrorOr)
  Schrittweise.Application/     Commands/Queries + Handler (MediatR), Repository-Schnittstellen, Beispieldaten
  Schrittweise.Infrastructure/  localStorage-Repositories, Benachrichtigungen (JS-Modul)
  Schrittweise.Web/             Blazor-Oberfläche: Seiten, Komponenten, Phone-Frame, Design-Tokens
tests/
  Schrittweise.Domain.Tests/
  Schrittweise.Application.Tests/
```

## Lokal starten

Voraussetzung: .NET SDK 11.

```bash
dotnet run --project src/Schrittweise.Web
dotnet test Schrittweise.slnx
```

## Auf GitHub Pages veröffentlichen

1. Repository auf GitHub anlegen und den Code auf den Branch `main` pushen.
2. In GitHub unter **Settings → Pages → Build and deployment → Source** die Option **GitHub Actions** wählen.
3. Der Workflow `.github/workflows/deploy.yml` testet, veröffentlicht und deployt bei jedem Push auf `main`
   (oder manuell über **Actions → Deploy to GitHub Pages → Run workflow**).

Der Workflow setzt den Basis-Pfad automatisch auf `/<repository-name>/` (bzw. `/` für ein Repository
`<name>.github.io`). Für eine eigene Domain die Repository-Variable `PAGES_BASE_PATH` auf `/` setzen.
Direktaufrufe wie `/todos` funktionieren über eine Kopie der `index.html` als `404.html`.

**Vor dem Veröffentlichen** in `src/Schrittweise.Web/Pages/Privacy.razor` und `Imprint.razor` die Platzhalter
`[NAME]`, `[ADRESSE]` und `[E-MAIL]` ersetzen.
