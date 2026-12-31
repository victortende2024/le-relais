# Le Relais

A multi-tenant B2B trade and logistics platform for Zimbabwe, built with .NET 8, SQL Server, and React.

**Le Relais** connects three kinds of business into a single trade network:

- **Sellers** list products, hold stock, issue invoices, and ship
- **Buyers** browse a cross-tenant catalog, place orders, and pay
- **Carriers** accept and deliver shipments with proof of delivery

The core domain is designed around one invariant: **two buyers cannot both take the last unit** — enforced by serializable-transaction atomic stock reservation.

## Run the whole stack in one command

Requirements:
- Docker Desktop (20.10+ with Compose v2)
- ~2 GB free RAM for the SQL Server container
- ~2 GB free disk

### Changing the database password after a first run

SQL Server stores the SA password in the master database inside the
`lerelais-sql-data` volume. Changing `SA_PASSWORD` in `.env` after a first
run has no effect until you wipe the volume:

    docker compose down -v
    docker compose up --build

```bash
git clone https://github.com/victortende2024/le-relais
cd le-relais
docker compose up --build