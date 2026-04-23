# Council Session Viewer Scripts

Scripts PowerShell e Bash per visualizzare le sessioni di Agent Teams in tempo reale usando layout multi-pannello (Windows Terminal o tmux).

## Panoramica

Questi script permettono di monitorare le sessioni di Council of Agents con pannelli separati per ogni agente (Coordinator, Product Analyst, Architect, QA Strategist) e un pannello di stato che mostra il progresso della deliberazione.

## Script Disponibili

### `watch-council-tmux.ps1` (Windows PowerShell)

Script principale per Windows che crea un layout multi-pannello usando **Windows Terminal** (se disponibile) o finestre PowerShell separate.

**Requisiti:**
- Windows 10/11
- PowerShell 5.1 o superiore
- Windows Terminal (opzionale, ma consigliato)

**Uso:**

```powershell
# Visualizza la sessione più recente
.\watch-council-tmux.ps1

# Visualizza una sessione specifica
.\watch-council-tmux.ps1 -TopicSlug "my-topic-slug"

# Lista sessioni disponibili
.\watch-council-tmux.ps1 -ListSessions
```

**Funzionalità:**
- Rileva automaticamente le sessioni attive (modificate negli ultimi 60 minuti)
- Crea pannelli separati per ogni agente che seguono i log in tempo reale
- Pannello di stato che mostra:
  - Round completati
  - Decisione raggiunta (`decision.md`)
  - Topic rifiutato (`rejection.md`)
  - Escalation (`escalation.md`)

### `council-session-detector.ps1` (Helper)

Script helper per rilevare sessioni attive e leggere la configurazione del council.

**Uso standalone:**

```powershell
.\council-session-detector.ps1
```

Mostra tutte le sessioni attive con i relativi agenti.

### `test-session-detector.ps1` (Test)

Script di test per verificare il funzionamento del session detector.

**Uso:**

```powershell
.\test-session-detector.ps1
```

### `watch-council-tmux.sh` (WSL/Linux/macOS)

Versione Bash per sistemi Unix-like che usa **tmux** nativo.

**Requisiti:**
- Bash
- tmux (`sudo apt-get install tmux` su Debian/Ubuntu, `brew install tmux` su macOS)
- jq (opzionale, per parsing JSON più robusto)

**Uso:**

```bash
# Rendi eseguibile (prima volta)
chmod +x watch-council-tmux.sh

# Visualizza la sessione più recente
./watch-council-tmux.sh

# Visualizza una sessione specifica
./watch-council-tmux.sh -t my-topic-slug

# Lista sessioni disponibili
./watch-council-tmux.sh -l
```

**Controlli tmux:**
- `Ctrl+B` poi `D`: detach dalla sessione (la sessione continua a girare)
- `Ctrl+B` poi `C`: crea nuova finestra
- `Ctrl+B` poi frecce: naviga tra pannelli
- `Ctrl+B` poi `Z`: zoom/unzoom pannello corrente

## Struttura Log

Gli script cercano i log nelle seguenti posizioni:

1. **Root council-log**: `council-console/council-log/{topic-slug}/logs/{agent}.log`
2. **Legacy locations**: `council-console/council-models/{model}/council-log/{topic-slug}/logs/{agent}.log`

I file di round sono in: `council-log/{topic-slug}/round-*.md`

## Layout

Il layout creato è organizzato così:

```
┌─────────────────┬─────────────────┐
│   Coordinator   │  Product Analyst│
├─────────────────┼─────────────────┤
│    Architect    │  QA Strategist  │
├─────────────────┴─────────────────┤
│        Status Panel               │
│  (Round progress, votes, etc.)    │
└───────────────────────────────────┘
```

Ogni pannello agente mostra:
- Log in tempo reale del rispettivo agente
- Timestamp e messaggi
- Output intermedio (se disponibile)

Il pannello di stato mostra:
- Numero di round completati
- Timestamp dell'ultimo round
- Stato finale (decision/rejection/escalation)
- Aggiornamento ogni 2 secondi

## Integrazione con CLI

### Automatic (recommended)

Use the `--watch` flag to launch the viewer automatically when starting a council:

```powershell
cd council-of-agents-web
pnpm council -- --topic "My topic" --watch
```

This spawns a Windows Terminal window (or separate PowerShell windows as fallback) with one pane per agent plus a status panel, all tailing the session logs in real-time.

### Manual

Launch the viewer in a separate terminal after starting a council:

```powershell
# In council-of-agents-web or council-console
pnpm council -- --topic "My topic"

# In another terminal:
cd council-console/src/ps-scripts
.\watch-council-tmux.ps1
```

## Troubleshooting

### Windows Terminal non trovato

Se Windows Terminal non è installato, lo script usa automaticamente finestre PowerShell separate. Per installare Windows Terminal:

- Windows 11: preinstallato
- Windows 10: [Microsoft Store](https://aka.ms/terminal)

### Nessuna sessione trovata

- Verifica che una sessione council sia attiva (lanciata di recente)
- Controlla che i log siano in `council-log/` o `council-models/*/council-log/`
- Usa `-ListSessions` per vedere tutte le sessioni disponibili

### Log file non trovati

Se i file `.log` individuali non esistono (modalità CLI senza Council Console), i pannelli monitoreranno i file `round-*.md` invece.

### tmux non disponibile (Linux/macOS)

Installa tmux:
- Debian/Ubuntu: `sudo apt-get install tmux`
- macOS: `brew install tmux`
- Fedora: `sudo dnf install tmux`

## Note

- Gli script sono standalone e non modificano il comportamento del council
- I log vengono letti in sola lettura
- Le sessioni tmux/Windows Terminal continuano a girare anche dopo la chiusura del terminale principale (tmux) o si chiudono insieme (Windows Terminal)
- Per sessioni molto lunghe, considera di usare `screen` o `tmux` in background su Linux
- **File temporanei**: Windows Terminal crea script temporanei in `%TEMP%\council-watch-{topic-slug}\`. Questi vengono lasciati per permettere il riavvio delle finestre, ma possono essere eliminati manualmente se necessario
