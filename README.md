# PrintechFixcare

Aplicación web full-stack para registrar, buscar y consultar soluciones de incidencias técnicas, códigos de error y diagnósticos de equipos de impresión.

Demo frontend: [printechfixcare.vercel.app](https://printechfixcare.vercel.app)

## Fase 2 — Arquitectura Full-Stack (Completada)

### Frontend
- Desarrollado con **HTML, CSS y JavaScript**.
- Integración con la API mediante `js/apiClient.js`.
- Indicador de estado en la interfaz: `API · SQL Server` vs `Modo local`.
- Respaldo automático en `localStorage` cuando la API no está disponible.
- Búsqueda instantánea por código de error, modelo o síntoma y filtro por categoría técnica.
- Creación, edición, consulta detallada y eliminación de incidencias (CRUD).
- Copiar pasos de solución al portapapeles y exportación/importación JSON con validación de esquema.

### Backend
- **C# / .NET 10 Minimal API** ubicada en `backend/`.
- Consultas parametrizadas con `Microsoft.Data.SqlClient` y uso de transacciones.
- Persistencia del campo `Notes` / `Notas` en incidencias.
- Endpoints REST:
  - `GET /api/health`
  - `GET /api/incidencias` (filtros opcionales `?q=` y `?categoria=`)
  - `GET /api/incidencias/{id}`
  - `POST /api/incidencias`
  - `PUT /api/incidencias/{id}`
  - `DELETE /api/incidencias/{id}`
  - `POST /api/consultas`

### Base de datos
- **SQL Server** (`DB_PrintechFixcare`), mantenida separada de `DB_PrintTech_MPS`.
- Esquema inicial en `database/schema.sql`.
- Migración idempotente en `database/migrations/001_add_notas.sql`.

### CI (GitHub Actions)
- **JS Check** (`.github/workflows/js-check.yml`): valida sintaxis JavaScript con `node --check js/app.js js/seed-data.js`.
- **Backend CI** (`.github/workflows/backend-ci.yml`): valida la compilación del backend .NET.

## Instrucciones rápidas para ejecutar en local

1. **Base de datos:** Ejecuta `database/schema.sql` en SQL Server para crear `DB_PrintechFixcare` y luego aplica la migración idempotente `database/migrations/001_add_notas.sql` si la base ya existía.
2. **Configuración del backend:** Crea `backend/appsettings.Development.json` a partir del archivo de ejemplo y configura tu cadena de conexión local a SQL Server.
3. **Iniciar el backend:** En la carpeta `backend/`, ejecuta:
   ```powershell
   $env:ASPNETCORE_ENVIRONMENT="Development"; dotnet run
   ```
4. **Iniciar el frontend:** Abre `index.html` con Live Server en `http://localhost:5500`.

## Roadmap

- **Fase 1 (Completada):** Frontend + `localStorage`.
- **Fase 2 (Completada):** Backend .NET 10 + SQL Server + `apiClient.js` + CI.
- **Fase 3 (Planificada):** Catálogo técnico + asistente de diagnóstico con IA.
