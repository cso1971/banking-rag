# Feature: Team Mates Chat - Visualizzazione Log in Formato Chat

## Panoramica

Questa feature aggiunge una nuova pagina al Council Console che visualizza i log dei Team Mates in formato chat, con avatar personalizzati e formattazione friendly dei messaggi.

## Modifiche Implementate

### 1. Server .NET (`council-console-server-dotnet`)

#### Endpoint API Nuovo
- **Endpoint**: `GET /council/logs/{*logDirPath}`
- **Funzionalità**: Legge i file `.log` da una cartella specificata e restituisce i messaggi parsati in formato JSON
- **Parsing dei Log**: Implementato parsing dei log con:
  - Estrazione timestamp (formato `HH:MM:SS`)
  - Identificazione dell'agente dal nome del file e dal contenuto
  - Rilevamento del tipo di linea (message, tool_call, step, result, council)
  - Rimozione di prefissi markdown per una visualizzazione più pulita

#### Funzioni Helper Aggiunte
- `AgentNameFromFileName()`: Estrae il nome dell'agente dal nome del file log
- `ParseLogContent()`: Parsea il contenuto del log in messaggi strutturati
- `IdentifyAgent()`: Identifica l'agente dal contenuto usando pattern regex
- `DetectLineType()`: Rileva il tipo di linea

#### File Statici
- Aggiunta cartella `wwwroot/agents-avatars/` con gli avatar dei Team Mates:
  - `agents.png` - Coordinator
  - `Product.png` - Product Analyst
  - `Architect.png` - Architect
  - `Tester.png` - QA Strategist

### 2. Frontend React (`council-console-ui`)

#### Nuova Pagina: Team Mates Chat
- **Route**: `/team-mates-chat`
- **Componente**: `src/pages/TeamMatesChat.tsx`
- **Funzionalità**:
  - Input per il percorso della cartella dei log (relativo a `council-console/`)
  - Visualizzazione dei messaggi in formato chat con:
    - Avatar circolari per ogni Team Mate
    - Nome dell'agente e timestamp
    - Formattazione friendly dei messaggi (rimozione markdown)
    - Scroll automatico ai nuovi messaggi
    - Stile dark theme coerente con il resto dell'applicazione

#### Routing
- Aggiunto React Router per navigazione tra pagine
- Route `/` per la console principale
- Route `/team-mates-chat` per la nuova pagina chat
- Link di navigazione nell'header di entrambe le pagine

#### API Client
- Aggiunta funzione `getLogMessages(logDirPath: string)` in `api.ts`
- Interfaccia `LogMessage` e `LogMessagesResponse` per il tipo dei dati

#### Refactoring
- Spostato il componente principale della console in `src/pages/Console.tsx`
- `App.tsx` ora gestisce solo il routing

#### Dipendenze
- Aggiunto `react-router-dom@^6.26.0` al `package.json`

## Struttura File Modificati

```
council-console/
├── src/
│   ├── council-console-server-dotnet/
│   │   ├── Program.cs (modificato - aggiunto endpoint e parsing)
│   │   └── wwwroot/
│   │       └── agents-avatars/ (nuovo - avatar files)
│   └── council-console-ui/
│       ├── package.json (modificato - aggiunto react-router-dom)
│       └── src/
│           ├── App.tsx (modificato - routing)
│           ├── api.ts (modificato - aggiunta funzione getLogMessages)
│           └── pages/ (nuovo)
│               ├── Console.tsx (nuovo - componente console principale)
│               └── TeamMatesChat.tsx (nuovo - pagina chat)
```

## Utilizzo

1. **Installare le dipendenze**:
   ```bash
   cd council-console/src/council-console-ui
   npm install
   ```

2. **Avviare il server .NET e l'UI React**

3. **Navigare alla pagina chat**:
   - URL: `http://localhost:3003/team-mates-chat` (o porta configurata)

4. **Caricare i log**:
   - Inserire il percorso della cartella dei log (es. `council-models/hub-and-spoke-console/council-log/aggiungere-supporto-per-la-persistenza-dei-run-state-nel-council-console-in-modo-188a73db/logs`)
   - Cliccare "Load Logs"

## Mapping Avatar

| Team Mate | File Avatar |
|-----------|------------|
| Coordinator | `agents.png` |
| Product Analyst | `Product.png` |
| Architect | `Architect.png` |
| QA Strategist | `Tester.png` |

## Formato Log Supportato

I log devono essere file `.log` con il seguente formato:
- Timestamp all'inizio della linea: `HH:MM:SS`
- Nome del file determina l'agente di default (es. `architect.log` → "Architect")
- Pattern di identificazione agenti nel contenuto:
  - `- **Product Analyst** —` → Product Analyst
  - `- **Architect** —` → Architect
  - `- **QA Strategist** —` → QA Strategist
  - `[council]` → Coordinator

## Note Tecniche

- Il parsing dei log è basato sul parser esistente in `log-viewer/src/parseCouncilLogs.ts`
- Gli avatar sono serviti come file statici da `wwwroot/agents-avatars/`
- Il percorso dei log è risolto relativamente a `COUNCIL_CONSOLE_ROOT`
- I messaggi sono ordinati per timestamp prima di essere restituiti
