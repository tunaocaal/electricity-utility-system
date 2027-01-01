# Benchmark

The old API from the internship against this one, on the same data. Measured on 1 January 2027.

## Setup

- Apple M4 with 16 GB of memory. PostgreSQL 18 in Docker, both APIs as Release builds on .NET 10.
- Each API could use at most 2 GB of managed memory (`DOTNET_GCHeapHardLimit`).
- The demo generator filled the new database: 25,000 subscribers, 300,000 readings, 275,000 invoices and
  1,100,000 invoice lines, 2,050,000 rows in total. The same subscribers, meters, contracts, readings, invoices
  and lines were then copied into the old schema, with the indexes the old project shipped.
- The old version is the internship project as of 6 August 2026. My team improved it later in the internship,
  and those improvements are not part of this comparison.

## Ten requests at a time, as the clients call it

The old mobile app called the endpoints without pages. The new API has no such endpoint, so this compares the two
designs, not the same amount of work.

| Request | Median | Size | Failed | Peak memory |
|---|---:|---:|---:|---:|
| Old `GET /api/Fatura/All` | 4,129 ms | 165.6 MB | 2 of 20 (`OutOfMemoryException`) | 2,244 MB |
| Old `GET /api/EndeksOkuma/GetWithDetails` | 3,607 ms | 116.5 MB | 0 of 20 | 2,190 MB |
| New `GET /invoices?page=1&pageSize=20` | 23 ms | 0.03 MB | 0 of 40 | 608 MB |

The memory of the new API is its peak over the whole test, including the requests below. With a 4 GB limit the old
API did not fail, but it was not faster and used up to 2.8 GB.

## The same page, 20 requests at a time

Median of three rounds, after a warm-up.

| Page | Old | New |
|---|---:|---:|
| Invoice list, first 20 | 336 ms | 39 ms |
| Subscriber search by name | 68 ms | 24 ms |

## Where the new API is not much faster

One request at a time, without load:

| Request | Old | New |
|---|---:|---:|
| Invoice list, page 10,000 | 72 ms | 61 ms |
| Summary report | 33 ms | 53 ms |

- Going to a far page by its number is slow in both. The new API can also continue from the last invoice
  (`?after=<id>`), which does not need to skip rows.
- The two reports do not show the same numbers: the old one is a dashboard, the new one sums every month.
