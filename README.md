# Wex Cards — Technical Assessment

A small **ASP.NET Core** solution that implements card issuance, purchase transactions, and **U.S. Treasury**–based currency conversion for balances and transaction retrieval. The design favors clear layering, **EF Core** persistence, **FluentValidation**, and automated tests.

## Architecture

| Project | Role |
|--------|------|
| **Wex.Cards.Domain** | EF Core entities, `CardDbContext`, and domain-oriented registration (connection string, migrations assembly). |
| **Wex.Cards.Currencies** | HTTP client for the [Treasury Reporting Rates of Exchange](https://fiscaldata.treasury.gov/datasets/treasury-reporting-rates-exchange/treasury-reporting-rates-of-exchange) API, filtering and rate-selection rules, and `ICurrencyConversionService` (current vs transaction-dated conversion). |
| **Wex.Cards.Transactions** | Card and transaction application services, validators, and outcome types used by the API. |
| **Wex.Cards.Server** | Web API (controllers, OpenAPI in development). |
| **Wex.Cards.Migrator** | One-shot EF migration runner (invoked before the server starts in local orchestration). |
| **Wex.Cards.AppHost** | **.NET Aspire** app host: provisions **SQLite**, runs the migrator, then starts the server with a shared database connection string. |

**Flow:** The API stores cards and purchase transactions in USD. When a client asks for a **balance** or **single transaction** in another currency, the **Currencies** layer calls Treasury, picks an eligible rate under the rules below, and returns original amounts plus conversion metadata (where applicable). Recording a purchase is validated so **total spend cannot exceed** the card’s credit limit.

## How this maps to the assessment requirements

1. **Create a card** — `POST /cards` accepts a credit limit; the card is persisted and receives a unique id (returned in the response and in `Location`).
2. **Store a purchase transaction** — `POST /cards/{id}/transactions` accepts description, transaction date, and amount, tied to the card id.
3. **Retrieve a transaction in a specified currency** — `GET /transactions/{transactionId}` supports optional `currency` and `country` query parameters. Conversion uses Treasury rates **on or before** the transaction date, drawn from the **prior six months**; if none qualify, the API returns an error aligned with the brief (no eligible rate for conversion).
4. **Available balance in a specified currency** — `GET /cards/{id}/Balance` computes **credit limit minus sum of purchases**, then converts that USD balance using the **latest** Treasury rate for the requested filter when `currency` and/or `country` are supplied.

Automated tests cover validators, card/transaction services, and currency conversion behavior (unit and, where useful, integration-style tests against the Treasury client).

## Running locally

Prerequisites: **.NET SDK** (version targeted by the repo, e.g. .NET 10) and, for the full Aspire experience, the workload/tooling you normally use with **.NET Aspire**.

- Start the **AppHost** project so SQLite is created, migrations run, and the API starts with a consistent connection string.
- Alternatively, run **Wex.Cards.Server** and **Wex.Cards.Migrator** yourself if you configure `ConnectionStrings:CardDb` to the same database file or instance.

Use the development OpenAPI endpoint (when enabled) to explore routes and payloads.

---

## Assumptions and notes

- **SQLite** is used **for reviewer convenience** (single file, no separate database server, aligns with “only Docker + .NET” style expectations for local runs). For **production**, this should be replaced with a **managed, production-grade database** (e.g. SQL Server, PostgreSQL, or Aurora), with connection resiliency, backups, and operational monitoring—not the embedded file approach used here.
- **Treasury API and USD** — The Treasury dataset is expressed in USD per unit of foreign currency. We **assume stored card limits and purchase amounts are in USD**, which matches using those rates consistently for conversion.
- **Converted amounts (no rounding)** — We **do not round** converted currency outputs: values are left as **raw `decimal`** from the Treasury rate calculation. The assessment did not specify rounding (minor units, half-up vs banker’s rounding, per-instrument rules, etc.), so imposing that logic would be a guess. A production system would normally fix rounding per target currency and regulatory or product rules.
- **Currency vs country in the API** — Treasury rows are **not uniquely identifiable by currency alone or by country alone** (e.g. “Dollar” can relate to multiple countries; a country can appear with more than one currency). The conversion API therefore accepts **`currency` and/or `country`**: at least one must be provided. If the filter is **ambiguous** (more than one distinct country–currency pair matches), the service **fails with a clear error** rather than guessing. If only one dimension is supplied, we still require the result set to collapse to a **single** distinct pair after filtering.
- **Credit limit** — We **reject** (validation error) any purchase that would cause **cumulative spend to exceed** the card’s credit limit. This was not spelled out in the PDF; it was treated as a reasonable guardrail for a card product.
- **Questions** — Work was done over a weekend window without sending follow-up questions to the product brief thread; where the brief was silent, the assumptions above apply.

If any of these assumptions should differ for a real product (e.g. multi-currency cards, different rounding, or softer limit handling), the validation and conversion layers are the natural places to adjust behavior.
