# Reports: movement months, stock uploads and code links

**Checked:** 2026-12-17 against `ReportsDbContext` and its configurations (migration `ReportsStockAnalysis`). Schema `reports`; spec [reports/003](../../specs/reports/003-stock-analysis/README.md).

```mermaid
erDiagram
    StockMonths ||--o{ StockRows : "rows, cascade"
    StockMonths {
        bigint Id PK "identity"
        date Month "first day of the month, unique"
        date PeriodFrom
        date PeriodTo "same month; before its end for a running month"
        bool IsPartial "a running month (S-1), never analysed as M"
        varchar260 SourceName "uploaded file name"
        int SkippedRows "rows the parser could not read"
        timestamptz CreatedAt
        timestamptz UpdatedAt "null; last replacing upload"
    }
    StockRows {
        bigint Id PK "identity"
        bigint StockMonthId FK
        date Month "copy of the month, to read by code and month without a join"
        varchar20 Code "1C code, digits without leading zeros = Admin product id, no FK"
        varchar300 Name "newest movement name, «(шт.)» kept"
        varchar300 Group "the group header above the row; null without one"
        numeric18_3 Start
        numeric18_3 In
        numeric18_3 Out
        numeric18_3 End "may be negative (reported, kept)"
    }
    StockUploads {
        uuid Id PK "v7"
        varchar260 FileName
        bigint Size "bytes of the file"
        varchar16 Status "Queued, Processing, Done, Failed"
        int Attempts "starts; a stopped job requeues up to 3"
        bytea Content "the file; null once finished"
        jsonb Result "months, rows, codes, new codes, skipped and negative rows; when Done"
        varchar2000 Error "reason; when Failed"
        timestamptz StartedAt
        timestamptz FinishedAt
        timestamptz CreatedAt "received"
        timestamptz UpdatedAt
    }
    CodeLinks {
        bigint Id PK "identity"
        varchar300 NameKey "sales product name key, unique"
        varchar300 Name
        varchar20 Code "1C code; null for «Не товар»"
        bool NotProduct "«Не товар»: the name sells under no code"
        timestamptz CreatedAt
        timestamptz UpdatedAt
    }
    HiddenStockCodes {
        bigint Id PK "identity"
        varchar20 Code "unique; «Не потрібен» in codes without product"
        timestamptz CreatedAt
        timestamptz UpdatedAt
    }
```

Indexes: `StockMonths(Month)` unique; `StockRows(Code, Month)` for a code's months, `StockRows(Month)` and `StockRows(StockMonthId)`; `StockUploads(Status, CreatedAt)` for the queue, `StockUploads(CreatedAt)` for the list; `CodeLinks(NameKey)` unique with the check `CK_CodeLinks_CodeOrNotProduct` (a code or «Не товар»); `HiddenStockCodes(Code)` unique. A unique violation of a concurrent `PUT` answers 409. `StockRows.Code`, `CodeLinks.Code` and `HiddenStockCodes.Code` refer to Catalog `Products.Id` as a value only, by the [module rules](../../standards/module-rules.md). The analysis reads every row as a projection (about 1 200 codes × 24 months) and computes in memory, so no search index is needed.

The stock upload's message `reports.stock-upload-queued` uses the module's `OutboxMessages` table described in [Reports: sales months, uploads and name links](reports-sales.md).
