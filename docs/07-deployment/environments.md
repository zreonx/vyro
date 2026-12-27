# Deployment Environments

| Environment | API Base URL | Storage | Database | Secrets |
|---|---|---|---|---|
| **Local** | `http://localhost:5080` (`10.0.2.2:5080` from Android emulator) | MinIO (`vyro-uploads`, `vyro-media`) | Local PostgreSQL 17 (Docker) | `appsettings.Development.json` + `.env` |
| **Staging** | HTTPS staging domain | Cloud S3/R2 staging buckets | Managed PostgreSQL 17 | Environment variables / secret manager |
| **Production** | HTTPS production domain | Cloud S3/R2 + CDN | Managed PostgreSQL 17 (HA + backups) | Secret manager (never committed) |

Debug Android builds allow cleartext HTTP strictly for local emulator development via `src/debug/AndroidManifest.xml`. Release builds strictly enforce HTTPS.
