# Reports: sales months and name links

**Checked:** 2026-12-16 against `ReportsDbContext` and its configurations. Schema `reports`; migration history in `reports."__EFMigrationsHistory"`.

```mermaid
erDiagram
    SalesMonths ||--o{ SalesLines : "lines, cascade"
    SalesMonths {
        bigint Id PK "identity"
        date Month "first day of the month, unique"
        date PeriodFrom
        date PeriodTo "same month; before the month's end for a part of it"
        varchar260 SourceName "uploaded file name"
        timestamptz CreatedAt
        timestamptz UpdatedAt "null; last replacing upload"
    }
    SalesLines {
        bigint Id PK "identity"
        bigint SalesMonthId FK
        date Month "copy of the month, for grouping without a join"
        varchar300 BuyerName
        varchar300 BuyerKey "lower case, single spaces"
        varchar300 ProductName
        varchar300 ProductKey "lower case, single spaces"
        numeric18_3 Quantity
        numeric18_2 Turnover
        varchar3 Currency "UAH or USD"
    }
    NameLinks {
        bigint Id PK "identity"
        int Kind "1 product, 2 buyer"
        varchar300 NameKey "unique with Kind"
        varchar300 Name
        varchar50 TargetCode "1C code of the Admin product or client, no FK; null for a mark"
        varchar300 TargetName "its name when linked; null for a mark"
        bool IsManual
        bool NotInAdmin "buyer 1C does not send (R-10)"
        timestamptz CreatedAt
        timestamptz UpdatedAt
    }
    UploadKeys {
        bigint Id PK "identity"
        varchar13 Prefix "kedr_rep_ and 4 characters, to recognise the key"
        char64 Hash "SHA-256 of the key, unique; the key is never stored"
        timestamptz LastUsedAt
        timestamptz RevokedAt "null while the key works"
        timestamptz CreatedAt
        timestamptz UpdatedAt
    }
```

Indexes: `SalesMonths(Month)` unique; `SalesLines(Month, ProductKey)` for sums by month, `SalesLines(BuyerKey, Month)` for the buyer filter, GIN trigram indexes on `SalesLines.ProductKey` and `SalesLines.BuyerKey` for word search (LIKE on the lower-case keys); `NameLinks(Kind, NameKey)` unique; check `CK_NameLinks_TargetOrMark`: a row has a target unless `NotInAdmin`. `TargetCode` refers to Catalog `Products.Id` or Sales `Counterparties.Id` as a value only, by the [module rules](../../standards/module-rules.md).
