# OPF / WMS_DATA Equipment Integration

**Status:** Implemented (equipment catalog pass). Work Order / Work Request lookup is out of scope for this pass.

## Connector architecture

```text
Getac / desktop  --HTTPS-->  Permit Control API  --PostgreSQL-->  opf_equipment*
                                      ^
                                      |
                         PermitControl.EquipmentConnector
                                      |
                         Microsoft.Data.SqlClient (read-only)
                                      |
                         Plant SQL Server / WMS_DATA.dbo.EQUIPMENTS
```

- Dedicated worker process: `PermitControl.EquipmentConnector`
- Independent of the Permit Control API process
- API request handlers never open SQL Server
- Connector reads WMS_DATA, upserts PostgreSQL `opf_equipment`, writes sanitized status / sync runs / command outcomes
- Desktop receives catalog only through the API and caches it in SQLite

## SQL driver selected

**Preferred: `Microsoft.Data.SqlClient`**

| Setting | Value |
| --- | --- |
| Encrypt | `true` (always; never disabled) |
| TrustServerCertificate | `false` by default (certificate validation required) |
| Access | read-only credentials |
| Writes to WMS_DATA | none |

### Temporary TLS trust override

`OPF_SQL_TRUST_SERVER_CERTIFICATE` (or `OpfSql:TrustServerCertificate`) defaults to **false**.

When **true** (temporary testing only):

- `Encrypt=true` (unchanged)
- `TrustServerCertificate=true`

Use this only when the plant SQL Server presents a self-signed certificate that is not trusted by the connector host (for example Ubuntu against `BTP-SQL2022` / `WMS_DATA`) or whose subject does not match the requested hostname. The connector logs a clear warning when validation is disabled.

**Production:** install a trusted SQL Server certificate with a DNS identity that matches the hostname the connector uses. Do not leave `OPF_SQL_TRUST_SERVER_CERTIFICATE=true` in production. Do not disable encryption. Do not change SQL Server or LOTO for this setting.

ODBC remains an option only if the plant SQL Server environment requires it. The Python LOTO ODBC choice does not require Permit Control to use ODBC.

## Source query contract

Database: `WMS_DATA`  
Table: `dbo.EQUIPMENTS`  
Authoritative id: `EQUIPMENTNO`

```sql
SELECT
    LTRIM(RTRIM(EQUIPMENTNO)) AS EquipmentNumber,
    LTRIM(RTRIM(DESCRIPTION)) AS Description,
    LTRIM(RTRIM(FUNCTLOCATION)) AS FunctLocation
FROM dbo.EQUIPMENTS
WHERE EQUIPMENTNO IS NOT NULL
  AND LTRIM(RTRIM(EQUIPMENTNO)) <> N''
ORDER BY EQUIPMENTNO
```

Ping: `SELECT 1`

Contract constants live in `PermitControl.Domain.OpfEquipmentSource` and are used only by the connector.

## PostgreSQL mapping

| Table | Purpose |
| --- | --- |
| `opf_equipment` | Synced catalog (`equipment_number` unique, description, funct_location, active, synced_at) |
| `opf_equipment_integration_status` | Singleton sanitized connection/catalog status (id = 1) |
| `opf_equipment_sync_runs` | Check/refresh audit rows |
| `opf_equipment_commands` | Admin CHECK / REFRESH command queue |

Separate from Administration `equipment` (area-scoped plant config). OPF catalog does not require `AreaId`.

Inactive marking: numbers missing from a successful refresh are set `active = false`; previous good rows are not deleted.

## Refresh strategy

| Trigger | Behavior |
| --- | --- |
| Scheduled | Default every 60 minutes (`EquipmentConnector:RefreshMinutes`) |
| Manual | `POST /api/v1/equipment/refresh` enqueues `REFRESH` for the connector |
| Check | `POST /api/v1/equipment/check` enqueues `CHECK` (ping only) |
| Poll | Connector polls pending commands every 5 seconds |

Failed refreshes leave the last good catalog in place and set catalog state `SYNC_FAILED` (or `NEVER_SYNCED` if never successful).

## Connection-status API

| Method | Path | Auth | Notes |
| --- | --- | --- | --- |
| GET | `/api/v1/equipment` | none beyond Plant Link | Paginated PostgreSQL search (`q`, `page`, `pageSize`) |
| GET | `/api/v1/equipment/status` | none beyond Plant Link | Sanitized status only |
| POST | `/api/v1/equipment/check` | ADMIN / SUPER_ADMIN session | Enqueue CHECK |
| POST | `/api/v1/equipment/refresh` | ADMIN / SUPER_ADMIN session | Enqueue REFRESH |
| GET | `/api/v1/equipment/commands/{id}` | ADMIN / SUPER_ADMIN session | Command outcome |

Status fields: SQL Server Connection, Equipment Catalog Status, Last Successful Refresh, Equipment Count, Last Error.  
Never returns credentials or connection strings.

`GET /api/v1/health/ready` continues to probe Permit Control PostgreSQL only. A WMS_DATA / SQL Server outage must not fail readiness when PostgreSQL remains healthy.

## Administration controls

Administration → System → **Equipment Integration**

Displays:

- SQL Server Connection
- Equipment Catalog Status
- Last Successful Refresh
- Equipment Count
- Last Error

Actions (authorized administrators):

- **CHECK CONNECTION**
- **REFRESH EQUIPMENT**

## SQLite cache behavior

- SyncCoordinator refreshes `reference_catalog` (`catalog = 'equipment'`) when Plant Link is `READY`
- Failed refresh keeps the previous good cache
- Offline search uses the cached catalog
- Empty cache: picker explains catalog is not synchronized; manual entry remains available
- WMS_DATA outages do not block permit creation or draft save

## Security

- Credentials stay server-side on the connector (`OPF_SQL_*` / `OpfSql:*`)
- Read-only SQL Server account
- TLS encryption always on; certificate validation on by default (`TrustServerCertificate=false`)
- `OPF_SQL_TRUST_SERVER_CERTIFICATE=true` is a temporary testing override only; connector warns when enabled
- Status endpoints expose only sanitized states and summaries (never credentials or connection strings)
- Desktop never holds OPF credentials and never queries SQL Server

## Deployment requirements

1. Apply EF migration `OpfEquipmentCatalog` to Permit Control PostgreSQL (do not auto-apply from the app).
2. Deploy `PermitControl.EquipmentConnector` as a separate Windows service / process.
3. Configure connector:

| Variable | Purpose |
| --- | --- |
| `PERMIT_DB_*` / `ConnectionStrings:PermitDatabase` | PostgreSQL (same plant DB as API) |
| `OPF_SQL_HOST` | SQL Server host (e.g. `BTP-SQL2022`) |
| `OPF_SQL_PORT` | Optional, default 1433 |
| `OPF_SQL_DATABASE` | Default `WMS_DATA` |
| `OPF_SQL_USER` / `OPF_SQL_PASSWORD` | Read-only credentials |
| `OPF_SQL_TRUST_SERVER_CERTIFICATE` | Optional, default `false`. Temporary testing only when the plant cert is self-signed / hostname mismatch |
| `EquipmentConnector:RefreshMinutes` | Schedule (default 60) |
| `EquipmentConnector:PollSeconds` | Command poll (default 5) |

4. Production: ensure SQL Server presents a TLS certificate trusted by the connector host with a matching DNS identity. For temporary lab/test against a self-signed cert only, set `OPF_SQL_TRUST_SERVER_CERTIFICATE=true` on the connector.
5. Keep API and connector processes independent; API does not require live WMS_DATA for normal permit requests.

**Redeploy:** changing `OPF_SQL_TRUST_SERVER_CERTIFICATE` (or shipping the connector TLS override) requires redeploying / restarting **PermitControl.EquipmentConnector only**. The Permit Control API, desktop app, PostgreSQL schema, and LOTO are unaffected.

## Tests

| Suite | Coverage |
| --- | --- |
| `OpfEquipmentTests` | Source SQL contract is read-only; command kinds; manage capability |
| `equipmentCatalog.test.ts` | Parse/search cache; Plant Link gating; ready refresh replace |

## Out of scope (this pass)

- Work Order / Work Request lookup
- Live `GET /api/v1/opf/equipment/{number}` read-through
- FUNCTLOCATION → Permit Area automatic mapping
- Historical permit equipment snapshot columns beyond current tag text
