# Reports: sales months, uploads and name links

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
    SalesUploads {
        uuid Id PK "v7, given to the script (R-13)"
        varchar260 FileName
        bigint Size "bytes of the file"
        varchar16 Source "Admin or Key"
        varchar16 Status "Queued, Processing, Done, Failed"
        int Attempts "starts; a stopped job requeues up to 3"
        bytea Content "the file; null once finished"
        jsonb Result "months, lines, unlinked names, skipped rows; when Done"
        varchar2000 Error "reason; when Failed"
        timestamptz StartedAt
        timestamptz FinishedAt
        timestamptz CreatedAt "received"
        timestamptz UpdatedAt
    }
    OutboxMessages {
        uuid Id PK
        varchar Type "reports.sales-upload-queued"
        text Payload "the upload id"
    }
```

Indexes: `SalesMonths(Month)` unique; `SalesLines(Month, ProductKey)` for sums by month, `SalesLines(BuyerKey, Month)` for the buyer filter, GIN trigram indexes on `SalesLines.ProductKey` and `SalesLines.BuyerKey` for word search (LIKE on the lower-case keys); `NameLinks(Kind, NameKey)` unique; `SalesUploads(Status, CreatedAt)` for the queue, `SalesUploads(CreatedAt)` for the list; check `CK_NameLinks_TargetOrMark`: a row has a target unless `NotInAdmin`. `TargetCode` refers to Catalog `Products.Id` or Sales `Counterparties.Id` as a value only, by the [module rules](../../standards/module-rules.md).


`OutboxMessages` is the module's outbox table of the shared outbox ([platform/006](../../specs/platform/006-transactional-outbox/README.md)): the queued upload and its message are saved together, and the scheduler tick delivers it (R-13).
