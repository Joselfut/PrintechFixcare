# PrintechFixcare Backend API (Phase 2 Scaffold)

## Purpose

This directory contains the Phase 2 backend scaffold for **PrintechFixcare**, built as an **ASP.NET Core Minimal API** targeting **`net10.0`** backed by **SQL Server** (`DB_PrintechFixcare`).

> **Important:** `DB_PrintechFixcare` is intentionally kept separate from `DB_PrintTech_MPS`.

## Setup Guide

### Step 1: Initialize the database

Run `database/schema.sql` against your SQL Server instance using **SQL Server Management Studio (SSMS)** or **`sqlcmd`**:

```bash
sqlcmd -S .\SQLEXPRESS -E -C -i database/schema.sql
```

This creates `DB_PrintechFixcare` (if it does not exist) along with the tables `dbo.Incidencias`, `dbo.PasosSolucion`, and `dbo.HistorialConsultas` and their indexes.

### Step 2: Configure local settings

Copy `backend/appsettings.Development.example.json` to `backend/appsettings.Development.json` (git-ignored so local credentials stay out of source control):

```bash
cp backend/appsettings.Development.example.json backend/appsettings.Development.json
```

Adjust the `ConnectionStrings:PrintechFixcare` value for your local SQL Server Express or LocalDB instance:

- **SQL Server Express:** `Server=.\SQLEXPRESS;Database=DB_PrintechFixcare;Trusted_Connection=True;TrustServerCertificate=True;`
- **LocalDB:** `Server=(localdb)\MSSQLLocalDB;Database=DB_PrintechFixcare;Trusted_Connection=True;TrustServerCertificate=True;`

### Step 3: Run the API

```bash
cd backend && dotnet run
```

## Planned Endpoints

| Method | Path | Description |
| --- | --- | --- |
| `GET` | `/api/health` | Health check for the API and database connectivity |
| `GET` | `/api/incidencias?q=&categoria=` | List or search incidents with optional query (`q`) and category (`categoria`) filters |
| `GET` | `/api/incidencias/{id}` | Retrieve a single incident and its solution steps by ID |
| `POST` | `/api/incidencias` | Create a new incident record |
| `PUT` | `/api/incidencias/{id}` | Update an existing incident record |
| `DELETE` | `/api/incidencias/{id}` | Delete an incident record by ID |
| `POST` | `/api/consultas` | Log a lookup/search query in `dbo.HistorialConsultas` |
