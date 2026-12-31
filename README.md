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
	
	---

## License

**Le Relais** is shared for **portfolio and evaluation purposes only**.

Copyright © 2026 Victor Tende. All rights reserved.

This source code is made available so that recruiters, hiring managers, and other developers can view, evaluate, and learn from it. You may:

- **View** the code on GitHub
- **Fork** it on GitHub for personal study or evaluation
- **Run** the Docker Compose stack locally to try the demo

You may **not**, without prior written permission from the copyright holder:

- Use this code, in whole or in part, in any commercial product or service
- Redistribute or republish it as your own work
- Incorporate it into another project intended for commercial use
- Offer it, or a modified version of it, as a hosted or managed service

For commercial licensing inquiries, contact vickietende@gmail.com.

See [LICENSE](LICENSE) for the full license terms.

---

*Built with .NET 8, SQL Server 2022, and React — packaged so anyone can run it with `docker compose up --build`.*

```bash
git clone https://github.com/victortende2024/le-relais
cd le-relais
docker compose up --build