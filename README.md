# PLC Heartbeat Monitor (Next.js + ASP.NET Core)

Reads the Siemens **Int** heartbeat at **`%DB1.DBW6`** (`"L1_General_DB".L1_Heart_Beat`) and shows it in a browser. The PLC is at **`192.168.0.71`**.

## How the PLC logic maps to this app

In TIA Portal, the rung does:

- **IF** `L1_Heart_Beat` (DB1.DBW6) is **non-zero** (the “contact” is on), **THEN** `MOVE` the constant **1** into the same word.

So while the CPU is scanning and the word is left non-zero, the program keeps refreshing it to **1**. If scanning stops, the value is no longer refreshed. An external system (or test) can **write 0** into the word; a healthy PLC that regains the rung will typically bring it back to **1** on the next scan.

This app **only reads** DB1.DBW6. It treats the heartbeat as **alive** when the value is **non-zero** (your UI label: “Alive (non-zero)”). In normal running mode you will usually see **`1`**; other non-zero values are still treated as alive.

S7 communication uses **ISO-on-TCP** to the PLC on **TCP port 102** (not Modbus).

## Configuration (dev)

| Area | Where |
|------|--------|
| PLC IP, rack, slot, DB, offset, CPU type | `backend/PlcHeartbeat.Api/appsettings.json` → `Plc` |
| CORS (browser → API) | `Cors:AllowedOrigins` in the same file |
| Next.js API base URL | `frontend/.env.local` → `NEXT_PUBLIC_API_BASE_URL` |

**API (local default):** `http://localhost:5192`  
**Endpoints:** `GET /api/heartbeat`, `GET /health`

## Run locally (two terminals)

**Terminal 1 — API (polls the PLC):**

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\run-backend.ps1
```

**Terminal 2 — UI:**

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\run-frontend.ps1
```

Open **http://localhost:3000**. The page calls **`http://localhost:5192/api/heartbeat`** about once per second.

**Listen on all interfaces (e.g. another PC on the LAN hits your machine):**

```powershell
dotnet run --project .\backend\PlcHeartbeat.Api\PlcHeartbeat.Api.csproj --launch-profile http-listen-all
```

## Deploy on a virtual server (verify server OS → PLC)

Use this when the **VM must prove** it can reach **`192.168.0.71`** and read the DB (same app, different bind and environment).

### 1) Network path

- The VM needs a **routed path** to the PLC subnet (same VLAN, corporate routing, VPN, etc.).
- **Outbound** from the server: allow **TCP to `192.168.0.71:102`** (S7). If the VM has a local firewall, open **outbound** to that destination (and **inbound** only if you expose the API/UI to other machines—see below).

**Windows (from the VM):**

```powershell
Test-NetConnection 192.168.0.71 -Port 102
```

`TcpTestSucceeded : True` is a good sign (still confirm with the API read).

**Linux (from the VM):** use your distro’s check for TCP 102 to the PLC IP (e.g. `nc -vz 192.168.0.71 102` if available).

On the **PLC / network** side, ensure the CPU or switch **allows the VM’s IP** to use S7 if you use IP-based access control.

### 2) Bind the API on the VM

By default, listening only on `localhost` is not enough for other hosts. Set:

```text
ASPNETCORE_URLS=http://0.0.0.0:5192
```

(Or use the `http-listen-all` profile when running with `dotnet run` from the project folder.)

### 3) PLC and CORS via environment (no code change)

You can override `appsettings` with environment variables (double underscore `__`):

| Variable | Example |
|----------|---------|
| `Plc__Ip` | `192.168.0.71` |
| `Plc__Rack` | `0` |
| `Plc__Slot` | `1` |
| `Plc__CpuType` | e.g. `S71200`, `S71500` (must match CPU; default in repo is `S71200`) |
| `ASPNETCORE_ENVIRONMENT` | `Production` |

**CORS:** If you open the **Next.js** UI in a browser using `http://<VM_IP>:3000`, the browser will call the API on another origin. Either:

- Set explicit origins in config, e.g. `Cors__AllowedOrigins__0=http://10.1.2.3:3000`, `Cors__AllowedOrigins__1=http://your-vm-name:3000`, or  
- With **`appsettings.Production.json`**, `Cors:AllowedOrigins` is empty and the app allows **any** origin (simple for lab VMs; tighten origins when possible).

### 4) Publish and run the API (example)

From the repo root:

```powershell
dotnet publish .\backend\PlcHeartbeat.Api\PlcHeartbeat.Api.csproj -c Release -o .\publish\api
```

Run on the VM (after installing the [.NET runtime](https://dotnet.microsoft.com/download) if you use framework-dependent deploy):

```powershell
cd publish\api
$env:ASPNETCORE_URLS = "http://0.0.0.0:5192"
$env:ASPNETCORE_ENVIRONMENT = "Production"
.\PlcHeartbeat.Api.exe
```

Point **`frontend/.env.local`** (or build-time env) at the VM:

```text
NEXT_PUBLIC_API_BASE_URL=http://<VM_IP_OR_DNS>:5192
```

Build and run the UI on the VM or another machine:

```powershell
cd frontend
npm ci
npm run build
$env:NEXT_PUBLIC_API_BASE_URL = "http://<VM_IP>:5192"
npm run start
```

By default Next listens on all interfaces on port 3000 when started with `npm run start` (verify with your Next version; use `-H 0.0.0.0` if you expose it explicitly).

**Quick API-only check from the VM:**

```powershell
Invoke-RestMethod "http://127.0.0.1:5192/api/heartbeat"
```

You want **`connected: true`**, a **`heartbeatRaw`** value (often **`1`**), and **`heartbeatIsAlive: true`**.

### Production build & deploy (Windows virtual server, RDP)

Use this flow when you **build on your PC** (or a build agent) and **copy** the result to the VM over **RDP** (paste, shared drive, or zip).

1. **On the build machine** (repo root), run the publish script. Pass the API URL **as clients will call it** (VM hostname or IP, no trailing slash):

   ```powershell
   Set-ExecutionPolicy -Scope Process Bypass
   .\scripts\publish-for-production.ps1 -PublicApiBaseUrl "http://YOUR_VM_IP:5192"
   ```

   Optional: **`-SelfContained`** packages the .NET runtime into `artifacts\api` (larger folder, no separate .NET install on the server).

   Outputs **`artifacts\api`**, **`artifacts\frontend`**, and **`artifacts\README-DEPLOY.txt`** with copy/paste run commands.

2. **Copy `artifacts`** to the server (zip → RDP → unzip to e.g. `C:\Apps\plc-heartbeat\`).

3. **On the VM**, install prerequisites **unless** you used `-SelfContained` for the API:

   - [.NET 10 Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (ASP.NET Core bundle if you host multiple apps; for Kestrel-only EXE, the runtime download is enough).
   - [Node.js LTS](https://nodejs.org/) (only if you run the Next.js UI on that VM).

4. **Firewall** (elevated PowerShell) if other PCs must reach the UI/API:

   ```powershell
   New-NetFirewallRule -DisplayName "PLC Heartbeat API 5192" -Direction Inbound -Protocol TCP -LocalPort 5192 -Action Allow
   New-NetFirewallRule -DisplayName "PLC Heartbeat UI 3000" -Direction Inbound -Protocol TCP -LocalPort 3000 -Action Allow
   ```

5. **Run** the API and UI in **two** PowerShell windows (see `artifacts\README-DEPLOY.txt`), or use **Task Scheduler** → “At startup” / “At log on” to run the same commands so they survive logoff (running as a service with [NSSM](https://nssm.cc/) is another common option).

**Important:** `NEXT_PUBLIC_*` is fixed at **Next.js build** time. If you change the public API URL later, rebuild with a new `-PublicApiBaseUrl` (or rebuild on the server with that env set).

## JSON from the API

`GET /api/heartbeat` returns camelCase JSON:

- `connected`
- `heartbeatRaw`
- `heartbeatIsAlive`
- `lastReadUtc`
- `error`

## If connection fails

- From the **VM**, confirm reachability to **`192.168.0.71:102`**.
- **Rack/slot** and **`CpuType`** match the hardware (TIA / device config).
- DB1 is readable with your PG/HMI settings (**optimized block access** / external access as required).
- No firewall block between VM and PLC on port **102**.

## Legacy Python app

The older Flask + snap7 sample (`app.py`, `run.ps1`) is optional and can be removed if unused.
